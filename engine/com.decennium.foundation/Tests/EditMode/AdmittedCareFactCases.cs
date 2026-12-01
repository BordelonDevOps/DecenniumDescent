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
        private static ExpeditionAssessmentV1 ReadCareFacts(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            int count=c.Kind==CommandKind.StabilizeCompanion?11:c.Kind==CommandKind.ConsumeDecay?7:19;
            Require(read.KnownFacts.Count==count,"Care fixed field shape incomplete: "+c.Kind);
            foreach(var f in read.KnownFacts)Require(f.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable
                &&f.Availability!=ExpeditionFactAvailabilityV1.Immediate,"Care projection failed or invented execution: "+f.Key+"/"+f.Availability);
            Require(before.SequenceEqual(Bytes(sim)),"Care assessment mutated native state.");return read;
        }
        private static void AssertMedicalFacts(ConnectedExpeditionSession session,Command c)
        {
            var state=ShortRestCapture(session);var attempt=state.CompanionStabilizations.Single(x=>x.CommandId==c.Id);
            var facts=ReadCareFacts(session,c);
            Require(OperatorFact(facts,"care.stabilization.natural").Value.Integer==attempt.Natural
                &&OperatorFact(facts,"care.stabilization.modifier").Value.Integer==attempt.Modifier
                &&OperatorFact(facts,"care.stabilization.total").Value.Integer==attempt.Total
                &&OperatorFact(facts,"care.stabilization.total").IntegerWidth==ExpeditionIntegerWidthV1.Int64
                &&OperatorFact(facts,"care.stabilization.succeeded").Value.Boolean==attempt.Succeeded
                &&OperatorFact(facts,"care.stabilization.at").Causes.Single().OperationId==c.Id,
                "Medical facts changed native roll, width, outcome or original cause.");
            if(attempt.Second==0)Require(OperatorFact(facts,"care.stabilization.second").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"No second d20 became a zero die.");
            if(attempt.Succeeded)Require(OperatorFact(facts,"care.stabilization.recoveryDie").Value.Integer==attempt.RecoveryDie
                &&OperatorFact(facts,"care.stabilization.recoveryAt").Value.Time==attempt.RecoveryAt,"Medical recovery schedule lost retained native values.");
            else Require(OperatorFact(facts,"care.stabilization.recoveryDie").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                &&OperatorFact(facts,"care.stabilization.recoveryAt").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Failed Medicine invented recovery.");
            if(c.Guidance==null)Require(OperatorFact(facts,"care.stabilization.guidanceD4").Availability==ExpeditionFactAvailabilityV1.NotApplicable,"Unguided Medicine invented a benefit use.");
            else Require(OperatorFact(facts,"care.stabilization.guidanceD4").Value.Integer==state.GuidanceUses.Single(x=>x.CommandId==c.Id).D4,
                "The independently authorized medical envelope lost the exact native Guidance die.");
        }
        private static void AssertWoundStockFacts(ConnectedExpeditionSession session,Command c,bool active)
        {
            var read=ReadCareFacts(session,c);
            var amounts=new[]{new RuleQuantity(1),new RuleQuantity(2),new RuleQuantity(4),new RuleQuantity(4),new RuleQuantity(1),new RuleQuantity(1,4)};
            var keys=new[]{"kitReserved","rationsConsumed","waterAConsumed","waterBConsumed","lampOilConsumed","sundriesConsumed"};
            var units=new[]{"medical-kit","dry-ration-pounds","clean-water-pints","clean-water-pints","lamp-oil-pints","sundries-pounds"};
            for(int i=0;i<keys.Length;i++) {
                var f=OperatorFact(read,"care.wound.stock."+keys[i]);
                Require(f.Value.Quantity==amounts[i]&&f.Value.UnitId==units[i]&&f.Availability==ExpeditionFactAvailabilityV1.Retained,
                    "Wound stock lost its exact native rational/unit: "+keys[i]);
            }
            Require(OperatorFact(read,"care.wound.stock.kitReservationRemaining").Value.Quantity==new RuleQuantity(active?1:0)
                &&OperatorFact(read,"care.wound.stock.kitReservationRemaining").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent,
                "Current kit reservation was reported as original cost.");
            if(active)Require(OperatorFact(read,"care.wound.stock.kitReleased").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                &&read.ConditionalObligations.Single().Key=="care.treatment_completion","Active wound fabricated kit release or lost conditional completion.");
            else Require(OperatorFact(read,"care.wound.stock.kitReleased").Value.Quantity==new RuleQuantity(1)
                &&read.ConditionalObligations.Count==0,"Ended treatment lost kit release or retained a future obligation.");
            // Isolated projection grants over genuine state, not new public authorities, submitted commands or saves.
            var state=ShortRestCapture(session);var flags=BindingFlags.NonPublic|BindingFlags.Static;
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",flags).GetValue(null);
            var receipt=state.Receipts.Single(x=>x.Id==c.Id);var method=type.GetMethod("ProjectTacticalAssessmentFactsV1",flags);
            var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion});
            var projected=(IReadOnlyList<ExpeditionFactV1>)method.Invoke(null,new object[]{state,c,narrow,owner,receipt,false,true,"",ExpeditionDecisionKind.None,""});
            Require(projected.Count==19&&projected.Where(x=>x.Key.StartsWith("care.wound.stock.",StringComparison.Ordinal))
                .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0)
                &&projected.Single(x=>x.Key=="care.wound.outcome").Value.Code==OperatorFact(read,"care.wound.outcome").Value.Code,
                "Actor control incorrectly implied inventory ownership or erased independently authorized clinical history.");
            var fresh=new Command("care-facts.fresh-stock",c.Actor,state.Revision,CommandKind.StartWoundTreatment,c.Target);
            projected=(IReadOnlyList<ExpeditionFactV1>)method.Invoke(null,new object[]{state,fresh,narrow,owner,null,false,false,"",ExpeditionDecisionKind.None,""});
            Require(projected.Where(x=>x.Key.StartsWith("care.wound.stock.",StringComparison.Ordinal))
                .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Fresh stock applicability preceded inventory authorization.");
            var missing=state.Copy();missing.WoundTreatments=Array.Empty<WoundTreatmentRecord>();
            projected=(IReadOnlyList<ExpeditionFactV1>)method.Invoke(null,new object[]{missing,c,narrow,owner,receipt,false,true,"",ExpeditionDecisionKind.None,""});
            Require(projected.Where(x=>x.Key.StartsWith("care.wound.stock.",StringComparison.Ordinal))
                .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Missing stock history exposed technical applicability before authorization.");
            var noPatient=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero},inventoryOwners:new[]{ConnectedExpeditionSession.Hero});
            projected=(IReadOnlyList<ExpeditionFactV1>)method.Invoke(null,new object[]{state,c,noPatient,owner,receipt,false,true,"",ExpeditionDecisionKind.None,""});
            Require(projected.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Medical history failed to require current own-patient admission.");
        }
    }
}
#endif
