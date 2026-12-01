#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool TryProjectInteractionCatalogConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null||c.Kind!=CommandKind.Interact)return false;
            bool Bound(int line,string token)=>origin.SourceLine==line&&origin.NativeCode==token;
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs"
                &&Bound(990,"OffCalendarActionAlreadySpent")&&(c.Target==SupplyCacheFixture.CacheId
                    &&c.X==(int)SupplyCacheInteraction.PickWithTools||c.Target==SharedFishingTrapFixture.TrapId
                    &&(c.X==(int)FishingTrapInteraction.Set||c.X==(int)FishingTrapInteraction.Resume
                        ||c.X==(int)FishingTrapInteraction.Retrieve||c.X==(int)FishingTrapInteraction.ResumeRetrieval)))return true;
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedSupplyCache.cs") {
                var cache=c.Actor==Hero&&c.Target==SupplyCacheFixture.CacheId&&OwnPhysicalActorV1(s,observation,c.Actor)?ProjectCache(s):null;
                if(Bound(133,"HandlingHandRequired")&&c.Target==SupplyCacheFixture.CacheId) {
                    if(cache!=null&&PublicHandsUnavailableV1(s,observation,c.Actor))code=ExpeditionConstraintCodeV1.HandsUnavailable;
                    return true;
                }
                if(Bound(158,"ActualThievesToolsRequired")&&c.Target==SupplyCacheFixture.CacheId
                    &&c.X==(int)SupplyCacheInteraction.PickWithTools) {
                    var tools=cache!=null?PhysicalItemV1(s,observation,PortableKitFixture.Tools):null;
                    if(tools!=null&&(tools.OwnerId!=c.Actor||tools.Placement=="Ground"
                        ||tools.Placement=="Contained"||tools.Placement=="Attached"))
                        code=ExpeditionConstraintCodeV1.EquipmentRequired;
                    return true;
                }
                if(Bound(128,"NoActiveSupplyCacheAttempt")&&c.X==(int)SupplyCacheInteraction.Interrupt) {
                    if(cache!=null&&string.IsNullOrEmpty(cache.PickAttemptId))code=ExpeditionConstraintCodeV1.WorkStateRequired;
                    return true;
                }
                if(Bound(135,"SupplyCacheLocked")&&c.X==(int)SupplyCacheInteraction.Open
                    ||Bound(136,"SupplyCacheAlreadyOpen")&&c.X==(int)SupplyCacheInteraction.Open
                    ||Bound(156,"SupplyCacheAlreadyUnlocked")&&c.X==(int)SupplyCacheInteraction.PickWithTools) {
                    if(cache!=null&&(origin.SourceLine==135&&cache.Locked||origin.SourceLine==136&&cache.Open||origin.SourceLine==156&&!cache.Locked))
                        code=ExpeditionConstraintCodeV1.InventoryAccessUnavailable;
                    return true;
                }
            }
            if(origin.SourcePath!="engine/com.decennium.foundation/Laboratory/Model/SharedFishingTrap.cs")return false;
            var operation=(FishingTrapInteraction)c.X;
            bool own=c.Actor==Companion&&c.Target==SharedFishingTrapFixture.TrapId&&OwnPhysicalActorV1(s,observation,c.Actor);
            var view=own?ProjectFishingTrap(s,observation):null;
            if(Bound(699,"FishingTrapBaitUnavailable")&&operation==FishingTrapInteraction.Set)return true;
            // This compound absence remains protected under the accepted deployment-origin disposition.
            if(Bound(737,"FishingTrapDeploymentUnavailable")&&(operation==FishingTrapInteraction.Pause
                ||operation==FishingTrapInteraction.Resume||operation==FishingTrapInteraction.Cancel))return true;
            if(Bound(685,"FishingTrapRetrievalNotWorking")&&operation==FishingTrapInteraction.PauseRetrieval
                ||Bound(685,"FishingTrapRetrievalNotPaused")&&operation==FishingTrapInteraction.ResumeRetrieval) {
                if(view!=null)code=view.RetrievalStatus.HasValue?ExpeditionConstraintCodeV1.WorkStateRequired:ExpeditionConstraintCodeV1.TargetUnavailable;
                return true;
            }
            if(Bound(750,"FishingTrapOutOfReach")&&operation==FishingTrapInteraction.Resume) {
                if(view!=null&&s.Actors.Any(a=>a.Id==c.Actor&&Math.Abs((long)a.X-view.SiteX)+Math.Abs((long)a.Y-view.SiteY)>1))
                    code=ExpeditionConstraintCodeV1.RangeConstraint;
                return true;
            }
            if(Bound(739,"FishingTrapNotSettingUp")&&operation==FishingTrapInteraction.Pause
                ||Bound(747,"FishingTrapNotPaused")&&operation==FishingTrapInteraction.Resume
                ||Bound(762,"FishingTrapAlreadyCommitted")&&operation==FishingTrapInteraction.Cancel) {
                // Null deliberately hides later setup/check states; never interpret it as committed.
                if(view?.SetupStatus!=null&&(operation==FishingTrapInteraction.Pause&&view.SetupStatus!=FishingTrapAttemptStatus.SettingUp
                    ||operation==FishingTrapInteraction.Resume&&view.SetupStatus!=FishingTrapAttemptStatus.Paused
                    ||operation==FishingTrapInteraction.Cancel&&view.SetupStatus!=FishingTrapAttemptStatus.SettingUp&&view.SetupStatus!=FishingTrapAttemptStatus.Paused))
                    code=ExpeditionConstraintCodeV1.WorkStateRequired;
                return true;
            }
            if(Bound(595,"FishingTrapRetrievalAlreadyActive")&&operation==FishingTrapInteraction.Retrieve) {
                if(view?.RetrievalStatus!=null&&view.RetrievalStatus!=FishingTrapRetrievalStatus.Complete)code=ExpeditionConstraintCodeV1.WorkStateRequired;
                return true;
            }
            if(Bound(591,"FishingTrapNotDeployed")&&operation==FishingTrapInteraction.Retrieve) {
                if(view?.PhysicalStatus!=null&&view.PhysicalStatus!=FishingTrapPhysicalStatus.Deployed&&view.PhysicalStatus!=FishingTrapPhysicalStatus.Abandoned)
                    code=ExpeditionConstraintCodeV1.WorkStateRequired;
                return true;
            }
            return false;
        }

        private List<CommandDescriptionDraftV1> BuildInteractionCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,
            Authority grant,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            if(!selected.Contains(CommandKind.Interact))return result;
            bool own=seat==ExpeditionSeat.Player&&OwnPhysicalActorV1(s,grant,actor);
            var cache=own&&actor==Hero?ProjectCache(s):null;
            var trap=own&&actor==Companion?ProjectFishingTrap(s,grant):null;
            var cacheTargets=cache==null?Array.Empty<string>():new[]{cache.Id};
            var trapTargets=trap==null?Array.Empty<string>():new[]{trap.Id};
            Command Make(string target,int operation,bool retrieve=false,string destination="")
                =>new Command("hc1.temporary",actor,s.Revision,CommandKind.Interact,target,x:operation,
                    inventory:retrieve?new InventoryRequest(default,destination,HandlingKind.Retrieve):null);
            ExpeditionCostDescriptionV1 Cost(string key,ExpeditionCostKindV1 kind,ExpeditionCostTriggerV1 trigger,
                ExpeditionValueV1 amount=null,params string[] references)=>new ExpeditionCostDescriptionV1(key,kind,trigger,amount,references);
            ExpeditionCostDescriptionV1 Work(string key,RuleTime? duration)=>Cost(key,ExpeditionCostKindV1.ReservedWorkDuration,
                ExpeditionCostTriggerV1.NativeInteractionWorkReservation,duration.HasValue?ExpeditionValueV1.OfTime(duration.Value):null,"Command.Actor","Command.Target");
            ExpeditionCostDescriptionV1 Zero()=>Cost("interaction.immediate-time",ExpeditionCostKindV1.ImmediateElapsedTime,
                ExpeditionCostTriggerV1.Request,ExpeditionValueV1.OfTime(new RuleTime(0)));
            ExpeditionCostDescriptionV1 Action()=>Cost("cache.action",ExpeditionCostKindV1.Action,
                ExpeditionCostTriggerV1.NativeActionExecution,ExpeditionValueV1.OfInteger(1),"Command.Actor");
            ExpeditionConditionalObligationV1 Obligation(string key,ExpeditionObligationConditionV1 condition,
                ExpeditionObligationConsequenceV1 consequence)=>new ExpeditionConditionalObligationV1(key,
                    ExpeditionDiagnosticStageV1.NativeContinuation,condition,consequence,"Command.Target");
            void Add(string variant,int ordinal,int operation,bool supported,string[] targets,
                ExpeditionCostDescriptionV1[] costs,ExpeditionConditionalObligationV1[] obligations,
                bool retrieve=false,string[] destinations=null,bool hostUnavailable=false)
            {
                destinations??=new[]{""};var parameters=CatalogCommonV1(CommandKind.Interact,actor,s.Revision,targets);
                parameters.Add(CatalogIntegerV1("Command.X",operation));parameters.Add(CatalogIntegerV1("Command.Y",0));
                parameters.Add(CatalogCodesV1("Command.OverwatchRider",typeof(OverwatchRider).FullName,
                    new[]{ExpeditionValueV1.OfOverwatchRiderV1(OverwatchRider.None)}));
                if(retrieve) {
                    parameters.Add(new ExpeditionParameterDomainV1("Command.Inventory.Amount",ExpeditionValueKindV1.Quantity,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,
                        new[]{ExpeditionValueV1.OfQuantity(default,ExpeditionQuantityDimensionV1.CommandScalar)},dimension:ExpeditionQuantityDimensionV1.CommandScalar));
                    parameters.Add(CatalogIdentityV1("Command.Inventory.Destination",destinations));
                    parameters.Add(CatalogCodesV1("Command.Inventory.Handling",nameof(HandlingKind),
                        new[]{ExpeditionValueV1.OfHandlingKind(HandlingKind.Retrieve)},ExpeditionParameterRequirementV1.Required));
                }
                var recipes=hostUnavailable?Array.Empty<Command>():targets.SelectMany(t=>destinations.Select(d=>Make(t,operation,retrieve,d))).ToArray();
                Array.Sort(recipes,CommandCanonicalOrderV1.Compare);
                var unique=new List<Command>();foreach(var c in recipes)
                    if(unique.Count==0||CommandCanonicalOrderV1.Compare(unique[unique.Count-1],c)!=0)unique.Add(c);
                var commands=unique.Select((c,i)=>CatalogReidentifyV1(c,ids.Allocate(s.Revision,CommandKind.Interact,ordinal,i))).ToArray();
                costs=supported&&!hostUnavailable?costs:Array.Empty<ExpeditionCostDescriptionV1>();
                result.Add(new CommandDescriptionDraftV1 {Kind=CommandKind.Interact,Variant=variant,Ordinal=ordinal,
                    Support=!supported?ExpeditionOperationSupportV1.NotSelected:hostUnavailable?ExpeditionOperationSupportV1.HostUnavailable:ExpeditionOperationSupportV1.Selected,
                    Parameters=parameters.ToArray(),Examples=commands,ExampleCosts=commands.Select(c=>costs).ToArray(),Costs=costs,
                    Obligations=supported&&!hostUnavailable?obligations:Array.Empty<ExpeditionConditionalObligationV1>(),
                    Present=retrieve?new[]{"Command.Inventory"}:Array.Empty<string>(),
                    Absent=FerryEmptyCatalogPayloadsV1.Where(p=>!retrieve||p!="Command.Inventory").Append("Command.GetConsecrateRequest()").ToArray()});
            }
            var none=Array.Empty<ExpeditionConditionalObligationV1>();
            var pickCosts=new List<ExpeditionCostDescriptionV1>{Action(),Zero()};
            if(!s.InventoryCombat)pickCosts.Add(Work("cache.pick-work",new RuleTime(6)));
            Add("cache.pick",0,(int)SupplyCacheInteraction.PickWithTools,true,cacheTargets,pickCosts.ToArray(),
                new[]{Obligation("cache.pick-check",ExpeditionObligationConditionV1.NativeCachePick,
                    ExpeditionObligationConsequenceV1.RequiresNativeCheckAtPaidEndpoint)});
            var openCosts=s.InventoryCombat?new[]{Cost("cache.interaction",ExpeditionCostKindV1.Interaction,
                    ExpeditionCostTriggerV1.NativeInteractionPayment,ExpeditionValueV1.OfInteger(1)),
                Cost("cache.second-interaction-action",ExpeditionCostKindV1.Action,ExpeditionCostTriggerV1.NativeSecondInteractionPayment,
                    ExpeditionValueV1.OfInteger(1)),Zero()}
                :new[]{Cost("cache.open-elapsed",ExpeditionCostKindV1.HandlingElapsedTime,ExpeditionCostTriggerV1.NativeHandlingExecution,
                    ExpeditionValueV1.OfTime(new RuleTime(1)))};
            Add("cache.open",1,(int)SupplyCacheInteraction.Open,true,cacheTargets,openCosts,new[]{
                Obligation("cache.open-completion",s.InventoryCombat?ExpeditionObligationConditionV1.NativeTacticalInteraction:ExpeditionObligationConditionV1.NativeOrdinaryHandling,
                    s.InventoryCombat?ExpeditionObligationConsequenceV1.SecondInteractionRequiresEligibleAction:ExpeditionObligationConsequenceV1.PhysicalChangeRequiresCompletedHandling)});
            Add("cache.interrupt",2,(int)SupplyCacheInteraction.Interrupt,true,cacheTargets,new[]{Zero()},new[]{
                Obligation("cache.interrupt-work",ExpeditionObligationConditionV1.NativeCacheInterruption,
                    ExpeditionObligationConsequenceV1.RetainSpentResourcesAndElapsedTimeReleaseFutureClaims)});
            bool trapSelected=s.FishingTraps.Any(t=>t.TrapId==SharedFishingTrapFixture.TrapId);
            var setup=new[]{Obligation("trap.setup-check",ExpeditionObligationConditionV1.NativeTrapSetup,
                ExpeditionObligationConsequenceV1.MayCommitBaitOpportunityAndLaterCheck)};
            Add("trap.set",3,(int)FishingTrapInteraction.Set,trapSelected,trapTargets,new[]{Work("trap.setup-work",new RuleTime(300)),
                Cost("trap.bait",ExpeditionCostKindV1.ReservedInventory,ExpeditionCostTriggerV1.NativeInteractionWorkReservation,
                    ExpeditionValueV1.OfQuantity(new RuleQuantity(1),SharedFishingTrapFixture.BaitUnit)),
                Cost("trap.scheduled-check-offset",ExpeditionCostKindV1.ScheduledCheckDelay,ExpeditionCostTriggerV1.NativeTrapSetupStart,
                    ExpeditionValueV1.OfTime(new RuleTime(3300))),Zero()},setup);
            var paused=new[]{Obligation("trap.pause-schedule",ExpeditionObligationConditionV1.NativeTrapPause,
                ExpeditionObligationConsequenceV1.RetainProgressAndOriginalSchedule)};
            var pauseBooking=paused.Concat(new[]{Obligation("trap.pause-future-worker",ExpeditionObligationConditionV1.NativeTrapPause,
                ExpeditionObligationConsequenceV1.CancelFutureWorkerBooking)}).ToArray();
            Add("trap.pause",4,(int)FishingTrapInteraction.Pause,trapSelected,trapTargets,new[]{Zero()},pauseBooking);
            RuleTime? Remaining(RuleTime? labor)=>labor.HasValue?CampGreens.Subtract(new RuleTime(300),labor.Value):(RuleTime?)null;
            Add("trap.resume",5,(int)FishingTrapInteraction.Resume,trapSelected,trapTargets,
                new[]{Work("trap.remaining-setup",Remaining(trap?.SetupLabor)),Zero()},setup.Concat(paused).ToArray());
            Add("trap.cancel",6,(int)FishingTrapInteraction.Cancel,trapSelected,trapTargets,new[]{Zero()},new[]{
                Obligation("trap.cancel-claims",ExpeditionObligationConditionV1.NativeTrapCancellation,
                    ExpeditionObligationConsequenceV1.ReleaseUnconsumedBaitAndOpportunity),
                Obligation("trap.cancel-future-worker",ExpeditionObligationConditionV1.NativeTrapCancellation,
                    ExpeditionObligationConsequenceV1.CancelFutureWorkerBooking)});
            // Trap identity remains public remotely. Retrieval receiver selection uses the
            // existing exact host route, independently of hidden catch/body/capacity state.
            var receivers=trap!=null&&KnownTrapInteraction(s,Make(trap.Id,(int)FishingTrapInteraction.Retrieve,true,trap.ReceiverId))
                ?new[]{trap.ReceiverId}:Array.Empty<string>();
            var retrieval=new[]{Obligation("trap.retrieval-completion",ExpeditionObligationConditionV1.NativeTrapRetrieval,
                ExpeditionObligationConsequenceV1.RequiresRetainedReceiverAndNativeCompletion)};
            Add("trap.retrieve",7,(int)FishingTrapInteraction.Retrieve,trapSelected,trapTargets,new[]{Work("trap.retrieval-work",new RuleTime(300)),
                Cost("trap.receiver",ExpeditionCostKindV1.ReservedReceiver,ExpeditionCostTriggerV1.NativeInteractionWorkReservation,
                    null,"Command.Inventory.Destination"),Zero()},retrieval,retrieve:true,destinations:receivers);
            Add("trap.pause-retrieval",8,(int)FishingTrapInteraction.PauseRetrieval,trapSelected,trapTargets,new[]{Zero()},pauseBooking.Concat(retrieval).ToArray());
            Add("trap.resume-retrieval",9,(int)FishingTrapInteraction.ResumeRetrieval,trapSelected,trapTargets,
                new[]{Work("trap.remaining-retrieval",Remaining(trap?.RetrievalLabor)),Zero()},retrieval);
            Add("trap.abandon",10,(int)FishingTrapInteraction.Abandon,trapSelected,trapTargets,Array.Empty<ExpeditionCostDescriptionV1>(),none,hostUnavailable:true);
            Add("cache.key",11,(int)SupplyCacheInteraction.UnlockWithKey,true,cacheTargets,Array.Empty<ExpeditionCostDescriptionV1>(),none,hostUnavailable:true);
            return result;
        }
    }
}
#endif
