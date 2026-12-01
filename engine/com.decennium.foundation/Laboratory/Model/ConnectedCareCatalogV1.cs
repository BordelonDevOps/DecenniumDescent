#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static bool TryProjectCareCatalogConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null||!CareCatalogKindsV1.Contains(c.Kind))return false;
            bool own=OwnPhysicalActorV1(s,observation,c.Actor);
            bool medical=OwnCareActorsV1(s,c,observation,true);
            bool Bound(int line,string token)=>origin.SourceLine==line&&origin.NativeCode==token;
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs") {
                if(Bound(896,"ClassRecoveryUnsupported")&&c.Kind==CommandKind.BeginShortRest) {
                    if(own&&c.Actor==Hero&&c.Target==ShortRestBerth.Id&&s.ConnectedClericRp)code=ExpeditionConstraintCodeV1.OperationNotSelected;
                    return true;
                }
                if(Bound(912,"WoundTreatmentParticipantOccupied")) {
                    if(own&&observation.Controls(WoundTreatmentStation.Healer)&&s.ConnectedWoundTreatment&&s.WoundTreatments.Any(r=>r.Outcome==WoundTreatmentOutcome.Active
                        &&(c.Actor==WoundTreatmentStation.Healer||c.Actor==WoundTreatmentStation.Patient)))code=ExpeditionConstraintCodeV1.ActorBusy;
                    return true;
                }
                // The public ordinary actor surface does not expose this exact compound activity ledger.
                if(Bound(990,"OffCalendarActionAlreadySpent")
                    &&(c.Kind==CommandKind.UseAlchemyDose||c.Kind==CommandKind.StartHarvestPreservationTreatment))return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedManufacturing.cs"&&c.Kind==CommandKind.UseAlchemyDose) {
                if(Bound(501,"AlchemyOwnTacticalTurnRequired")) {
                    if(own&&(!s.InventoryCombat||s.Encounter!=null&&s.Encounter.CurrentActor!=c.Actor))code=ExpeditionConstraintCodeV1.TurnRequired;
                    return true;
                }
                // Own control alone does not disclose every hand/equipment dependency of this guard.
                if(Bound(504,"AlchemyUserIncapable"))return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedClericLongRest.cs"
                &&c.Kind==CommandKind.BeginLongRest&&Bound(49,"LongRestRequiresEarnedCleric2")) {
                if(s.ConnectedClericLongRest&&c.Actor==Companion&&c.Target==ClericLongRestProfile.SiteId
                    &&OwnSettlementFactAccessV1(s,observation,c.Actor)&&s.ClericInvocationPath==null)code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedClericLongRest.cs"
                &&c.Kind==CommandKind.BeginLongRest&&Bound(56,"LongRestRequiresStationaryBerthAccess")) {
                // The owning long-rest view publishes berth coordinates. A visible position
                // mismatch or own traversal suffices; hidden walkability is never explained.
                if(own&&s.ConnectedClericLongRest&&c.Actor==Companion&&c.Target==ClericLongRestProfile.SiteId
                    &&(s.Actors.Any(a=>a.Id==c.Actor&&(a.X!=ClericLongRestProfile.X||a.Y!=ClericLongRestProfile.Y))
                        ||s.WorldTraversals.Any(t=>t.ActorId==c.Actor)))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedHarvestPreservationTreatment.cs"
                &&c.Kind==CommandKind.StartHarvestPreservationTreatment&&Bound(380,"HarvestTreatmentDuringCombatUnsupported")) {
                if(own&&s.InventoryCombat)code=ExpeditionConstraintCodeV1.ContextRequired;return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWoundTreatment.cs") {
                if(Bound(38,"WoundTreatmentRequiresOrdinaryStation")&&c.Kind==CommandKind.StartWoundTreatment) {
                    if(medical&&s.ConnectedWoundTreatment&&s.InventoryCombat)code=ExpeditionConstraintCodeV1.ContextRequired;
                    return true;
                }
                if(Bound(44,"WoundTreatmentRequiresStationaryAccess")&&c.Kind==CommandKind.StartWoundTreatment) {
                    if(medical&&s.ConnectedWoundTreatment&&s.Actors.Any(a=>a.Id==Hero&&(a.X!=1||a.Y!=2)
                        ||a.Id==Companion&&(a.X!=1||a.Y!=3)))code=ExpeditionConstraintCodeV1.ContextRequired;
                    return true;
                }
                if(Bound(70,"NoActiveWoundTreatment")&&c.Kind==CommandKind.InterruptWoundTreatment) {
                    if(medical&&s.ConnectedWoundTreatment)code=ExpeditionConstraintCodeV1.TargetUnavailable;return true;
                }
                if(Bound(74,"WoundTreatmentAlreadyActive")&&c.Kind==CommandKind.StartWoundTreatment) {
                    if(medical&&s.ConnectedWoundTreatment&&s.WoundTreatments.Any(r=>r.Outcome==WoundTreatmentOutcome.Active))
                        code=ExpeditionConstraintCodeV1.WorkStateRequired;
                    return true;
                }
            }
            return false;
        }

        private static readonly CommandKind[] CareCatalogKindsV1={CommandKind.UseAlchemyDose,CommandKind.StartHarvestPreservationTreatment,
            CommandKind.StabilizeCompanion,CommandKind.StartWoundTreatment,CommandKind.InterruptWoundTreatment,CommandKind.ConsumeDecay,
            CommandKind.BeginShortRest,CommandKind.InterruptShortRest,CommandKind.BeginMutationShortRest,CommandKind.BeginLongRest,
            CommandKind.InterruptLongRest,CommandKind.ResolveExpeditionStrainRecovery};

        private List<CommandDescriptionDraftV1> BuildCareCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,
            Authority grant,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            bool own=seat==ExpeditionSeat.Player&&Party.Contains(actor)&&OwnPhysicalActorV1(s,grant,actor);
            bool hero=own&&actor==Hero,companion=own&&actor==Companion;
            bool medical=hero&&OwnPhysicalActorV1(s,grant,Companion);
            var items=own?ProjectItems(s,grant).ToArray():Array.Empty<ExpeditionOwnedItem>();
            Command Make(CommandKind kind,string target,bool inventory=false,string destination="",string guidance=null)
                =>new Command("hc1.temporary",actor,s.Revision,kind,target,
                    inventory:inventory?new InventoryRequest(new RuleQuantity(1),destination,HandlingKind.Pickup):null,
                    guidance:guidance==null?null:new GuidanceChoice(guidance));
            string[] Target(CommandKind kind,bool visible,string id)
                =>visible&&id!=null&&KnownTarget(s,seat,Make(kind,id))?new[]{id}:Array.Empty<string>();
            ExpeditionCostDescriptionV1 Cost(string key,ExpeditionCostKindV1 kind,ExpeditionCostTriggerV1 trigger,
                ExpeditionValueV1 amount,params string[] references)=>new ExpeditionCostDescriptionV1(key,kind,trigger,amount,references);
            ExpeditionCostDescriptionV1 Duration(string key,int seconds,params string[] references)
                =>Cost(key,ExpeditionCostKindV1.ReservedWorkDuration,ExpeditionCostTriggerV1.NativeCareReservation,
                    ExpeditionValueV1.OfTime(new RuleTime(seconds)),references);
            ExpeditionCostDescriptionV1 Zero()=>Cost("care.immediate-time",ExpeditionCostKindV1.ImmediateElapsedTime,
                ExpeditionCostTriggerV1.Request,ExpeditionValueV1.OfTime(new RuleTime(0)));
            ExpeditionCostDescriptionV1 Action()=>Cost("care.action",ExpeditionCostKindV1.Action,
                ExpeditionCostTriggerV1.NativeActionExecution,ExpeditionValueV1.OfInteger(1),"Command.Actor");
            ExpeditionConditionalObligationV1 Obligation(string key,ExpeditionObligationConditionV1 condition,
                ExpeditionObligationConsequenceV1 consequence,params string[] references)
                =>new ExpeditionConditionalObligationV1(key,ExpeditionDiagnosticStageV1.NativeContinuation,condition,consequence,references);
            void Add(CommandKind kind,string variant,int ordinal,bool supported,string[] targets,
                ExpeditionCostDescriptionV1[] costs,ExpeditionConditionalObligationV1[] obligations,
                bool inventory=false,string unit=null,string[] destinations=null,string[] guidance=null,
                string[] exampleTargets=null,bool unavailable=false)
            {
                if(!selected.Contains(kind))return;
                destinations??=new[]{""};
                var parameters=CatalogCommonV1(kind,actor,s.Revision,targets);
                parameters.Add(CatalogIntegerV1("Command.X",0));parameters.Add(CatalogIntegerV1("Command.Y",0));
                parameters.Add(CatalogCodesV1("Command.OverwatchRider",typeof(OverwatchRider).FullName,
                    new[]{ExpeditionValueV1.OfOverwatchRiderV1(OverwatchRider.None)}));
                if(inventory) {
                    var amount=unit==null?ExpeditionValueV1.OfQuantity(new RuleQuantity(1),ExpeditionQuantityDimensionV1.CommandScalar)
                        :ExpeditionValueV1.OfQuantity(new RuleQuantity(1),unit);
                    parameters.Add(new ExpeditionParameterDomainV1("Command.Inventory.Amount",ExpeditionValueKindV1.Quantity,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,new[]{amount},
                        unit:unit,dimension:unit==null?ExpeditionQuantityDimensionV1.CommandScalar:(ExpeditionQuantityDimensionV1?)null));
                    parameters.Add(CatalogIdentityV1("Command.Inventory.Destination",destinations));
                    parameters.Add(CatalogCodesV1("Command.Inventory.Handling",nameof(HandlingKind),
                        new[]{ExpeditionValueV1.OfHandlingKind(HandlingKind.Pickup)},ExpeditionParameterRequirementV1.Required));
                }
                if(guidance!=null)parameters.Add(CatalogIdentityV1("Command.Guidance.EffectId",guidance));
                var recipes=(exampleTargets??targets).SelectMany(t=>destinations.SelectMany(d=>(guidance??new string[]{null})
                    .Select(g=>Make(kind,t,inventory,d,g)))).ToArray();
                Array.Sort(recipes,CommandCanonicalOrderV1.Compare);
                var unique=new List<Command>();foreach(var c in recipes)
                    if(unique.Count==0||CommandCanonicalOrderV1.Compare(unique[unique.Count-1],c)!=0)unique.Add(c);
                var commands=unique.Select((c,i)=>CatalogReidentifyV1(c,ids.Allocate(s.Revision,kind,ordinal,i))).ToArray();
                var present=new List<string>();if(inventory)present.Add("Command.Inventory");if(guidance!=null)present.Add("Command.Guidance");
                costs=supported&&!unavailable?costs:Array.Empty<ExpeditionCostDescriptionV1>();
                result.Add(new CommandDescriptionDraftV1 {Kind=kind,Variant=variant,Ordinal=ordinal,
                    Support=!supported?ExpeditionOperationSupportV1.NotSelected:unavailable?ExpeditionOperationSupportV1.NativeUnavailable:ExpeditionOperationSupportV1.Selected,
                    Parameters=parameters.ToArray(),Costs=costs,Obligations=supported&&!unavailable?obligations:Array.Empty<ExpeditionConditionalObligationV1>(),
                    Examples=commands,ExampleCosts=commands.Select(c=>costs).ToArray(),Present=present.ToArray(),
                    Absent=FerryEmptyCatalogPayloadsV1.Where(p=>!present.Contains(p)).Append("Command.GetConsecrateRequest()").ToArray()});
            }
            var none=Array.Empty<ExpeditionConditionalObligationV1>();
            string vial=ConnectedVialRules.SelectedId(s);
            var doseTargets=items.Where(i=>s.AlchemyDoses.Any(d=>d.Id==i.Id&&grant.MayUseInventory(d.OwnerId)&&grant.Controls(d.CustodianId))
                &&KnownTarget(s,seat,Make(CommandKind.UseAlchemyDose,i.Id,true,actor))).Select(i=>i.Id).OrderBy(i=>i,StringComparer.Ordinal).ToArray();
            var doseCosts=new[]{Action(),Cost("dose.consumed",ExpeditionCostKindV1.ConsumedInventory,ExpeditionCostTriggerV1.NativeDoseUse,
                null,"Command.Target","Command.Inventory.Amount"),Zero()};
            var doseObligations=new[]{Obligation("dose.native-healing",ExpeditionObligationConditionV1.NativeDoseUse,
                ExpeditionObligationConsequenceV1.RequiresActualHealingRollAndRecipientCap,"Command.Inventory.Destination")};
            Add(CommandKind.UseAlchemyDose,"dose.bench",0,true,doseTargets.Where(id=>id!=vial).ToArray(),doseCosts,doseObligations,
                inventory:true,destinations:own?Party.Where(id=>OwnPhysicalActorV1(s,grant,id)).OrderBy(id=>id,StringComparer.Ordinal).ToArray():Array.Empty<string>());
            bool selectedVial=s.ConnectedCarriedVial||s.ConnectedStowedVial||s.ConnectedTacticalVial||s.ConnectedCompanionDose;
            Add(CommandKind.UseAlchemyDose,"dose.selected-held",1,selectedVial,hero&&selectedVial?doseTargets.Where(id=>id==vial).ToArray():Array.Empty<string>(),
                doseCosts,doseObligations,inventory:true,destinations:hero?Party.Where(id=>id==Hero||s.ConnectedCompanionDose&&id==Companion)
                    .Where(id=>OwnPhysicalActorV1(s,grant,id)).OrderBy(id=>id,StringComparer.Ordinal).ToArray():Array.Empty<string>());

            var preserve=Make(CommandKind.StartHarvestPreservationTreatment,s.BloodSpecimen?.LotId??"",true);
            string[] specimen=companion&&OwnPreservationRequestV1(s,preserve,grant)?new[]{preserve.Target}:Array.Empty<string>();
            Add(CommandKind.StartHarvestPreservationTreatment,"blood.preserve",0,s.BloodSpecimen!=null,specimen,new[]{
                Cost("preservation.specimen",ExpeditionCostKindV1.ReservedInventory,ExpeditionCostTriggerV1.NativeCareReservation,
                    ExpeditionValueV1.OfQuantity(new RuleQuantity(1),"drop-black_blood_sample"),"Command.Target"),
                Cost("preservation.supply",ExpeditionCostKindV1.ReservedInventory,ExpeditionCostTriggerV1.NativeCareReservation,
                    ExpeditionValueV1.OfQuantity(new RuleQuantity(1,2),"mass-pound")),Duration("preservation.worker",1800,"Command.Actor"),Zero()},
                new[]{Obligation("preservation.completion",ExpeditionObligationConditionV1.NativeHarvestPreservationInterval,
                    ExpeditionObligationConsequenceV1.RequiresNativeTreatmentCheckAndSettlement)},inventory:true,unit:"drop-black_blood_sample");

            bool stabilization=s.ConnectedCompanionStabilization||s.ConnectedClericCasting;
            var patient=Target(CommandKind.StabilizeCompanion,medical&&stabilization,Companion);
            var medicine=new[]{Obligation("stabilize.check",ExpeditionObligationConditionV1.NativeStabilization,
                ExpeditionObligationConsequenceV1.RequiresMedicineCheckAndConditionalStableRecovery)};
            Add(CommandKind.StabilizeCompanion,"care.stabilize-plain",0,stabilization,patient,new[]{Action(),Zero()},medicine);
            // Guidance is an own-recipient observation. Turn/access restrictions belong to assessment.
            var guidance=medical&&s.ConnectedClericCasting?s.SpellEffects.Where(e=>e.Present&&e.SpellId=="guidance"&&e.TargetId==Hero&&e.ExpiresAt>s.RuleClock)
                .Select(e=>e.Id).OrderBy(id=>id,StringComparer.Ordinal).ToArray():Array.Empty<string>();
            Add(CommandKind.StabilizeCompanion,"care.stabilize-guidance",1,s.ConnectedClericCasting,patient,
                new[]{Action(),Cost("stabilize.guidance",ExpeditionCostKindV1.GuidanceEffect,ExpeditionCostTriggerV1.NativeMedicineCheck,
                    ExpeditionValueV1.OfInteger(1),"Command.Guidance.EffectId"),Zero()},medicine,guidance:guidance);

            var woundTarget=Target(CommandKind.StartWoundTreatment,medical&&s.ConnectedWoundTreatment,Companion);
            // These are fixed source roles, not selectors or observations of a particular basket's remaining stock.
            var woundCosts=new List<ExpeditionCostDescriptionV1>{Duration("wound.healer",28800,"Command.Actor"),
                Duration("wound.patient",28800,"Command.Target"),Cost("wound.kit",ExpeditionCostKindV1.ReservedInventory,
                    ExpeditionCostTriggerV1.NativeCareReservation,ExpeditionValueV1.OfQuantity(new RuleQuantity(1),"medical-kit")),Zero()};
            var roles=new[]{"food","water-a","water-b","oil","sundries"};
            var stock=WoundTreatmentStation.Stock(0).ToArray();
            for(int i=0;i<stock.Length;i++)woundCosts.Add(Cost("wound."+roles[i],ExpeditionCostKindV1.ConsumedInventory,
                ExpeditionCostTriggerV1.NativeTreatmentStart,ExpeditionValueV1.OfQuantity(stock[i].Amount,stock[i].UnitId)));
            Add(CommandKind.StartWoundTreatment,"care.wound-start",0,s.ConnectedWoundTreatment,woundTarget,woundCosts.ToArray(),
                new[]{Obligation("wound.completion",ExpeditionObligationConditionV1.NativeWoundTreatmentInterval,ExpeditionObligationConsequenceV1.MayReachDueCheckOrEndBeforeIt)});
            var interruption=new[]{Obligation("care.interruption",ExpeditionObligationConditionV1.NativeCareInterruption,
                ExpeditionObligationConsequenceV1.RetainSpentResourcesAndElapsedTimeReleaseFutureClaims)};
            Add(CommandKind.InterruptWoundTreatment,"care.wound-interrupt",0,s.ConnectedWoundTreatment,woundTarget,new[]{Zero()},interruption);
            Add(CommandKind.ConsumeDecay,"care.consume-decay",0,s.ConnectedConsumeDecay,
                Target(CommandKind.ConsumeDecay,hero&&s.ConnectedConsumeDecay,ConsumeDecaySite.Id),new[]{Action(),Zero()},
                new[]{Obligation("decay.temporary-hp",ExpeditionObligationConditionV1.NativeConsumeDecay,
                    ExpeditionObligationConsequenceV1.NativeTemporaryHpStrongestOnly)});

            var shortView=hero&&s.ConnectedShortRest?new ExpeditionShortRestView(s):null;
            var shortCosts=new[]{Duration("rest.short.worker",3600,"Command.Actor"),Zero()};
            var shortObligations=new[]{Obligation("rest.short.completion",ExpeditionObligationConditionV1.NativeShortRest,
                ExpeditionObligationConsequenceV1.RequiresUninterruptedHourAndNativeBenefitEligibility)};
            Add(CommandKind.BeginShortRest,"rest.short",0,s.ConnectedShortRest,
                Target(CommandKind.BeginShortRest,shortView!=null,ShortRestBerth.Id),shortCosts,shortObligations);
            Add(CommandKind.BeginShortRest,"rest.short-cleric-candidate",1,s.ConnectedClericRp,
                Target(CommandKind.BeginShortRest,hero&&s.ConnectedClericRp,ShortRestBerth.Id),Array.Empty<ExpeditionCostDescriptionV1>(),none,unavailable:true);
            Add(CommandKind.InterruptShortRest,"rest.short-interrupt",0,s.ConnectedShortRest,
                shortView?.Intervals.Where(r=>r.ActorId==actor).Select(r=>r.Id).OrderBy(id=>id,StringComparer.Ordinal).ToArray()??Array.Empty<string>(),
                new[]{Zero()},interruption,exampleTargets:shortView==null||shortView.ActiveIntervalId==""?Array.Empty<string>():new[]{shortView.ActiveIntervalId});
            var mutations=hero&&s.ConnectedFleshWarden?new ExpeditionMutationView(s).EligibleMutations:Array.Empty<string>();
            var mutationTargets=new[]{FleshWardenProfile.FleshWarden,FleshWardenProfile.SpinalBuffer};
            var mutationKeys=new[]{"rest.mutation-flesh-warden","rest.mutation-spinal-buffer"};
            for(int i=0;i<2;i++)Add(CommandKind.BeginMutationShortRest,mutationKeys[i],i,s.ConnectedFleshWarden,
                mutations.Where(id=>id==mutationTargets[i]).ToArray(),shortCosts,shortObligations.Concat(new[]{
                    Obligation("rest.mutation.completion",ExpeditionObligationConditionV1.NativeMutationRest,
                        ExpeditionObligationConsequenceV1.ApplySelectedMutationOnlyOnCompletedRest,"Command.Target")}).ToArray());
            var longView=companion&&s.ConnectedClericLongRest?new ExpeditionClericLongRestView(s,grant):null;
            Add(CommandKind.BeginLongRest,"rest.long",0,s.ConnectedClericLongRest,
                Target(CommandKind.BeginLongRest,longView!=null,ClericLongRestProfile.SiteId),new[]{Duration("rest.long.worker",28800,"Command.Actor"),Zero()},
                new[]{Obligation("rest.long.completion",ExpeditionObligationConditionV1.NativeLongRest,
                    ExpeditionObligationConsequenceV1.RequiresUninterruptedIntervalAndSeparateBenefitEligibility)});
            Add(CommandKind.InterruptLongRest,"rest.long-interrupt",0,s.ConnectedClericLongRest,
                longView?.Attempts.Where(r=>r.ActorId==actor).Select(r=>r.Id).OrderBy(id=>id,StringComparer.Ordinal).ToArray()??Array.Empty<string>(),
                new[]{Zero()},interruption,exampleTargets:longView==null||longView.ActiveIntervalId==""?Array.Empty<string>():new[]{longView.ActiveIntervalId});
            // The owning native selector enforces a single current offer; never union later offers or choose a point for the player.
            var offer=longView?.RecoveryOffers.SingleOrDefault(o=>o.Pending&&o.ActorId==actor);
            Add(CommandKind.ResolveExpeditionStrainRecovery,"rest.strain-point",0,s.ConnectedClericLongRest,
                offer?.PointIds.OrderBy(id=>id,StringComparer.Ordinal).ToArray()??Array.Empty<string>(),new[]{Zero()},
                new[]{Obligation("rest.recovery.continuation",ExpeditionObligationConditionV1.NativeStrainRecoveryChoice,
                    ExpeditionObligationConsequenceV1.MayStopOrSuspendBeforeRequestedTarget,"Command.Target")});
            return result;
        }
    }
}
#endif
