#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static TestOnlySharedWorldPolicy SoldierFiringPolicy(uint seed,long targetHp=26,long targetSight=30)
            =>new TestOnlySharedWorldPolicy(SoldierCharacterBuildFixture.ForTacticalTechniques(),new OverwatchFoundationFixture(),
                new CharacterAdvancementFixture(null,false,false,true,true,true,true,true),new SharedCombatFixture(targetHp,seed,26))
                .EnableObservation(new ObservationFixture(8,8,Array.Empty<ObservationGridCell>(),new[]{
                    new ObservationSightProfile(TestOnlyPolicy.ActorId,30,30),
                    new ObservationSightProfile(TestOnlyPolicy.CompanionId,30,30),
                    new ObservationSightProfile(AdditionalTacticalActor.Id,targetSight,targetSight)}))
                .EnableSoldierSniperShotV1();

        private static void AddSoldierFiringEvidenceCases(Dictionary<string,Action> cases,string directory)
        {
            var host=TestOnlySharedWorldPolicy.Host();var codec=new SnapshotCodec();
            cases.Add("soldier_firing_visible_hit_miss_and_casualty_retain_pre_damage_evidence",()=>{
                foreach(int natural in new[]{18,1})foreach(long hp in new[]{26L,1L}) {
                    var p=SoldierFiringPolicy(SeedForNatural(natural),hp);var s=World(p);PrepareSoldierTechniqueTurn(s);
                    var before=s.Capture();var command=SniperCommand(s);var shooter=before.Actors.Single(x=>x.Id==command.Actor);
                    Require(ObservationRules.CanSee(before,AdditionalTacticalActor.Id,command.Actor),"The authored target could not see the firing position before the shot.");
                    WorldCommit(s,command);var after=s.Capture();var shot=after.RangedAttacks.Single();
                    Require(shot.Attack.Hit==(natural!=1),"The firing evidence case did not exercise its intended hit or miss.");
                    foreach(string observer in new[]{TestOnlyPolicy.CompanionId,AdditionalTacticalActor.Id}) {
                        var knowledge=after.ObserverKnowledge.Single(x=>x.ObserverId==observer&&x.TargetId==command.Actor);
                        // Knowledge is the latest observation, not an append-only event log.
                        // Continuous sight supersedes AttackEvidence at command end; a
                        // firing observer incapacitated by this hit retains AttackEvidence.
                        var expected=observer==AdditionalTacticalActor.Id&&hp==1&&natural==18
                            ?ObservationEvidenceKind.AttackEvidence:ObservationEvidenceKind.DirectSight;
                        Require(knowledge.Evidence==expected&&knowledge.CurrentLocationKnown
                            &&knowledge.LastKnownX==new RuleQuantity(shooter.X)&&knowledge.LastKnownY==new RuleQuantity(shooter.Y)
                            &&knowledge.EvidenceAt==before.RuleClock&&knowledge.EvidenceRevision==after.Revision,
                            "A directly seeing observer lost firing-time provenance, including on a miss or after target damage.");
                    }
                    if(hp==1&&natural==18)Require(after.Lives.Single(x=>x.ActorId==AdditionalTacticalActor.Id).Hp==0,
                        "The casualty case did not make its observer unable to see after damage.");
                    Require(before.ObserverKnowledge.Where(x=>x.TargetId!=command.Actor).All(x=>after.ObserverKnowledge.Any(x.SameAs)),
                        "Firing propagated knowledge unrelated to the observed shooter.");
                }
            });
            cases.Add("soldier_firing_each_observer_is_independent_and_rejection_retry_restore_preserve_evidence",()=>{
                var p=SoldierFiringPolicy(SeedForNatural(1),targetSight:0);var s=World(p);PrepareSoldierTechniqueTurn(s);
                var before=s.Capture();var frozen=Bytes(s);var command=SniperCommand(s);
                var denied=new Command("firing.wrong-turn",command.Actor,before.Revision,CommandKind.SniperShot,command.Target,
                    ranged:new RangedRequest("wrong.turn",RepeatingCrossbowFixture.WeaponId,"",0));
                Require(s.Execute(host,denied).Outcome==Outcome.Rejected&&Bytes(s).SequenceEqual(frozen),
                    "Rejected firing changed observer evidence or other native state.");
                var restoredBefore=new Simulation(p,codec.Decode(frozen),ExecutionProfile.Laboratory);
                WorldCommit(s,command);WorldCommit(restoredBefore,command);var after=s.Capture();
                Require(Bytes(s).SequenceEqual(Bytes(restoredBefore)),
                    "The shot did not replay through the same independent observer checks.");
                var seen=after.ObserverKnowledge.Single(x=>x.ObserverId==TestOnlyPolicy.CompanionId&&x.TargetId==command.Actor);
                var unseenBefore=before.ObserverKnowledge.Where(x=>x.ObserverId==AdditionalTacticalActor.Id).ToArray();
                var unseenAfter=after.ObserverKnowledge.Where(x=>x.ObserverId==AdditionalTacticalActor.Id).ToArray();
                Require(seen.Evidence==ObservationEvidenceKind.DirectSight&&seen.EvidenceRevision==after.Revision
                    &&unseenBefore.Length==unseenAfter.Length&&unseenBefore.All(x=>unseenAfter.Any(x.SameAs)),
                    "A non-seeing target acquired evidence from another observer, or the eligible observer did not receive evidence.");
                var accepted=Bytes(s);var path=Path.Combine(directory,"soldier-firing-evidence.ddsave");new FileSaveStore().Save(path,after);
                var restored=new Simulation(p,new FileSaveStore().Load(path),ExecutionProfile.Laboratory);
                Require(accepted.SequenceEqual(Bytes(restored))&&restored.Execute(host,command).Outcome==Outcome.Duplicate
                    &&accepted.SequenceEqual(Bytes(restored)),"Firing evidence changed on strict restore or an exact retry.");
            });
            cases.Add("soldier_firing_isolated_sensory_conditions_prevent_disclosure",()=>{
                // Detached condition controls qualify the exact predicate only; they are
                // not a gameplay producer for hidden-attacker reveal or sensory events.
                foreach(string kind in new[]{"Blinded","Unconscious","Invisible"}) {
                    var p=SoldierFiringPolicy(SeedForNatural(1));var s=World(p);PrepareSoldierTechniqueTurn(s);
                    var snapshot=s.Capture();var command=SniperCommand(s);
                    string affected=kind=="Invisible"?command.Actor:AdditionalTacticalActor.Id;
                    snapshot.Conditions=snapshot.Conditions.Select(j=>j.Target!=affected?j:ConditionHistory.Restore(j)
                        .Append(ConditionOperation.Apply("firing.control."+kind,j.Now,CJApp("firing.effect."+kind,kind),
                            kind=="Unconscious"?"firing.control.prone":"")).State.Journal).ToArray();
                    var before=snapshot.ObserverKnowledge.Where(x=>x.ObserverId==AdditionalTacticalActor.Id).ToArray();
                    var method=typeof(TestOnlySharedWorldPolicy).GetMethod("RecordProjectileFiringEvidence",BindingFlags.NonPublic|BindingFlags.Static);
                    Require(method!=null,"The native firing-time evidence helper is missing.");
                    try {method.Invoke(null,new object[]{snapshot,command});}
                    catch(TargetInvocationException ex) {throw ex.InnerException??ex;}
                    var after=snapshot.ObserverKnowledge.Where(x=>x.ObserverId==AdditionalTacticalActor.Id).ToArray();
                    Require(before.Length==after.Length&&before.All(x=>after.Any(x.SameAs)),
                        "The exact direct-sight gate disclosed firing through "+kind+" or latched an unobserved Invisible episode.");
                }
            });
        }
    }
}
#endif
