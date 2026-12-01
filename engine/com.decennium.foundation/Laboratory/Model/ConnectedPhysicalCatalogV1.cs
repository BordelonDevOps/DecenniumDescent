#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly CommandKind[] PhysicalCatalogKindsV1={CommandKind.HandlePortableEquipment,
            CommandKind.OpenPortableContainer,CommandKind.ClosePortableContainer,CommandKind.EquipPortableItem,
            CommandKind.RemovePortableItem,CommandKind.HandleVessel};

        // Candidate identity comes from the owning public view, not native eligibility.
        // In particular, vessel location, contents and pending use never prune Flask choices.
        private List<CommandDescriptionDraftV1> BuildPhysicalCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,
            Authority grant,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            bool own=seat==ExpeditionSeat.Player&&Party.Contains(actor)&&OwnPhysicalActorV1(s,grant,actor);
            var items=own?ProjectItems(s,grant).ToArray():Array.Empty<ExpeditionOwnedItem>();
            Command Make(CommandKind kind,string target,HandlingKind? handling=null,string destination="")
                =>new Command("hc1.temporary",actor,s.Revision,kind,target,
                    inventory:handling.HasValue?new InventoryRequest(new RuleQuantity(1),destination,handling.Value):null);
            string[] Portable(CommandKind kind)=>items.Where(i=>s.PortableEquipment.Any(p=>p.Id==i.Id)
                &&KnownTarget(s,seat,Make(kind,i.Id,kind==CommandKind.HandlePortableEquipment?HandlingKind.Pickup:(HandlingKind?)null)))
                .Select(i=>i.Id).OrderBy(i=>i,StringComparer.Ordinal).ToArray();
            string[] Focus(CommandKind kind)=>own&&s.ConnectedClericCasting?Portable(kind).Where(id=>id==SpellCastingProfile.FocusId
                &&s.PortableEquipment.Single(i=>i.Id==id).CustodianId==actor).ToArray():Array.Empty<string>();
            string[] recipients=own?Party.Where(id=>id!=actor&&OwnPhysicalActorV1(s,grant,id)).OrderBy(id=>id,StringComparer.Ordinal).ToArray():Array.Empty<string>();
            void Add(CommandKind kind,string variant,int ordinal,string[] targets,HandlingKind? handling=null,
                string[] destinations=null,bool supported=true,bool unavailable=false,bool ordinaryOnly=false)
            {
                if(!selected.Contains(kind))return;
                destinations??=new[]{""};
                var parameters=CatalogCommonV1(kind,actor,s.Revision,targets);
                parameters.Add(CatalogIntegerV1("Command.X",0));parameters.Add(CatalogIntegerV1("Command.Y",0));
                parameters.Add(CatalogCodesV1("Command.OverwatchRider",typeof(OverwatchRider).FullName,
                    new[]{ExpeditionValueV1.OfOverwatchRiderV1(OverwatchRider.None)}));
                if(handling.HasValue) {
                    parameters.Add(new ExpeditionParameterDomainV1("Command.Inventory.Amount",ExpeditionValueKindV1.Quantity,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,
                        new[]{ExpeditionValueV1.OfQuantity(new RuleQuantity(1),ExpeditionQuantityDimensionV1.CommandScalar)},
                        dimension:ExpeditionQuantityDimensionV1.CommandScalar));
                    parameters.Add(CatalogIdentityV1("Command.Inventory.Destination",destinations));
                    parameters.Add(CatalogCodesV1("Command.Inventory.Handling",nameof(HandlingKind),
                        new[]{ExpeditionValueV1.OfHandlingKind(handling.Value)},ExpeditionParameterRequirementV1.Required));
                }
                var recipes=targets.SelectMany(t=>destinations.Select(d=>Make(kind,t,handling,d))).ToArray();
                Array.Sort(recipes,CommandCanonicalOrderV1.Compare);
                var unique=new List<Command>();foreach(var c in recipes)
                    if(unique.Count==0||CommandCanonicalOrderV1.Compare(unique[unique.Count-1],c)!=0)unique.Add(c);
                var commands=unique.Select((c,i)=>CatalogReidentifyV1(c,ids.Allocate(s.Revision,kind,ordinal,i))).ToArray();
                var costs=new List<ExpeditionCostDescriptionV1>();var obligations=new List<ExpeditionConditionalObligationV1>();
                if(supported&&!unavailable) {
                    if(!s.InventoryCombat||ordinaryOnly) {
                        costs.Add(new ExpeditionCostDescriptionV1("handling.elapsed",ExpeditionCostKindV1.HandlingElapsedTime,
                            ExpeditionCostTriggerV1.NativeHandlingExecution,ExpeditionValueV1.OfTime(new RuleTime(1))));
                        obligations.Add(new ExpeditionConditionalObligationV1("handling.completed-time",ExpeditionDiagnosticStageV1.NativeContinuation,
                            ExpeditionObligationConditionV1.NativeOrdinaryHandling,ExpeditionObligationConsequenceV1.PhysicalChangeRequiresCompletedHandling));
                    } else {
                        costs.Add(new ExpeditionCostDescriptionV1("handling.interaction",ExpeditionCostKindV1.Interaction,
                            ExpeditionCostTriggerV1.NativeInteractionPayment,ExpeditionValueV1.OfInteger(1)));
                        costs.Add(new ExpeditionCostDescriptionV1("handling.second-interaction-action",ExpeditionCostKindV1.Action,
                            ExpeditionCostTriggerV1.NativeSecondInteractionPayment,ExpeditionValueV1.OfInteger(1)));
                        obligations.Add(new ExpeditionConditionalObligationV1("handling.second-interaction",ExpeditionDiagnosticStageV1.NativeContinuation,
                            ExpeditionObligationConditionV1.NativeTacticalInteraction,ExpeditionObligationConsequenceV1.SecondInteractionRequiresEligibleAction));
                    }
                }
                if(supported&&(kind==CommandKind.OpenPortableContainer||kind==CommandKind.ClosePortableContainer))
                    obligations.Add(new ExpeditionConditionalObligationV1("container.specimen-exposure",ExpeditionDiagnosticStageV1.NativeContinuation,
                        ExpeditionObligationConditionV1.NativeProtectedSpecimenContainerAccess,ExpeditionObligationConsequenceV1.PreserveNativeExposureCutoffAndAge));
                result.Add(new CommandDescriptionDraftV1 {Kind=kind,Variant=variant,Ordinal=ordinal,
                    Support=!supported?ExpeditionOperationSupportV1.NotSelected:unavailable?ExpeditionOperationSupportV1.NativeUnavailable:ExpeditionOperationSupportV1.Selected,
                    Parameters=parameters.ToArray(),Costs=costs.ToArray(),Obligations=obligations,Examples=commands,
                    ExampleCosts=commands.Select(c=>costs.ToArray()).ToArray(),
                    Absent=FerryEmptyCatalogPayloadsV1.Where(p=>!handling.HasValue||p!="Command.Inventory").Append("Command.GetConsecrateRequest()").ToArray(),
                    Present=handling.HasValue?new[]{"Command.Inventory"}:Array.Empty<string>()});
            }
            bool portable=policy.PortableDescriptionSelectedV1;
            var portableTargets=Portable(CommandKind.HandlePortableEquipment);
            Add(CommandKind.HandlePortableEquipment,"portable.pickup",0,portableTargets,HandlingKind.Pickup,supported:portable);
            Add(CommandKind.HandlePortableEquipment,"portable.drop",1,portableTargets,HandlingKind.Drop,supported:portable);
            Add(CommandKind.HandlePortableEquipment,"portable.retrieve",2,portableTargets,HandlingKind.Retrieve,supported:portable);
            string vial=ConnectedVialRules.SelectedId(s);
            Add(CommandKind.HandlePortableEquipment,"vial.stow",3,own&&actor==ConnectedVialRules.CarrierId&&s.ConnectedStowedVial
                    ?portableTargets.Where(id=>id==vial).ToArray():Array.Empty<string>(),HandlingKind.Stow,
                destinations:s.ConnectedStowedVial?portableTargets.Where(id=>id==ConnectedVialRules.PackId).ToArray():Array.Empty<string>(),
                supported:portable&&s.ConnectedStowedVial,ordinaryOnly:true);
            Add(CommandKind.HandlePortableEquipment,"focus.handover",4,Focus(CommandKind.HandlePortableEquipment),HandlingKind.Handover,
                destinations:recipients,supported:portable&&s.ConnectedClericCasting);
            var clubs=own&&s.ConnectedClericCasting&&actor==Companion?items.Where(i=>i.Id==SpellCastingProfile.CompanionClubId
                &&KnownTarget(s,seat,Make(CommandKind.HandlePortableEquipment,i.Id,HandlingKind.Pickup))).Select(i=>i.Id).ToArray():Array.Empty<string>();
            Add(CommandKind.HandlePortableEquipment,"cleric.club-pickup",5,clubs,HandlingKind.Pickup,
                supported:portable&&s.ConnectedClericCasting,ordinaryOnly:true);
            Add(CommandKind.OpenPortableContainer,"container.open",0,Portable(CommandKind.OpenPortableContainer),supported:portable);
            Add(CommandKind.ClosePortableContainer,"container.close",0,Portable(CommandKind.ClosePortableContainer),supported:portable);
            Add(CommandKind.EquipPortableItem,"focus.wear",0,Focus(CommandKind.EquipPortableItem),supported:portable&&s.ConnectedClericCasting);
            Add(CommandKind.RemovePortableItem,"focus.remove",0,Focus(CommandKind.RemovePortableItem),supported:portable&&s.ConnectedClericCasting);
            var flask=s.Vessels.SingleOrDefault(v=>v.Id==TestOnlyFillingPolicy.FlaskId);
            bool vessel=own&&s.ConnectedClericCasting&&flask!=null&&grant.MayUseInventory(flask.OwnerId)&&grant.Controls(flask.CustodianId)
                &&s.VesselContents.Where(v=>v.VesselId==flask.Id).All(v=>s.Work.Lots.Single(l=>l.Id==v.LotId).Amount==default
                    ||grant.MayUseInventory(s.InventoryLots.Single(l=>l.LotId==v.LotId).OwnerId));
            var vesselTargets=vessel?new[]{flask.Id}:Array.Empty<string>();
            var handlingKinds=new[]{HandlingKind.Pickup,HandlingKind.Drop,HandlingKind.Handover,HandlingKind.Retrieve,HandlingKind.Stow};
            var variants=new[]{"flask.pickup","flask.drop","flask.handover","flask.retrieve","flask.stow"};
            for(int i=0;i<variants.Length;i++)Add(CommandKind.HandleVessel,variants[i],i,vesselTargets,handlingKinds[i],
                destinations:i==2?recipients:new[]{""},supported:s.ConnectedClericCasting,unavailable:i>=3);
            return result;
        }
    }
}
#endif
