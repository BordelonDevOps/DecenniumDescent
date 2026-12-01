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
        private static ExpeditionAssessmentV1 ReadContainerFactsV1(ConnectedExpeditionSession session,Command command)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision);
            Require(read.KnownFacts.Count==19&&read.KnownFacts.Select(x=>x.Key).Distinct().Count()==19
                &&read.KnownFacts.Skip(14).Select(x=>x.Key).SequenceEqual(new[]{"physical.container.currentOpen",
                    "physical.container.controlledOpeningAt","physical.container.openingEvidenceId",
                    "physical.container.openingKind","physical.container.currentProtection"}),"Container registered order changed.");
            Require(read.ConditionalObligations.Count==0&&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable
                &&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),"Container read invented execution or lost a projection.");
            Require(before.SequenceEqual(Bytes(sim)),"Container assessment changed native state.");return read;
        }

        private static void AssertContainerHistoryV1(ConnectedExpeditionSession session,Command command)
        {
            var state=CastingSimulation(session).Capture();var read=ReadContainerFactsV1(session,command);
            var receipt=state.Receipts.Single(x=>x.Id==command.Id);
            var handling=state.PortableHandling.Single(x=>x.Revision==receipt.Revision);
            Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted
                &&OperatorFact(read,"physical.portable.eventId").Value.Identity==handling.Id
                &&OperatorFact(read,"physical.portable.operation").Value.Code==(command.Kind==CommandKind.OpenPortableContainer?"Open":"Close")
                &&OperatorFact(read,"physical.portable.startedAt").Value.Time==handling.StartedAt
                &&OperatorFact(read,"physical.portable.endedAt").Value.Time==handling.EndedAt
                &&OperatorFact(read,"physical.container.currentOpen").Value.Boolean==state.PortableEquipment.Single(x=>x.Id==command.Target).Open,
                "Container history/current state diverged from its own native event.");
            foreach(var fact in read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained))
                Require(fact.Causes.Count==1&&fact.Causes[0].OperationId==command.Id&&fact.Causes[0].Revision==receipt.Revision,
                    "Container history acquired another operation's cause.");
            foreach(var fact in read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent))
                Require(fact.Causes.Count==0,"Current container facts acquired historical causes.");
            if(command.Target!=state.BloodSpecimen?.VesselId)
                Require(read.KnownFacts.Skip(15).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),
                    "An ordinary container disclosed protected treatment applicability.");
        }

        private static void AddAdmittedContainerFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_container_opening_protection_history_boundaries_and_restore",()=> {
                const string worker=ConnectedExpeditionSession.Companion;
                const ExpeditionSeat player=ExpeditionSeat.Player;
                var session=ConnectedExpeditionSession.Start();var sim=CastingSimulation(session);
                Require(sim.Capture().BloodSpecimen?.LotId==ConnectedBloodSpecimen.SpecimenId
                    &&sim.Capture().BloodSpecimen.VesselId==ConnectedBloodSpecimen.Vessel,
                    "The public walkthrough did not select the connected specimen.");
                var sequence=QualityWalkthrough().ToArray();var firstOpen=sequence.Single(x=>x.Id=="i-90");
                var controlledOpen=sequence.Single(x=>x.Id=="i-101");
                var treatmentStart=sequence.Single(x=>x.Id=="i-91");
                ConnectedExpeditionSession pendingTreatmentRestore=null;
                Snapshot beforeTreatment=null;
                foreach(var command in sequence.TakeWhile(x=>x.Id!="i-101")) {
                    if(command.Id=="i-90") {
                        beforeTreatment=sim.Capture();var fresh=ReadContainerFactsV1(session,command);
                        Require(OperatorFact(fresh,"physical.container.currentOpen").Value.Boolean==false
                            &&fresh.KnownFacts.Skip(15).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                            "A fresh opening invented treatment or opening history.");
                    }
                    if(command.Id=="i-91") {
                        var freshTreatment=ReadDosePreservationV1(session,command);
                        Require(freshTreatment.Admissible&&freshTreatment.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                            "Fresh treatment invented a job or claims.");
                    }
                    var result=command.Kind==CommandKind.AdvanceClock||command.Kind==CommandKind.EndFixedEncounter
                        ?session.SubmitSessionCommand(command):session.Submit(command.Actor==ConnectedExpeditionSession.FirstOpponent
                            ?ExpeditionSeat.FirstOpponent:player,command);
                    Require(result.Response==ExpeditionResponse.Committed,"Container public prefix failed at "+command.Id);
                    if(command.Id=="i-91") {
                        AssertPreservationHistoryV1(session,command,false,true);
                        string pendingWork=Path.Combine(directory,"preservation-working.ddsave");session.Save(pendingWork);
                        pendingTreatmentRestore=ConnectedExpeditionSession.Start();pendingTreatmentRestore.Restore(pendingWork);
                    }
                    if(command.Id=="i-92") {
                        AssertPreservationHistoryV1(session,treatmentStart,true,false);
                        Require(pendingTreatmentRestore.SubmitSessionCommand(command).Response==ExpeditionResponse.Committed
                            &&Bytes(sim).SequenceEqual(Bytes(CastingSimulation(pendingTreatmentRestore))),"Pending treatment restore diverged at settlement.");
                        session.Save(Path.Combine(directory,"preservation-sealed.ddsave"));
                    }
                    if(command.Id=="i-90")AssertContainerHistoryV1(session,command);
                }
                var selected=sim.Capture().BloodSpecimen;
                var treatment=sim.Capture().HarvestPreservationTreatmentAttempts.Single();
                Require(treatment.InventoryLotId==selected.LotId&&treatment.ContainerId==selected.VesselId&&treatment.WorkerId==worker
                    &&treatment.Status==HarvestPreservationTreatmentStatus.Success,"Public specimen treatment did not succeed.");
                var beforeOpening=ReadContainerFactsV1(session,controlledOpen);
                Require(OperatorFact(beforeOpening,"physical.container.currentProtection").Value.Boolean==true
                    &&beforeOpening.KnownFacts.Skip(15).Take(3).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                    "A fresh protected-container read predicted opening evidence.");
                string pending=Path.Combine(directory,"container-before-controlled-opening.ddsave");session.Save(pending);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(pending);
                foreach(var target in new[]{session,restored}) {
                    Require(target.Submit(player,controlledOpen).Response==ExpeditionResponse.Committed,"Controlled opening failed.");
                    AssertPreservationHistoryV1(target,treatmentStart,true,true);
                    AssertContainerHistoryV1(target,controlledOpen);
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(ReadContainerFactsV1(session,controlledOpen))==OperatorFactSignature(ReadContainerFactsV1(restored,controlledOpen)),
                    "Opening continuation diverged after restore.");
                var opened=sim.Capture();var evidence=opened.HarvestPreservationEvidence.Single();
                var openingFacts=ReadContainerFactsV1(session,controlledOpen);
                Require(OperatorFact(openingFacts,"physical.container.controlledOpeningAt").Value.Time==evidence.At
                    &&OperatorFact(openingFacts,"physical.container.openingEvidenceId").Value.Identity==evidence.Id
                    &&OperatorFact(openingFacts,"physical.container.openingKind").Value.Code=="ControlledOpening"
                    &&OperatorFact(openingFacts,"physical.container.currentProtection").Value.Boolean==true,
                    "The exact controlled opening was not retained.");
                Require(ReadContainerFactsV1(session,firstOpen).KnownFacts.Skip(15).Take(3)
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),"Later treatment/opening replaced the initial unprotected Open.");
                string openedSave=Path.Combine(directory,"container-controlled-opening.ddsave");session.Save(openedSave);
                // Independent source boundary: native opening limit is60 seconds; closing pays one second.
                foreach(int elapsedBeforeClose in new[]{58,59}) {
                    var branch=ConnectedExpeditionSession.Start();branch.Restore(openedSave);
                    var replay=ConnectedExpeditionSession.Start();replay.Restore(openedSave);
                    Command close=null;
                    foreach(var target in new[]{branch,replay}) {
                        var state=CastingSimulation(target).Capture();
                        var advance=new Command("container-wait-"+elapsedBeforeClose,ConnectedExpeditionSession.Hero,state.Revision,
                            CommandKind.AdvanceClock,x:elapsedBeforeClose,y:1);
                        Require(target.SubmitSessionCommand(advance).Response==ExpeditionResponse.Committed,"Container wait failed.");
                        close=new Command("container-close-"+elapsedBeforeClose,worker,CastingSimulation(target).Capture().Revision,
                            CommandKind.ClosePortableContainer,selected.VesselId);
                        Require(ReadContainerFactsV1(target,close).Admissible&&target.Submit(player,close).Response==ExpeditionResponse.Committed,
                            "Source-bound closing failed.");
                        AssertContainerHistoryV1(target,close);
                        var closed=ReadContainerFactsV1(target,close);
                        Require(OperatorFact(closed,"physical.container.currentOpen").Value.Boolean==false
                            &&OperatorFact(closed,"physical.container.currentProtection").Value.Boolean==(elapsedBeforeClose==58)
                            &&closed.KnownFacts.Skip(15).Take(3).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                            "Close invented an opening or reset native protection at the60-second boundary.");
                        var oldOpen=ReadContainerFactsV1(target,controlledOpen);
                        Require(OperatorFact(oldOpen,"physical.container.currentOpen").Value.Boolean==false
                            &&OperatorFact(oldOpen,"physical.container.controlledOpeningAt").Value.Time==evidence.At
                            &&OperatorFact(oldOpen,"physical.container.currentProtection").Value.Boolean==(elapsedBeforeClose==58),
                            "Historical opening overwrote independently current closure/protection.");
                    }
                    Require(Bytes(CastingSimulation(branch)).SequenceEqual(Bytes(CastingSimulation(replay))),"Closing replay diverged.");
                    var before=Bytes(CastingSimulation(branch));
                    Require(branch.Submit(player,close).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(CastingSimulation(branch))),
                        "Closing retry mutated protection or paid time again.");
                    branch.Save(Path.Combine(directory,"container-closed-at-"+(elapsedBeforeClose+1)+".ddsave"));
                }
                // Narrowed internal observation is an isolated permission control, never a public authority or saved game.
                var flags=BindingFlags.NonPublic|BindingFlags.Static;var type=typeof(ConnectedExpeditionSession);
                var owner=(Authority)type.GetField("PlayerGrant",flags).GetValue(null);
                var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero,worker});
                var project=type.GetMethod("ProjectTacticalAssessmentFactsV1",flags);
                foreach(var state in new[]{beforeTreatment,opened}) {
                    var receipt=state.Receipts.SingleOrDefault(x=>x.Id==controlledOpen.Id);
                    var facts=(IReadOnlyList<ExpeditionFactV1>)project.Invoke(null,new object[]{state,controlledOpen,narrow,owner,receipt,false,false,"",ExpeditionDecisionKind.None,""});
                    Require(facts.Count==19&&facts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),
                        "Narrowed inventory rights revealed treatment/evidence existence.");
                }
            });
        }
    }
}
#endif
