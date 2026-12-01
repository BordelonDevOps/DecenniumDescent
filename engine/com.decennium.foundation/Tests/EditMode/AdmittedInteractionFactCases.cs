#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static ExpeditionAssessmentV1 ReadInteractionFactsV1(ConnectedExpeditionSession session,Command command)
        {
            var sim=CastingSimulation(session);var before=Bytes(sim);
            var read=session.AssessCommandV1(ExpeditionSeat.Player,command,sim.Capture().Revision);
            int count=command.Target==SupplyCacheFixture.CacheId?11:17;
            Require(read.KnownFacts.Count==count&&read.KnownFacts.Select(x=>x.Key).Distinct().Count()==count
                &&read.KnownFacts.All(x=>x.Availability!=ExpeditionFactAvailabilityV1.ProjectionUnavailable&&x.Availability!=ExpeditionFactAvailabilityV1.Immediate),
                "Interaction shape/projection failed: "+command.Id+"/"+string.Join(",",read.KnownFacts.Where(x=>x.Availability==ExpeditionFactAvailabilityV1.ProjectionUnavailable).Select(x=>x.Key)));
            Require(before.SequenceEqual(Bytes(sim)),"Interaction facts changed native state.");return read;
        }
        private static void AssertInteractionCurrentV1(ConnectedExpeditionSession session,Command command)
        {
            var read=ReadInteractionFactsV1(session,command);var view=session.View(ExpeditionSeat.Player);
            void Current(string key,object expected) {
                var f=OperatorFact(read,key);
                if(expected==null||expected is string text&&text=="") {
                    Require(f.Availability==ExpeditionFactAvailabilityV1.NotApplicable&&f.Value==null&&f.Causes.Count==0,"Missing current optional value differs: "+key);return;
                }
                Require(f.Availability==ExpeditionFactAvailabilityV1.ObservedCurrent&&f.Causes.Count==0&&f.Value!=null,"Current fact gained historical cause: "+key);
                object actual=f.Value.Kind==ExpeditionValueKindV1.Identity?(object)f.Value.Identity
                    :f.Value.Kind==ExpeditionValueKindV1.Boolean?f.Value.Boolean
                    :f.Value.Kind==ExpeditionValueKindV1.Time?f.Value.Time
                    :f.Value.Kind==ExpeditionValueKindV1.Quantity?f.Value.Quantity:f.Value.Code;
                Require(Equals(actual,expected),"Current fact differs from established owning view: "+key);
            }
            if(command.Target==SupplyCacheFixture.CacheId) {
                var cache=view.Cache;
                if(cache==null) {Require(read.KnownFacts.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld),"Remote cache leaked facts.");return;}
                Current("physical.cache.id",cache.Id);Current("physical.cache.locked",cache.Locked);Current("physical.cache.open",cache.Open);
                Current("physical.cache.pickAttemptId",cache.PickAttemptId);Current("physical.cache.pickDueAt",cache.PickDueAt);
                if(!cache.Open)Require(OperatorFact(read,"physical.cache.availableRations").Availability==ExpeditionFactAvailabilityV1.Withheld,"Closed stock revealed zero or absence.");
                else {Current("physical.cache.availableRations",cache.AvailablePounds);if(cache.AvailablePounds.HasValue)
                    Require(OperatorFact(read,"physical.cache.availableRations").Value.UnitId=="TEST_ONLY.ration-pound","Cache stock changed units.");}
            } else {
                var trap=view.FishingTrap;
                Current("physical.trap.id",trap.Id);Current("physical.trap.attemptId",trap.AttemptId);
                Current("physical.trap.setupLabor",trap.SetupLabor);Current("physical.trap.deployedAt",trap.DeployedAt);
                Current("physical.trap.checkDueAt",trap.ScheduledCheckAt);Current("physical.trap.setupStatus",trap.SetupStatus?.ToString());
                Current("physical.trap.retrievalLabor",trap.RetrievalLabor);Current("physical.trap.retrievalStatus",trap.RetrievalStatus?.ToString());
                Current("physical.trap.observedLocally",trap.ObservedLocally);
                if(trap.ObservedLocally) {
                    Current("physical.trap.physicalStatus",trap.PhysicalStatus?.ToString());Current("physical.trap.checkOutcome",trap.CheckOutcome?.ToString());
                    Current("physical.trap.capturedBodyId",trap.CapturedCreatureId);
                } else foreach(string key in new[]{"physical.trap.physicalStatus","physical.trap.checkOutcome","physical.trap.capturedBodyId","physical.trap.checkResolvedAt"}) {
                    var f=OperatorFact(read,key);Require(f.Availability==ExpeditionFactAvailabilityV1.Withheld&&f.Value==null&&f.Causes.Count==0,"Remote trap exposed local history: "+key);
                }
            }
        }
        private static void AssertCachePickHistoryV1(ConnectedExpeditionSession session,Command command)
        {
            AssertInteractionCurrentV1(session,command);var read=ReadInteractionFactsV1(session,command);
            var s=CastingSimulation(session).Capture();var receipt=s.Receipts.Single(x=>x.Id==command.Id);
            var attempt=s.SupplyCacheAttempts.Single(x=>x.Id=="inventory."+receipt.Revision.ToString(CultureInfo.InvariantCulture)+".cache-attempt");
            Require(OperatorFact(read,"physical.cache.attemptMethod").Value.Code=="ThievesTools"
                &&OperatorFact(read,"physical.cache.attemptStartedAt").Value.Time==attempt.StartedAt
                &&OperatorFact(read,"physical.cache.attemptStatus").Value.Code==attempt.Status.ToString(),"Cache history borrowed another pick.");
            foreach(string key in new[]{"physical.cache.attemptMethod","physical.cache.attemptStartedAt"}) {
                var f=OperatorFact(read,key);Require(f.Causes.Count==1&&f.Causes[0].OperationId==command.Id&&f.Causes[0].Revision==receipt.Revision,"Cache origin cause differs.");
            }
            var end=OperatorFact(read,"physical.cache.attemptEndedAt");
            Require(end.Value?.Time==attempt.EndedAt&&end.Causes.Count==0,"Cache terminal time invented a resolver receipt.");
            var automatic=OperatorFact(read,"physical.cache.automaticFailure");
            Require(attempt.Status==SupplyCacheAttemptStatus.Working||attempt.Status==SupplyCacheAttemptStatus.Interrupted
                ?automatic.Availability==ExpeditionFactAvailabilityV1.NotApplicable&&automatic.Value==null
                :automatic.Value?.Boolean==attempt.AutomaticFailure&&automatic.Causes.Count==0,"Cache check presence differs from actual terminal check.");
        }
        private static void AssertTrapExactHistoryV1(ConnectedExpeditionSession session,Command set,Command retrieve=null)
        {
            foreach(var command in retrieve==null?new[]{set}:new[]{set,retrieve}) {
                AssertInteractionCurrentV1(session,command);var read=ReadInteractionFactsV1(session,command);
                var s=CastingSimulation(session).Capture();var origin=s.Receipts.Single(x=>x.Id==set.Id);
                var attempt=s.FishingTrapAttempts.Single(x=>x.Id=="fishing.trap."+origin.Revision.ToString(CultureInfo.InvariantCulture));
                var check=OperatorFact(read,"physical.trap.checkResolvedAt");
                Require(check.Value?.Time==attempt.CheckResolvedAt&&check.Causes.Count==0,"Trap check borrowed a different set or invented resolver.");
                if(retrieve==null) {
                    Require(read.KnownFacts.Where(x=>x.Key=="physical.trap.retrievalId"||x.Key=="physical.trap.retrievalDestinationId"
                        ||x.Key=="physical.trap.retrievalStartedAt"||x.Key=="physical.trap.retrievalCompletedAt")
                        .All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotApplicable),"Unretrieved original set borrowed newer retrieval.");continue;
                }
                var receipt=s.Receipts.Single(x=>x.Id==retrieve.Id);
                var job=s.FishingTrapRetrievals.Single(x=>x.Id=="fishing.trap.retrieval."+receipt.Revision.ToString(CultureInfo.InvariantCulture));
                Require(OperatorFact(read,"physical.trap.retrievalId").Value.Identity==job.Id
                    &&OperatorFact(read,"physical.trap.retrievalDestinationId").Value.Identity==retrieve.Inventory.Destination
                    &&OperatorFact(read,"physical.trap.retrievalStartedAt").Value.Time==job.StartedAt,"Trap original retrieval binding differs.");
                foreach(string key in new[]{"physical.trap.retrievalId","physical.trap.retrievalDestinationId","physical.trap.retrievalStartedAt"}) {
                    var f=OperatorFact(read,key);Require(f.Causes.Count==1&&f.Causes[0].OperationId==retrieve.Id&&f.Causes[0].Revision==receipt.Revision,"Trap retrieval borrowed cause.");
                }
                var end=OperatorFact(read,"physical.trap.retrievalCompletedAt");Require(end.Value?.Time==job.CompletedAt&&end.Causes.Count==0,"Trap completion invented resolver.");
            }
        }
        private static void AssertTrapResumeHistoryV1(ConnectedExpeditionSession session,Command originalSet,string resumeId)
        {
            var s=CastingSimulation(session).Capture();var resume=CommandHistory.Read(s.Receipts.Single(x=>x.Id==resumeId));
            AssertInteractionCurrentV1(session,resume);
            var expected=ReadInteractionFactsV1(session,originalSet);var actual=ReadInteractionFactsV1(session,resume);
            foreach(var f in actual.KnownFacts.Skip(12)) {
                var e=OperatorFact(expected,f.Key);
                Require(f.Availability==e.Availability&&f.Value?.Identity==e.Value?.Identity&&f.Value?.Time==e.Value?.Time
                    &&f.Causes.Select(x=>x.OperationId+":"+x.Revision).SequenceEqual(e.Causes.Select(x=>x.OperationId+":"+x.Revision)),
                    "Retained resume interval failed exact original history join: "+resumeId+"/"+f.Key);
            }
        }
        private static void AddAdmittedInteractionFactCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("int05_interaction_original_set_survives_new_attempt_and_erased_resume",()=> {
                var session=ConnectedExpeditionSession.StartWithFishingTrap();const string actor=ConnectedExpeditionSession.Companion;
                Command Request(string id,FishingTrapInteraction operation)=>new Command(id,actor,CastingSimulation(session).Capture().Revision,
                    CommandKind.Interact,SharedFishingTrapFixture.TrapId,(int)operation);
                void Commit(Command command) {
                    AssertPublicInteractionReadV1(session,command);AssertInteractionCurrentV1(session,command);
                    Require(session.Submit(ExpeditionSeat.Player,command).Response==ExpeditionResponse.Committed,"Interaction history producer failed: "+command.Id);
                    AssertInteractionCurrentV1(session,command);
                }
                var first=Request("history-trap-first",FishingTrapInteraction.Set);Commit(first);
                Commit(Request("history-trap-pause",FishingTrapInteraction.Pause));
                var erased=Request("history-trap-resume-erased",FishingTrapInteraction.Resume);Commit(erased);
                Commit(Request("history-trap-cancel",FishingTrapInteraction.Cancel));
                var state=CastingSimulation(session).Capture();var erasedReceipt=state.Receipts.Single(x=>x.Id==erased.Id);
                Require(state.Work.WorkerIntervals.All(x=>x.Id!="fishing.trap.1.setup."+erasedReceipt.Revision.ToString(CultureInfo.InvariantCulture)),"Immediate cancellation did not erase zero-paid interval.");
                AssertTrapExactHistoryV1(session,first);
                var second=Request("history-trap-second",FishingTrapInteraction.Set);Commit(second);
                AssertTrapExactHistoryV1(session,first);AssertTrapExactHistoryV1(session,second);
                var old=ReadInteractionFactsV1(session,first);
                Require(OperatorFact(old,"physical.trap.attemptId").Value.Identity!="fishing.trap.1"
                    &&OperatorFact(old,"physical.trap.checkResolvedAt").Availability==ExpeditionFactAvailabilityV1.NotApplicable,
                    "Current latest identity replaced requested original set history.");
                var missing=ReadInteractionFactsV1(session,erased);
                Require(missing.KnownFacts.Skip(12).All(x=>x.Availability==ExpeditionFactAvailabilityV1.NotRetained&&x.Value==null&&x.Causes.Count==0),
                    "Erased Resume linkage fabricated history or absence.");
                string path=Path.Combine(directory,"interaction-two-attempts.ddsave");session.Save(path);
                var restored=ConnectedExpeditionSession.StartWithFishingTrap();restored.Restore(path);
                AssertTrapExactHistoryV1(restored,first);AssertInteractionCurrentV1(restored,erased);
                Require(Bytes(CastingSimulation(session)).SequenceEqual(Bytes(CastingSimulation(restored))),"Interaction read/save restore diverged.");
                var flags=BindingFlags.Static|BindingFlags.NonPublic;var type=typeof(ConnectedExpeditionSession);
                var currentDefinition=type.GetMethod("AssessmentFactDefinitionV1",flags).Invoke(null,new object[]{"physical.cache.open"});
                bool rejectedCurrent=false;
                try { typeof(ExpeditionFactV1).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single()
                    .Invoke(new object[]{currentDefinition,ExpeditionFactAvailabilityV1.NotRetained,null,null,null,null}); }
                catch(TargetInvocationException e) when(e.InnerException is ArgumentException) {rejectedCurrent=true;}
                Require(rejectedCurrent,"Cache historical-subject exception weakened unrelated current fact validation.");
                var owner=(Authority)type.GetField("PlayerGrant",flags).GetValue(null);
                var receipt=CastingSimulation(session).Capture().Receipts.Single(x=>x.Id==first.Id);
                var denied=(IReadOnlyList<ExpeditionFactV1>)type.GetMethod("ProjectTacticalAssessmentFactsV1",flags).Invoke(null,
                    new object[]{CastingSimulation(session).Capture(),first,new Authority(owner.Principal,new[]{actor}),owner,receipt,false,false,"",ExpeditionDecisionKind.None,""});
                Require(denied.Count==17&&denied.All(x=>x.Availability==ExpeditionFactAvailabilityV1.Withheld&&x.Value==null&&x.Causes.Count==0),"Revoked inventory grant exposed trap history applicability.");
                var before=Bytes(CastingSimulation(session));session.SetSeatEnabled(ExpeditionSeat.Player,false);
                Require(session.AssessCommandV1(ExpeditionSeat.Player,first,CastingSimulation(session).Capture().Revision).Disposition==ExpeditionAssessmentDispositionV1.NotAuthorized
                    &&session.Submit(ExpeditionSeat.Player,first).Response==ExpeditionResponse.NotAuthorized&&before.SequenceEqual(Bytes(CastingSimulation(session))),"Revocation failed before exact receipt.");
            });
        }
    }
}
#endif
