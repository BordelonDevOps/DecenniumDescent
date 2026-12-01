#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool ProjectInteractionFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
            =>c.Target==SupplyCacheFixture.CacheId
                ?ProjectCacheFactV1(facts,definition,s,c,observation,authority,receipt,conflict)
                :ProjectTrapFactV1(facts,definition,s,c,observation,authority,receipt,conflict);

        private static bool ProjectCacheFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>PhysicalAbsentV1(facts,definition,a);
            void Present(ExpeditionValueV1 value,CommandReceipt cause=null)=>PhysicalPresentV1(facts,definition,value,cause);
            var operation=(SupplyCacheInteraction)c.X;
            if(c.Actor!=Hero||!OwnPhysicalActorV1(s,observation,Hero)
                ||(operation!=SupplyCacheInteraction.PickWithTools&&operation!=SupplyCacheInteraction.Open&&operation!=SupplyCacheInteraction.Interrupt)) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            var cache=ReachableCache(s);
            if(cache==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            var key=definition.Key;
            if(key=="physical.cache.availableRations") {
                // Permission precedes the nullable-zero convention of the public cache view.
                bool stock=observation.MayUseInventory(Hero)&&cache.Open
                    &&s.Work.Lots.Any(x=>x.Id==cache.RationLotId&&InSelectedCache(x)&&x.CustodianId==Hero)
                    &&s.InventoryLots.Any(x=>x.LotId==cache.RationLotId&&x.OwnerId==Hero&&x.Access==InventoryAccess.Ground);
                if(!stock)Absent(ExpeditionFactAvailabilityV1.Withheld);
                else {var amount=AvailableCacheRations(s,cache);Present(amount>default(RuleQuantity)
                    ?ExpeditionValueV1.OfQuantity(amount,TestOnlyCacheIds.RationUnit):null);}
                return true;
            }
            var view=ProjectCache(s);
            switch(key) {
                case "physical.cache.id":Present(ExpeditionValueV1.OfIdentity(view.Id));return true;
                case "physical.cache.locked":Present(ExpeditionValueV1.OfBoolean(view.Locked));return true;
                case "physical.cache.open":Present(ExpeditionValueV1.OfBoolean(view.Open));return true;
                case "physical.cache.pickAttemptId":Present(string.IsNullOrEmpty(view.PickAttemptId)?null:ExpeditionValueV1.OfIdentity(view.PickAttemptId));return true;
                case "physical.cache.pickDueAt":Present(view.PickDueAt.HasValue?ExpeditionValueV1.OfTime(view.PickDueAt.Value):null);return true;
            }
            if(receipt==null) {Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;}
            if(operation==SupplyCacheInteraction.Open) {Absent();return true;}
            // A historical continuation needs its own proven origin; current active work is never its substitute.
            if(operation==SupplyCacheInteraction.Interrupt) {Absent(ExpeditionFactAvailabilityV1.NotRetained);return true;}
            var attempt=s.SupplyCacheAttempts.SingleOrDefault(x=>x.Id==PhysicalIdentityV1(receipt.Revision,"cache-attempt")
                &&x.CacheId==cache.Id&&x.ActorId==c.Actor&&x.Method==SupplyCacheUnlockMethod.ThievesTools);
            if(attempt==null)throw new InvalidOperationException("Committed cache pick lacks its exact native attempt.");
            switch(key) {
                case "physical.cache.attemptMethod":Present(ExpeditionValueV1.OfSupplyCacheUnlockMethod(attempt.Method),receipt);break;
                case "physical.cache.attemptStartedAt":Present(ExpeditionValueV1.OfTime(attempt.StartedAt),receipt);break;
                case "physical.cache.attemptEndedAt":Present(attempt.EndedAt.HasValue?ExpeditionValueV1.OfTime(attempt.EndedAt.Value):null);break;
                case "physical.cache.attemptStatus":Present(ExpeditionValueV1.OfSupplyCacheAttemptStatus(attempt.Status));break;
                case "physical.cache.automaticFailure":
                    if(attempt.Status==SupplyCacheAttemptStatus.Succeeded||attempt.Status==SupplyCacheAttemptStatus.Failed)
                        Present(ExpeditionValueV1.OfBoolean(attempt.AutomaticFailure));else Absent();break;
                default:throw new InvalidOperationException("Unbound cache interaction fact.");
            }
            return true;
        }

        private static string TrapIdentityV1(long revision,bool retrieval=false)
            =>(retrieval?"fishing.trap.retrieval.":"fishing.trap.")+revision.ToString(CultureInfo.InvariantCulture);
        private static CommandReceipt TrapOriginV1(Snapshot s,Authority authority,string id,bool retrieval)
        {
            string prefix=retrieval?"fishing.trap.retrieval.":"fishing.trap.";
            if(id==null||!id.StartsWith(prefix,StringComparison.Ordinal)
                ||!long.TryParse(id.Substring(prefix.Length),NumberStyles.None,CultureInfo.InvariantCulture,out long revision)
                ||TrapIdentityV1(revision,retrieval)!=id)throw new InvalidOperationException("Invalid native trap origin identity.");
            var origin=OwnFactReceiptV1(s,authority,revision);
            if(origin==null) {
                if(!s.Receipts.Any(x=>x.Revision==revision))throw new InvalidOperationException("Native trap origin receipt is missing.");
                return null;
            }
            var command=CommandHistory.Read(origin);
            if(command.Kind!=CommandKind.Interact||command.Actor!=Companion||command.Target!=SharedFishingTrapFixture.TrapId
                ||command.X!=(int)(retrieval?FishingTrapInteraction.Retrieve:FishingTrapInteraction.Set)
                ||retrieval&&command.Inventory?.Destination!=ConnectedTrapProfile.ReceiverIdentity)
                throw new InvalidOperationException("Native trap origin does not match its exact receipt.");
            return origin;
        }
        private static bool ProjectTrapFactV1(List<ExpeditionFactV1> facts,ExpeditionFactDefinitionV1 definition,
            Snapshot s,Command c,Authority observation,Authority authority,CommandReceipt receipt,bool conflict)
        {
            void Absent(ExpeditionFactAvailabilityV1 a=ExpeditionFactAvailabilityV1.NotApplicable)=>PhysicalAbsentV1(facts,definition,a);
            void Present(ExpeditionValueV1 value,CommandReceipt cause=null)=>PhysicalPresentV1(facts,definition,value,cause);
            var operation=(FishingTrapInteraction)c.X;
            if(c.Actor!=Companion||c.Target!=SharedFishingTrapFixture.TrapId||!OwnPhysicalActorV1(s,observation,Companion)
                ||!observation.MayUseInventory(Companion)||!Enum.IsDefined(typeof(FishingTrapInteraction),operation)
                ||operation==FishingTrapInteraction.Abandon
                ||operation==FishingTrapInteraction.Retrieve&&c.Inventory?.Destination!=ConnectedTrapProfile.ReceiverIdentity) {
                Absent(ExpeditionFactAvailabilityV1.Withheld);return true;
            }
            var view=ProjectFishingTrap(s,observation);
            if(view==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            string key=definition.Key;
            bool local=key=="physical.trap.physicalStatus"||key=="physical.trap.checkOutcome"
                ||key=="physical.trap.capturedBodyId"||key=="physical.trap.checkResolvedAt";
            if(local&&!view.ObservedLocally) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            switch(key) {
                case "physical.trap.id":Present(ExpeditionValueV1.OfIdentity(view.Id));return true;
                case "physical.trap.attemptId":Present(string.IsNullOrEmpty(view.AttemptId)?null:ExpeditionValueV1.OfIdentity(view.AttemptId));return true;
                case "physical.trap.setupLabor":Present(view.SetupLabor.HasValue?ExpeditionValueV1.OfTime(view.SetupLabor.Value):null);return true;
                case "physical.trap.deployedAt":Present(view.DeployedAt.HasValue?ExpeditionValueV1.OfTime(view.DeployedAt.Value):null);return true;
                case "physical.trap.checkDueAt":Present(view.ScheduledCheckAt.HasValue?ExpeditionValueV1.OfTime(view.ScheduledCheckAt.Value):null);return true;
                case "physical.trap.setupStatus":Present(view.SetupStatus.HasValue?ExpeditionValueV1.OfFishingTrapAttemptStatus(view.SetupStatus.Value):null);return true;
                case "physical.trap.retrievalLabor":Present(view.RetrievalLabor.HasValue?ExpeditionValueV1.OfTime(view.RetrievalLabor.Value):null);return true;
                case "physical.trap.retrievalStatus":Present(view.RetrievalStatus.HasValue?ExpeditionValueV1.OfFishingTrapRetrievalStatus(view.RetrievalStatus.Value):null);return true;
                case "physical.trap.observedLocally":Present(ExpeditionValueV1.OfBoolean(view.ObservedLocally));return true;
                case "physical.trap.physicalStatus":Present(view.PhysicalStatus.HasValue?ExpeditionValueV1.OfFishingTrapPhysicalStatus(view.PhysicalStatus.Value):null);return true;
                case "physical.trap.checkOutcome":Present(view.CheckOutcome.HasValue?ExpeditionValueV1.OfFishingTrapCheckOutcome(view.CheckOutcome.Value):null);return true;
                case "physical.trap.capturedBodyId":Present(string.IsNullOrEmpty(view.CapturedCreatureId)?null:ExpeditionValueV1.OfIdentity(view.CapturedCreatureId));return true;
            }
            if(receipt==null) {Absent(conflict?ExpeditionFactAvailabilityV1.Withheld:ExpeditionFactAvailabilityV1.NotApplicable);return true;}
            FishingTrapAttemptRecord attempt=null;FishingTrapRetrievalRecord retrieval=null;
            if(operation==FishingTrapInteraction.Set) {
                attempt=s.FishingTrapAttempts.SingleOrDefault(x=>x.Id==TrapIdentityV1(receipt.Revision)&&x.SetterId==Companion&&x.TrapId==c.Target);
                if(attempt==null)throw new InvalidOperationException("Committed trap set lacks its exact native attempt.");
            } else if(operation==FishingTrapInteraction.Retrieve) {
                retrieval=s.FishingTrapRetrievals.SingleOrDefault(x=>x.Id==TrapIdentityV1(receipt.Revision,true)
                    &&x.TrapId==c.Target&&x.WorkerId==Companion&&x.DestinationId==c.Inventory.Destination);
                if(retrieval==null)throw new InvalidOperationException("Committed trap retrieval lacks its exact native job.");
                attempt=s.FishingTrapAttempts.SingleOrDefault(x=>x.Id==retrieval.AttemptId&&x.TrapId==c.Target&&x.SetterId==Companion);
                if(attempt==null)throw new InvalidOperationException("Retrieval lacks its exact native set attempt.");
            } else if(operation==FishingTrapInteraction.Resume||operation==FishingTrapInteraction.ResumeRetrieval) {
                bool retrieving=operation==FishingTrapInteraction.ResumeRetrieval;
                string suffix=(retrieving?".work.":".setup.")+receipt.Revision.ToString(CultureInfo.InvariantCulture);
                var interval=s.Work.WorkerIntervals.SingleOrDefault(x=>x.Id.StartsWith("fishing.trap.",StringComparison.Ordinal)
                    &&x.Id.EndsWith(suffix,StringComparison.Ordinal));
                // CancelFutureWork can erase a zero-paid interval; its absence is a native retention limit.
                if(interval==null) {Absent(ExpeditionFactAvailabilityV1.NotRetained);return true;}
                if(interval.Id!=interval.JobId+suffix||interval.WorkerId!=c.Actor)
                    throw new InvalidOperationException("Retained trap resume interval does not bind its exact job/worker.");
                if(retrieving) {
                    retrieval=s.FishingTrapRetrievals.SingleOrDefault(x=>x.Id==interval.JobId);
                    if(retrieval==null||retrieval.TrapId!=c.Target||retrieval.WorkerId!=Companion
                        ||retrieval.DestinationId!=ConnectedTrapProfile.ReceiverIdentity)
                        throw new InvalidOperationException("Retained retrieval resume interval lacks its required native job.");
                    attempt=s.FishingTrapAttempts.SingleOrDefault(x=>x.Id==retrieval.AttemptId);
                } else attempt=s.FishingTrapAttempts.SingleOrDefault(x=>x.Id==interval.JobId);
                if(attempt==null||attempt.TrapId!=c.Target||attempt.SetterId!=Companion)
                    throw new InvalidOperationException("Retained trap resume interval lacks its required native set.");
            } else {Absent(ExpeditionFactAvailabilityV1.NotRetained);return true;}
            var setOrigin=TrapOriginV1(s,authority,attempt.Id,false);
            if(setOrigin==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            if(key=="physical.trap.checkResolvedAt") {
                Present(attempt.CheckResolvedAt.HasValue?ExpeditionValueV1.OfTime(attempt.CheckResolvedAt.Value):null);return true;
            }
            retrieval= retrieval??s.FishingTrapRetrievals.SingleOrDefault(x=>x.AttemptId==attempt.Id&&x.TrapId==c.Target
                &&x.WorkerId==Companion&&x.DestinationId==ConnectedTrapProfile.ReceiverIdentity);
            if(retrieval==null) {Absent();return true;}
            var retrievalOrigin=TrapOriginV1(s,authority,retrieval.Id,true);
            if(retrievalOrigin==null) {Absent(ExpeditionFactAvailabilityV1.Withheld);return true;}
            switch(key) {
                case "physical.trap.retrievalId":Present(ExpeditionValueV1.OfIdentity(retrieval.Id),retrievalOrigin);break;
                case "physical.trap.retrievalDestinationId":Present(ExpeditionValueV1.OfIdentity(retrieval.DestinationId),retrievalOrigin);break;
                case "physical.trap.retrievalStartedAt":Present(ExpeditionValueV1.OfTime(retrieval.StartedAt),retrievalOrigin);break;
                case "physical.trap.retrievalCompletedAt":Present(retrieval.CompletedAt.HasValue?ExpeditionValueV1.OfTime(retrieval.CompletedAt.Value):null);break;
                default:throw new InvalidOperationException("Unbound trap interaction fact.");
            }
            return true;
        }
    }
}
#endif
