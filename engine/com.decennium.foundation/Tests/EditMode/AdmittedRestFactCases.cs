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
        private static ExpeditionAssessmentV1 ReadRestFacts(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            int count=c.Kind==CommandKind.BeginShortRest?11:c.Kind==CommandKind.BeginLongRest||c.Kind==CommandKind.InterruptLongRest?33
                :c.Kind==CommandKind.ResolveExpeditionStrainRecovery?10:21;
            Require(read.KnownFacts.Count==count,"Rest fixed field shape incomplete: "+c.Kind);
            foreach(var f in read.KnownFacts)Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable
                &&f.Availability!=ExpeditionFactAvailabilityV1.Immediate,"Rest projection failed or invented execution: "+f.Key+"/"+f.Availability);
            Require(before.SequenceEqual(Bytes(sim)),"Rest assessment mutated state.");return read;
        }
        private static Command RestCommand(ConnectedExpeditionSession session,string id)
            =>CommandHistory.Read(ShortRestCapture(session).Receipts.Single(x=>x.Id==id));

        private static void AddAdmittedRestFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_rest_facts_short_mutation_history_restore_and_privacy",()=> {
                const string hero=ConnectedExpeditionSession.Hero;
                foreach(bool mutation in new[]{false,true}) {
                    var session=mutation?ShortRestArrival(ConnectedExpeditionSession.StartWithFleshWarden(),true):ShortRestArrival();
                    string path=Path.Combine(directory,"rest-facts-arrival-"+mutation+".ddsave");session.Save(path);
                    var restored=mutation?ConnectedExpeditionSession.StartWithFleshWarden():ConnectedExpeditionSession.StartWithShortRest();restored.Restore(path);
                    Command first=null,last=null,cancel=null;
                    foreach(var current in new[]{session,restored}) {
                        Command Make(string id,CommandKind kind,string target="",int seconds=0)=>new Command(id,hero,ShortRestCapture(current).Revision,kind,target,x:seconds,y:seconds==0?0:1);
                        var kind=mutation?CommandKind.BeginMutationShortRest:CommandKind.BeginShortRest;
                        string target=mutation?FleshWardenProfile.SpinalBuffer:ShortRestBerth.Id;
                        last=Make("rest-facts-next",kind,target);CommitVialRoute(current,last);
                        var interval=ShortRestCapture(current).ShortRests.Last();
                        cancel=Make("rest-facts-cancel",CommandKind.InterruptShortRest,interval.Id);CommitVialRoute(current,cancel);
                        var interrupted=ReadRestFacts(current,cancel);
                        Require(interrupted.ConditionalObligations.Count==0&&OperatorFact(interrupted,"rest.short.interruption").Value.Code=="Explicit"
                            &&OperatorFact(interrupted,"rest.short.endedAt").Causes.Single().OperationId==cancel.Id,"Interruption rebound old record or inherited an unrelated obligation.");
                        if(!mutation)Require(interrupted.KnownFacts.Where(x=>x.Key.StartsWith("rest.mutation.",StringComparison.Ordinal))
                            .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Unselected mutation profile leaked applicability.");
                        else Require(OperatorFact(interrupted,"rest.mutation.capacityClamp").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Interrupted mutation fabricated settlement.");
                        first=Make("rest-facts-first",kind,target);
                        Require(ReadRestFacts(current,first).KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),"Fresh rest invented retained history.");
                        CommitVialRoute(current,first);
                        var active=ReadRestFacts(current,first);
                        Require(OperatorFact(active,"rest.short.outcome").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent
                            &&OperatorFact(active,"rest.short.outcome").Value.Code=="Active"
                            &&OperatorFact(active,"rest.short.healing").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&OperatorFact(active,"rest.short.startedAt").Causes.Single().OperationId==first.Id,"Active rest lost temporal or causal distinction.");
                        CommitVialRoute(current,Make("rest-facts-hour",CommandKind.AdvanceClock,seconds:3600));
                        var completed=ReadRestFacts(current,first);
                        Require(OperatorFact(completed,"rest.short.outcome").Value.Code=="Completed"
                            &&OperatorFact(completed,"rest.short.healing").Value.Integer==0
                            &&OperatorFact(completed,"rest.short.endedAt").Causes.Count==0,"Completion fabricated healing or exposed foreign clock authority.");
                        if(mutation) {
                            var native=ShortRestCapture(current).FleshWarden.Choices.Last().Change;
                            Require(native.CapacityClamp>0&&OperatorFact(completed,"rest.mutation.capacityClamp").Value.Integer==native.CapacityClamp
                                &&OperatorFact(completed,"rest.mutation.hpAfter").Value.Integer==26,"Actual replacement clamp was not retained.");
                            var old=ReadRestFacts(current,RestCommand(current,"capacity.first-rest"));
                            Require(OperatorFact(old,"rest.mutation.selected").Value.Identity==FleshWardenProfile.FleshWarden,"Old mutation history rebound to latest choice.");
                        }
                        Require(OperatorFact(ReadRestFacts(current,cancel),"rest.short.outcome").Value.Code=="Interrupted",
                            "Completed rest rebound the earlier interrupted history.");
                        var before=Bytes(CastingSimulation(current));
                        Require(current.Submit(ExpeditionSeat.Player,first).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(CastingSimulation(current))),"Rest retry applied another interval.");
                        Require(current.AssessCommandV1(ExpeditionSeat.Player,first,ShortRestCapture(current).Revision-1).KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale rest disclosed history.");
                        current.SetSeatEnabled(ExpeditionSeat.Player,false);
                        Require(current.AssessCommandV1(ExpeditionSeat.Player,first,ShortRestCapture(current).Revision).KnownFacts.Count==0,"Revoked rest retained history access.");
                        current.SetSeatEnabled(ExpeditionSeat.Player,true);
                    }
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored)))
                        &&OperatorFactSignature(ReadRestFacts(session,cancel))==OperatorFactSignature(ReadRestFacts(restored,cancel)),"Rest restore/replay diverged.");
                    session.Save(Path.Combine(directory,"rest-facts-completed-"+mutation+".ddsave"));
                }
            });
        }
    }
}
#endif
