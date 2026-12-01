#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        // Frozen selected candidate census; not an admission grant. The selected host
        // intersection below remains authoritative. Missing composers are projection
        // failures, never evidence of an unsupported gameplay operation.
        private static readonly CommandKind[] RegisteredSeatCatalogKindsV1={
            CommandKind.SelectCombatStance,
            CommandKind.AttackClub,
            CommandKind.AttackCreatureFeature,
            CommandKind.TacticalStep,
            CommandKind.EndRegularTurn,
            CommandKind.EncounterDash,
            CommandKind.UseIntimidatingPresence,
            CommandKind.TearExposedSeal,
            CommandKind.RespondOpportunityAttack,
            CommandKind.ResolveKnockout,
            CommandKind.RespondPress,
            CommandKind.RespondSanctuary,
            CommandKind.BeginWorldStep,
            CommandKind.SuspendWorldStep,
            CommandKind.ResumeWorldStep,
            CommandKind.BeginReinforcementApproach,
            CommandKind.Hide,
            CommandKind.Search,
            CommandKind.CancelExplorationHide,
            CommandKind.CancelExplorationSearch,
            CommandKind.Interact,
            CommandKind.HandlePortableEquipment,
            CommandKind.OpenPortableContainer,
            CommandKind.ClosePortableContainer,
            CommandKind.HandleInventory,
            CommandKind.PortionInventory,
            CommandKind.EquipPortableItem,
            CommandKind.RemovePortableItem,
            CommandKind.HandleVessel,
            CommandKind.StartIntake,
            CommandKind.InterruptIntake,
            CommandKind.UseAlchemyDose,
            CommandKind.StartWaterFill,
            CommandKind.PauseWaterFill,
            CommandKind.ResumeWaterFill,
            CommandKind.CancelWaterFill,
            CommandKind.StartMining,
            CommandKind.PauseMining,
            CommandKind.ResumeMining,
            CommandKind.StartFormulaResearch,
            CommandKind.PauseFormulaWork,
            CommandKind.ResumeFormulaWork,
            CommandKind.CancelFormulaWork,
            CommandKind.StartManufacturing,
            CommandKind.PauseManufacturing,
            CommandKind.ResumeManufacturing,
            CommandKind.CancelManufacturing,
            CommandKind.ResolveManufacturingQuality,
            CommandKind.StartHarvestPreservationTreatment,
            CommandKind.StartHavenAppraisal,
            CommandKind.StartHavenSale,
            CommandKind.PurchaseHavenMeal,
            CommandKind.StartExpeditionBill,
            CommandKind.CloseExpeditionEpisode,
            CommandKind.StartNextCharterPlan,
            CommandKind.AcceptNextCharter,
            CommandKind.StartCharterAttempt,
            CommandKind.ObserveCharterApproach,
            CommandKind.StabilizeCompanion,
            CommandKind.StartWoundTreatment,
            CommandKind.InterruptWoundTreatment,
            CommandKind.ConsumeDecay,
            CommandKind.BeginShortRest,
            CommandKind.InterruptShortRest,
            CommandKind.BeginMutationShortRest,
            CommandKind.BeginLongRest,
            CommandKind.InterruptLongRest,
            CommandKind.ResolveExpeditionStrainRecovery,
            CommandKind.AwardCharacterMilestone,
            CommandKind.AdvanceCharacterLevel,
            CommandKind.AcquireEarnedSpell,
            CommandKind.CastKnownSpell,
            CommandKind.GroundCastingStrain,
            CommandKind.EndSpellConcentration,
            CommandKind.FocusDetectedAura,
            CommandKind.UseHealingRite,
            CommandKind.UseDivineInvocation,
            CommandKind.UseConsecrate
        };
        private static readonly CommandKind[] CombatCatalogKindsV1={CommandKind.SelectCombatStance,CommandKind.AttackClub,
            CommandKind.TacticalStep,CommandKind.EndRegularTurn,CommandKind.RespondOpportunityAttack,CommandKind.ResolveKnockout,CommandKind.RespondPress};
        private static readonly string[] EmptyCatalogPayloadsV1={"Command.Combat","Command.Inventory","Command.IntimidatingPresence","Command.Guidance","Command.SanctuaryResponse"};
        private sealed class CommandDescriptionDraftV1
        {
            internal CommandKind Kind;internal string Variant;internal int Ordinal;
            internal ExpeditionOperationSupportV1 Support;
            internal ExpeditionParameterDomainV1[] Parameters;
            internal ExpeditionCostDescriptionV1[] Costs;
            internal IReadOnlyList<ExpeditionConditionalObligationV1> Obligations;
            internal Command[] Examples;
            internal ExpeditionCostDescriptionV1[][] ExampleCosts;
            internal string[] Absent;internal string[] Present;
        }
        private static ExpeditionParameterDomainV1 CatalogIdentityV1(string path,IEnumerable<string> values,
            ExpeditionParameterRequirementV1 requirement=ExpeditionParameterRequirementV1.Required)
            =>new ExpeditionParameterDomainV1(path,ExpeditionValueKindV1.Identity,requirement,ExpeditionDomainKindV1.FiniteComplete,
                values.Select(ExpeditionValueV1.OfParameterIdentityV1));
        private static ExpeditionParameterDomainV1 CatalogIntegerV1(string path,int value)
            =>new ExpeditionParameterDomainV1(path,ExpeditionValueKindV1.Integer,ExpeditionParameterRequirementV1.Required,
                ExpeditionDomainKindV1.FiniteComplete,new[]{ExpeditionValueV1.OfInteger(value)},width:ExpeditionIntegerWidthV1.Int32);
        private static ExpeditionParameterDomainV1 CatalogBooleanV1(string path,bool value)
            =>new ExpeditionParameterDomainV1(path,ExpeditionValueKindV1.Boolean,ExpeditionParameterRequirementV1.Optional,
                ExpeditionDomainKindV1.FiniteComplete,new[]{ExpeditionValueV1.OfBoolean(value)});
        private static ExpeditionParameterDomainV1 CatalogCodesV1(string path,string family,IEnumerable<ExpeditionValueV1> values)
            =>new ExpeditionParameterDomainV1(path,ExpeditionValueKindV1.Code,ExpeditionParameterRequirementV1.Optional,
                ExpeditionDomainKindV1.FiniteComplete,values,codeFamily:family);
        private static List<ExpeditionParameterDomainV1> CatalogCommonV1(CommandKind kind,string actor,long revision,IEnumerable<string> targets)
            =>new List<ExpeditionParameterDomainV1>{
                new ExpeditionParameterDomainV1("Command.Id",ExpeditionValueKindV1.Identity,ExpeditionParameterRequirementV1.Required,
                    ExpeditionDomainKindV1.Constrained,constraints:new[]{"Command.Id.native-ascii-1-through-96","Command.Id.principal-scoped-retry"}),
                CatalogIdentityV1("Command.Actor",new[]{actor}),
                new ExpeditionParameterDomainV1("Command.ExpectedRevision",ExpeditionValueKindV1.Integer,ExpeditionParameterRequirementV1.Required,
                    ExpeditionDomainKindV1.Constrained,examples:new[]{ExpeditionValueV1.OfInteger(revision)},width:ExpeditionIntegerWidthV1.Int64,
                    constraints:new[]{"Command.ExpectedRevision.fresh-current-or-original-exact-retry"}),
                new ExpeditionParameterDomainV1("Command.Kind",ExpeditionValueKindV1.Code,ExpeditionParameterRequirementV1.Required,
                    ExpeditionDomainKindV1.FiniteComplete,new[]{ExpeditionValueV1.OfCommandKindV1(kind)},codeFamily:nameof(CommandKind)),
                CatalogIdentityV1("Command.Target",targets)
            };
        private static Command CatalogReidentifyV1(Command c,string id)
            =>new Command(id,c.Actor,c.ExpectedRevision,c.Kind,c.Target,c.X,c.Y,c.Inventory,c.Combat,c.Advancement,c.Ranged,c.OverwatchRider,
                c.SuppressionFire,c.DefensiveFormation,c.ExpeditionAssignment,c.HarvestSelection,c.MiningSelection,c.ProspectingExposure,
                c.RouteMappingWork,c.IntimidatingPresence,c.HealingRite,c.SpellCast,c.Guidance,c.SanctuaryResponse,c.DivineInvocation,c.GetConsecrateRequest());

        public ExpeditionCommandCatalogV1 DescribeCommandsV1(ExpeditionSeat seat,string actor,long expectedObservationRevision)
        {
            lock(gate) {
                var state=simulation.Capture();var grant=SeatGrant(seat);
                string profile=state.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1":state.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                bool authorized=grant!=null&&actor!=null&&grant.Controls(actor);
                if(!authorized)return new ExpeditionCommandCatalogV1(state.Revision,profile,"",ExpeditionCatalogDispositionV1.NotAuthorized,
                    diagnostic:new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission));
                if(expectedObservationRevision!=state.Revision)return new ExpeditionCommandCatalogV1(state.Revision,profile,actor,
                    ExpeditionCatalogDispositionV1.StaleObservation,diagnostic:new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation));
                var selected=RegisteredSeatCatalogKindsV1.Where(k=>ExposedCommand(state,seat,k)).ToArray();
                bool complete=selected.All(CombatCatalogKindsV1.Contains);
                bool read=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var conditions=ConditionResolutionScope.EnterRead(context,current);
                    return BuildCombatCatalogDraftsV1(current,seat,actor,grant,selected);
                },out List<CommandDescriptionDraftV1> drafts);
                if(!read)return new ExpeditionCommandCatalogV1(state.Revision,profile,actor,ExpeditionCatalogDispositionV1.ProjectionUnavailable,
                    diagnostic:new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection));
                // All assessments occur after the owning projection callback ends, under
                // the same gate. No seat helper recaptures state from inside that callback.
                var descriptions=drafts.OrderBy(d=>(int)d.Kind).ThenBy(d=>d.Ordinal).Select(d=>new ExpeditionCommandDescriptionV1(
                    d.Kind,d.Variant,d.Ordinal,ExpeditionDispatchRouteV1.Player,d.Support,d.Parameters,d.Costs,d.Obligations,
                    new[]{new ExpeditionPublicSourceV1(profile,ExpeditionSourceStatusV1.ExplicitFixture)},ExpeditionDomainKindV1.IllustrativeOnly,
                    d.Examples.Select((c,i)=>new ExpeditionCommandExampleV1(i,c,AssessCommandV1(seat,c,state.Revision),d.ExampleCosts[i])),d.Absent,d.Present)).ToArray();
                return new ExpeditionCommandCatalogV1(state.Revision,profile,actor,
                    complete?ExpeditionCatalogDispositionV1.Available:ExpeditionCatalogDispositionV1.ProjectionUnavailable,descriptions,
                    complete?null:new ExpeditionDiagnosticV1(ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection));
            }
        }
        private List<CommandDescriptionDraftV1> BuildCombatCatalogDraftsV1(Snapshot s,ExpeditionSeat seat,string actor,Authority grant,CommandKind[] selected)
        {
            var result=new List<CommandDescriptionDraftV1>();var ids=new ConnectedCommandExampleIdsV1(s.Receipts,grant.Principal);
            string acting=ActingActor(s,out var decision,out string decisionId);
            bool ownResponse=acting==actor&&(decision==ExpeditionDecisionKind.Knockout||decision==ExpeditionDecisionKind.Opportunity||decision==ExpeditionDecisionKind.Press);
            bool activeSeat=seat==ExpeditionSeat.Player||seat==ExpeditionSeat.FirstOpponent&&FirstEncounterActive(s)
                ||seat==ExpeditionSeat.RecoveryOpponent&&PostRecoveryProfile.Active(s)||seat==ExpeditionSeat.FerryOpponent&&FerryWraithProfile.Active(s);
            bool inRoster=activeSeat&&s.InventoryCombat&&s.Encounter.Order.Contains(actor);
            string turn=inRoster&&s.Encounter.CurrentActor==actor?s.Encounter.CurrentTurnId:null;
            string responseTurn=inRoster&&ownResponse?s.Encounter.CurrentTurnId:null;
            string[] targets=inRoster?s.Encounter.Order.Where(t=>t!=actor&&ObservationRules.CanSee(s,actor,t)).OrderBy(t=>t,StringComparer.Ordinal).ToArray():Array.Empty<string>();
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==actor);
            string[] clubs=life==null?Array.Empty<string>():s.Clubs.Where(x=>x.OwnerId==actor&&grant.MayUseInventory(x.OwnerId)
                &&x.CustodianId==actor&&x.HeldBy==actor&&x.ProfileId==TestOnlyClubAttackPolicy.ClubProfile&&life.HeldItems.Contains(x.Id))
                .Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            bool ferry=seat==ExpeditionSeat.FerryOpponent&&actor==FerryWraithProfile.Actor&&s.FerryWraith!=null;
            var ownActor=s.Actors.SingleOrDefault(x=>x.Id==actor);
            var cells=new List<CombatCell>();
            if(inRoster&&ownActor!=null)for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++) {
                long x=(long)ownActor.X+dx,y=(long)ownActor.Y+dy;
                if((dx!=0||dy!=0)&&x>=int.MinValue&&x<=int.MaxValue&&y>=int.MinValue&&y<=int.MaxValue)cells.Add(new CombatCell((int)x,(int)y));
            }
            Command Make(CommandKind kind,string target="",int x=0,int y=0,CombatRequest combat=null)
                =>new Command("hc1.temporary",actor,s.Revision,kind,target,x,y,combat:combat);
            void Add(CommandKind kind,string variant,int ordinal,ExpeditionOperationSupportV1 support,string[] targetDomain,
                IEnumerable<Command> recipes,bool combat,int stance=0,bool choice=false,bool attacks=false,bool feature=false,
                ExpeditionCostDescriptionV1[] costs=null,IReadOnlyList<ExpeditionConditionalObligationV1> obligations=null)
            {
                bool response=kind==CommandKind.RespondOpportunityAttack||kind==CommandKind.ResolveKnockout||kind==CommandKind.RespondPress;
                string payloadTurn=response?responseTurn:turn;
                var parameters=CatalogCommonV1(kind,actor,s.Revision,targetDomain);
                if(kind==CommandKind.TacticalStep)foreach(string axis in new[]{"Command.X","Command.Y"})
                    parameters.Add(new ExpeditionParameterDomainV1(axis,ExpeditionValueKindV1.Integer,ExpeditionParameterRequirementV1.Required,
                        ExpeditionDomainKindV1.Constrained,examples:cells.Select(p=>axis=="Command.X"?p.X:p.Y).Distinct().OrderBy(n=>n).Select(ExpeditionValueV1.OfInteger),
                        lower:ExpeditionValueV1.OfInteger(int.MinValue),upper:ExpeditionValueV1.OfInteger(int.MaxValue),width:ExpeditionIntegerWidthV1.Int32,
                        constraints:new[]{"move.tactical-step.checked-adjacent-pair","move.tactical-step.native-geometry-and-capability"}));
                else {parameters.Add(CatalogIntegerV1("Command.X",0));parameters.Add(CatalogIntegerV1("Command.Y",0));}
                if(combat) {
                    parameters.Add(CatalogIdentityV1("Command.Combat.TurnId",payloadTurn==null?Array.Empty<string>():new[]{payloadTurn}));
                    parameters.Add(CatalogIdentityV1("Command.Combat.WeaponId",attacks&&!feature?clubs:new[]{""}));
                    parameters.Add(CatalogIntegerV1("Command.Combat.Stance",stance));
                    parameters.Add(CatalogCodesV1("Command.Combat.Knockout",typeof(AttackKnockoutMode).FullName,
                        (attacks?new[]{AttackKnockoutMode.OrdinaryOutcome,AttackKnockoutMode.KnockOutIfEligible,AttackKnockoutMode.AskIfEligible}
                            :new[]{AttackKnockoutMode.OrdinaryOutcome}).Select(ExpeditionValueV1.OfKnockoutInstruction)));
                    parameters.Add(CatalogBooleanV1("Command.Combat.Choice",choice));
                    parameters.Add(CatalogCodesV1("Command.Combat.PressInstruction",typeof(PressHitInstruction).FullName,
                        (attacks?new[]{PressHitInstruction.ArmOrReplace,PressHitInstruction.KeepExisting}:new[]{PressHitInstruction.ArmOrReplace})
                            .Select(ExpeditionValueV1.OfPressInstruction)));
                    parameters.Add(CatalogIdentityV1("Command.Combat.FeatureId",feature?(ferry?new[]{FerryWraithProfile.Feature}:Array.Empty<string>()):new[]{""}));
                }
                var sorted=recipes.ToArray();Array.Sort(sorted,CommandCanonicalOrderV1.Compare);
                var unique=new List<Command>();foreach(var c in sorted)if(unique.Count==0||CommandCanonicalOrderV1.Compare(unique[unique.Count-1],c)!=0)unique.Add(c);
                var commands=unique.Select((c,i)=>CatalogReidentifyV1(c,ids.Allocate(s.Revision,kind,ordinal,i))).ToArray();
                var known=costs??Array.Empty<ExpeditionCostDescriptionV1>();
                ExpeditionCostDescriptionV1[] ExampleCosts(Command c) {
                    if(kind!=CommandKind.TacticalStep)return known;
                    long? amount=policy.TacticalStepDescriptionCostV1(s,actor,c.X,c.Y);
                    return new[]{new ExpeditionCostDescriptionV1("move.native-cost",ExpeditionCostKindV1.MovementFeet,
                        ExpeditionCostTriggerV1.NativeMovementCompletion,amount.HasValue?ExpeditionValueV1.OfQuantity(new RuleQuantity(amount.Value),
                            ExpeditionQuantityDimensionV1.DistanceFeet):null,"Command.X","Command.Y")};
                }
                var exampleCosts=commands.Select(ExampleCosts).ToArray();
                result.Add(new CommandDescriptionDraftV1{Kind=kind,Variant=variant,Ordinal=ordinal,Support=support,Parameters=parameters.ToArray(),Costs=known,
                    Obligations=obligations??Array.Empty<ExpeditionConditionalObligationV1>(),Examples=commands,ExampleCosts=exampleCosts,
                    Absent=EmptyCatalogPayloadsV1.Where(p=>!combat||p!="Command.Combat").ToArray(),Present=combat?new[]{"Command.Combat"}:Array.Empty<string>()});
            }
            IEnumerable<Command> AttackRecipes(CommandKind kind,IEnumerable<string> chosenTargets,IEnumerable<string> sources,bool opportunity,bool feature)
            {
                string attackTurn=opportunity?responseTurn:turn;
                if(attackTurn==null)yield break;
                foreach(string target in chosenTargets)foreach(string source in sources)
                foreach(var ko in new[]{AttackKnockoutMode.OrdinaryOutcome,AttackKnockoutMode.KnockOutIfEligible,AttackKnockoutMode.AskIfEligible})
                foreach(var press in new[]{PressHitInstruction.ArmOrReplace,PressHitInstruction.KeepExisting})
                    yield return Make(kind,target,combat:new CombatRequest(attackTurn,weaponId:feature?"":source,knockout:ko,choice:opportunity,pressInstruction:press,featureId:feature?source:""));
            }
            ExpeditionCostDescriptionV1[] AttackCost(bool reaction)=>new[]{new ExpeditionCostDescriptionV1(reaction?"attack.reaction":"attack.action",
                reaction?ExpeditionCostKindV1.Reaction:ExpeditionCostKindV1.Action,ExpeditionCostTriggerV1.NativeAttackExecution,ExpeditionValueV1.OfInteger(1))};
            foreach(var kind in selected.Where(CombatCatalogKindsV1.Contains).OrderBy(k=>(int)k)) {
                if(kind==CommandKind.SelectCombatStance) {
                    var names=new[]{"aggressive","guarded","mobile","focused","carrying"};
                    for(int i=0;i<5;i++) {
                        bool denied=i==2||i==4;int stance=i+1;
                        Add(kind,"stance."+names[i],i,denied?ExpeditionOperationSupportV1.NativeUnavailable:ExpeditionOperationSupportV1.Selected,new[]{""},
                            turn==null?Array.Empty<Command>():new[]{Make(kind,combat:new CombatRequest(turn,stance:stance))},true,stance:stance,
                            obligations:denied?null:StanceObligationsV1);
                    }
                } else if(kind==CommandKind.AttackClub)Add(kind,"attack.club",0,ExpeditionOperationSupportV1.Selected,targets,
                    AttackRecipes(kind,targets,clubs,false,false),true,attacks:true,costs:AttackCost(false),obligations:AttackObligationsV1);
                else if(kind==CommandKind.TacticalStep)Add(kind,"move.tactical-step",0,ExpeditionOperationSupportV1.Selected,turn==null?Array.Empty<string>():new[]{turn},
                    turn==null?Array.Empty<Command>():cells.Select(p=>Make(kind,turn,p.X,p.Y)),false,
                    costs:new[]{new ExpeditionCostDescriptionV1("move.native-cost",ExpeditionCostKindV1.MovementFeet,ExpeditionCostTriggerV1.NativeMovementCompletion,parameters:new[]{"Command.X","Command.Y"})},obligations:MovementObligationsV1);
                else if(kind==CommandKind.EndRegularTurn)Add(kind,"turn.end",0,ExpeditionOperationSupportV1.Selected,turn==null?Array.Empty<string>():new[]{turn},
                    turn==null?Array.Empty<Command>():new[]{Make(kind,turn)},false,
                    costs:new[]{new ExpeditionCostDescriptionV1("turn.outgoing-boundary",ExpeditionCostKindV1.OutgoingTurnBoundary)},obligations:TurnBoundaryObligationsV1);
                else if(kind==CommandKind.RespondOpportunityAttack) {
                    var pending=ownResponse&&decision==ExpeditionDecisionKind.Opportunity&&responseTurn!=null?new[]{decisionId}:Array.Empty<string>();
                    Add(kind,"oa.decline",0,ExpeditionOperationSupportV1.Selected,pending,pending.Select(id=>Make(kind,id,combat:new CombatRequest(responseTurn))),true,obligations:MovementObligationsV1);
                    Add(kind,"oa.take-club",1,ExpeditionOperationSupportV1.Selected,pending,AttackRecipes(kind,pending,clubs,true,false),true,
                        choice:true,attacks:true,costs:AttackCost(true),obligations:new[]{AttackObligationsV1[2],AttackObligationsV1[0],AttackObligationsV1[1],MovementObligationsV1[0]});
                    Add(kind,"oa.take-ferry-feature",2,ferry?ExpeditionOperationSupportV1.Selected:ExpeditionOperationSupportV1.NotSelected,pending,
                        AttackRecipes(kind,pending,ferry?new[]{FerryWraithProfile.Feature}:Array.Empty<string>(),true,true),true,
                        choice:true,attacks:true,feature:true,costs:ferry?AttackCost(true):null,obligations:ferry?new[]{AttackObligationsV1[2],AttackObligationsV1[0],AttackObligationsV1[1],MovementObligationsV1[0]}:null);
                } else {
                    bool ko=kind==CommandKind.ResolveKnockout;
                    var pending=ownResponse&&decision==(ko?ExpeditionDecisionKind.Knockout:ExpeditionDecisionKind.Press)&&responseTurn!=null?new[]{decisionId}:Array.Empty<string>();
                    for(int i=0;i<2;i++) {
                        bool choose=i==1;
                        Add(kind,ko?(choose?"ko.knockout":"ko.ordinary"):(choose?"press.follow":"press.decline"),i,ExpeditionOperationSupportV1.Selected,pending,
                            pending.Select(id=>Make(kind,id,combat:new CombatRequest(responseTurn,choice:choose))),true,choice:choose,
                            costs:!ko&&choose?new[]{new ExpeditionCostDescriptionV1("press.follow-entitlement",ExpeditionCostKindV1.PressFollowEntitlement,
                                ExpeditionCostTriggerV1.NativePressAcceptance,ExpeditionValueV1.OfInteger(1))}:null,obligations:MovementObligationsV1);
                    }
                }
            }
            return result;
        }
    }
    public sealed partial class TestOnlySharedWorldPolicy
    {
        internal long? TacticalStepDescriptionCostV1(Snapshot state,string actor,int x,int y)
            =>bodies.TacticalStepDescriptionCostV1(state,actor,x,y);
    }
    public sealed partial class TestOnlyClubAttackPolicy
    {
        // The host supplies its owning read scope and authorized current origin. This
        // is exactly the native cost, separate from eligibility and actual spending.
        internal long? TacticalStepDescriptionCostV1(Snapshot state,string actor,int x,int y)
            =>DeclaredGeometryProfile.Selected(state)&&!DeclaredGeometryProfile.SupportsAnchorAt(state,x,y)
                ?(long?)null:StepCost(state,actor,x,y);
    }
}
#endif
