param([Parameter(Mandatory)][string]$Managed,[Parameter(Mandatory)][string]$Name)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$refs=@(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll'|ForEach-Object FullName)
$assemblies=[ordered]@{}
foreach($part in 'Core','Persistence','LabModel'){
    $dll=Get-Item -LiteralPath "$Managed/Decennium.Foundation.$part.dll"
    if([Reflection.Assembly]::LoadFrom($dll.FullName).Location -ne $dll.FullName){throw 'Wrong DLL'}
    $refs+=$dll.FullName
    $assemblies[$dll.Name]=(Get-FileHash -LiteralPath $dll.FullName).Hash
}
$code=@'
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;

public sealed class InfiltrationCheck {
    const string Thief = CampfireSourceRosterContent.Thief;
    const string Weapon = "camp.party.thief.shortsword.1";
    public uint Seed;
    public string Profile, Recipe, OpeningAction, WeaponId;
    public string[] OfferRecipes;
    public long OpeningTime, OpeningRevision, CoatingRevision, HideRevision;
    public int WatchAttempts;
    public bool Issued, PaidBonusAction, PaidHide, Restored, AttemptedHide, ContinuedIdentically;
    public Dictionary<string,string> StrictSha256 = new Dictionary<string,string>();
    public List<string> Trace = new List<string>();
    CampfireSourceSession game, mirror;

    void Check(bool ok,string why) {
        if(!ok)throw new InvalidDataException("Seed "+Seed+" "+why+" after "+String.Join(" ",Trace));
    }
    void Stock(Snapshot s){
        var p=s.SourcePoison;
        Check(CampfireInfiltrationProfile.IsSelected(s) && s.ContentFingerprint==Profile,"profile selection");
        Check(p.OwnerId==Thief && p.Attempts.Count==0 && p.Active==null && !p.PreparationOpen
            && p.BeneficialCompletedAt==null && !p.SuppliesConsumed,"unexpected preparation Watch or supplies");
        Check(p.Doses.Count==3 && p.Doses.Select(x=>x.RecipeId).SequenceEqual(CampfirePoisonProfile.Recipes)
            && p.Doses.Select(x=>x.VialId).SequenceEqual(CampfirePoisonProfile.VialIds)
            && p.Doses.Select(x=>x.Id).Distinct().Count()==3,"dose inventory");
        Check(p.Doses.All(x=>x.ActorId==Thief && x.IsIssued && x.Revision==0
            && x.At==default(RuleTime) && x.AttemptId=="" && x.CreatedCommandId==""
            && x.SuppliesFactId=="" && x.KitId==""),"dose origin");
    }
    void RoundTrip(string stage){
        byte[] raw=game.Save();
        var replay=new CampfireSourceSession(seed:Seed,saved:raw,fullReplay:true);
        Check(raw.SequenceEqual(replay.Save()),"strict replay "+stage);
        var s=replay.Capture(); Stock(s);
        Check(s.Revision==game.Capture().Revision && s.Receipts.Length==s.Revision,"receipt count "+stage);
        var loaded=CampfireSourceSession.LoadPlayerSnapshot(s);
        Check(loaded.SourceSeed==Seed && raw.SequenceEqual(loaded.Save()),"player seed and bytes "+stage);
        if(mirror!=null)Check(raw.SequenceEqual(mirror.Save()),"resumed continuation "+stage);
        mirror=loaded;
        StrictSha256.Add(stage,Convert.ToHexString(SHA256.HashData(raw)));
    }
    void Submit(Command c){
        Check(c.Actor==Thief,"wrong option actor");
        Check(game.SubmitPlayer(c).Outcome==Outcome.Committed,"submission "+c.Kind);
        if(mirror!=null)Check(mirror.SubmitPlayer(c).Outcome==Outcome.Committed,"continuation "+c.Kind);
        var s=game.Capture();
        Trace.Add($"r{s.Revision} {c.Kind} t={s.RuleClock.Numerator}/{s.RuleClock.Denominator}");
        Check(s.RuleClock<new RuleTime(CampfirePoisonProfile.WatchSeconds) && s.Encounter==null
            && s.SourceApproach.Phase==CampfireApproachPhase.Approach,"premature entry or Watch");
        Stock(s);
    }
    IReadOnlyList<Command> Options(){
        var opts=game.Options(Thief);
        Check(!opts.Any(x=>x.Kind==CommandKind.BeginPoisonPreparation || x.Kind==CommandKind.InterruptPoisonPreparation),"Watch offered");
        return opts;
    }
    void Advance(){
        Check(Trace.Count<64,"unexpected clock progress");
        var c=Options().Where(x=>x.Kind==CommandKind.AdvanceClock && x.X>0 && x.Y>0)
            .OrderBy(x=>x.X/(decimal)x.Y).FirstOrDefault();
        Check(c!=null,"no native clock boundary");
        Submit(c);
    }
    void Finish(){
        while(game.Capture().SourceApproach.PendingActivity!=null)Advance();
    }
    void CheckOpening(){
        game=new CampfireSourceSession(seed:Seed,infiltration:true);
        var genesis=game.Capture(); Profile=genesis.ContentFingerprint; Stock(genesis);
        Check(genesis.Revision==0 && genesis.RandomState==Seed && genesis.RuleClock==default(RuleTime)
            && genesis.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation,"genesis");
        RoundTrip("genesis");
        var command=Options().Single(x=>x.Kind==CommandKind.BeginCampfireApproach);
        Submit(command);
        var s=game.Capture(); var first=CommandHistory.Read(s.Receipts.Single());
        Check(s.Revision==1 && s.RandomState==Seed && s.RuleClock==default(RuleTime)
            && first.Kind==CommandKind.BeginCampfireApproach && first.Actor==Thief
            && s.SourceApproach.BeginCommandId==command.Id && s.SourceApproach.BeganAt==default(RuleTime)
            && s.SourcePoison.Coatings.Count==0,"opening action, RNG or clock");
        Check(s.MeleeWeaponReadiness.Any(x=>x.ItemId==Weapon && x.Kind==WeaponReadinessKind.Held)
            && s.Lives.Single(x=>x.ActorId==Thief).HeldItems.Contains(Weapon),"weapon not already held");
        OpeningRevision=s.Revision;OpeningTime=s.RuleClock.Numerator;
        OpeningAction=first.Kind.ToString();Issued=s.SourcePoison.Doses.All(x=>x.IsIssued);
        Check(!Options().Any(x=>x.Kind==CommandKind.BeginCampfireApproach),"duplicate Begin offered");
        RoundTrip("approach");
    }
    void ApplyAndHide(int recipe){
        while(!Options().Any(x=>x.Kind==CommandKind.ApplyPreparedPoison))Advance();
        var s=game.Capture();
        var offers=Options().Where(x=>x.Kind==CommandKind.ApplyPreparedPoison && x.Target==Weapon).ToArray();
        OfferRecipes=offers.Select(c=>s.SourcePoison.Doses.Single(d=>d.Id==c.PoisonApply.DoseId).RecipeId)
            .Distinct().OrderBy(id=>id,StringComparer.Ordinal).ToArray();
        Check(OfferRecipes.SequenceEqual(CampfirePoisonProfile.Recipes.OrderBy(id=>id,StringComparer.Ordinal)),"three selectable recipes");
        var dose=s.SourcePoison.Doses[recipe];
        var c=offers.Single(x=>x.PoisonApply.DoseId==dose.Id);
        Submit(c);
        var pending=game.Capture();
        Check(pending.SourceApproach.PendingActivity?.BonusActionPaid==true
            && pending.SourcePoison.Coatings.Count==0,"coating payment and reservation");
        RoundTrip("coatingPending");
        Finish();s=game.Capture();
        var coating=s.SourcePoison.Coatings.Single();
        Check(coating.Present && coating.DoseId==dose.Id && coating.WeaponId==Weapon
            && coating.ActorId==Thief && coating.BonusActionPaid==1,"completed coating");
        Recipe=dose.RecipeId;WeaponId=coating.WeaponId;PaidBonusAction=true;CoatingRevision=s.Revision;
        RoundTrip("coated");
        while(!Options().Any(x=>x.Kind==CommandKind.Hide))Advance();
        Submit(Options().Single(x=>x.Kind==CommandKind.Hide));
        Check(game.Capture().SourceApproach.PendingActivity?.ActionPaid==true,"Hide payment");
        RoundTrip("hidePending");
        Finish();s=game.Capture();
        Check(SourceThiefRules.AttemptedHide(s) && s.SourcePoison.Coatings.Single().Present,"Hide attempt and coating");
        Check(!Options().Any(x=>x.Kind==CommandKind.ApplyPreparedPoison && x.PoisonApply.DoseId==dose.Id),"reused dose");
        HideRevision=s.Revision;PaidHide=true;AttemptedHide=true;WatchAttempts=s.SourcePoison.Attempts.Count;
        RoundTrip("hideAttempted");
        Restored=true;ContinuedIdentically=true;
    }
    public static InfiltrationCheck Run(uint seed,int recipe){
        var check=new InfiltrationCheck{Seed=seed};
        check.CheckOpening();check.ApplyAndHide(recipe);
        return check;
    }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
$index=0
$checks=@(foreach($seed in 1,2,3,4,9,14,19,816){
    $case=[InfiltrationCheck]::Run([uint32]$seed,$index%3)
    Write-Host "Seed $seed approach r$($case.OpeningRevision), $($case.Recipe), Hide attempt r$($case.HideRevision)"
    $index++
    $case
})
[ordered]@{status='PASS';assemblies=$assemblies;fullReplay=$true;scope='Windows player DLLs in fresh pwsh. Public session options, native opening, coating and Hide. No automatic Hide success assumed.';driverSha256=(Get-FileHash -LiteralPath $PSCommandPath).Hash;checks=$checks}|ConvertTo-Json -Depth 9|Set-Content -LiteralPath "$PSScriptRoot/$Name.json"

