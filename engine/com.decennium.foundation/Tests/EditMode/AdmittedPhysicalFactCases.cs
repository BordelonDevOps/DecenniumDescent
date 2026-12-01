#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static ExpeditionAssessmentV1 ReadPortableFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            Require(read.KnownFacts.Count==14&&read.KnownFacts.Select(x=>x.Key).Distinct().Count()==14,"Portable registered field shape changed.");
            Require(read.ConditionalObligations.Count==0,"Physical handling inherited an unrelated tactical obligation.");
            foreach(var f in read.KnownFacts)Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable
                &&f.Availability!=ExpeditionFactAvailabilityV1.Immediate,"Portable read lost a projection or invented execution: "+f.Key);
            Require(before.SequenceEqual(Bytes(sim)),"Portable assessment mutated native state.");return read;
        }
        private static void AssertPortableHistoryV1(ConnectedExpeditionSession session,Command c)
        {
            var state=CastingSimulation(session).Capture();var receipt=state.Receipts.Single(x=>x.Id==c.Id);
            var native=state.PortableHandling.Single(x=>x.Revision==receipt.Revision);
            var read=ReadPortableFactsV1(session,c);
            Require(OperatorFact(read,"physical.portable.eventId").Value.Identity==native.Id
                &&OperatorFact(read,"physical.portable.operation").Value.Code==native.Operation.ToString()
                &&OperatorFact(read,"physical.portable.placementBefore").Value.Code==native.Before.ToString()
                &&OperatorFact(read,"physical.portable.placementAfter").Value.Code==native.After.ToString()
                &&OperatorFact(read,"physical.portable.startedAt").Value.Time==native.StartedAt
                &&OperatorFact(read,"physical.portable.endedAt").Value.Time==native.EndedAt
                &&OperatorFact(read,"physical.portable.tactical").Value.Boolean==native.Tactical,
                "Portable history lost the actual committed native operation.");
            foreach(var f in read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained))
                Require(f.Causes.Single().OperationId==c.Id&&f.Causes.Single().Revision==receipt.Revision,"Portable history substituted a later cause.");
            Require(OperatorFact(read,"physical.portable.currentPlacement").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent
                &&OperatorFact(read,"physical.portable.currentPlacement").Causes.Count==0,"Current placement acquired historical meaning.");
            // Isolated narrower observation grants over real gameplay state; not public host authorities or saved controls.
            var flags=BindingFlags.NonPublic|BindingFlags.Static;var type=typeof(ConnectedExpeditionSession);
            var owner=(Authority)type.GetField("PlayerGrant",flags).GetValue(null);
            var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion});
            var project=type.GetMethod("ProjectTacticalAssessmentFactsV1",flags);
            foreach(var bound in new[]{receipt,null}) {
                var projected=(IReadOnlyList<ExpeditionFactV1>)project.Invoke(null,new object[]{state,c,narrow,owner,bound,false,false,"",ExpeditionDecisionKind.None,""});
                Require(projected.Count==14&&projected.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&x.Value==null&&x.Causes.Count==0),"Missing inventory rights exposed historical applicability or current facts.");
            }
        }
        private static ExpeditionAssessmentV1 ReadInventoryFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            int count=c.Kind==CommandKind.HandleVessel?12:c.Kind==CommandKind.HandleInventory?14:c.Kind==CommandKind.PortionInventory?9:11;
            Require(read.KnownFacts.Count==count,"Inventory/intake field shape changed.");
            Require(read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable
                &&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),"Inventory/intake projection unavailable or fabricated execution.");
            Require(before.SequenceEqual(Bytes(sim)),"Inventory/intake read mutated gameplay state.");return read;
        }
        private static void AssertInventoryHistoryV1(ConnectedExpeditionSession session,Command c)
        {
            var state=CastingSimulation(session).Capture();var receipt=state.Receipts.Single(x=>x.Id==c.Id);
            var child=state.InventoryLots.Single(x=>x.LotId=="inventory."+receipt.Revision+".lot");
            var lot=state.Work.Lots.Single(x=>x.Id==child.LotId);var read=ReadInventoryFactsV1(session,c);
            Require(OperatorFact(read,"physical.inventory.childId").Value.Identity==child.LotId
                &&OperatorFact(read,"physical.inventory.parentId").Value.Identity==c.Target
                &&OperatorFact(read,"physical.inventory.createdAmount").Value.Quantity==c.Inventory.Amount
                &&OperatorFact(read,"physical.inventory.createdAmount").Value.UnitId==lot.UnitId
                &&OperatorFact(read,"physical.inventory.currentAvailable").Value.Quantity==state.Work.AvailableAmount(child.LotId)
                &&OperatorFact(read,"physical.inventory.currentAvailable").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent
                &&OperatorFact(read,"physical.inventory.createdOwnerId").Availability==ExpeditionFactAvailabilityV1.NotRetained,
                "Inventory projection replaced actual portion, native unit/current balance or unretained original title.");
            if(c.Kind==CommandKind.HandleInventory)Require(OperatorFact(read,"physical.inventory.handlingKind").Value.Code=="Pickup"
                &&OperatorFact(read,"physical.inventory.handlingId").Value.Identity=="inventory."+receipt.Revision+".handling",
                "Cache pickup lost its exact native handling identity/kind.");
        }
        private static void AssertIntakeAmountsV1(ConnectedExpeditionSession session,Command c,RuleQuantity reserved,RuleQuantity consumed,RuleQuantity remaining,RuleQuantity released)
        {
            var read=ReadInventoryFactsV1(session,c);
            Require(OperatorFact(read,"physical.intake.reservedAmount").Value.Quantity==reserved
                &&OperatorFact(read,"physical.intake.consumedAmount").Value.Quantity==consumed
                &&OperatorFact(read,"physical.intake.remainingClaimAmount").Value.Quantity==remaining
                &&OperatorFact(read,"physical.intake.releasedAmount").Value.Quantity==released,
                "Intake original amount, current consumption, remaining or release changed.");
            Require(OperatorFact(read,"physical.intake.consumedAmount").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent
                &&OperatorFact(read,"physical.intake.consumedAmount").Causes.Count==0
                &&OperatorFact(read,"physical.intake.attemptConsumedDelta").Availability==(c.Kind==CommandKind.StartIntake
                    ?ExpeditionFactAvailabilityV1.NotApplicable:ExpeditionFactAvailabilityV1.NotRetained),
                "Current intake balance was turned into an original-attempt delta.");
        }
        private static void AssertMissingIntakeBoundaryV1(ConnectedExpeditionSession session,Command originalCommand)
        {
            var state=CastingSimulation(session).Capture();var flags=BindingFlags.NonPublic|BindingFlags.Static;
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",flags).GetValue(null);
            var project=type.GetMethod("ProjectTacticalAssessmentFactsV1",flags);var receipt=state.Receipts.Single(x=>x.Id==originalCommand.Id);
            var job=state.Intakes.Single(x=>x.Id=="inventory."+receipt.Revision+".intake");
            var missing=state.Copy();missing.Intakes=Array.Empty<IntakeRecord>();
            var failed=(IReadOnlyList<ExpeditionFactV1>)project.Invoke(null,new object[]{missing,originalCommand,owner,owner,receipt,false,false,"",ExpeditionDecisionKind.None,""});
            Require(failed.Count==11&&failed.All(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable),
                "Missing required committed intake was mislabeled inapplicable.");
            var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion});
            var fresh=new Command("intake-fresh-boundary",originalCommand.Actor,state.Revision,CommandKind.StartIntake,
                originalCommand.Target,inventory:originalCommand.Inventory);
            foreach(var grant in new[]{owner,narrow}) {
                var unstarted=(IReadOnlyList<ExpeditionFactV1>)project.Invoke(null,new object[]{state,fresh,grant,owner,null,false,false,"",ExpeditionDecisionKind.None,""});
                if(grant==owner)Require(unstarted.All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                    "Authorized fresh StartIntake was mistaken for missing private interrupt history.");
                else Require(unstarted.Where(x=>x.Key!="physical.intake.id"&&x.Key!="physical.intake.status")
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Fresh StartIntake details bypassed source permission.");
            }
            var interrupt=new Command("intake-private-probe",originalCommand.Actor,state.Revision,CommandKind.InterruptIntake,job.Id);
            foreach(var snapshot in new[]{state,missing}) {
                var result=(IReadOnlyList<ExpeditionFactV1>)project.Invoke(null,new object[]{snapshot,interrupt,narrow,owner,null,false,false,"",ExpeditionDecisionKind.None,""});
                Require(result.Where(x=>x.Key!="physical.intake.id"&&x.Key!="physical.intake.status")
                    .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),
                    "Missing intake detail applicability escaped current stock disclosure.");
            }
        }
        private static void AssertVesselPickupFactsV1(ConnectedExpeditionSession session,string commandId)
        {
            var state=CastingSimulation(session).Capture();var command=CommandHistory.Read(state.Receipts.Single(x=>x.Id==commandId));
            var read=ReadInventoryFactsV1(session,command);
            var hidden=OperatorFact(read,"physical.vessel.locationBeforeId");
            Require(hidden.Availability==ExpeditionFactAvailabilityV1.Withheld&&hidden.Value==null&&hidden.Causes.Count==0
                &&OperatorFact(read,"physical.vessel.locationAfterId").Value.Identity==command.Actor
                &&OperatorFact(read,"physical.vessel.currentCustodianId").Value.Identity==command.Actor
                &&OperatorFact(read,"physical.vessel.handlingKind").Value.Code=="Pickup"
                &&OperatorFact(read,"physical.vessel.endedAt").Value.Time==OperatorFact(read,"physical.vessel.startedAt").Value.Time.Value.AddSeconds(1),
                "Actual flask pickup lost timing/actor history or exposed the unauthorized Plot endpoint.");
        }
        private static void AssertPhysicalDoseQuantityV1(ConnectedExpeditionSession session,string id,bool spent)
        {
            var state=CastingSimulation(session).Capture();var command=new Command("physical-dose-read",ConnectedExpeditionSession.Hero,
                state.Revision,CommandKind.HandlePortableEquipment,id,inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Drop));
            var f=OperatorFact(ReadPortableFactsV1(session,command),"physical.portable.currentQuantity");
            Require(f.Value.Quantity==new RuleQuantity(spent?0:1)&&f.Value.Dimension==ExpeditionQuantityDimensionV1.ItemCount
                &&f.Value.UnitId==null&&f.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent,
                "Actual linked dose lost its authorized one-or-zero ItemCount branch.");
        }
        private static void AssertPortableRationQuantityV1(ConnectedExpeditionSession session)
        {
            var state=CastingSimulation(session).Capture();var c=new Command("physical-ration-read",ConnectedExpeditionSession.Hero,
                state.Revision,CommandKind.HandlePortableEquipment,PortableKitFixture.Rations,inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
            var facts=ReadPortableFactsV1(session,c);var quantity=OperatorFact(facts,"physical.portable.currentQuantity");
            Require(quantity.Value.Quantity==new RuleQuantity(20)&&quantity.Value.UnitId=="TEST_ONLY.ration-pound"
                &&quantity.Value.Dimension==null&&quantity.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent,
                "Authorized untouched Explorer pack lost its source twenty ration pounds.");
            Require(OperatorFact(facts,"physical.portable.eventId").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                "Fresh physical read fabricated a handling event.");
        }
    }
}
#endif
