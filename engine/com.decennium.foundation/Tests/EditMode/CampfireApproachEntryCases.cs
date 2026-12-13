#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static Authority EntryGrant(Command c)=>c.Kind==CommandKind.AdvanceClock?CampfireSourceScenario.ApproachClockAuthority()
            :CampfireSourceScenario.Enemies.Contains(c.Actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
        private static Command[] EntryOptions(TestOnlySharedWorldPolicy p,Simulation sim,string actor,bool clock=false)
        {
            var grant=clock?CampfireSourceScenario.ApproachClockAuthority():CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
            return p.DiscoverCommands(sim.Capture(),grant,actor).Where(c=>sim.QueryCommand(grant,c).Admissible).ToArray();
        }
        private static void EntryCommit(Simulation sim,Command c)
        {
            Require(c!=null,"Missing genuine entry command.");var before=Bytes(sim);var q=sim.QueryCommand(EntryGrant(c),c);
            Require(q.Admissible&&before.SequenceEqual(Bytes(sim)),"Entry read refused/mutated "+c.Kind+": "+q.Code);
            var r=sim.Execute(EntryGrant(c),c);Require(r.Outcome==Outcome.Committed,"Entry command failed "+c.Id+" / "+c.Kind+" at "+sim.Capture().RuleClock+": "+r.Code);
        }
        private static Simulation EntryCopy(Simulation sim,uint seed=1)=>new Simulation(CampfireSourceScenario.CreateApproachPolicy(seed),new SnapshotCodec().Decode(Bytes(sim)),ExecutionProfile.Laboratory);
        private static void EntrySave(Simulation sim,string path)=>new FileSaveStore().Save(path,sim.Capture());
        private static void EntryReplay(Simulation sim,uint seed=1)
        {
            var replay=World(CampfireSourceScenario.CreateApproachPolicy(seed));foreach(var receipt in sim.Capture().Receipts)EntryCommit(replay,CommandHistory.Read(receipt));
            Require(Bytes(sim).SequenceEqual(Bytes(replay)),"Genuine approach/entry receipts did not replay exactly.");
        }
        private static void EntryClockTo(TestOnlySharedWorldPolicy p,Simulation sim,string actor,RuleTime target)
        {
            for(int guard=0;sim.Capture().RuleClock<target;guard++){
                Require(guard<30,"Approach clock did not reach the requested real boundary.");
                var c=EntryOptions(p,sim,actor,true).FirstOrDefault(x=>x.Kind==CommandKind.AdvanceClock);Require(c!=null,"No actual approach clock option.");
                var s=sim.Capture();var remaining=RuleTime.FromFraction((BigInteger)target.Numerator*s.RuleClock.Denominator-(BigInteger)s.RuleClock.Numerator*target.Denominator,(BigInteger)target.Denominator*s.RuleClock.Denominator);
                if(new RuleTime(c.X,c.Y)>remaining)c=new Command(c.Id,c.Actor,c.ExpectedRevision,c.Kind,x:checked((int)remaining.Numerator),y:checked((int)remaining.Denominator));
                EntryCommit(sim,c);
            }
        }
        private static void EntryBegin(TestOnlySharedWorldPolicy p,Simulation sim,string actor)
        {
            EntryCommit(sim,EntryOptions(p,sim,actor).Single(c=>c.Kind==CommandKind.BeginCampfireApproach));
            Require(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.Approach&&sim.Capture().Encounter==null,"Leaving safety invented combat before an actual trigger.");
        }
        private static void EntryResolveTie(TestOnlySharedWorldPolicy p,Simulation sim)
        {
            if(sim.Capture().SourceApproach.Phase!=CampfireApproachPhase.InitiativeChoice)return;
            var choices=EntryOptions(p,sim,CampfireSourceRosterContent.Paladin).Where(c=>c.Kind==CommandKind.ResolveCampfireInitiativeTie).ToArray();
            Require(choices.Length>1,"PC initiative tie offers no actual player choice.");
            var copy=EntryCopy(sim);var before=sim.Capture().RandomState;EntryCommit(sim,choices[0]);EntryCommit(copy,choices[0]);
            Require(before==sim.Capture().RandomState&&Bytes(sim).SequenceEqual(Bytes(copy)),"Pending initiative restore redrew or changed the selected order.");
        }
        private static void EntryReady(TestOnlySharedWorldPolicy p,Simulation sim)
        {
            foreach(var actor in CampfireSourceScenario.Party){
                var mercy=EntryOptions(p,sim,actor).FirstOrDefault(c=>c.Kind==CommandKind.SelectMercyBeneficiaries&&c.MercySelection.BeneficiaryIds.Count==0);
                if(mercy!=null)EntryCommit(sim,mercy);
            }
            string current=sim.Capture().Encounter.CurrentActor;
            var stance=EntryOptions(p,sim,current).FirstOrDefault(c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Guarded);
            if(stance!=null)EntryCommit(sim,stance);
        }
        private static void EntryAdvanceTurn(TestOnlySharedWorldPolicy p,Simulation sim)
        {
            EntryReady(p,sim);string current=sim.Capture().Encounter.CurrentActor;
            EntryCommit(sim,EntryOptions(p,sim,current).Single(c=>c.Kind==CommandKind.EndRegularTurn));
        }
        private static void AddCampfireApproachEntryCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_approach_hidden_detection_boundary",()=>{
                var p=CampfireSourceScenario.CreateApproachPolicy();var sim=World(p);string actor=CampfireSourceRosterContent.Thief;
                var initial=sim.Capture();Require(!initial.ObserverKnowledge.Any(x=>CampfireSourceScenario.Enemies.Contains(x.ObserverId)||CampfireSourceScenario.Enemies.Contains(x.TargetId)),"Nonlocal enemies received observation knowledge.");
                EntryBegin(p,sim,actor);var s=sim.Capture();int ordinal=s.WorldSchedule.Order.ToList().IndexOf(actor);
                EntryClockTo(p,sim,actor,s.WorldSchedule.Start(ordinal));
                var hide=EntryOptions(p,sim,actor).FirstOrDefault(c=>c.Kind==CommandKind.Hide);EntryCommit(sim,hide);
                var hiddenCopy=EntryCopy(sim);var complete=EntryOptions(p,sim,actor,true).First(c=>c.Kind==CommandKind.AdvanceClock);
                EntryCommit(sim,complete);EntryCommit(hiddenCopy,complete);Require(Bytes(sim).SequenceEqual(Bytes(hiddenCopy)),"Pending genuine Hide restored differently.");
                Require(sim.Capture().ObserverKnowledge.Any(x=>x.TargetId==actor&&x.HiddenAttemptId!=""),"Chosen legal Hide did not produce real per-observer Hidden evidence.");
                EntrySave(sim,Path.Combine(directory,"approach-hidden.ddsave"));
                var route=new[]{(4,3),(3,3),(2,3),(1,3),(1,4),(1,5),(1,6),(1,7),(1,8),(1,9),(1,10)};
                Snapshot beforeDetection=null;Command detectingClock=null;
                foreach(var point in route){
                    if(sim.Capture().SourceApproach.Phase!=CampfireApproachPhase.Approach)break;
                    var body=sim.Capture().Actors.Single(a=>a.Id==actor);
                    var step=EntryOptions(p,sim,actor).FirstOrDefault(c=>c.Kind==CommandKind.BeginWorldStep&&c.X==point.Item1-body.X&&c.Y==point.Item2-body.Y);
                    EntryCommit(sim,step);
                    for(int guard=0;sim.Capture().WorldTraversals.Length>0&&sim.Capture().SourceApproach.Phase==CampfireApproachPhase.Approach;guard++){
                        Require(guard<12,"Ordinary traversal did not progress.");var clock=EntryOptions(p,sim,actor,true).First(c=>c.Kind==CommandKind.AdvanceClock);
                        var before=sim.Capture();EntryCommit(sim,clock);
                        if(sim.Capture().SourceApproach.Phase!=CampfireApproachPhase.Approach){beforeDetection=before;detectingClock=clock;}
                    }
                }
                var detected=sim.Capture();Require(beforeDetection!=null&&detected.SourceApproach.Initiative!=null,"Exposed approach did not automatically trigger initiative.");
                Require(detected.SourceApproach.Awareness.Any(x=>CampfireSourceScenario.Enemies.Contains(x.ObserverId)),"Detection lacks an actual observer-specific threat event.");
                Require(detected.WorldTraversals.Any(x=>x.ActorId==actor&&x.Status==WorldTraversalStatus.Suspended&&x.DistanceFeet>default(RuleQuantity)&&x.DistanceFeet<new RuleQuantity(5)),"Detection overshot/snapped instead of retaining a real fractional edge.");
                var limits=detected.SourceApproach.Awareness.Where(x=>x.ThreatId==actor&&CampfireSourceScenario.Enemies.Contains(x.ObserverId)).ToArray();
                Require(limits.Length>0&&limits.All(x=>x.Kind==SourceThreatEvidenceKind.SightEntryLimit),"Actual boundary was not explicitly retained as sight-entry-limit threat evidence.");
                foreach(var threat in limits){
                    Require(!ObservationRules.CanSee(detected,threat.ObserverId,actor)&&!ObservationRules.LocationKnown(detected,threat.ObserverId,actor)
                        &&ObservationRules.HiddenTo(detected,threat.ObserverId,actor),"Threat-only limit invented direct sight, location knowledge, or removed the actual Hide.");
                    Require(!ObservationGeometry.LineOfEffectClear(detected,threat.ObserverId,actor),"Blocked boundary incorrectly became a legal attack ray.");
                }
                var restore=new Simulation(CampfireSourceScenario.CreateApproachPolicy(),new SnapshotCodec().Decode(new SnapshotCodec().Encode(beforeDetection)),ExecutionProfile.Laboratory);
                EntryCommit(restore,detectingClock);Require(Bytes(restore).SequenceEqual(Bytes(sim)),"Restoring immediately before detection changed exact entry/RNG.");
                var split=new Simulation(CampfireSourceScenario.CreateApproachPolicy(),new SnapshotCodec().Decode(new SnapshotCodec().Encode(beforeDetection)),ExecutionProfile.Laboratory);
                var delta=RuleTime.FromFraction((BigInteger)detected.RuleClock.Numerator*beforeDetection.RuleClock.Denominator-(BigInteger)beforeDetection.RuleClock.Numerator*detected.RuleClock.Denominator,(BigInteger)detected.RuleClock.Denominator*beforeDetection.RuleClock.Denominator);
                Require(delta>default(RuleTime),"Detection fixture requires a genuinely advanced boundary.");
                var exact=new Command(detectingClock.Id,actor,beforeDetection.Revision,CommandKind.AdvanceClock,x:checked((int)delta.Numerator),y:checked((int)delta.Denominator));EntryCommit(split,exact);
                var same=split.Capture();Require(same.RuleClock==detected.RuleClock&&same.RandomState==detected.RandomState
                    &&same.SourceApproach.Draws.Select(x=>x.Total).SequenceEqual(detected.SourceApproach.Draws.Select(x=>x.Total))
                    &&same.WorldTraversals.Single().DistanceFeet==detected.WorldTraversals.Single().DistanceFeet,"Ending advancement exactly at the boundary postponed/redrew detection.");
                var retry=Bytes(sim);Require(sim.Execute(EntryGrant(detectingClock),detectingClock).Outcome==Outcome.Duplicate&&retry.SequenceEqual(Bytes(sim)),"Detection retry repeated initiative or movement.");
                EntrySave(sim,Path.Combine(directory,"approach-detected-exact.ddsave"));EntryResolveTie(p,sim);EntryReplay(sim);
            });
            cases.Add("campfire_approach_target_pending_opening",()=>{
                var p=CampfireSourceScenario.CreateApproachPolicy();var sim=World(p);string actor=CampfireSourceRosterContent.Cleric;
                EntryBegin(p,sim,actor);var before=sim.Capture();
                var declaration=EntryOptions(p,sim,actor).FirstOrDefault(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening.Intent.Kind==CommandKind.UseDivineSmite&&c.CampfireOpening.Intent.Target=="");
                EntryCommit(sim,declaration);var rolled=sim.Capture();
                Require(rolled.SourceApproach.Draws.Count==10&&rolled.SourceApproach.SurprisedActors.Count==6
                    &&rolled.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Pending&&rolled.SourceApproach.Opening.Intent.Target==""
                    &&rolled.SourceDivineSmite.Uses.Count==before.SourceDivineSmite.Uses.Count&&CampDivineConviction(rolled)==CampDivineConviction(before),"Declaration invented a target, paid an attack or failed actual concealed entry/surprise.");
                var soldier=rolled.SourceApproach.Draws.Single(x=>x.ActorId==CampfireSourceRosterContent.Soldier);var thief=rolled.SourceApproach.Draws.Single(x=>x.ActorId==CampfireSourceRosterContent.Thief);
                Require(soldier.DexterityModifier==3&&soldier.FeatureModifier==2&&thief.DexterityModifier==4&&thief.FeatureModifier==5,"Actual initiative feature contributions changed.");
                EntrySave(sim,Path.Combine(directory,"approach-opening-pending.ddsave"));EntryResolveTie(p,sim);
                Require(sim.Capture().Encounter.CurrentActor!=actor,"The declared opening incorrectly guarantees first initiative in this fixture.");
                var afterEntry=EntryCopy(sim);EntryAdvanceTurn(p,sim);EntryAdvanceTurn(CampfireSourceScenario.CreateApproachPolicy(),afterEntry);
                Require(Bytes(sim).SequenceEqual(Bytes(afterEntry)),"Pending opener continuation changed after restore.");
                var declarationRetry=Bytes(sim);
                Require(sim.Execute(EntryGrant(declaration),declaration).Outcome==Outcome.Duplicate&&declarationRetry.SequenceEqual(Bytes(sim)),
                    "Retrying the concealed declaration rolled initiative or paid the pending attack again.");
                // Plan a real route around the south wall toward the eastern passage.
                // Planning reads authored support/occupancy; every actual step still
                // passes the current native command query and spends its real budget.
                (int X,int Y) NextPassageStep(Snapshot state) {
                    var body=state.Actors.Single(x=>x.Id==actor);var origin=(body.X,body.Y);var goal=(9,5);
                    var queue=new Queue<(int X,int Y)>();var prior=new Dictionary<(int X,int Y),(int X,int Y)>();
                    queue.Enqueue(origin);prior.Add(origin,origin);
                    while(queue.Count>0&&!prior.ContainsKey(goal)) {
                        var cell=queue.Dequeue();
                        foreach(var delta in new[]{(1,1),(1,0),(0,1),(-1,1),(1,-1),(0,-1),(-1,0),(-1,-1)}) {
                            var next=(cell.X+delta.Item1,cell.Y+delta.Item2);
                            if(prior.ContainsKey(next)||WorldSpatialQueries.Step(state,actor,cell.X,cell.Y,next.Item1,next.Item2,true,true,
                                (x,y)=>CampfireApproachProfile.SupportsAnchor(x,y))!=SpatialStepFailure.None)continue;
                            prior.Add(next,cell);queue.Enqueue(next);
                        }
                    }
                    Require(prior.ContainsKey(goal)&&origin!=goal,"No supported unoccupied route to the authored eastern passage.");
                    var destination=goal;while(prior[destination]!=origin)destination=prior[destination];return destination;
                }
                var movement=new List<string>();int budgetEnds=0;Command smite=null;
                for(int guard=0;smite==null;guard++) {
                    Require(guard<55,"Pending opening did not reach one legal target through bounded actual movement/turns.");
                    EntryReady(p,sim);var state=sim.Capture();
                    if(state.Encounter.CurrentActor!=actor){EntryAdvanceTurn(p,sim);continue;}
                    var available=EntryOptions(p,sim,actor);
                    smite=available.FirstOrDefault(c=>c.Kind==CommandKind.UseDivineSmite&&c.Id==state.SourceApproach.Opening.Intent.Id
                        &&c.Target!=""&&CampfireSourceScenario.Enemies.Contains(c.Target));
                    if(smite!=null)break;
                    var destination=NextPassageStep(state);
                    var step=p.DiscoverCommands(state,CampfireSourceScenario.PlayerAuthority(),actor)
                        .FirstOrDefault(c=>c.Kind==CommandKind.TacticalStep&&c.X==destination.X&&c.Y==destination.Y);
                    Require(step!=null,"Actual movement discovery omitted the next supported passage step.");
                    var query=sim.QueryCommand(EntryGrant(step),step);
                    if(!query.Admissible) {
                        Require(query.Code=="InsufficientMovement","Passage step refused for an unexpected native reason: "+query.Code);
                        budgetEnds++;EntryAdvanceTurn(p,sim);continue;
                    }
                    var cost=query.Costs.Single(x=>x.Kind=="movement-feet").ExactAmount;
                    var spent=state.WorldIntervals.Single(x=>x.ActorId==actor).MovementSpent;EntryCommit(sim,step);
                    var moved=sim.Capture();var body=moved.Actors.Single(x=>x.Id==actor);
                    Require(cost>default(RuleQuantity)&&body.X==destination.X&&body.Y==destination.Y
                        &&moved.WorldIntervals.Single(x=>x.ActorId==actor).MovementSpent==spent+cost
                        &&moved.RuleClock==state.RuleClock&&moved.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Pending
                        &&moved.SourceDivineSmite.Uses.Count==before.SourceDivineSmite.Uses.Count
                        &&CampDivineConviction(moved)==CampDivineConviction(before),"Paid route teleported, refunded, cast early or changed its pending opening.");
                    movement.Add(state.Revision+" -> "+moved.Revision+": ("+body.X+","+body.Y+") paid "+cost+"ft");
                }
                Require(movement.Count>0&&smite!=null,"Concealed opener did not genuinely move before choosing a legal target.");
                var beforeSmite=sim.Capture();
                Require(ObservationRules.LocationKnown(beforeSmite,actor,smite.Target),"Opening selected an unlocated target.");
                var savedBefore=Path.Combine(directory,"approach-opening-before-smite.ddsave");EntrySave(sim,savedBefore);
                var restoredBefore=new Simulation(CampfireSourceScenario.CreateApproachPolicy(),new FileSaveStore().Load(savedBefore),ExecutionProfile.Laboratory);
                Require(Bytes(sim).SequenceEqual(Bytes(restoredBefore)),"Actual moved pending opening changed on file save/restore.");
                var smiteQuery=sim.QueryCommand(EntryGrant(smite),smite);
                Require(smiteQuery.Costs.Count==2&&smiteQuery.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)
                    &&smiteQuery.Costs.Any(x=>x.Kind=="conviction"&&x.Amount==1),"Opening Smite did not expose its real shared payment.");
                EntryCommit(sim,smite);EntryCommit(restoredBefore,smite);var paid=sim.Capture();
                Require(Bytes(sim).SequenceEqual(Bytes(restoredBefore)),"One paid opening Smite changed hit/damage/RNG after file restore.");
                var use=paid.SourceDivineSmite.Uses.Single(x=>x.CommandId==smite.Id);
                Require(paid.SourceDivineSmite.Uses.Count==beforeSmite.SourceDivineSmite.Uses.Count+1
                    &&use.ActorId==actor&&use.TargetId==smite.Target&&use.Revision==paid.Revision&&use.ActionPaid==1&&use.ConvictionPaid==1
                    &&use.ConvictionBefore==CampDivineConviction(beforeSmite)&&use.ConvictionAfter==use.ConvictionBefore-1
                    &&CampDivineConviction(paid)==use.ConvictionAfter&&paid.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent
                    &&paid.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Executed
                    &&paid.SourceApproach.Opening.ResolutionCommandId==smite.Id&&paid.SourceApproach.Opening.ResolvedRevision==paid.Revision
                    &&paid.RuleClock==beforeSmite.RuleClock&&paid.Lives.Single(x=>x.ActorId==smite.Target).Hp==use.After.Hp,
                    "Opening completion lost its exact selected target, single paid use, shared pool, life or receipt.");
                var paidBytes=Bytes(sim);Require(sim.Execute(EntryGrant(smite),smite).Outcome==Outcome.Duplicate&&paidBytes.SequenceEqual(Bytes(sim)),
                    "Opening Smite retry repaid, rerolled or re-applied damage.");
                var savedPaid=Path.Combine(directory,"approach-opening-paid-smite.ddsave");EntrySave(sim,savedPaid);
                var continued=new Simulation(CampfireSourceScenario.CreateApproachPolicy(),new FileSaveStore().Load(savedPaid),ExecutionProfile.Laboratory);
                Require(paidBytes.SequenceEqual(Bytes(continued)),"Paid opening changed on actual file reload.");
                int turn=paid.Encounter.TurnOrdinal,roundSize=paid.Encounter.Order.Count;
                for(int i=0;i<roundSize;i++) {
                    EntryAdvanceTurn(p,sim);EntryAdvanceTurn(CampfireSourceScenario.CreateApproachPolicy(),continued);
                    Require(Bytes(sim).SequenceEqual(Bytes(continued)),"Restored paid opening diverged during the following real roster round.");
                }
                var final=sim.Capture();
                Require(final.Encounter.CurrentActor==actor&&final.Encounter.TurnOrdinal==turn+roundSize
                    &&final.RuleClock>paid.RuleClock&&final.SourceDivineSmite.Uses.Count==paid.SourceDivineSmite.Uses.Count
                    &&CampDivineConviction(final)==CampDivineConviction(paid)
                    &&final.Lives.Select(x=>x.Hp).SequenceEqual(paid.Lives.Select(x=>x.Hp))
                    &&final.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Executed,
                    "Full-round continuation reset health/resources, repeated Smite or lost the executed opening.");
                EntrySave(sim,Path.Combine(directory,"approach-opening-full-round.ddsave"));EntryReplay(sim);
                File.WriteAllLines(Path.Combine(directory,"approach-opening-paid-smite.txt"),new[]{
                    "GENUINE NATIVE COMMAND PATH: concealed target-pending declaration -> rolled order -> paid movement -> legal target -> one paid Smite -> file restore -> full round -> exact receipt replay.",
                    "Movement commands="+movement.Count+"; real budget-exhausted End turns="+budgetEnds+"; target="+smite.Target,
                    "Smite hit="+use.Attack.Hit+"; critical="+use.Attack.Critical+"; actual HP lost="+use.ActualHpLost+"; Conviction="+use.ConvictionBefore+" -> "+use.ConvictionAfter,
                    "Final revision="+final.Revision+"; turn="+final.Encounter.TurnOrdinal+"; RNG="+final.RandomState
                }.Concat(movement));
            });
        }
    }
}
#endif
