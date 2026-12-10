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
        private static void AddCampfireTechniquesIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_techniques_current_authority_pure_reads_and_finite_atomic_denials",()=>{
                var s=CampTechLoaded(SeedForNatural(18));string soldier=CampfireSourceRosterContent.Soldier,target=CampfireSourceScenario.Enemies[0];
                var player=CampfireSourceScenario.PlayerAuthority();var noActor=new Authority("camp.player",Array.Empty<string>());
                var noInventory=new Authority("camp.player",CampfireSourceScenario.Party,false,true,Array.Empty<string>(),CampfireSourceScenario.Party);
                var frozen=Bytes(s);var options=s.DiscoverCommands(player,soldier).Where(x=>x.Command.Kind==CommandKind.WarningShot||x.Command.Kind==CommandKind.CoveringFire).ToArray();
                Require(options.Length==12&&options.GroupBy(x=>x.Command.Kind).All(g=>g.Select(x=>x.Command.Target).OrderBy(x=>x,StringComparer.Ordinal)
                    .SequenceEqual(CampfireSourceScenario.Enemies.OrderBy(x=>x,StringComparer.Ordinal)))
                    &&options.All(x=>x.Query.Admissible&&s.QueryCommand(player,x.Command).Admissible&&s.AssessCommandFactsV1(player,x.Command,s.Capture().Revision).Admissible)
                    &&frozen.SequenceEqual(Bytes(s)),"Pure technique discovery omitted actual enemies, invented subjects, or changed state/RNG.");
                var cast=CampSourceRanged(s,CommandKind.CoveringFire,target);CampHealingReject(s,noActor,cast);CampHealingReject(s,noInventory,cast);
                CampHealingReject(s,player,new Command("camp.tech.wrong-weapon",soldier,s.Capture().Revision,CommandKind.WarningShot,target,
                    ranged:new RangedRequest(s.Capture().Encounter.CurrentTurnId,"camp.no-such-weapon","",0)));
                CampHealingReject(s,player,CampSourceRanged(s,CommandKind.WarningShot,CampfireSourceRosterContent.Cleric));
                CampTechCommit(s,cast);var paid=Bytes(s);Require(s.Execute(player,cast).Outcome==Outcome.Duplicate&&paid.SequenceEqual(Bytes(s)),"Technique retry duplicated payment/effect.");
                CampHealingReject(s,noActor,cast);CampHealingReject(s,noInventory,cast);
                var conflict=new Command(cast.Id,cast.Actor,cast.ExpectedRevision,CommandKind.WarningShot,target,ranged:cast.Ranged);
                CampHealingReject(s,player,conflict);
                CampHealingReject(s,player,CampSourceRanged(s,CommandKind.WarningShot,CampfireSourceScenario.Enemies[1]));
                CampTechAdvance(s,CampfireSourceRosterContent.Thief);CampHealingReject(s,player,CampSourceRanged(s,CommandKind.WarningShot,target));
                var retained=Bytes(s);Require(s.Execute(player,cast).Outcome==Outcome.Duplicate&&retained.SequenceEqual(Bytes(s)),"Matching retry after real turn advance rechecked fresh gameplay.");
                CampHealingReject(s,noInventory,cast);CampHealingReject(s,noActor,cast);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-techniques-current-authority.ddsave"),s.Capture());
                // Empty magazine is earned by a real one-bolt load and one paid shot, with29 reserve untouched.
                var empty=CampTechLoaded(SeedForNatural(1),bolts:1);CampTechCommit(empty,CampSourceRanged(empty,CommandKind.WarningShot,target));
                CampTechAdvance(empty,soldier,true);Require(empty.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==0
                    &&empty.Capture().AmmunitionLots.Single().AvailableQuantity==29,"One paid miss failed to produce the genuine empty magazine.");
                CampHealingReject(empty,player,CampSourceRanged(empty,CommandKind.CoveringFire,target));
                new FileSaveStore().Save(Path.Combine(directory,"campfire-techniques-earned-empty-magazine.ddsave"),empty.Capture());
                // Real custody loss, without altering a record or granting another weapon.
                var hands=CampTechLoaded(SeedForNatural(18));CampTechCommit(hands,CampMeleeHandle(hands,soldier,CampfireSourceRosterContent.SoldierWeaponId,HandlingKind.Drop));
                CampHealingReject(hands,player,CampSourceRanged(hands,CommandKind.CoveringFire,target));
            });
            cases.Add("campfire_techniques_strict_effect_attack_recharge_and_source_history",()=>{
                uint seed=SeedForNatural(18);var policy=CampfireSourceScenario.CreateTechniquesPolicy(seed);var codec=new SnapshotCodec();
                var s=CampTechLoaded(seed);CampTechCommit(s,CampSourceRanged(s,CommandKind.CoveringFire,CampfireSourceScenario.Enemies[0]));
                var baseline=s.Capture();var denied=new List<string>();
                void Reject(Func<Snapshot,Snapshot> forge,string label){
                    var live=Bytes(s);byte[] malformed=null;bool rejected=false;
                    try{malformed=codec.Encode(forge(baseline.Copy()));}catch(ArgumentException){rejected=true;}catch(InvalidDataException){rejected=true;}
                    if(malformed!=null){Require(!codec.Encode(baseline).SequenceEqual(malformed),"No-op malformed technique input: "+label);
                        try{_=new Simulation(policy,codec.Decode(malformed),ExecutionProfile.Laboratory);}catch(ArgumentException){rejected=true;}catch(InvalidDataException){rejected=true;}}
                    Require(rejected&&live.SequenceEqual(Bytes(s)),"Forged technique history accepted "+label+" or changed real state.");denied.Add(label);
                }
                Reject(b=>{b.SoldierTacticalEffects=Array.Empty<SoldierTacticalEffectRecord>();return b;},"erased successful hit effect");
                Reject(b=>{var x=b.SoldierTacticalEffects.Single();b.SoldierTacticalEffects=new[]{new SoldierTacticalEffectRecord(x.Id,x.Kind,x.SourceActorId,
                    CampfireSourceScenario.Enemies[1],x.OriginAttackId,x.ApplicationOrder,x.AppliedRevision,x.AppliedAt,x.ExpiryActorId,x.ExpirySlot,x.ExpiryPhase)};return b;},"aliased actual hit target");
                Reject(b=>{var x=b.SoldierTacticalEffects.Single();b.SoldierTacticalEffects=new[]{new SoldierTacticalEffectRecord(x.Id,x.Kind,x.SourceActorId,x.TargetActorId,
                    x.OriginAttackId,x.ApplicationOrder,x.AppliedRevision,x.AppliedAt,x.ExpiryActorId,x.ExpirySlot+10,x.ExpiryPhase)};return b;},"extended future expiry");
                Reject(b=>{b.SoldierTacticalEffects=b.SoldierTacticalEffects.Select(x=>x.Resolve(SoldierTacticalEffectStatus.Consumed,b.Revision,"camp.unearned-consumer")).ToArray();return b;},"invented consuming attack");
                Reject(b=>{b.TacticalAttackAudits=Array.Empty<TacticalAttackAuditRecord>();return b;},"erased native attack audit");
                Reject(b=>{b.RangedAttacks=Array.Empty<RangedAttackRecord>();return b;},"erased paid technique attack");
                Reject(b=>{b.CharacterFeatureRuntime=b.CharacterFeatureRuntime.Select(x=>x.ActorId==CampfireSourceRosterContent.Soldier
                    ?new CharacterFeatureRuntimeRecord(x.ActorId,x.LastRegularStart,x.BonusActionAvailable,x.RepositionRechargeRemaining,x.RepositionTurnOrdinal,
                        x.RepositionBudgetRemaining,x.WarningShotRechargeRemaining,0,x.TacticalAssessmentRechargeRemaining,x.SuppressionFireRechargeRemaining):x).ToArray();return b;},"refunded independent Covering recharge");
                Reject(b=>{b.CharacterFeatureGrants=b.CharacterFeatureGrants.Where(x=>x.FeatureId!=CharacterFeatureIds.CoveringFire).ToArray();return b;},"erased chronological selected grant");
                var bytes=Bytes(s);Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),"Actual paid technique failed strict restore.");
                var old=World(CampfireSourceScenario.CreateOverwatchPolicy(seed));var oldBytes=Bytes(old);
                Require(old.Capture().WireSchemaVersion==126&&oldBytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),codec.Decode(oldBytes),ExecutionProfile.Laboratory)))
                    &&!old.DiscoverCommands(CampfireSourceScenario.PlayerAuthority(),CampfireSourceRosterContent.Soldier).Any(x=>x.Command.Kind==CommandKind.WarningShot||x.Command.Kind==CommandKind.CoveringFire),
                    "New selected-technique profile changed the preceding126 factory/admitted command boundary.");
                File.WriteAllLines(Path.Combine(directory,"campfire-techniques-forgery-controls.txt"),denied);
            });
        }
    }
}
#endif
