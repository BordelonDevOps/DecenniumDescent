#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfirePoisonIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_poison_authority_pure_reads_restore_and_strict_history",()=>{
                string thief=CampfireSourceRosterContent.Thief;var policy=CampfireSourceScenario.CreatePoisonPolicy();var codec=new SnapshotCodec();
                var noInventory=new Authority("camp.player",new[]{thief},false,true,Array.Empty<string>(),new[]{thief});
                var noActor=new Authority("camp.player",Array.Empty<string>());var player=CampfireSourceScenario.PlayerAuthority();var s=World(policy);
                var begin=CampPoisonBegin(s);CampHealingReject(s,noInventory,begin);CampHealingReject(s,noActor,begin);CampPoisonCommit(s,begin);
                var started=Bytes(s);Require(s.Execute(player,begin).Outcome==Outcome.Duplicate&&started.SequenceEqual(Bytes(s)),"Preparation retry repeated exclusive claims.");
                CampHealingReject(s,noInventory,begin);CampHealingReject(s,noActor,begin);
                var clock=CampPoisonClock(s,28800);CampPoisonCommit(s,clock,authority:CampfireSourceScenario.PreparationClockAuthority());
                var prepared=s.Capture();var before=Bytes(s);var complete=prepared.SourcePoison.Attempts.Single();
                CampHealingReject(s,new Authority("camp.preparation-clock",new[]{thief}),clock);
                Require(before.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(before),ExecutionProfile.Laboratory))),"Actual completed preparation did not restore strictly.");
                CampPoisonAdverseApproach(s);var coat=CampPoisonCoat(s);CampHealingReject(s,noInventory,coat);CampHealingReject(s,noActor,coat);
                CampHealingReject(s,player,CampPoisonCoat(s,weapon:thief+".dagger.1"));
                CampHealingCommit(s,CampMeleeHandle(s,thief,thief+".dagger.1",HandlingKind.Retrieve));CampHealingReject(s,player,CampPoisonCoat(s));
                CampHealingCommit(s,CampMeleeHandle(s,thief,thief+".dagger.1",HandlingKind.Stow));
                var frozen=Bytes(s);var choices=s.DiscoverCommands(player,thief).Where(x=>x.Command.Kind==CommandKind.ApplyPreparedPoison).ToArray();
                Require(choices.Length==3&&choices.Select(x=>x.Command.PoisonApply.DoseId).Distinct().Count()==3
                    &&choices.All(x=>x.Command.Target==thief+".shortsword.1"&&x.Query.Admissible
                        &&s.QueryCommand(player,x.Command).Admissible&&s.AssessCommandFactsV1(player,x.Command,s.Capture().Revision).Admissible)
                    &&frozen.SequenceEqual(Bytes(s)),"Finite coating discovery/pure facts lost actual doses or held-weapon eligibility.");
                coat=CampPoisonCoat(s);CampPoisonCommit(s,coat);var coated=s.Capture();var bytes=Bytes(s);
                Require(s.Execute(player,coat).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(s)),"Coating retry consumed another dose/Bonus Action.");
                CampHealingReject(s,noInventory,coat);CampHealingReject(s,noActor,coat);
                CampHealingReject(s,player,new Command(coat.Id,coat.Actor,coat.ExpectedRevision,coat.Kind,coat.Target,
                    poisonApply:new SourcePoisonApplyRequest(coated.SourcePoison.Doses.Single(x=>x.RecipeId=="poison.bloodleech").Id)));
                Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),"Actual coating did not restore with physical provenance.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-coating-authority.ddsave"),coated);
                uint seed=CampPoisonClericSeed();var genuine=CampPoisonCleric(seed);var nativePolicy=CampfireSourceScenario.CreatePoisonPolicy(seed);
                var poisoned=genuine.Capture();var app=poisoned.SourcePoison.Applications.Single();var save=poisoned.SourcePoison.Saves.Single();var rejected=new List<string>();
                void Reject(Snapshot baseline,Func<Snapshot,Snapshot> forge,string label,TestOnlySharedWorldPolicy selected=null){
                    var live=Bytes(genuine);var original=codec.Encode(baseline);byte[] malformed=null;bool denied=false;
                    try{malformed=codec.Encode(forge(baseline.Copy()));}catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    if(malformed!=null){Require(!original.SequenceEqual(malformed),"Poison malformed-input control is a no-op: "+label);
                        try{_=new Simulation(selected??nativePolicy,codec.Decode(malformed),ExecutionProfile.Laboratory);}catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}}
                    Require(denied&&live.SequenceEqual(Bytes(genuine)),"Malformed poison history accepted "+label+" or changed genuine state.");rejected.Add(label);
                }
                Reject(prepared,b=>{b.SourcePoison=b.SourcePoison.WithDoses(Array.Empty<SourcePreparedPoisonDose>());return b;},"removed completion's actual physical output",policy);
                Reject(prepared,b=>{b.SourcePoison=b.SourcePoison.WithAttempts(Array.Empty<SourcePoisonRestAttempt>());return b;},"kept doses without completed rest",policy);
                Reject(prepared,b=>{var d=b.SourcePoison.Doses.First();var wrong=new SourcePreparedPoisonDose(d.Id,d.ActorId,d.RecipeId,d.VialId,d.KitId,d.AttemptId,d.SuppliesFactId,d.CreatedCommandId,d.Revision,new RuleTime(0));
                    b.SourcePoison=b.SourcePoison.WithDoses(b.SourcePoison.Doses.Select(x=>x.Id==d.Id?wrong:x));return b;},"backdated prepared contents to genesis",policy);
                Reject(coated,b=>{b.SourcePoison=b.SourcePoison.WithCoatings(Array.Empty<SourcePoisonCoatingRecord>());return b;},"refunded consumed dose and coating",policy);
                Reject(poisoned,b=>{b.SourcePoison=b.SourcePoison.WithAttackAttempts(Array.Empty<SourcePoisonAttackAttempt>());return b;},"erased committed attempt consumption");
                Reject(poisoned,b=>{b.SourcePoison=b.SourcePoison.WithSaves(Array.Empty<SourcePoisonSaveRecord>());return b;},"kept applied poison without its actual save");
                Reject(poisoned,b=>{var changed=new SourcePoisonSaveRecord(save.Id,save.AttackId,save.SettlementCommandId,save.Revision,save.At,save.OwnerId,save.TargetId,
                    save.RecipeId,save.Dc,save.ConstitutionModifier+1,save.ProficiencyBonus,save.Wounds,save.StrainModifier,save.VenombiteModifier,save.OtherTemporaryBonus,
                    save.RawAdvantage,save.RawDisadvantage,save.First,save.Second,save.Selected,save.Aura,save.RandomBefore,save.RandomAfter,save.WordsConsumed,save.AutomaticFailure);
                    b.SourcePoison=b.SourcePoison.WithSaves(new[]{changed});return b;},"invented save modifier while retaining the actual roll");
                Reject(poisoned,b=>{b.SourcePoison=b.SourcePoison.WithApplications(Array.Empty<SourcePoisonApplicationRecord>());return b;},"erased recipe/application provenance");
                Reject(poisoned,b=>{var extended=new SourcePoisonApplicationRecord(app.Id,app.SaveId,app.Revision,app.At,app.OwnerId,app.TargetId,app.RecipeId,app.CalendarId,
                    app.NextTargetTurn+10,app.NormalExpiresAt.AddSeconds(6),app.CriticalExpiresAt,app.NormalComponentId,app.CriticalComponentId,app.CapacityPrevented,app.NormalPrevention,app.CriticalPrevention);
                    b.SourcePoison=b.SourcePoison.WithApplications(new[]{extended});return b;},"extended Poisoned beyond its original future target End");
                Reject(poisoned,b=>{b.SourcePoison=b.SourcePoison.WithEntry("camp.forged.entry",b.SourcePoison.EntryRevision,b.SourcePoison.EntryAt.Value);return b;},"invented phase/locality entry cause");
                CampHealingAdvance(genuine,CampfireSourceRosterContent.Cleric,beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingCommit(genuine,CampHealingRite(genuine,CampfireSourceRosterContent.Cleric,RadianceCurePreference.Poisoned));
                Reject(genuine.Capture(),b=>{b.SourceRadianceUses=Array.Empty<SourceRadianceUseRecord>();return b;},"erased actual poison cure provenance");
                foreach(int wire in new[]{117,118,119,120,121,122,123,124}){
                    var older=wire==117?CampfireSourceScenario.CreatePolicy():wire==118?CampfireSourceScenario.CreateMeleePolicy():wire==119?CampfireSourceScenario.CreateHealingPolicy():
                        wire==120?CampfireSourceScenario.CreateConsecrationPolicy():wire==121?CampfireSourceScenario.CreateInvocationPolicy():wire==122?CampfireSourceScenario.CreateLayOnHandsPolicy():
                        wire==123?CampfireSourceScenario.CreateSmitePolicy():CampfireSourceScenario.CreateBlessingPolicy();var old=World(older);var original=Bytes(old);
                    Require(old.Capture().WireSchemaVersion==wire&&old.Capture().SourcePoison==null&&original.SequenceEqual(Bytes(new Simulation(older,codec.Decode(original),ExecutionProfile.Laboratory))),
                        "Older source factory acquired125 rest/poison state or changed its bytes.");
                    Throws<ArgumentException>(()=>new Simulation(older,codec.Decode(Bytes(genuine)),ExecutionProfile.Laboratory));
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-poison-integrity.txt"),rejected.Concat(new[]{
                    "Malformed negative inputs only; encoded-byte no-op guard. Actual earlier accepted save files are qualified separately. No forged preparation, stock, save, condition or cure is presented as a genuine gameplay producer."}));
            });
        }
    }
}
#endif
