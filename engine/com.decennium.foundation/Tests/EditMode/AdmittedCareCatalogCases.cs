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
        private static ExpeditionCommandExampleV1 CareExecute(ConnectedExpeditionSession live,Func<ConnectedExpeditionSession> factory,
            string directory,string actor,string variant,string target=null,string destination=null)
        {
            var description=PhysicalDescription(live,actor,variant);
            var example=description.Examples.Single(e=>(target==null||e.Command.Target==target)
                &&(destination==null||e.Command.Inventory?.Destination==destination));
            var before=ShortRestCapture(live);string path=Path.Combine(directory,"care-before-"+before.Revision+"-"+variant+".ddsave");
            live.Save(path);var restored=factory();restored.Restore(path);ExecuteCatalogPair(live,restored,ExpeditionSeat.Player,example);
            Require(ShortRestCapture(live).RuleClock==before.RuleClock,"Care initiation/interruption advanced shared time.");return example;
        }
        private static void AddAdmittedCareCatalogCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_care_catalog_short_mutation_generated_restore",()=>{
                const string hero=ConnectedExpeditionSession.Hero;
                foreach(bool mutation in new[]{false,true}) {
                    Func<ConnectedExpeditionSession> factory=mutation?ConnectedExpeditionSession.StartWithFleshWarden:ConnectedExpeditionSession.StartWithShortRest;
                    var live=factory();
                    live.Restore(CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/rest-facts/rest-facts-arrival-"+mutation+".ddsave",
                        mutation?"b6dd46b3ba55592c2fda2faf7e06cea5bf28dbcde0feed80fa2167f42ec8d0e2":"46c6338ff653490f39857fc7513868810b283a43708374f357d5bf519ea5d65f",
                        "genuine-rest-arrival-"+mutation));
                    string variant=mutation?"rest.mutation-spinal-buffer":"rest.short";
                    var before=ShortRestCapture(live);var description=PhysicalDescription(live,hero,variant);
                    Require(description.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(3600)
                        &&description.RequiredAbsentPayloads.Contains("Command.GetConsecrateRequest()"),"Short rest duration/payload contract changed.");
                    CareExecute(live,factory,directory,hero,variant);
                    var started=ShortRestCapture(live);var active=started.ShortRests.Single(r=>r.Outcome==ShortRestOutcome.Active);
                    Require(started.RandomState==before.RandomState&&active.DueAt==before.RuleClock.AddSeconds(3600)
                        &&active.HitDiceSpent==0&&active.Healing==0,"Rest start fabricated RNG, healing or completion.");
                    ClericCommit(live,hero,CommandKind.AdvanceClock,x:600,y:1);
                    CareExecute(live,factory,directory,hero,"rest.short-interrupt",active.Id);
                    var interrupted=ShortRestCapture(live);
                    Require(interrupted.ShortRests.Single(r=>r.Id==active.Id).Outcome==ShortRestOutcome.Interrupted
                        &&interrupted.RuleClock==before.RuleClock.AddSeconds(600),"Rest interruption lost elapsed time or outcome.");
                    var historical=PhysicalDescription(live,hero,"rest.short-interrupt");
                    Require(historical.Parameters.Single(p=>p.ParameterPath=="Command.Target").Alternatives.Any(v=>v.Identity==active.Id)
                        &&historical.Examples.Count==0,"Historical rest domain was pruned or invented an active example.");
                    CareExecute(live,factory,directory,hero,variant);
                    string pending=Path.Combine(directory,"care-rest-pending-"+mutation+".ddsave");live.Save(pending);
                    var replay=factory();replay.Restore(pending);
                    foreach(var current in new[]{live,replay})ClericCommit(current,hero,CommandKind.AdvanceClock,x:3600,y:1);
                    var completed=ShortRestCapture(live);
                    Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay)))
                        &&completed.ShortRests.Last().Outcome==ShortRestOutcome.Completed&&completed.ShortRests.Last().Healing==0,
                        "Rest completion/save replay diverged or invented healing.");
                    if(mutation)Require(completed.FleshWarden.Choices.Last().MutationId==FleshWardenProfile.SpinalBuffer,
                        "Completed generated mutation rest did not apply elected card.");
                    live.Save(Path.Combine(directory,"care-rest-completed-"+mutation+".ddsave"));
                }
            });
            cases.Add("int05_care_catalog_dose_generated_use_and_once_only_restore",()=>{
                const string hero=ConnectedExpeditionSession.Hero;
                foreach(bool selected in new[]{false,true}) {
                    Func<ConnectedExpeditionSession> factory=selected?ConnectedExpeditionSession.StartWithCompanionDose:ConnectedExpeditionSession.Start;
                    var live=factory();
                    live.Restore(CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/dose-preservation-facts/saves/"
                        +(selected?"companion-dose-ready":"loose-dose-before-use")+".ddsave",
                        selected?"d7f8ae1bd0f3b2efdc52ebe52b022546659c41e6173092c193c6a047f02be297":"8d5fa53fe3543dec2bf74976aa40434ba2717be7150994be6636991ac5545b76",
                        "genuine-dose-"+selected));
                    var before=ShortRestCapture(live);string variant=selected?"dose.selected-held":"dose.bench";
                    string recipient=selected?ConnectedExpeditionSession.Companion:hero;
                    var description=PhysicalDescription(live,hero,variant);
                    var example=description.Examples.First(e=>e.Command.Inventory.Destination==recipient&&e.Assessment.Admissible);
                    Require(description.Parameters.Single(p=>p.ParameterPath=="Command.Inventory.Amount").Dimension==ExpeditionQuantityDimensionV1.CommandScalar
                        &&description.KnownCosts.Single(c=>c.Key=="dose.consumed").Amount==null,
                        "Dose request flag was misrepresented as a physical quantity cost.");
                    CareExecute(live,factory,directory,hero,variant,example.Command.Target,recipient);
                    var after=ShortRestCapture(live);var dose=after.AlchemyDoses.Single(d=>d.Id==example.Command.Target);
                    Require(dose.Spent&&dose.RecipientId==recipient&&after.RandomState!=before.RandomState
                        &&after.Lives.Single(l=>l.ActorId==recipient).Hp==before.Lives.Single(l=>l.ActorId==recipient).Hp+dose.ActualHealing,
                        "Generated dose lost actual native rolls, recipient or capped healing.");
                    live.Save(Path.Combine(directory,"care-dose-used-"+selected+".ddsave"));
                }
            });
            cases.Add("int05_care_catalog_wound_interruption_restart_and_completion",()=>{
                const string hero=ConnectedExpeditionSession.Hero;
                var live=ConnectedExpeditionSession.StartWithWoundTreatment();
                live.Restore(CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/care-facts/wound-treatment-active.ddsave",
                    "28fb5bf46c392c7d020032eecbebdcdc12ab261c90bc992138d1a93e2f9e563c","genuine-wound-active"));
                var before=ShortRestCapture(live);var first=before.WoundTreatments.Single(r=>r.Outcome==WoundTreatmentOutcome.Active);
                // Isolated disclosure grants over the genuine active treatment; no new public authority or submitted fixture.
                var flags=BindingFlags.NonPublic|BindingFlags.Static;var type=typeof(ConnectedExpeditionSession);
                var owner=(Authority)type.GetField("PlayerGrant",flags).GetValue(null);
                var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Companion});
                var busy=new Command("care-busy-observation",ConnectedExpeditionSession.Companion,before.Revision,
                    CommandKind.UseAlchemyDose,before.AlchemyDoses.First().Id,inventory:new InventoryRequest(new RuleQuantity(1),hero));
                var origin=new NativeCommandConstraintV1("WoundTreatmentParticipantOccupied",
                    "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs",912);
                var projection=type.GetMethod("TryProjectCareCatalogConstraintV1",flags);
                foreach(var authority in new[]{owner,narrow}) {
                    var arguments=new object[]{before,authority,busy,origin,default(ExpeditionConstraintCodeV1)};
                    Require((bool)projection.Invoke(null,arguments)&&(ExpeditionConstraintCodeV1)arguments[4]
                        ==(authority==owner?ExpeditionConstraintCodeV1.ActorBusy:ExpeditionConstraintCodeV1.RequestUnavailable),
                        "Companion control disclosed the healer's private treatment work.");
                }
                CareExecute(live,ConnectedExpeditionSession.StartWithWoundTreatment,directory,hero,"care.wound-interrupt");
                var interrupted=ShortRestCapture(live);
                Require(interrupted.WoundTreatments.Single(r=>r.Id==first.Id).Outcome==WoundTreatmentOutcome.Interrupted
                    &&interrupted.Work.Reservations.Where(r=>r.JobId==first.Id&&r.LotId!=WoundTreatmentStation.KitLot)
                        .All(r=>r.Status==ReservationStatus.Consumed),"Treatment interruption refunded the spent basket.");
                CareExecute(live,ConnectedExpeditionSession.StartWithWoundTreatment,directory,hero,"care.wound-start");
                var started=ShortRestCapture(live);var second=started.WoundTreatments.Single(r=>r.Outcome==WoundTreatmentOutcome.Active);
                Require(started.RandomState==before.RandomState&&second.DueAt==started.RuleClock.AddSeconds(28800)
                    &&started.Work.WorkerIntervals.Count(i=>i.JobId==second.Id)==2,"Treatment start lost dual occupancy or rolled early.");
                string path=Path.Combine(directory,"care-wound-restarted.ddsave");live.Save(path);
                var replay=ConnectedExpeditionSession.StartWithWoundTreatment();replay.Restore(path);
                foreach(var current in new[]{live,replay})ClericCommit(current,hero,CommandKind.AdvanceClock,x:28800,y:1);
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay)))
                    &&ShortRestCapture(live).WoundTreatments.Single(r=>r.Id==second.Id).Outcome!=WoundTreatmentOutcome.Active,
                    "Treatment due check failed to settle deterministically.");
                live.Save(Path.Combine(directory,"care-wound-settled.ddsave"));
            });
            cases.Add("int05_care_catalog_recovery_point_continuation_and_long_rest",()=>{
                const string actor=ConnectedExpeditionSession.Companion;
                string path=CatalogInput(directory,"2026-11-23-int05-admitted-command-surface/rest-facts/int05-strain-pending-offer.ddsave",
                    "4a00b9639affa48f46f520020fe3106d28ac56c5787a77b52f4aa719a2206518","genuine-strain-pending");
                var live=NewWorkControlExpedition();live.Restore(path);var replay=NewWorkControlExpedition();replay.Restore(path);
                var before=ShortRestCapture(live);var offer=before.ExpeditionStrainRecoveryOffers.Single(o=>o.Pending&&o.ActorId==actor);
                var description=PhysicalDescription(live,actor,"rest.strain-point");
                Require(description.Examples.Select(e=>e.Command.Target).OrderBy(x=>x,StringComparer.Ordinal)
                    .SequenceEqual(offer.PointIds.OrderBy(x=>x,StringComparer.Ordinal))
                    &&description.Examples.All(e=>e.Command.Target!=offer.Id),"Recovery domain substituted offer identity or chose/omitted a point.");
                var example=description.Examples.First();ExecuteCatalogPair(live,replay,ExpeditionSeat.Player,example);
                var after=ShortRestCapture(live);
                Require(after.RuleClock==new RuleTime(172806)&&after.ExpeditionStrainRemovals.Count(r=>r.PointId==example.Command.Target)==1
                    &&!after.ExpeditionStrainRecoveryOffers.Single(o=>o.Id==offer.Id).Pending,
                    "Generated recovery did not remove exactly the chosen point and resume the actual suspended clock.");
                CareExecute(live,NewWorkControlExpedition,directory,actor,"rest.long");
                var rest=ShortRestCapture(live).ClericLongRests.Single(r=>r.Outcome==ClericLongRestOutcome.Active);
                CareExecute(live,NewWorkControlExpedition,directory,actor,"rest.long-interrupt",rest.Id);
                Require(ShortRestCapture(live).ClericLongRests.Single(r=>r.Id==rest.Id).Outcome==ClericLongRestOutcome.Interrupted,
                    "Generated Long Rest interruption lost its actual interval.");
                live.Save(Path.Combine(directory,"care-strain-continued-long-rest-interrupted.ddsave"));
            });
            cases.Add("int05_care_catalog_preservation_generated_start_settlement_restore",()=>{
                const string actor=ConnectedExpeditionSession.Companion;
                var live=ConnectedExpeditionSession.Start();
                foreach(var c in QualityWalkthrough().TakeWhile(c=>c.Id!="i-91")) {
                    var r=c.Kind==CommandKind.AdvanceClock||c.Kind==CommandKind.EndFixedEncounter?live.SubmitSessionCommand(c)
                        :live.Submit(c.Actor==ConnectedExpeditionSession.FirstOpponent?ExpeditionSeat.FirstOpponent:ExpeditionSeat.Player,c);
                    Require(r.Response==ExpeditionResponse.Committed,"Genuine preservation prefix failed: "+c.Id);
                }
                var before=ShortRestCapture(live);var d=PhysicalDescription(live,actor,"blood.preserve");
                var amount=d.Parameters.Single(p=>p.ParameterPath=="Command.Inventory.Amount");
                Require(amount.UnitId=="drop-black_blood_sample"&&amount.Dimension==null
                    &&amount.Alternatives.Single().Quantity==new RuleQuantity(1)
                    &&d.KnownCosts.Single(c=>c.Key=="preservation.supply").Amount.Quantity==new RuleQuantity(1,2)
                    &&d.KnownCosts.Single(c=>c.Key=="preservation.supply").Amount.UnitId=="mass-pound",
                    "Selected specimen unit was replaced by mass, item count or a command scalar.");
                CareExecute(live,ConnectedExpeditionSession.Start,directory,actor,"blood.preserve");
                var started=ShortRestCapture(live);var treatment=started.HarvestPreservationTreatmentAttempts.Single();
                Require(started.RandomState==before.RandomState&&treatment.Work.Remaining==new RuleTime(1800),
                    "Treatment start invented a check or immediate elapsed labor.");
                string path=Path.Combine(directory,"care-preservation-working.ddsave");live.Save(path);
                var replay=ConnectedExpeditionSession.Start();replay.Restore(path);
                foreach(var current in new[]{live,replay})ClericCommit(current,ConnectedExpeditionSession.Hero,CommandKind.AdvanceClock,x:1800,y:1);
                var after=ShortRestCapture(live);var ended=after.HarvestPreservationTreatmentAttempts.Single();
                Require(Bytes(CastingSimulation(live)).SequenceEqual(Bytes(CastingSimulation(replay)))
                    &&ended.Status==HarvestPreservationTreatmentStatus.Success
                    &&after.Work.Reservations.Single(r=>r.Id==ended.SupplyReservationId).ConsumedAmount==new RuleQuantity(1,2)
                    &&after.Work.Reservations.Single(r=>r.Id==ended.TargetReservationId).ReleasedAmount==new RuleQuantity(1),
                    "Actual preservation check lost exact consumption, specimen release or deterministic settlement.");
                live.Save(Path.Combine(directory,"care-preservation-sealed.ddsave"));
            });
            cases.Add("int05_care_catalog_profile_domains_costs_and_authority",()=>{
                const string hero=ConnectedExpeditionSession.Hero,companion=ConnectedExpeditionSession.Companion;
                var cleric=NewClericLongRestExpedition();var sim=CastingSimulation(cleric);var before=Bytes(sim);
                var candidate=PhysicalDescription(cleric,hero,"rest.short-cleric-candidate");
                Require(candidate.Support==ExpeditionOperationSupportV1.NativeUnavailable&&candidate.KnownCosts.Count==0
                    &&candidate.Examples.Count==1&&!candidate.Examples[0].Assessment.Admissible,"Cleric short rest became a benefit grant.");
                Require(PhysicalDescription(cleric,hero,"rest.short").Support==ExpeditionOperationSupportV1.NotSelected,
                    "Cleric composition inherited a Short Rest grant.");
                var longRest=PhysicalDescription(cleric,companion,"rest.long");
                Require(longRest.Examples.Count==1&&!longRest.Examples[0].Assessment.Admissible
                    &&longRest.KnownCosts.Single(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration).Amount.Time==new RuleTime(28800),
                    "Unearned Long Rest candidate disappeared or lost source duration.");
                Require(PhysicalDescription(cleric,hero,"care.stabilize-guidance").Examples.Count==0
                    &&PhysicalDescription(cleric,hero,"dose.selected-held").Support==ExpeditionOperationSupportV1.NotSelected,
                    "Cleric composition invented Guidance or carried dose selection.");
                var stale=cleric.DescribeCommandsV1(ExpeditionSeat.Player,hero,sim.Capture().Revision+1);
                cleric.SetSeatEnabled(ExpeditionSeat.Player,false);
                var revoked=cleric.DescribeCommandsV1(ExpeditionSeat.Player,hero,sim.Capture().Revision);
                cleric.SetSeatEnabled(ExpeditionSeat.Player,true);
                Require(stale.Operations.Count==0&&revoked.Operations.Count==0&&Bytes(sim).SequenceEqual(before),
                    "Care catalog authority/freshness read changed state or leaked descriptions.");
                var wound=ConnectedExpeditionSession.StartWithWoundTreatment();
                var costs=PhysicalDescription(wound,hero,"care.wound-start").KnownCosts;
                Require(costs.Count(c=>c.Kind==ExpeditionCostKindV1.ReservedWorkDuration&&c.Amount.Time==new RuleTime(28800))==2
                    &&costs.Single(c=>c.Key=="wound.food").Amount.Quantity==new RuleQuantity(2)
                    &&costs.Single(c=>c.Key=="wound.water-a").Amount.Quantity==new RuleQuantity(4)
                    &&costs.Single(c=>c.Key=="wound.water-b").Amount.Quantity==new RuleQuantity(4)
                    &&costs.Single(c=>c.Key=="wound.sundries").Amount.Quantity==new RuleQuantity(1,4),
                    "Sealed treatment basket or dual occupancy cost changed.");
            });
        }
    }
}
#endif
