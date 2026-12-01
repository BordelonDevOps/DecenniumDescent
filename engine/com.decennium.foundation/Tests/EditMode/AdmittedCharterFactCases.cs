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
        private static bool CharterRequestV1(Command c)=>c.Kind==CommandKind.StartNextCharterPlan||c.Kind==CommandKind.AcceptNextCharter
            ||c.Kind==CommandKind.StartCharterAttempt||c.Kind==CommandKind.ObserveCharterApproach;
        private static ExpeditionAssessmentV1 ReadCharterFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            int keys=c.Kind==CommandKind.StartNextCharterPlan?28:c.Kind==CommandKind.AcceptNextCharter?9:c.Kind==CommandKind.StartCharterAttempt?10:16;
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==keys
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate)
                &&read.ConditionalObligations.Count==0,"Charter fact shape/projection failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(sim)),"Charter assessment mutated authoritative state.");return read;
        }
        private static IReadOnlyList<ExpeditionFactV1> ProjectCharterProbeV1(ConnectedExpeditionSession session,Command c,Snapshot s,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
            var receipt=s.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectCharterAssessmentFactsV1",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(session,new object[]{s,c,observation,owner,receipt,false});
        }
        private static void AssertPlanSupplyDeniedV1(ConnectedExpeditionSession session,Command c)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Hero,ConnectedExpeditionSession.Companion});
            var facts=ProjectCharterProbeV1(session,c,CastingSimulation(session).Capture(),narrow);
            var supply=facts.Where(x=>x.Key.StartsWith("plan.report.supply.",StringComparison.Ordinal)).ToArray();
            Require(supply.Length==2&&supply.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Instance==null&&x.Value==null&&x.Causes.Count==0),
                "Inventory denial leaked planning report applicability or hidden supply cardinality.");
        }
        private static void AssertCharterHistoryV1(ConnectedExpeditionSession session,Command c)
        {
            var s=CastingSimulation(session).Capture();var read=ReadCharterFactsV1(session,c);
            Require(read.Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted,"Historical charter assessment re-ran fresh eligibility.");
            foreach(var f in read.KnownFacts) {
                if(f.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval)Require(f.Availability==ExpeditionFactAvailabilityV1.NotRetained&&f.Value==null&&f.Causes.Count==0,"Charter interval reconstructed from today's state.");
                if(f.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation)Require(f.Causes.Count==0,"Current charter value borrowed a receipt cause.");
            }
            if(c.Kind==CommandKind.StartNextCharterPlan) {
                var plan=s.NextCharterPlans.Single(x=>x.StartRevision==c.ExpectedRevision+1);var report=plan.Report;
                Require(OperatorFact(read,"plan.id").Value.Identity==plan.Id
                    &&OperatorFact(read,"plan.status.current").Value.Code==plan.Status.ToString()
                    &&OperatorFact(read,"plan.remaining.current").Value.Time==plan.Work.Remaining,"Plan current work/original identity changed.");
                if(report==null)Require(read.KnownFacts.Where(x=>x.Key.StartsWith("plan.report.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),"Pending planning job invented a report.");
                else {
                    var cause=s.Receipts.Single(x=>x.Revision==report.Revision);var start=s.Receipts.Single(x=>x.Id==c.Id);
                    Require(cause.Principal!=start.Principal&&OperatorFact(read,"plan.report.revision").Value.Integer==report.Revision
                        &&OperatorFact(read,"plan.report.departure_permitted").Value.Boolean==false&&OperatorFact(read,"plan.report.hazard_safety_established").Value.Boolean==false,
                        "Conditional plan became hazard clearance or departure permission.");
                    foreach(var f in read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained&&x.TemporalMeaning==ExpeditionTemporalMeaningV1.ResolvingCommit))
                        Require(f.Causes.Count==1&&f.Causes[0].OperationId==cause.Id&&f.Causes[0].Revision==report.Revision,"Plan report cause was replaced by original/latest command.");
                    foreach(var tuple in new[]{("plan.report.actual_pounds",report.ActualPounds,ExpeditionQuantityDimensionV1.MassPounds),("plan.report.actual_load",report.ActualLoad,ExpeditionQuantityDimensionV1.PrintedLoad)}) {
                        var f=OperatorFact(read,tuple.Item1);var knowledge=OperatorFact(read,tuple.Item1+".knowledge");
                        Require(tuple.Item2.HasValue?f.Value.Quantity==tuple.Item2.Value&&f.Value.Dimension==tuple.Item3&&knowledge.Value.Code=="Known"
                            :f.Availability==ExpeditionFactAvailabilityV1.NotRetained&&f.Value==null&&knowledge.Value.Code=="Unrepresented","Retained carrying quantity changed its technical dimension or nullable meaning.");
                    }
                    var roots=read.KnownFacts.Where(x=>x.Key=="plan.report.supply.root_id").ToArray();
                    var amounts=read.KnownFacts.Where(x=>x.Key=="plan.report.supply.ready_available").ToArray();
                    Require(roots.Length==3&&amounts.Length==3,"Authorized fixed plan lost a supply role.");
                    for(int i=0;i<3;i++)Require(roots[i].Value.Identity==report.Supplies[i].RootId
                        &&roots[i].Instance.Kind==ExpeditionFactInstanceKindV1.PlanSupply&&roots[i].Instance.PublicOrdinal==i
                        &&amounts[i].Instance.PublicOrdinal==i&&amounts[i].Value.Quantity==report.Supplies[i].ReadyAvailable
                        &&amounts[i].Value.UnitId==(i==0?"TEST_ONLY.ration-pound":"prototype.potable-water.pint"),"Plan supply changed recorded availability, role order or native unit.");
                }
                AssertPlanSupplyDeniedV1(session,c);
            } else if(c.Kind==CommandKind.AcceptNextCharter) {
                var a=s.NextCharterAgreement;
                Require(OperatorFact(read,"agreement.charter_id").Value.Identity==a.Terms.CharterId
                    &&OperatorFact(read,"agreement.plan_report_revision").Value.Integer==67
                    &&OperatorFact(read,"agreement.prior_close_revision").Value.Integer==53
                    &&OperatorFact(read,"agreement.observed_scout_ready").Value.Boolean==a.Observation.ScoutAtStage
                    &&OperatorFact(read,"agreement.status.current").Value.Code==a.StatusAt(s.RuleClock).ToString(),"Acceptance lost predecessor or native observation/status.");
                Require(read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained).All(x=>x.Causes.Single().OperationId==c.Id
                    &&x.Causes.Single().Revision==a.AcceptedRevision),"Precommit agreement observation was exposed as a separate receipt.");
            } else {
                var a=s.CharterAttempt;bool start=c.Kind==CommandKind.StartCharterAttempt;
                var events=a.Events.Where(x=>x.CommandId==c.Id&&x.Revision==c.ExpectedRevision+1).ToArray();
                foreach(var key in new[]{"charter.event.kind","charter.event.command_id","charter.event.revision","charter.event.at"}) {
                    var fields=read.KnownFacts.Where(x=>x.Key==key).ToArray();Require(fields.Length==events.Length,"Repeated charter events were collapsed or borrowed from another request.");
                    for(int i=0;i<fields.Length;i++)Require(fields[i].Instance.Kind==ExpeditionFactInstanceKindV1.CharterEvent&&fields[i].Instance.PublicOrdinal==i
                        &&fields[i].TemporalMeaning==(start?ExpeditionTemporalMeaningV1.OriginalCommit:ExpeditionTemporalMeaningV1.ResolvingCommit)
                        &&fields[i].Causes.Single().OperationId==c.Id&&fields[i].Causes.Single().Revision==events[i].Revision,"Event ordinal, operation temporal binding or cause changed.");
                }
                var kinds=read.KnownFacts.Where(x=>x.Key=="charter.event.kind").Select(x=>x.Value.Code).ToArray();
                Require(kinds.SequenceEqual(events.Select(x=>x.Kind.ToString()))
                    &&OperatorFact(read,"charter.id").Causes.Single().OperationId==a.Admitted.CommandId
                    &&OperatorFact(read,"charter.outcome.current").Value.Code==a.Outcome.ToString(),"Charter origin/current outcome confused with observation resolution.");
                if(start)Require(OperatorFact(read,"charter.admission.strain").Value.Integer==0&&OperatorFact(read,"charter.admission.rest_debt").Value.Boolean==false,"Actual admission fatigue/debt changed.");
                else Require(OperatorFact(read,"charter.observation.method").Value.Code=="direct-visible-local-surface"
                    &&OperatorFact(read,"charter.observation.x").Value.Integer==3&&OperatorFact(read,"charter.observation.y").Value.Integer==3
                    &&OperatorFact(read,"charter.observation.hidden_established").Value.Boolean==false
                    &&OperatorFact(read,"charter.observation.future_passage_established").Value.Boolean==false,"Direct observed surface was promoted to hidden safety/future access.");
            }
        }

        private static void AddAdmittedCharterFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_charter_reports_events_pending_restore_and_replay",()=> {
                var session=ConnectedExpeditionSession.Start();var replay=ConnectedExpeditionSession.Start();var history=new List<Command>();
                foreach(var c in QualityWalkthrough().Where(x=>x.ExpectedRevision<90)) {
                    if(CharterRequestV1(c)) {ReadCharterFactsV1(session,c);if(c.Kind==CommandKind.StartNextCharterPlan)AssertPlanSupplyDeniedV1(session,c);history.Add(c);}
                    CommitVialRoute(session,c);CommitVialRoute(replay,c);
                    foreach(var past in history)AssertCharterHistoryV1(session,past);
                    Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Charter assessment/save continuation diverged from deterministic public replay.");
                    long revision=c.ExpectedRevision+1;
                    if(new long[]{66,67,78,83,85,86,88}.Contains(revision)) {
                        string path=Path.Combine(directory,"charter-"+revision+".ddsave");session.Save(path);
                        var restore=ConnectedExpeditionSession.Start();restore.Restore(path);session=restore;
                        Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Pending/report/observed/returned save restore diverged.");
                    }
                }
                foreach(var c in history) {
                    var before=Bytes(CastingSimulation(session));Require(session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.Duplicate
                        &&before.SequenceEqual(Bytes(CastingSimulation(session))),"Charter retry re-executed historical work or events.");
                    var stale=session.AssessCommandV1(ExpeditionSeat.Player,c,0);
                    Require(stale.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Stale observation disclosed history.");
                    foreach(var f in stale.KnownFacts.Where(x=>x.Key.StartsWith("charter.event.")))Require(f.TemporalMeaning==(c.Kind==CommandKind.StartCharterAttempt
                        ?ExpeditionTemporalMeaningV1.OriginalCommit:ExpeditionTemporalMeaningV1.ResolvingCommit),"Unavailable shape collapsed per-operation event metadata.");
                }
            });
            cases.Add("int05_charter_continued_observation_privacy_and_integrity",()=> {
                var session=ConnectedExpeditionSession.Start();var commands=QualityWalkthrough().Where(x=>x.ExpectedRevision<85).ToArray();
                foreach(var c in commands)CommitVialRoute(session,c);
                var plan=commands.Single(x=>x.Kind==CommandKind.StartNextCharterPlan);var accept=commands.Single(x=>x.Kind==CommandKind.AcceptNextCharter);
                var start=commands.Single(x=>x.Kind==CommandKind.StartCharterAttempt);
                void Paid(CommandKind kind,string target="",int x=0,int y=0,InventoryRequest inventory=null) {
                    long revision=CastingSimulation(session).Capture().Revision;
                    CommitVialRoute(session,new Command("charter.public."+revision,ConnectedExpeditionSession.Hero,revision,kind,target,x,y,inventory:inventory));
                }
                Paid(CommandKind.HandlePortableEquipment,PortableKitFixture.Rations,inventory:new InventoryRequest(new RuleQuantity(1),"",HandlingKind.Drop));
                Paid(CommandKind.AdvanceClock,x:6,y:1);
                Require(CastingSimulation(session).Capture().CharterAttempt.Interrupted,"Actual dropped preparation did not suspend the charter objective.");
                Paid(CommandKind.HandlePortableEquipment,PortableKitFixture.Rations,inventory:new InventoryRequest(new RuleQuantity(1),"",HandlingKind.Pickup));
                Paid(CommandKind.AdvanceClock,x:6,y:1);
                var state=CastingSimulation(session).Capture();var observe=new Command("charter.public.observe",ConnectedExpeditionSession.Hero,state.Revision,
                    CommandKind.ObserveCharterApproach,state.CharterAttempt.Id);CommitVialRoute(session,observe);
                AssertCharterHistoryV1(session,observe);
                Require(ReadCharterFactsV1(session,observe).KnownFacts.Where(x=>x.Key=="charter.event.kind").Select(x=>x.Value.Code)
                    .SequenceEqual(new[]{"Continued","Observed"}),"Actual resumed observation did not retain both ordered events.");
                string path=Path.Combine(directory,"charter-continued-observation.ddsave");session.Save(path);
                var restore=ConnectedExpeditionSession.Start();restore.Restore(path);session=restore;AssertCharterHistoryV1(session,observe);
                Paid(CommandKind.BeginWorldStep,"walk",x:-1);Paid(CommandKind.AdvanceClock,x:6,y:1);
                Paid(CommandKind.AdvanceClock,x:24000,y:1);
                foreach(var c in new[]{plan,accept,start,observe})AssertCharterHistoryV1(session,c);
                Require(OperatorFact(ReadCharterFactsV1(session,accept),"agreement.status.current").Value.Code=="Expired","Agreement current expiry was hidden or rewrote historical acceptance.");
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;var type=typeof(ConnectedExpeditionSession);
                var policy=type.GetField("policy",flags).GetValue(session);var field=policy.GetType().GetField("nextCharterAgreementProfile",flags);var original=field.GetValue(policy);
                try {
                    field.SetValue(policy,new TestOnlyNextCharterAgreementProfile(recordsAccessible:false));
                    foreach(var c in new[]{accept,start,observe}) {
                        var denied=ReadCharterFactsV1(session,c);
                        Require(denied.KnownFacts.Where(x=>x.Key!="charter.outcome.current").All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld
                            &&x.Instance==null&&x.Value==null&&x.Causes.Count==0),"Revoked report records exposed history or event cardinality.");
                        if(c!=accept)Require(OperatorFact(denied,"charter.outcome.current").Availability==ExpeditionFactAvailabilityV1.ObservedCurrent,"Report permissions erased independent own work status.");
                    }
                } finally {field.SetValue(policy,original);}
                state=CastingSimulation(session).Capture();var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
                // Isolated cloned-state controls: not saved or used as gameplay producers.
                var clone=state.Copy();clone.NextCharterPlans=Array.Empty<NextCharterPlanRecord>();
                var broken=ProjectCharterProbeV1(session,accept,clone,owner);
                Require(broken.All(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable),"Missing mandatory acceptance plan became permission denial/absence.");
                clone=state.Copy();clone.CharterAttempt=null;
                foreach(var c in new[]{start,observe})Require(ProjectCharterProbeV1(session,c,clone,owner).All(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable),"Own recorded charter request lost mandatory-record fault semantics.");
                clone=state.Copy();string hiddenRoot=clone.NextCharterPlans.Single().Report.Supplies[0].RootId;
                clone.Work=new WorkLedger(clone.Work.Lots.Select(x=>x.Id==hiddenRoot?new ResourceLot(x.Id,x.UnitId,x.Amount,x.LocationId,"TEST_ONLY.foreign-custodian"):x),clone.Work.WorkerIntervals,clone.Work.Reservations);
                var filtered=ProjectCharterProbeV1(session,plan,clone,owner).Where(x=>x.Key=="plan.report.supply.root_id").ToArray();
                Require(filtered.Length==2&&filtered.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Retained)
                    &&filtered[0].Instance.PublicOrdinal==0&&filtered[1].Instance.PublicOrdinal==1&&filtered.All(x=>x.Value.Identity!=hiddenRoot),"One denied supply erased other roots, leaked a placeholder or exported native ordinal gaps.");
                var foreign=new Authority("TEST_ONLY.foreign-reader",new[]{ConnectedExpeditionSession.Hero},inventoryOwners:new[]{ConnectedExpeditionSession.Hero});
                Require(ProjectCharterProbeV1(session,observe,state,foreign).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Foreign principal gained charter records through an actor name.");
                var bytes=Bytes(CastingSimulation(session));session.SetSeatEnabled(ExpeditionSeat.Player,false);
                foreach(var c in new[]{plan,accept,start,observe})Require(session.AssessCommandV1(ExpeditionSeat.Player,c,state.Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&session.Submit(ExpeditionSeat.Player,c).Response==ExpeditionResponse.NotAuthorized,"Disabled player reached charter receipt/history.");
                Require(bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Permission/integrity probes changed authoritative state.");
            });
        }
    }
}
#endif
