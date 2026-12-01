#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static readonly CommandKind[] ExplorationCatalogKindsV1={CommandKind.BeginWorldStep,CommandKind.SuspendWorldStep,
            CommandKind.ResumeWorldStep,CommandKind.BeginReinforcementApproach,CommandKind.Hide,CommandKind.Search,
            CommandKind.CancelExplorationHide,CommandKind.CancelExplorationSearch};
        private static readonly string[] ObservationCatalogPayloadsV1={"Command.Inventory","Command.Combat","Command.Advancement","Command.Ranged",
            "Command.SuppressionFire","Command.DefensiveFormation","Command.ExpeditionAssignment","Command.HarvestSelection","Command.MiningSelection",
            "Command.ProspectingExposure","Command.RouteMappingWork","Command.IntimidatingPresence","Command.Guidance","Command.SanctuaryResponse"};
        private static readonly ExpeditionConditionalObligationV1[] CatalogTravelObligationsV1={
            new ExpeditionConditionalObligationV1("travel.future_progress",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativePartialTraversal,ExpeditionObligationConsequenceV1.ProgressRequiresNativeClockAndAllowance)};
        private static readonly ExpeditionConditionalObligationV1[] CatalogObservationObligationsV1={
            new ExpeditionConditionalObligationV1("observation.due_check",ExpeditionDiagnosticStageV1.NativeContinuation,
                ExpeditionObligationConditionV1.NativeOrdinaryObservationAttempt,ExpeditionObligationConsequenceV1.MayReachDueCheckOrEndBeforeIt)};

        // Invoked only inside the session's owning read scope. These are public candidate
        // domains; native assessment, rather than hidden-state pruning, decides availability.
        private List<CommandDescriptionDraftV1> BuildExplorationCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,
            Authority grant,CommandKind[] selected,ConnectedCommandExampleIdsV1 ids)
        {
            var result=new List<CommandDescriptionDraftV1>();
            bool own=seat==ExpeditionSeat.Player&&Party.Contains(actor)&&grant.Controls(actor)&&s.Actors.Any(a=>a.Id==actor);
            bool declared=s.DeclaredGeometry!=null;
            var edge=own?s.WorldTraversals.SingleOrDefault(e=>e.ActorId==actor):null;
            var deltas=new[]{new CombatCell(-1,0),new CombatCell(0,-1),new CombatCell(0,1),new CombatCell(1,0)};
            string turn=own&&s.ConnectedFrightened&&s.InventoryCombat&&s.Encounter.CurrentActor==actor?s.Encounter.CurrentTurnId:null;
            string[] Effects()=>turn!=null&&s.ConnectedClericCasting?s.SpellEffects.Where(e=>e.Present&&e.SpellId=="guidance"
                &&e.TargetId==actor&&e.ExpiresAt>s.RuleClock).Select(e=>e.Id).OrderBy(id=>id,StringComparer.Ordinal).ToArray():Array.Empty<string>();
            string[] Token(string token)=>token==null?Array.Empty<string>():new[]{token};
            Command Make(CommandKind kind,string target="",int x=0,int y=0,string guidance=null)
                =>new Command("hc1.temporary",actor,s.Revision,kind,target,x,y,guidance:guidance==null?null:new GuidanceChoice(guidance));
            ExpeditionCostDescriptionV1[] DashCost(bool running)=>running?new[]{new ExpeditionCostDescriptionV1("dash.native-action",
                ExpeditionCostKindV1.Action,ExpeditionCostTriggerV1.NativeDashPayment,policy.WorldDashDescriptionPaymentV1(s,actor))}:Array.Empty<ExpeditionCostDescriptionV1>();
            void Add(CommandKind kind,string variant,int ordinal,string[] targets,IEnumerable<Command> recipes,
                ExpeditionOperationSupportV1 support=ExpeditionOperationSupportV1.Selected,
                ExpeditionCostDescriptionV1[] costs=null,IEnumerable<ExpeditionConditionalObligationV1> obligations=null,
                bool cardinal=false,bool search=false,bool guidance=false,string[] effects=null)
            {
                var parameters=CatalogCommonV1(kind,actor,s.Revision,targets);
                foreach(string axis in new[]{"Command.X","Command.Y"}) {
                    if(cardinal)parameters.Add(new ExpeditionParameterDomainV1(axis,ExpeditionValueKindV1.Integer,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.FiniteComplete,
                        new[]{-1,0,1}.Select(ExpeditionValueV1.OfInteger),width:ExpeditionIntegerWidthV1.Int32,
                        constraints:new[]{"world.cardinal-delta-pair","world.checked-destination-and-native-geometry"}));
                    else if(search)parameters.Add(new ExpeditionParameterDomainV1(axis,ExpeditionValueKindV1.Integer,
                        ExpeditionParameterRequirementV1.Required,ExpeditionDomainKindV1.Constrained,
                        lower:ExpeditionValueV1.OfInteger(0),upper:ExpeditionValueV1.OfInteger(axis=="Command.X"?s.ObservationMapWidth:s.ObservationMapHeight),
                        upperInclusive:false,width:ExpeditionIntegerWidthV1.Int32,constraints:new[]{"search.public-map-and-own-range-pair"}));
                    else parameters.Add(CatalogIntegerV1(axis,0));
                }
                bool declaredTravel=declared&&(kind==CommandKind.BeginWorldStep||kind==CommandKind.SuspendWorldStep||kind==CommandKind.ResumeWorldStep);
                bool observation=ObservationFactsKindV1(kind);
                if(declaredTravel||observation)parameters.Add(CatalogCodesV1("Command.OverwatchRider",typeof(OverwatchRider).FullName,
                    new[]{ExpeditionValueV1.OfOverwatchRiderV1(OverwatchRider.None)}));
                if(guidance)parameters.Add(CatalogIdentityV1("Command.Guidance.EffectId",effects??Array.Empty<string>()));
                var commands=recipes.ToArray();Array.Sort(commands,CommandCanonicalOrderV1.Compare);
                var unique=new List<Command>();foreach(var c in commands)
                    if(unique.Count==0||CommandCanonicalOrderV1.Compare(unique[unique.Count-1],c)!=0)unique.Add(c);
                commands=unique.Select((c,i)=>CatalogReidentifyV1(c,ids.Allocate(s.Revision,kind,ordinal,i))).ToArray();
                var known=costs??Array.Empty<ExpeditionCostDescriptionV1>();
                ExpeditionCostDescriptionV1[] ExampleCosts(Command c) {
                    if(!cardinal||support!=ExpeditionOperationSupportV1.Selected)return known;
                    long? full=policy.WorldStepDescriptionCostV1(s,actor,c.X,c.Y);
                    return known.Where(k=>k.Key!="world.full-edge-cost").Append(new ExpeditionCostDescriptionV1("world.full-edge-cost",
                        ExpeditionCostKindV1.MovementFeet,ExpeditionCostTriggerV1.NativeWorldEdgeProgress,
                        full.HasValue?ExpeditionValueV1.OfQuantity(new RuleQuantity(full.Value),ExpeditionQuantityDimensionV1.DistanceFeet):null,
                        "Command.X","Command.Y")).ToArray();
                }
                result.Add(new CommandDescriptionDraftV1{Kind=kind,Variant=variant,Ordinal=ordinal,Support=support,Parameters=parameters.ToArray(),
                    Costs=known,Obligations=(obligations??Array.Empty<ExpeditionConditionalObligationV1>()).ToArray(),Examples=commands,
                    ExampleCosts=commands.Select(ExampleCosts).ToArray(),
                    Absent=(declaredTravel?FerryEmptyCatalogPayloadsV1:observation?ObservationCatalogPayloadsV1:EmptyCatalogPayloadsV1).Where(p=>!guidance||p!="Command.Guidance").ToArray(),
                    Present=guidance?new[]{"Command.Guidance"}:Array.Empty<string>()});
            }
            foreach(var kind in selected.Where(ExplorationCatalogKindsV1.Contains)) {
                if(kind==CommandKind.BeginWorldStep)for(int i=0;i<3;i++) {
                    bool run=i!=0;bool context=own&&(i==0||i==1&&declared||i==2&&!declared);
                    bool supported=i==0||i==1&&declared;
                    var costs=!supported?Array.Empty<ExpeditionCostDescriptionV1>():DashCost(run).Append(new ExpeditionCostDescriptionV1("world.full-edge-cost",
                        ExpeditionCostKindV1.MovementFeet,ExpeditionCostTriggerV1.NativeWorldEdgeProgress,parameters:new[]{"Command.X","Command.Y"})).ToArray();
                    Add(kind,i==0?"world.walk":i==1?"world.run-declared":"world.run-predeclared",i,new[]{run?"run":"walk"},
                        context?deltas.Select(d=>Make(kind,run?"run":"walk",d.X,d.Y)):Array.Empty<Command>(),
                        !supported?ExpeditionOperationSupportV1.NotSelected:ExpeditionOperationSupportV1.Selected,costs,
                        !supported?null:run?DashObligationsV1.Concat(CatalogTravelObligationsV1):CatalogTravelObligationsV1,cardinal:true);
                }
                else if(kind==CommandKind.SuspendWorldStep||kind==CommandKind.ResumeWorldStep) {
                    bool suspend=kind==CommandKind.SuspendWorldStep;
                    for(int i=0;i<(suspend?1:2);i++) {
                        bool context=edge!=null&&(suspend?edge.Status!=WorldTraversalStatus.Suspended:
                            i==0?edge.Status==WorldTraversalStatus.Suspended:edge.Running&&edge.Status==WorldTraversalStatus.WaitingForRefresh
                                &&TestOnlySharedWorldPolicy.WorldOffCalendarDescriptionV1(s,actor));
                        Add(kind,suspend?"world.suspend":i==0?"world.resume-suspended":"world.resume-waiting-running-activity",i,new[]{""},
                            context?new[]{Make(kind)}:Array.Empty<Command>(),costs:suspend?null:DashCost(edge?.Running==true),
                            obligations:suspend?CatalogTravelObligationsV1:DashObligationsV1.Concat(CatalogTravelObligationsV1));
                    }
                } else if(kind==CommandKind.BeginReinforcementApproach) {
                    var d=s.Reinforcement?.Definition;var target=own&&actor==Companion&&d?.CompanionId==actor&&d.ControllerId==grant.Principal?Token(d.Id):Array.Empty<string>();
                    Add(kind,"reinforcement.begin",0,target,target.Select(t=>Make(kind,t)),obligations:new[]{
                        new ExpeditionConditionalObligationV1("reinforcement.end_round_admission",ExpeditionDiagnosticStageV1.NativeContinuation,
                            ExpeditionObligationConditionV1.NativeReinforcementArrival,ExpeditionObligationConsequenceV1.AdmissionRequiresNativeEndRoundChecks)}.Concat(CatalogTravelObligationsV1));
                } else if(kind==CommandKind.CancelExplorationHide||kind==CommandKind.CancelExplorationSearch) {
                    bool hide=kind==CommandKind.CancelExplorationHide;
                    var target=Token(own&&(hide?actor==Hero&&s.ExplorationHide?.Definition.HiderId==actor:actor==Companion&&s.ExplorationSearch?.Definition.SearcherId==actor)
                        ?hide?s.ExplorationHide?.Pending?.Id:s.ExplorationSearch?.Pending?.Id:null);
                    Add(kind,hide?"hide.cancel":"search.cancel",0,target,target.Select(t=>Make(kind,t)));
                } else {
                    bool hide=kind==CommandKind.Hide;
                    bool ordinary=own&&OrdinaryObservationOpen(s)&&(hide?actor==Hero&&s.ExplorationHide?.Definition.HiderId==actor:
                        actor==Companion&&s.ExplorationSearch?.Definition.SearcherId==actor);
                    string start=ordinary?(hide?HideStartToken(s):SearchStartToken(s)):null;
                    for(int i=0;i<3;i++) {
                        bool guided=i==2;bool supported=i==0?ConnectedExplorationObservation.IsSelected(s):s.ConnectedFrightened&&(!guided||s.ConnectedClericCasting);
                        var target=Token(i==0?start:turn);var effects=guided?Effects():Array.Empty<string>();
                        var cells=hide?new[]{new CombatCell(0,0)}:target.Length==0?Array.Empty<CombatCell>():
                            TestOnlySharedWorldPolicy.SearchDescriptionCellsV1(s,actor,i==0).ToArray();
                        var recipes=target.SelectMany(t=>cells.SelectMany(c=>(guided?effects:new string[]{null}).Select(e=>Make(kind,t,c.X,c.Y,e))));
                        var costs=new List<ExpeditionCostDescriptionV1>{new ExpeditionCostDescriptionV1("observation.native-action",ExpeditionCostKindV1.Action,
                            ExpeditionCostTriggerV1.NativeActionExecution,ExpeditionValueV1.OfInteger(1))};
                        if(i==0) {
                            RuleTime? due=null;
                            if(start!=null)due=hide?s.WorldSchedule.Start(checked(s.WorldIntervals.Single(a=>a.ActorId==actor).LastStart+s.WorldSchedule.Order.Count)):
                                WorldActivityIntervalRecord.EndAt(s.WorldSchedule,s.WorldActivityIntervals.Single(a=>a.ActorId==actor).IntervalIndex);
                            costs.Add(new ExpeditionCostDescriptionV1("observation.remaining-wait",ExpeditionCostKindV1.PendingProcedureWait,
                                ExpeditionCostTriggerV1.NativeProcedureDue,due.HasValue?ExpeditionValueV1.OfTime(CampGreens.Subtract(due.Value,s.RuleClock)):null));
                        }
                        Add(kind,(hide?"hide.":"search.")+(i==0?"ordinary":i==1?"tactical-decline":"tactical-guidance"),i,target,recipes,
                            support:supported?ExpeditionOperationSupportV1.Selected:ExpeditionOperationSupportV1.NotSelected,
                            costs:supported?costs.ToArray():null,obligations:supported&&i==0?CatalogObservationObligationsV1:null,search:!hide,guidance:guided,effects:effects);
                    }
                }
            }
            return result;
        }
    }
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal static bool WorldOffCalendarDescriptionV1(Snapshot s,string actor)=>IsOffCalendarActivity(s,actor);
        internal ExpeditionValueV1 WorldDashDescriptionPaymentV1(Snapshot s,string actor)
        {
            bool? paid=WorldTiming.ForActor(s,actor)!=null?s.WorldIntervals.SingleOrDefault(a=>a.ActorId==actor)?.DashPaid:
                IsOffCalendarActivity(s,actor)?s.WorldActivityIntervals.SingleOrDefault(a=>a.ActorId==actor)?.DashPaid:null;
            return paid.HasValue?ExpeditionValueV1.OfInteger(paid.Value?0:1):null;
        }
        internal long? WorldStepDescriptionCostV1(Snapshot s,string actor,int dx,int dy)
        {
            var a=s.Actors.SingleOrDefault(x=>x.Id==actor);if(a==null)return null;
            try {
                int x=checked(a.X+dx),y=checked(a.Y+dy);
                if(!WorldWalkable(s,x,y))return null;
                return checked(CostPerFoot(s,actor,x,y)*5);
            } catch(OverflowException) {return null;}
        }
        internal static IEnumerable<CombatCell> SearchDescriptionCellsV1(Snapshot s,string actor,bool ordinary)
        {
            var profile=s.ObservationProfiles.SingleOrDefault(p=>p.ActorId==actor);if(profile==null)yield break;
            var origin=ordinary?SearchPoint(s.ExplorationSearch.Definition.Anchor):ObservationGeometry.Position(s,actor);
            for(int y=0;y<s.ObservationMapHeight;y++)for(int x=0;x<s.ObservationMapWidth;x++)
                if(WithinRange(origin,new ObservationPoint(new RuleQuantity(x),new RuleQuantity(y)),profile.SearchRangeFeet))yield return new CombatCell(x,y);
        }
    }
}
#endif
