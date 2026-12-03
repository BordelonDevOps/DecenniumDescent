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
        private static bool KnowledgeFactCommandV1(Command c)=>c.Kind==CommandKind.StartFormulaResearch||c.Kind==CommandKind.ResumeFormulaWork
            ||c.Kind==CommandKind.PauseFormulaWork||c.Kind==CommandKind.CancelFormulaWork||c.Kind==CommandKind.StartManufacturing
            ||c.Kind==CommandKind.PauseManufacturing||c.Kind==CommandKind.ResumeManufacturing||c.Kind==CommandKind.CancelManufacturing
            ||c.Kind==CommandKind.ResolveManufacturingQuality;

        private static ExpeditionAssessmentV1 ReadKnowledgeFactsV1(ConnectedExpeditionSession session,Command c)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);var read=session.AssessCommandV1(ExpeditionSeat.Player,c,sim.Capture().Revision);
            int count=c.Kind.ToString().Contains("Formula")?36:51;
            Require(read.KnownFacts.Select(x=>x.Key).Distinct().Count()==count&&read.ConditionalObligations.Count==0
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Knowledge work fact shape failed: "+c.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(sim)),"Knowledge work read mutated state.");
            foreach(var f in read.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentObservation||x.TemporalMeaning==ExpeditionTemporalMeaningV1.CurrentContinuation))
                Require(f.Causes.Count==0,"Current knowledge-work observation invented history.");
            foreach(var f in read.KnownFacts.Where(x=>x.TemporalMeaning==ExpeditionTemporalMeaningV1.AttemptInterval))
                Require(f.Availability==ExpeditionFactAvailabilityV1.NotRetained||f.Availability==ExpeditionFactAvailabilityV1.NotApplicable||f.Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Assessment reconstructed an execution interval.");
            return read;
        }

        private static IReadOnlyList<ExpeditionFactV1> ProbeKnowledgeFactsV1(ConnectedExpeditionSession session,Command c,Snapshot state,Authority observation)
        {
            var type=typeof(ConnectedExpeditionSession);var owner=(Authority)type.GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var receipt=state.Receipts.SingleOrDefault(x=>x.Id==c.Id&&x.Principal==owner.Principal);
            return (IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectKnowledgeWorkAssessmentFactsV1",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(session,new object[]{state,c,observation,owner,receipt,false});
        }

        private static void AddAdmittedKnowledgeWorkFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_knowledge_work_facts_connected_restore_replay_and_settlement",()=> {
                var session=NewWorkControlExpedition();var replay=NewWorkControlExpedition();var history=new List<Command>();
                Snapshot State()=>CastingSimulation(session).Capture();
                void Same()=>Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Knowledge work replay diverged.");
                void Commit(Command c) {
                    if(KnowledgeFactCommandV1(c))ReadKnowledgeFactsV1(session,c);
                    CommitVialRoute(session,c);CommitVialRoute(replay,c);Same();
                    if(KnowledgeFactCommandV1(c))history.Add(c);
                    foreach(var past in history)Require(ReadKnowledgeFactsV1(session,past).Disposition==ExpeditionAssessmentDispositionV1.AlreadyCommitted,"Exact work retry lost its receipt.");
                }
                void Restore(string label) {
                    string path=Path.Combine(directory,"knowledge-facts-"+label+".ddsave");session.Save(path);var before=Bytes(CastingSimulation(session));
                    session=NewWorkControlExpedition();session.Restore(path);Require(before.SequenceEqual(Bytes(CastingSimulation(session))),"Knowledge work restore changed state.");Same();
                    foreach(var c in history)ReadKnowledgeFactsV1(session,c);
                }
                var route=QualityWalkthrough().ToArray();
                foreach(var c in route) {
                    Commit(c);
                    if(State().Revision==94) {
                        var read=ReadKnowledgeFactsV1(session,c);
                        Require(OperatorFact(read,"work.claim.ids").Values.Count==0
                            &&read.KnownFacts.Where(x=>x.Key.StartsWith("work.claim.")&&x.Key!="work.claim.ids").All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld)
                            &&OperatorFact(read,"research.previous_attempt_id").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&OperatorFact(read,"research.known.current").Value.Boolean==false,"Research invented claims, predecessor or prior knowledge.");Restore("research-working");
                    }
                    if(State().Revision==95) {Require(State().FormulaWork.Single().Status==FormulaWorkStatus.Paused,"Native research work-window boundary changed.");Restore("research-paused");}
                    if(State().Revision==97) {
                        var start=history.First();var read=ReadKnowledgeFactsV1(session,start);
                        Require(State().FormulaWork.Single().Status==FormulaWorkStatus.Success&&OperatorFact(read,"research.known.current").Value.Boolean==true
                            &&OperatorFact(read,"work.labor.current").Value.Time==new RuleTime(28800)
                            &&OperatorFact(read,"work.retained.current").Value.Time==new RuleTime(28800)
                            &&OperatorFact(read,"work.completed_phases").Value.Integer==1
                            &&OperatorFact(read,"research.check.second_die.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                            &&OperatorFact(read,"research.check.first_die.current").Value.Integer==State().FormulaWork.Single().First,
                            "Actual completed eight-hour research was not projected faithfully.");Restore("research-complete");
                    }
                    if(State().Revision==104)Restore("manufacturing-working");
                    if(State().Revision==105) {
                        var read=ReadKnowledgeFactsV1(session,history.Last());
                        Require(OperatorFact(read,"work.retained.current").Value.Time==new RuleTime(900)
                            &&OperatorFact(read,"work.completed_phases").Value.Integer==1
                            &&OperatorFact(read,"manufacture.quality.current").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                            "Stabilization invented a check or lost the first retained phase.");Restore("manufacturing-stabilized");
                    }
                }
                var manufacture=history.Last();var pending=ReadKnowledgeFactsV1(session,manufacture);
                Require(State().ManufacturingOrders.Single().Status==ManufacturingStatus.AwaitingChoice
                    &&OperatorFact(pending,"manufacture.quality.current").Value.Code=="Exceptional"
                    &&OperatorFact(pending,"manufacture.continuation.original_cause_id").Availability==ExpeditionFactAvailabilityV1.Withheld
                    &&OperatorFact(pending,"manufacture.settlement.choice").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                    "Pending choice leaked the clock principal or became an executed settlement.");Restore("quality-pending");
                var choice=new Command("knowledge-facts-quality",ConnectedExpeditionSession.Companion,State().Revision,
                    CommandKind.ResolveManufacturingQuality,State().ConnectedBatch.OrderId,x:(int)CraftQualityChoice.Durability);
                Commit(choice);var settled=ReadKnowledgeFactsV1(session,choice);
                Require(OperatorFact(settled,"manufacture.output.ids").Values.Count==5
                    &&settled.KnownFacts.Where(x=>x.Key=="manufacture.output.maximum_structural_hp").All(x=>x.Value.Integer==2)
                    &&settled.KnownFacts.Where(x=>x.Key=="manufacture.output.hp.current").All(x=>x.Value.Integer==2)
                    &&OperatorFact(settled,"manufacture.settlement.choice").Value.Code=="Durability"
                    &&OperatorFact(settled,"manufacture.settlement.retained_catalyst_index").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                    &&OperatorFact(settled,"manufacture.settlement.mishap_code").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                    "Exceptional Durability must produce five two-HP vials, without fabricated catalyst/mishap outcomes.");
                var packaging=settled.KnownFacts.Single(x=>x.Key=="manufacture.settlement.claim.released"&&x.Instance.SubjectId.EndsWith(".packaging"));
                Require(packaging.Value.Quantity==new RuleQuantity(2)&&packaging.Causes.Single().OperationId==choice.Id
                    &&OperatorFact(settled,"manufacture.settlement.revision").Value.Integer==State().Revision
                    &&OperatorFact(settled,"manufacture.specimen.disposition").Value.Code=="Consumed"
                    &&OperatorFact(settled,"manufacture.continuation.original_cause_id").Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Settlement lost its actual cause, packaging release, specimen disposition or pending privacy.");
                var rows=settled.KnownFacts.Where(x=>x.Key=="manufacture.output.created_at").ToArray();
                Require(rows.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(Enumerable.Range(0,5))
                    &&rows.Select(x=>x.Instance.SubjectId).SequenceEqual(OperatorFact(settled,"manufacture.output.ids").Values.Select(x=>x.Identity)),"Output instance order diverged from authorized IDs.");
                Restore("settled");
                Commit(new Command("knowledge-facts-continue",ConnectedExpeditionSession.Companion,State().Revision,CommandKind.BeginWorldStep,"walk",x:1));
                Commit(new Command("knowledge-facts-continue-clock",ConnectedExpeditionSession.Hero,State().Revision,CommandKind.AdvanceClock,x:6,y:1));
                ReadKnowledgeFactsV1(session,manufacture);Same();
            });

            cases.Add("int05_knowledge_work_facts_fractional_controls_and_cancellation",()=> {
                foreach(bool research in new[]{true,false}) {
                    var session=NewWorkControlExpedition();var replay=NewWorkControlExpedition();
                    foreach(var c in QualityWalkthrough().Take(research?94:104)) {CommitVialRoute(session,c);CommitVialRoute(replay,c);}
                    Snapshot State()=>CastingSimulation(session).Capture();
                    string id=research?State().FormulaWork.Single().Id:State().ManufacturingOrders.Single().Id;
                    void Commit(CommandKind kind,int n=0,int d=0) {
                        var c=new Command("knowledge-control."+State().Revision,kind==CommandKind.AdvanceClock?ConnectedExpeditionSession.Hero:ConnectedExpeditionSession.Companion,
                            State().Revision,kind,kind==CommandKind.AdvanceClock?"":id,x:n,y:d);
                        if(KnowledgeFactCommandV1(c))ReadKnowledgeFactsV1(session,c);
                        CommitVialRoute(session,c);CommitVialRoute(replay,c);
                        Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(replay))),"Control replay diverged.");
                        if(KnowledgeFactCommandV1(c))ReadKnowledgeFactsV1(session,c);
                    }
                    Commit(CommandKind.AdvanceClock,1,2);
                    Commit(research?CommandKind.PauseFormulaWork:CommandKind.PauseManufacturing);
                    var paused=research?State().FormulaWork.Single().Work:State().ManufacturingOrders.Single().Work;
                    Require(paused.Labor==new RuleTime(1,2)&&paused.Retained==(research?new RuleTime(1,2):default),"Research retention and manufacturing partial-phase loss were flattened.");
                    string path=Path.Combine(directory,research?"knowledge-facts-research-control.ddsave":"knowledge-facts-manufacturing-control.ddsave");session.Save(path);
                    session=NewWorkControlExpedition();session.Restore(path);
                    Commit(research?CommandKind.ResumeFormulaWork:CommandKind.ResumeManufacturing);
                    Commit(research?CommandKind.CancelFormulaWork:CommandKind.CancelManufacturing);
                    var cancel=new Command("knowledge-control."+(State().Revision-1),ConnectedExpeditionSession.Companion,State().Revision-1,
                        research?CommandKind.CancelFormulaWork:CommandKind.CancelManufacturing,id);
                    var read=ReadKnowledgeFactsV1(session,cancel);
                    Require(OperatorFact(read,"work.status.current").Value.Code=="Cancelled"&&OperatorFact(read,"work.labor.current").Value.Time==new RuleTime(1,2),"Cancellation invented labor or lost its terminal status.");
                    if(!research)Require(OperatorFact(read,"manufacture.settlement.choice").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(read,"manufacture.settlement.xp_awarded").Availability==ExpeditionFactAvailabilityV1.NotApplicable
                        &&OperatorFact(read,"manufacture.output.ids").Values.Count==0
                        &&OperatorFact(read,"manufacture.specimen.disposition").Value.Code=="Consumed","Cancelled batch fabricated Complete outcomes.");
                    session.Save(Path.Combine(directory,research?"knowledge-facts-research-cancelled.ddsave":"knowledge-facts-manufacturing-cancelled.ddsave"));
                }
            });

            cases.Add("int05_knowledge_work_facts_predecessor_privacy_and_integrity",()=> {
                var session=ReachQualityChoice(2);var state=CastingSimulation(session).Capture();
                var owner=(Authority)typeof(ConnectedExpeditionSession).GetField("PlayerGrant",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                var narrow=new Authority(owner.Principal,new[]{ConnectedExpeditionSession.Companion});
                var research=QualityWalkthrough().Single(x=>x.Kind==CommandKind.StartFormulaResearch);
                var resume=QualityWalkthrough().Single(x=>x.Kind==CommandKind.ResumeFormulaWork);
                var manufacture=QualityWalkthrough().Single(x=>x.Kind==CommandKind.StartManufacturing);
                Require(OperatorFact(ReadKnowledgeFactsV1(session,resume),"research.known.current").Value.Boolean==true,"Predecessor ResumeFormulaWork lost its approved history scope.");
                var hidden=ProbeKnowledgeFactsV1(session,manufacture,state,narrow);
                Require(hidden.Single(x=>x.Key=="work.status.current").Value.Code=="AwaitingChoice"
                    &&hidden.Single(x=>x.Key=="work.claim.ids").Values.Count==0
                    &&hidden.Where(x=>x.Key.StartsWith("manufacture.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld
                        ||x.Key.StartsWith("manufacture.continuation.clock.")&&x.Availability==ExpeditionFactAvailabilityV1.NotRetained),"Current inventory rights were borrowed from historical work control.");
                var clone=state.Copy();clone.Work=new WorkLedger(clone.Work.Lots,clone.Work.WorkerIntervals,clone.Work.Reservations.Where(x=>x.JobId!=clone.ConnectedBatch.OrderId));
                Require(ProbeKnowledgeFactsV1(session,manufacture,clone,owner).Single(x=>x.Key=="work.claim.ids").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                    &&ProbeKnowledgeFactsV1(session,manufacture,clone,narrow).Single(x=>x.Key=="work.claim.ids").Values.Count==0,"Authorized missing claim was hidden, or hidden claim absence was disclosed.");
                var missingClaims=ProbeKnowledgeFactsV1(session,manufacture,clone,owner);
                Require(missingClaims.Single(x=>x.Key=="work.claim.amount").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                    &&missingClaims.Single(x=>x.Key=="manufacture.specimen.disposition.current").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Missing authorized claim scalar/specimen join bypassed integrity handling.");
                clone=state.Copy();clone.FormulaWork=Array.Empty<FormulaWorkRecord>();
                Require(ProbeKnowledgeFactsV1(session,research,clone,owner).Single(x=>x.Key=="research.recipe_id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable,
                    "Missing committed research record masqueraded as revoked evidence permission.");
                clone=state.Copy();clone.ManufacturingOrders=Array.Empty<ManufacturingOrderRecord>();
                Require(ProbeKnowledgeFactsV1(session,manufacture,clone,owner).Single(x=>x.Key=="manufacture.recipe_id").Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable
                    &&ProbeKnowledgeFactsV1(session,manufacture,clone,narrow).Single(x=>x.Key=="manufacture.recipe_id").Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Missing committed manufacturing record erased a valid disclosure grant or exposed unavailable permission.");
                // Detached branch control: this is not a new genuine host Masterwork producer.
                clone=state.Copy();var exceptional=clone.ManufacturingOrders.Single();
                clone.ManufacturingOrders=new[]{new ManufacturingOrderRecord(exceptional.Id,exceptional.WorkerId,exceptional.RecipeId,exceptional.MaterialSet,
                    exceptional.ExtraVials,exceptional.TakeTen,exceptional.Status,exceptional.Work,exceptional.StartedAt,exceptional.UpdatedAt,exceptional.StabilizedAt,
                    exceptional.First,exceptional.Second,exceptional.Natural,CraftQuality.Masterwork,exceptional.Choice,exceptional.RetainedCatalyst,
                    exceptional.Mishap,exceptional.XpAward,exceptional.FindingId,exceptional.MishapIncidentId)};
                var masterwork=ProbeKnowledgeFactsV1(session,manufacture,clone,owner);
                Require(masterwork.Single(x=>x.Key=="manufacture.quality.current").Value.Code=="Masterwork"
                    &&masterwork.Single(x=>x.Key=="manufacture.continuation.original_cause_id").Availability==ExpeditionFactAvailabilityV1.Withheld,
                    "Exceptional pending permission incorrectly suppressed other actual permitted quality or exposed continuation cause.");
                var policy=(TestOnlySharedWorldPolicy)typeof(ConnectedExpeditionSession).GetField("policy",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session);
                var evidence=typeof(TestOnlySharedWorldPolicy).GetField("research",BindingFlags.Instance|BindingFlags.NonPublic);var original=evidence.GetValue(policy);
                evidence.SetValue(policy,new SharedResearchFixture(accessible:false));
                try {
                    var revoked=ProbeKnowledgeFactsV1(session,research,state,owner);
                    Require(revoked.Single(x=>x.Key=="work.status.current").Value.Code=="Success"
                        &&revoked.Where(x=>x.Key.StartsWith("research.")).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Revoked evidence still exposed source/check details or erased ordinary work status.");
                } finally {evidence.SetValue(policy,original);}
                var control=new Command("knowledge-predecessor-control",ConnectedExpeditionSession.Companion,state.Revision,CommandKind.PauseManufacturing,state.ConnectedBatch.OrderId);
                Require(ProbeKnowledgeFactsV1(session,control,state,owner).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"History extension enabled predecessor controls.");
                var foreign=new Authority("TEST_ONLY.foreign",new[]{ConnectedExpeditionSession.Companion},inventoryOwners:new[]{ConnectedExpeditionSession.Companion});
                Require(ProbeKnowledgeFactsV1(session,research,state,foreign).All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Foreign principal obtained research history.");
                var quality=new Command("knowledge-privacy-quality",ConnectedExpeditionSession.Companion,state.Revision,
                    CommandKind.ResolveManufacturingQuality,state.ConnectedBatch.OrderId,x:(int)CraftQualityChoice.Durability);
                CommitVialRoute(session,quality);state=CastingSimulation(session).Capture();clone=state.Copy();
                // Detached ownership control over an actual produced dose. Filtering must precede public ordinals.
                var hiddenDose=clone.AlchemyDoses.First(x=>!clone.PortableEquipment.Any(p=>p.LinkKind==PortableLinkKind.AlchemyDose&&p.LinkedId==x.Id));
                clone.AlchemyDoses=clone.AlchemyDoses.Select(d=>d.Id!=hiddenDose.Id?d:new AlchemyDoseRecord(d.Id,d.OrderId,d.RecipeId,d.MakerId,
                    ConnectedExpeditionSession.FirstOpponent,ConnectedExpeditionSession.FirstOpponent,d.LocationId,d.CreatedAt,d.MaximumHp,d.Hp,
                    d.UsedAt,d.UserId,d.RecipientId,d.FirstD4,d.SecondD4,d.PotentialHealing,d.ActualHealing)).ToArray();
                var filtered=ProbeKnowledgeFactsV1(session,manufacture,clone,owner);var publicIds=filtered.Single(x=>x.Key=="manufacture.output.ids").Values.Select(x=>x.Identity).ToArray();
                var publicRows=filtered.Where(x=>x.Key=="manufacture.output.created_at").ToArray();
                Require(publicIds.Length==4&&!publicIds.Contains(hiddenDose.Id)&&publicRows.Select(x=>x.Instance.SubjectId).SequenceEqual(publicIds)
                    &&publicRows.Select(x=>x.Instance.PublicOrdinal).SequenceEqual(Enumerable.Range(0,4)),"Hidden output leaked an identity/count placeholder or public ordinal gap.");
                var bytes=Bytes(CastingSimulation(session));session.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(session.AssessCommandV1(ExpeditionSeat.Player,research,state.Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&session.Submit(ExpeditionSeat.Player,research).Response==ExpeditionResponse.NotAuthorized&&bytes.SequenceEqual(Bytes(CastingSimulation(session))),"Disabled seat accessed a matching work receipt.");
            });
        }
    }
}
#endif
