#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        // Technical failure probe only; all state/projection validation stays native.
        private sealed class CampAssessmentFault : ICommandPolicy, IReadStateProjectionPolicyV1, ICommandAssessmentFactsPolicyV1
        {
            private readonly TestOnlySharedWorldPolicy native=CampfireAmbushScenario.CreatePolicy();
            public bool ThrowProjection;
            public int ResolverCalls;
            public string ContentFingerprint=>native.ContentFingerprint;
            public bool TestOnly=>true;
            public Snapshot Initial()=>native.Initial();
            public string ValidateState(Snapshot s)=>native.ValidateState(s);
            public string Resolve(Snapshot s,Command c){ResolverCalls++;return native.Resolve(s,c);}
            public IReadStateProjectionV1 CreateReadProjection(ReadStateStampV1 stamp,Snapshot s)
                =>((IReadStateProjectionPolicyV1)native).CreateReadProjection(stamp,s);
            public bool SupportsAssessment(CommandKind kind)=>true;
            public bool RequiresVerifiedAssessment(CommandKind kind)=>false;
            public NativeCommandAssessmentV1 AssessFacts(NativeReadContextV1 context,Snapshot s,Authority a,Command c)
            {
                if(ThrowProjection)throw new InvalidOperationException("Injected projection failure.");
                return NativeCommandAssessmentV1.VerificationUnavailableAt(s.Revision);
            }
        }
        private static void AddCampfireAmbushCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_technical_assessment_failure_blocks_enemy_strategy",()=>{
                foreach(bool projection in new[]{false,true}) {
                    var run=new CampfireAmbushSession();
                    foreach(string actor in CampfireAmbushScenario.Party) {
                        Require(run.SubmitPlayer(run.Options(actor).First(c=>c.Kind==CommandKind.SelectCombatStance)).Outcome==Outcome.Committed,"Stance failed.");
                        Require(run.SubmitPlayer(run.Options(actor).Single(c=>c.Kind==CommandKind.EndRegularTurn)).Outcome==Outcome.Committed,"Turn failed.");
                    }
                    var fault=new CampAssessmentFault{ThrowProjection=projection};
                    var sim=new Simulation(fault,run.Capture(),ExecutionProfile.Laboratory);
                    typeof(CampfireAmbushSession).GetField("simulation",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(run,sim);
                    var before=run.Save();
                    Throws<InvalidOperationException>(()=>run.Options(CampfireAmbushScenario.Enemies[0]));
                    Throws<InvalidOperationException>(()=>run.StepEnemy());
                    Require(fault.ResolverCalls==0&&before.SequenceEqual(run.Save()),"Technical read failure executed strategy or mutated state.");
                }
            });
            cases.Add("campfire_roster_native_commands_restore_and_authority",()=>{
                var session=new CampfireAmbushSession();var initial=session.Capture();
                Require(initial.Actors.Length==10&&initial.Actors.Select(x=>x.Id).Distinct().Count()==10
                    &&initial.TacticalAllies.Length==21&&initial.WorldSchedule.Order.Count==10,"Incomplete camp roster.");
                Require(initial.Lives.All(x=>x.HeldItems.Count==1)&&initial.Clubs.Select(x=>x.Id).Distinct().Count()==10,"Shared weapon or missing held item.");
                var bytes=session.Save();var options=session.Options(CampfireAmbushScenario.Party[0]);
                Require(options.Any(x=>x.Kind==CommandKind.SelectCombatStance)&&bytes.SequenceEqual(session.Save()),"Read changed state or omitted stance.");
                var stance=options.First(x=>x.Kind==CommandKind.SelectCombatStance);
                Require(session.SubmitPlayer(stance).Outcome==Outcome.Committed,"Stance failed.");
                var restored=new CampfireAmbushSession(saved:session.Save());
                Require(session.Save().SequenceEqual(restored.Save()),"Restore changed camp state.");
                var step=session.Options(CampfireAmbushScenario.Party[0]).First(x=>x.Kind==CommandKind.TacticalStep);
                Require(session.SubmitPlayer(step).Outcome==Outcome.Committed&&restored.SubmitPlayer(step).Outcome==Outcome.Committed
                    &&session.Save().SequenceEqual(restored.Save()),"Restored step/replay differs.");
                var before=session.Save();var enemy=CampfireAmbushScenario.Enemies[0];
                var denied=session.SubmitPlayer(new Command("camp.illegal-control",enemy,session.Capture().Revision,CommandKind.EndRegularTurn,session.Capture().Encounter.CurrentTurnId));
                Require(denied.Outcome==Outcome.Rejected&&before.SequenceEqual(session.Save()),"Player controlled enemy or rejected request mutated state.");
                Require(new TestOnlySharedWorldPolicy(new SharedCombatFixture()).Initial().Actors.Length==3,"Legacy roster changed.");
            });
            cases.Add("campfire_pending_reaction_restore_and_roster_replay",()=>{
                var session=new CampfireAmbushSession();string hero=CampfireAmbushScenario.Party[0];
                Require(session.SubmitPlayer(session.Options(hero).First(c=>c.Kind==CommandKind.SelectCombatStance)).Outcome==Outcome.Committed,"Stance failed.");
                Require(session.SubmitPlayer(session.Options(hero).Single(c=>c.Kind==CommandKind.TacticalStep&&c.X==1&&c.Y==1)).Outcome==Outcome.Committed,"Approach failed.");
                Require(session.SubmitPlayer(session.Options(hero).Single(c=>c.Kind==CommandKind.TacticalStep&&c.X==0&&c.Y==0)).Outcome==Outcome.Committed,"Departure failed.");
                Require(TestOnlyClubAttackPolicy.PendingMove(session.Capture())!=null,"No actual reaction decision produced.");
                var restored=new CampfireAmbushSession(saved:session.Save());
                Require(session.StepEnemy()?.Outcome==Outcome.Committed&&restored.StepEnemy()?.Outcome==Outcome.Committed
                    &&session.Save().SequenceEqual(restored.Save()),"Pending reaction restore/replay differs.");
                var corrupted=session.Capture();corrupted.Actors.Single(a=>a.Id==CampfireAmbushScenario.Party[3]).Tokens=1;
                Throws<ArgumentException>(()=>new CampfireAmbushSession(saved:new SnapshotCodec().Encode(corrupted)));
                var run=new CampfireAmbushSession();var seen=new HashSet<string>();
                for(int i=0;i<75;i++) {
                    var before=run.Capture();seen.Add(before.Encounter.CurrentActor);
                    var result=run.StepEnemy();
                    if(result==null)foreach(string actor in CampfireAmbushScenario.Party) {
                        var command=run.SuggestPlayer(actor);if(command==null)continue;
                        if(command.Kind==CommandKind.TacticalStep) {
                            var body=before.Actors.Single(a=>a.Id==actor);
                            Require(WorldSpatialQueries.DistanceInCells(body.X,body.Y,command.X,command.Y)==1,"Nonlocal move advertised.");
                        }
                        result=run.SubmitPlayer(command);break;
                    }
                    Require(result?.Outcome==Outcome.Committed,"Finite command driver stalled or rejected.");
                }
                Require(seen.Count==10&&run.Capture().MeleeAttacks.Length>3,"Not all ten actors participated in actual combat.");
                var endpoint=run.Save();
                var endpointRestored=new CampfireAmbushSession(saved:endpoint);
                Require(endpoint.SequenceEqual(endpointRestored.Save()),"Valid full-roster endpoint failed restoration.");
                foreach(string actor in CampfireAmbushScenario.Party.Concat(CampfireAmbushScenario.Enemies))
                    Require(run.Options(actor).Select(c=>c.Id).SequenceEqual(endpointRestored.Options(actor).Select(c=>c.Id)),"Restored options differ.");
                var altered=run.Capture();
                altered.Receipts.First(r=>r.Principal==CampfireAmbushScenario.EnemyAuthority().Principal).Principal=CampfireAmbushScenario.PlayerAuthority().Principal;
                Throws<ArgumentException>(()=>new CampfireAmbushSession(saved:new SnapshotCodec().Encode(altered)));
                var next=run.StepEnemy();var restoredNext=endpointRestored.StepEnemy();
                if(next==null)foreach(string actor in CampfireAmbushScenario.Party) {
                    var command=run.SuggestPlayer(actor);if(command==null)continue;
                    next=run.SubmitPlayer(command);restoredNext=endpointRestored.SubmitPlayer(command);break;
                }
                Require(next?.Outcome==Outcome.Committed&&restoredNext?.Outcome==Outcome.Committed
                    &&run.Save().SequenceEqual(endpointRestored.Save()),"Full-roster restored continuation differs.");
            });
        }
    }
}
#endif
