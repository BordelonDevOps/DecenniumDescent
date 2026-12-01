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
        private static ExpeditionAssessmentV1 ReadDosePreservationV1(ConnectedExpeditionSession session,Command command)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision);
            int count=command.Kind==CommandKind.UseAlchemyDose?10:18;
            Require(read.KnownFacts.Count==count&&read.KnownFacts.Select(x=>x.Key).Distinct().Count()==count
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Dose/preservation fact shape or pure projection failed: "+command.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(sim)),"Dose/preservation assessment changed state.");return read;
        }

        private static void AssertDoseHistoryV1(ConnectedExpeditionSession session,Command command)
        {
            var state=CastingSimulation(session).Capture();var dose=state.AlchemyDoses.Single(x=>x.Id==command.Target);
            var read=ReadDosePreservationV1(session,command);var receipt=state.Receipts.Single(x=>x.Id==command.Id);
            Require(OperatorFact(read,"physical.dose.id").Value.Identity==dose.Id
                &&OperatorFact(read,"physical.dose.usedAt").Value.Time==dose.UsedAt
                &&OperatorFact(read,"physical.dose.userId").Value.Identity==command.Actor
                &&OperatorFact(read,"physical.dose.recipientId").Value.Identity==command.Inventory.Destination
                &&OperatorFact(read,"physical.dose.potentialHealing").Value.Integer==dose.PotentialHealing
                &&OperatorFact(read,"physical.dose.actualHealing").Value.Integer==dose.ActualHealing,
                "Dose use lost its exact native user/recipient/healing outcome.");
            Require(read.KnownFacts.Skip(7).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotRetained&&x.TemporalMeaning==ExpeditionTemporalMeaningV1.OriginalCommit&&x.Value==null&&x.Causes.Count==0),
                "Dose history reconstructed an unretained HP interval.");
            foreach(var f in read.KnownFacts.Take(6))Require(f.Causes.Count==1&&f.Causes[0].OperationId==command.Id&&f.Causes[0].Revision==receipt.Revision,
                "Dose use borrowed another cause.");
            bool listed=session.View(ExpeditionSeat.Player).Items.Any(x=>x.Id==dose.Id);
            var current=OperatorFact(read,"physical.dose.currentSpent");
            Require(listed?current.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent&&current.Value.Boolean==true
                :current.Availability==ExpeditionFactAvailabilityV1.Withheld&&current.Value==null,"Spent-dose history granted inventory-list access.");
            var flags=BindingFlags.NonPublic|BindingFlags.Static;var type=typeof(ConnectedExpeditionSession);
            var owner=(Authority)type.GetField("PlayerGrant",flags).GetValue(null);
            var project=type.GetMethod("ProjectTacticalAssessmentFactsV1",flags);
            IReadOnlyList<ExpeditionFactV1> Project(Authority observation)=>(IReadOnlyList<ExpeditionFactV1>)project.Invoke(null,
                new object[]{state,command,observation,owner,receipt,false,false,"",ExpeditionDecisionKind.None,""});
            var denied=Project(new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion}));
            Require(denied.Count==10&&denied.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),
                "Revoked dose inventory rights exposed history applicability.");
            if(dose.RecipientId!=dose.UserId&&dose.RecipientId!=dose.CustodianId) {
                var isolated=Project(new Authority(owner.Principal,new[]{dose.UserId,dose.CustodianId},inventoryOwners:new[]{dose.OwnerId}));
                Require(isolated.Take(3).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained)
                    &&isolated.Where(x=>x.Key!="physical.dose.id"&&x.Key!="physical.dose.usedAt"&&x.Key!="physical.dose.userId"&&x.Key!="physical.dose.currentSpent")
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),
                    "Dose user/item permission disclosed the separately protected recipient.");
            }
        }

        private static void AssertPreservationHistoryV1(ConnectedExpeditionSession session,Command command,bool completed,bool supplyAccessible)
        {
            var state=CastingSimulation(session).Capture();var job=state.HarvestPreservationTreatmentAttempts.Single();
            var read=ReadDosePreservationV1(session,command);var receipt=state.Receipts.Single(x=>x.Id==command.Id);
            Require(OperatorFact(read,"physical.preservation.attemptId").Value.Identity==job.Id
                &&OperatorFact(read,"physical.preservation.workerId").Value.Identity==ConnectedExpeditionSession.Companion
                &&OperatorFact(read,"physical.preservation.skillId").Value.Identity=="alchemy"
                &&OperatorFact(read,"physical.preservation.treatedAmount").Value.Quantity==new RuleQuantity(1)
                &&OperatorFact(read,"physical.preservation.treatedAmount").Value.UnitId==ConnectedBloodSpecimen.MaterialId
                &&OperatorFact(read,"physical.preservation.targetClaimAmount").Value.Quantity==new RuleQuantity(1)
                &&OperatorFact(read,"physical.preservation.toolId").Value.Identity==state.BloodSpecimen.ToolId
                &&OperatorFact(read,"physical.preservation.remainingWork").Value.Time==new RuleTime(completed?0:1800)
                &&OperatorFact(read,"physical.preservation.labor").Value.Time==job.Work.Labor
                &&OperatorFact(read,"physical.preservation.retainedProgress").Value.Time==job.Work.Retained,
                "Preservation lost selected source units, exact claims or native work meaning.");
            Require(read.ConditionalObligations.Count==(completed?0:1),"Treatment completion descriptor does not track actual pending work.");
            if(!completed)Require(read.ConditionalObligations.Single().ConditionCode==ExpeditionObligationConditionV1.NativeHarvestPreservationInterval,
                "Treatment received another work family's obligation.");
            foreach(var field in new[]{"physical.preservation.completedAt","physical.preservation.sealedAt","physical.preservation.degree"}) {
                var f=OperatorFact(read,field);
                Require(f.Availability==(completed?ExpeditionFactAvailabilityV1.Retained:ExpeditionFactAvailabilityV1.NotApplicable)&&f.Causes.Count==0,
                    "Terminal treatment field invented a future outcome or clock cause.");
            }
            var amount=OperatorFact(read,"physical.preservation.supplyClaimAmount");var consumed=OperatorFact(read,"physical.preservation.supplyConsumed");
            if(supplyAccessible)Require(amount.Value.Quantity==new RuleQuantity(1,2)&&amount.Value.UnitId=="mass-pound"
                &&consumed.Value.Quantity==(completed?new RuleQuantity(1,2):default)&&consumed.Causes.Count==0,
                "Accessible native preservative claim/consumption changed amount or unit.");
            else Require(amount.Availability==ExpeditionFactAvailabilityV1.Withheld&&consumed.Availability==ExpeditionFactAvailabilityV1.Withheld
                &&amount.Value==null&&consumed.Value==null,"Sealed vessel disclosed inaccessible preservative stock.");
            foreach(var f in read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained&&x.TemporalMeaning==ExpeditionTemporalMeaningV1.OriginalCommit))
                Require(f.Causes.Single().OperationId==command.Id&&f.Causes.Single().Revision==receipt.Revision,"Treatment origin changed.");
        }

        private static void AddAdmittedDosePreservationFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_loose_dose_use_history_survives_inventory_disappearance",()=> {
                const string hero=ConnectedExpeditionSession.Hero;const ExpeditionSeat player=ExpeditionSeat.Player;
                var session=StartVialScenario(ConnectedExpeditionSession.Start());var sim=CastingSimulation(session);
                VialWalk(session,"dose-later-entry",108,-1,12);
                Require(sim.Capture().InventoryCombat&&sim.Capture().Encounter.CurrentActor==hero,"Actual later encounter did not begin.");
                CommitVialRoute(session,Tac(sim,CommandKind.SelectCombatStance,stance:(int)CombatStance.Aggressive));
                CommitVialRoute(session,Tac(sim,CommandKind.TacticalStep,x:1,y:3));
                CommitVialRoute(session,Tac(sim,CommandKind.TacticalStep,x:2,y:3));
                Require(session.AdvanceAutomaticDefender().Response==ExpeditionResponse.Committed,"Actual opportunity response failed.");
                if(TestOnlyClubAttackPolicy.CurrentPressOffer(sim.Capture()) is PressOfferRecord offer&&offer.ActorId==hero)
                    CommitVialRoute(session,PressChoice(sim,false));
                var state=sim.Capture();var dose=state.AlchemyDoses.First();
                Require(!state.PortableEquipment.Any(x=>x.LinkedId==dose.Id)&&session.View(player).Items.Any(x=>x.Id==dose.Id),
                    "Loose dose producer accidentally used a carried-vial profile.");
                var use=new Command("public-loose-dose",hero,state.Revision,CommandKind.UseAlchemyDose,dose.Id,
                    inventory:new InventoryRequest(new RuleQuantity(1),hero));
                var fresh=ReadDosePreservationV1(session,use);
                Require(fresh.Admissible&&OperatorFact(fresh,"physical.dose.currentSpent").Value.Boolean==false
                    &&fresh.KnownFacts.Where(x=>x.Key!="physical.dose.currentSpent").All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),
                    "Fresh dose assessment fabricated a use or healing result.");
                string pending=Path.Combine(directory,"loose-dose-before-use.ddsave");session.Save(pending);
                var restored=ConnectedExpeditionSession.Start();restored.Restore(pending);
                foreach(var target in new[]{session,restored}) {
                    CommitVialRoute(target,use);AssertDoseHistoryV1(target,use);
                    Require(!target.View(player).Items.Any(x=>x.Id==dose.Id),"Spent loose dose remained in public current inventory.");
                    var before=Bytes(CastingSimulation(target));
                    Require(target.Submit(player,use).Response==ExpeditionResponse.Duplicate&&before.SequenceEqual(Bytes(CastingSimulation(target))),
                        "Dose retry healed or spent Action/RNG twice.");
                }
                Require(Bytes(sim).SequenceEqual(Bytes(CastingSimulation(restored)))
                    &&OperatorFactSignature(ReadDosePreservationV1(session,use))==OperatorFactSignature(ReadDosePreservationV1(restored,use)),
                    "Loose dose result or retained history diverged after restore.");
                session.Save(Path.Combine(directory,"loose-dose-used.ddsave"));
            });
        }
    }
}
#endif
