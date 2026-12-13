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
        // Self-contained played setup; no earlier saved artifact, edited position,
        // synthetic HP, resource refill or fabricated command history is required.
        private static Simulation ApproachGroundReady(TestOnlySharedWorldPolicy policy)
        {
            var sim=World(policy);string actor=CampfireSourceRosterContent.Thief;
            EntryBegin(policy,sim,actor);var s=sim.Capture();int ordinal=s.WorldSchedule.Order.ToList().IndexOf(actor);
            EntryClockTo(policy,sim,actor,s.WorldSchedule.Start(ordinal));
            EntryCommit(sim,EntryOptions(policy,sim,actor).First(c=>c.Kind==CommandKind.Hide));
            EntryCommit(sim,EntryOptions(policy,sim,actor,true).First(c=>c.Kind==CommandKind.AdvanceClock));
            Require(sim.Capture().ObserverKnowledge.Any(x=>x.TargetId==actor&&x.HiddenAttemptId!=""),"Ground route did not earn its actual Hide.");
            var route=new[]{(4,3),(3,3),(2,3),(1,3),(1,4),(1,5),(1,6),(1,7),(1,8),(1,9),(1,10)};
            foreach(var point in route){
                if(sim.Capture().SourceApproach.Phase!=CampfireApproachPhase.Approach)break;
                var body=sim.Capture().Actors.Single(x=>x.Id==actor);
                EntryCommit(sim,EntryOptions(policy,sim,actor).First(c=>c.Kind==CommandKind.BeginWorldStep
                    &&c.X==point.Item1-body.X&&c.Y==point.Item2-body.Y));
                for(int guard=0;sim.Capture().WorldTraversals.Length>0&&sim.Capture().SourceApproach.Phase==CampfireApproachPhase.Approach;guard++){
                    Require(guard<12,"Ground route clock did not reach its actual boundary.");
                    EntryCommit(sim,EntryOptions(policy,sim,actor,true).First(c=>c.Kind==CommandKind.AdvanceClock));
                }
            }
            Require(sim.Capture().SourceApproach.Initiative!=null,"Ground route did not enter actual rolled initiative.");
            EntryResolveTie(policy,sim);
            for(int guard=0;sim.Capture().Encounter.CurrentActor!=actor;guard++){
                Require(guard<10,"Actual Thief turn was not reached.");EntryAdvanceTurn(policy,sim);
            }
            EntryReady(policy,sim);
            var edge=sim.Capture().WorldTraversals.Single(x=>x.ActorId==actor);
            Require(edge.Status==WorldTraversalStatus.Suspended&&edge.DistanceFeet>default(RuleQuantity)&&edge.DistanceFeet<new RuleQuantity(5),
                "Ground route lost its genuine fractional entry pose.");
            return sim;
        }
        private static Command ApproachGroundHandle(TestOnlySharedWorldPolicy policy,Simulation sim,string actor,string item,HandlingKind handling)
            =>policy.DiscoverCommands(sim.Capture(),CampfireSourceScenario.PlayerAuthority(),actor)
                .FirstOrDefault(c=>c.Kind==CommandKind.HandleMeleeWeapon&&c.Target==item&&c.Inventory?.Handling==handling);
        private static void AddCampfireApproachGroundCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_approach_exact_ground_drop_pickup_restore_and_replay",()=>{
                var policy=CampfireSourceScenario.CreateApproachPolicy();var sim=ApproachGroundReady(policy);
                string actor=CampfireSourceRosterContent.Thief;var before=sim.Capture();var baseline=Bytes(sim);
                var point=WorldPositionResolver.Position(before,actor);var body=before.Actors.Single(x=>x.Id==actor);
                var weapon=before.PortableEquipment.Single(x=>x.CustodianId==actor&&x.ProfileId=="martial-melee-weapons.shortsword"
                    &&before.MeleeWeaponReadiness.Any(r=>r.ItemId==x.Id&&r.Kind==WeaponReadinessKind.Held));
                Require(point.X!=new RuleQuantity(body.X)||point.Y!=new RuleQuantity(body.Y),"Ground case needs a genuinely non-anchor pose.");
                EntrySave(sim,Path.Combine(directory,"approach-ground-before.ddsave"));

                // MECHANICAL CONSEQUENCE CONTROL ONLY: directly invoke the existing
                // mandatory drop helper on a detached copy of the genuine pose. This
                // is not an inflicted incapacitation, supported save or played receipt.
                var mechanical=before.Copy();var method=typeof(TestOnlySharedWorldPolicy).GetMethod("DropSourceMeleeEquipment",BindingFlags.Static|BindingFlags.NonPublic);
                Require(method!=null,"Mandatory source drop helper is unavailable.");
                method.Invoke(null,new object[]{mechanical,mechanical.Actors.Single(x=>x.Id==actor)});
                var consequence=mechanical.SourceApproach.GroundPoses.Single(x=>x.ItemId==weapon.Id);
                Require(consequence.X==point.X&&consequence.Y==point.Y&&consequence.SourceActorId==actor
                    &&mechanical.MeleeWeaponReadiness.Single(x=>x.ItemId==weapon.Id).Kind==WeaponReadinessKind.Ground
                    &&mechanical.Lives.Single(x=>x.ActorId==actor).Hp==before.Lives.Single(x=>x.ActorId==actor).Hp
                    &&mechanical.RandomState==before.RandomState&&baseline.SequenceEqual(Bytes(sim)),
                    "Detached mandatory-drop projection moved the item, changed HP/RNG or mutated the real simulation.");

                var drop=ApproachGroundHandle(policy,sim,actor,weapon.Id,HandlingKind.Drop);
                var restoredBefore=EntryCopy(sim);EntryCommit(sim,drop);EntryCommit(restoredBefore,drop);
                Require(Bytes(sim).SequenceEqual(Bytes(restoredBefore)),"Exact drop changed after restoring the genuine pre-drop state.");
                var dropped=sim.Capture();var pose=dropped.SourceApproach.GroundPoses.Single(x=>x.ItemId==weapon.Id);
                var physical=dropped.PortableEquipment.Single(x=>x.Id==weapon.Id);
                Require(pose.SourceActorId==actor&&pose.Revision==dropped.Revision&&pose.At==dropped.RuleClock
                    &&pose.X==point.X&&pose.Y==point.Y&&physical.Placement==PortablePlacement.Ground
                    &&physical.GroundX==body.X&&physical.GroundY==body.Y
                    &&dropped.MeleeWeaponReadiness.Single(x=>x.ItemId==weapon.Id).Kind==WeaponReadinessKind.Ground
                    &&!dropped.Lives.Any(x=>x.HeldItems.Contains(weapon.Id))&&dropped.RandomState==before.RandomState,
                    "Actual drop snapped its exact pose or lost native custody/cause/RNG facts.");
                var droppedBytes=Bytes(sim);Require(sim.Execute(EntryGrant(drop),drop).Outcome==Outcome.Duplicate
                    &&droppedBytes.SequenceEqual(Bytes(sim)),"Matching drop retry changed exact ground state.");
                EntrySave(sim,Path.Combine(directory,"approach-ground-dropped.ddsave"));
                var codec=new SnapshotCodec();var forged=dropped.Copy();
                forged.SourceApproach=forged.SourceApproach.WithGroundPoses(forged.SourceApproach.GroundPoses.Select(x=>x.ItemId==weapon.Id
                    ?new SourceApproachGroundPose(x.ItemId,x.SourceActorId,x.Revision,x.At,x.X+new RuleQuantity(1,10),x.Y):x));
                bool rejected=false;try{new Simulation(CampfireSourceScenario.CreateApproachPolicy(),codec.Decode(codec.Encode(forged)),ExecutionProfile.Laboratory);}
                catch(ArgumentException){rejected=true;}catch(InvalidDataException){rejected=true;}catch(InvalidOperationException){rejected=true;}
                Require(rejected&&droppedBytes.SequenceEqual(Bytes(sim)),"Changed exact ground coordinate survived strict restoration or changed original state.");

                var pickup=ApproachGroundHandle(policy,sim,actor,weapon.Id,HandlingKind.Pickup);
                Require(pickup!=null,"Actual grounded weapon has no discoverable pickup option.");
                var query=sim.QueryCommand(EntryGrant(pickup),pickup);
                if(!query.Admissible){
                    Require(query.Code=="ActionAlreadySpent","Exact pickup failed for a reason other than carried paid allowance: "+query.Code);
                    Require(sim.Execute(EntryGrant(pickup),pickup).Outcome==Outcome.Rejected&&droppedBytes.SequenceEqual(Bytes(sim)),"Rejected early pickup changed ground state.");
                    EntryAdvanceTurn(policy,sim);
                    for(int guard=0;sim.Capture().Encounter.CurrentActor!=actor;guard++){
                        Require(guard<10,"Next actual pickup turn was not reached.");EntryAdvanceTurn(policy,sim);
                    }
                    EntryReady(policy,sim);pickup=ApproachGroundHandle(policy,sim,actor,weapon.Id,HandlingKind.Pickup);
                }
                var beforePickup=sim.Capture();var priorInterval=beforePickup.WorldIntervals.Single(x=>x.ActorId==actor);
                var restored=EntryCopy(sim);EntryCommit(sim,pickup);EntryCommit(restored,pickup);
                var after=sim.Capture();var afterPoint=WorldPositionResolver.Position(after,actor);var interval=after.WorldIntervals.Single(x=>x.ActorId==actor);
                Require(Bytes(sim).SequenceEqual(Bytes(restored))&&!after.SourceApproach.GroundPoses.Any(x=>x.ItemId==weapon.Id)
                    &&after.PortableEquipment.Single(x=>x.Id==weapon.Id).Placement==PortablePlacement.Carried
                    &&after.MeleeWeaponReadiness.Single(x=>x.ItemId==weapon.Id).Kind==WeaponReadinessKind.Held
                    &&after.Lives.Single(x=>x.ActorId==actor).HeldItems.Contains(weapon.Id)
                    &&afterPoint.X==point.X&&afterPoint.Y==point.Y&&after.RandomState==beforePickup.RandomState
                    &&interval.Interactions==priorInterval.Interactions+1
                    &&interval.ActionSpent==(priorInterval.ActionSpent||priorInterval.Interactions==1),
                    "Pickup lost exact reach/custody, charged the wrong interaction, moved the actor or changed after restore.");
                var final=Bytes(sim);Require(sim.Execute(EntryGrant(pickup),pickup).Outcome==Outcome.Duplicate&&final.SequenceEqual(Bytes(sim)),"Pickup retry changed state.");
                EntrySave(sim,Path.Combine(directory,"approach-ground-picked-up.ddsave"));EntryReplay(sim);
                File.WriteAllText(Path.Combine(directory,"approach-ground-coverage.txt"),
                    "GENUINE: paid Hide/path, exact detection, rolled entry, ordinary drop/pickup, strict restoration, retry and full receipt replay.\n"
                    +"MECHANICAL ONLY: mandatory held-equipment drop helper on a detached genuine-pose copy; no inflicted incapacity or arranged-save acceptance.\n");
            });
        }
    }
}
#endif
