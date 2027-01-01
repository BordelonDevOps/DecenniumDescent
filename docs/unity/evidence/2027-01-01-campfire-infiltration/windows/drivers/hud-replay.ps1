param([Parameter(Mandatory)][string]$Managed,[Parameter(Mandatory)][string]$Name,[string]$Trial='Thief01')
$ErrorActionPreference='Stop'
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
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
public static class HudReplay {
    public static string Capture(string path){
        byte[] raw=File.ReadAllBytes(path);
        var g=new CampfireSourceSession(seed:2,saved:raw,fullReplay:true);
        var s=g.Capture();
        if(!raw.SequenceEqual(g.Save())||!CampfireShadeProfile.IsSelected(s))throw new Exception("Replay mismatch");
        const string id=CampfireSourceRosterContent.Thief;
        string name=Path.GetFileName(path);
        if(name=="genesis.ddsave"){
            if(s.Revision!=0||s.RandomState!=2)throw new Exception("Not fresh seed 2");
            return "r0 seed 2";
        }
        var poison=s.SourcePoison;
        if(CampfireInfiltrationProfile.IsSelected(s)||poison.Doses.Count!=3||poison.Attempts.Count!=1
            ||poison.BeneficialCompletedAt!=new RuleTime(CampfirePoisonProfile.WatchSeconds)
            ||!poison.SuppliesConsumed||poison.Doses.Any(d=>d.IsIssued||d.AttemptId!=poison.Attempts[0].Id
                ||d.At!=poison.BeneficialCompletedAt||d.Revision<1))
            throw new Exception("Legacy Watch provenance or resource cost changed");
        var coat=poison.Coatings.Single(a=>a.ActorId==id);
        var dose=poison.Doses.Single(d=>d.Id==coat.DoseId);
        var hiddenCue=SourceThiefRules.AttemptedHide(s);
        var vanished=SourceThiefRules.Vanished(s);
        var spent=s.WorldIntervals.Single(i=>i.ActorId==id).ActionSpent;
        var bonus=s.BonusActions.Single(i=>i.ActorId==id).Available;
        bool before=name=="prefix.ddsave",end=name=="vanish.ddsave";
        if(!before && !end && name!="strike.ddsave")throw new Exception("Unexpected file");
        if(dose.RecipeId!="poison.bloodleech"||coat.BonusActionPaid!=1||before!=hiddenCue
            ||before==spent||end==bonus||end!=vanished||end==SourceThiefRules.VanishAvailable(s))
            throw new Exception("Invalid Thief payment, coating or concealment");
        if(before){
            if(!coat.Present||!g.Options(id).Any(c=>CampfireCoordination.IsPlannedStrike(s,c)))
                throw new Exception("Missing Backstab plan or weapon coating");
        }else{
            var attempt=poison.AttackAttempts.Single(a=>a.DoseId==dose.Id&&a.WeaponId==coat.WeaponId);
            var hit=s.MeleeAttacks.Single(a=>a.Id==attempt.AttackId);
            var save=poison.Saves.Single(x=>x.Id==attempt.SaveId);
            if(!hit.Attack.Hit||hit.AttackerId!=id||hit.TargetId!=CampfireSourceScenario.Enemies[2]
                ||save.Success||save.RecipeId!=dose.RecipeId||save.AttackId!=hit.Id||save.TargetId!=hit.TargetId
                ||!poison.Applications.Any(a=>a.Revision==hit.Revision&&a.RecipeId==dose.RecipeId&&a.TargetId==hit.TargetId))
                throw new Exception("Changed strike or poison resolution");
        }
        return $"r{s.Revision} hideCue {hiddenCue} ActionSpent {spent} BonusAvailable {bonus} Vanish {vanished} poison {dose.RecipeId} Watch 28800 verified RNG {s.RandomState}";
    }
}
'@
Add-Type -ReferencedAssemblies $refs -TypeDefinition $code
$checks=@(foreach($folder in $Trial){
    foreach($f in Get-ChildItem -LiteralPath "$PSScriptRoot/$folder" -Filter '*.ddsave'){
        [ordered]@{folder=$folder;file=$f.Name;restored=[HudReplay]::Capture($f.FullName);identical=$true;sha256=(Get-FileHash $f.FullName).Hash}
    }
})
if($checks.Count -ne 4 -or @($checks.file|Sort-Object -Unique).Count -ne 4){throw 'Expected four HUD snapshots'}
[ordered]@{assemblies=$assemblies;fullReplay=$true;checks=$checks}|ConvertTo-Json -Depth 6|Set-Content "$PSScriptRoot/$Name.json"
Write-Host "PASS $($checks.Count) strict HUD saves"
