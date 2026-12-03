#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class ConnectedExpeditionSession
    {
        private static ExpeditionDiagnosticStageV1? PublicAssessmentStageV1(NativeAssessmentEnforcementStageV1? stage)
        {
            switch(stage) {
                case NativeAssessmentEnforcementStageV1.CorePreflight:return ExpeditionDiagnosticStageV1.CorePreflight;
                case NativeAssessmentEnforcementStageV1.NativeEligibility:return ExpeditionDiagnosticStageV1.NativeEligibility;
                case NativeAssessmentEnforcementStageV1.NativeContinuation:return ExpeditionDiagnosticStageV1.NativeContinuation;
                case NativeAssessmentEnforcementStageV1.CommitValidation:return ExpeditionDiagnosticStageV1.CommitValidation;
                default:return null;
            }
        }

        private static bool DiscloseAssessedImpossibilityV1(Snapshot s,Authority observation,Command c,
            NativeCommitImpossibilityV1 proof,bool sessionOperator=false)
        {
            if(proof==NativeCommitImpossibilityV1.SelectedReceiptGrammar)return true;
            if(proof==NativeCommitImpossibilityV1.ClockEndpointArithmetic)return sessionOperator&&c.Kind==CommandKind.AdvanceClock;
            // Portion needs total stock, not only publicly available stock. Its protected
            // cause/progress is withheld; do not infer rights from a hidden reservation count.
            if(proof!=NativeCommitImpossibilityV1.IntakeScheduleArithmetic||c.Kind!=CommandKind.StartIntake
                ||!OwnPhysicalActorV1(s,observation,c.Actor)||!PublicQuantityAmountWitnessV1(s,observation,c.Target))return false;
            var item=s.InventoryLots.SingleOrDefault(x=>x.LotId==c.Target);
            var lot=s.Work.Lots.SingleOrDefault(x=>x.Id==c.Target);
            // Same unit and selected food/water rate rights as the quantity catalog.
            return OwnedPhysicalLotUnitV1(s,observation,item,lot)
                &&(item.Nutrition==NutritionKind.FoodPounds||item.Nutrition==NutritionKind.WaterPints);
        }

        private bool TryProjectAssessmentConstraintV1(Snapshot state,Authority grant,Authority observation,Command command,
            NativeCommandConstraintV1 constraint,out ExpeditionConstraintCodeV1 code)
        {
            if(TryProjectContinuedSweepConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectMagicCatalogConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectManagementCatalogConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectWorkCatalogConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectInteractionCatalogConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectCareCatalogConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectQuantityCatalogConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectPhysicalCatalogConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectCatalogConstraintV1(state,observation,command,constraint,out code))return true;
            if(TryProjectConnectedReadConstraintV1(state,observation,command,constraint,out code))return true;
            // Accepted exact origin: PUBLIC_DENIAL_VOCABULARY_PROPOSAL /nativeMappings/234.
            // OWN_ACTOR and OWN_ITEMS use the established owned-club view predicate.
            if(constraint?.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs"
                &&constraint.SourceLine==253&&constraint.NativeCode=="ClubNotHeld") {
                string weapon=command.Combat?.WeaponId;
                bool own=grant.Controls(command.Actor) && (weapon=="" || state.Clubs.Any(x=>x.Id==weapon
                    &&grant.MayUseInventory(x.OwnerId)&&grant.Controls(x.CustodianId)));
                code=own?ExpeditionConstraintCodeV1.EquipmentRequired:ExpeditionConstraintCodeV1.RequestUnavailable;
                return true;
            }
            return AssessmentDiagnosticBindingsV1.TryGet(constraint,out code);
        }


        // Exact indexed origins found by the continued genuine-save read sweep.
        // This only selects a public diagnostic AFTER native assessment; it never
        // executes a guard, advances a choice, or grants a new observation right.
        // Finite admitted callers of the native shared recovery prefix. Ordinary
        // Hide/Search return earlier; only their tactical variants reach this origin.
        // Cancel observation commands require actual pending tokens and return earlier.
        private static bool RecoveryOriginCallerV1(CommandKind kind)
        {
            switch(kind) {
                case CommandKind.SelectCombatStance:
                case CommandKind.AttackClub:
                case CommandKind.AttackCreatureFeature:
                case CommandKind.TacticalStep:
                case CommandKind.EndRegularTurn:
                case CommandKind.EncounterDash:
                case CommandKind.TearExposedSeal:
                case CommandKind.RespondOpportunityAttack:
                case CommandKind.ResolveKnockout:
                case CommandKind.RespondPress:
                case CommandKind.BeginWorldStep:
                case CommandKind.SuspendWorldStep:
                case CommandKind.ResumeWorldStep:
                case CommandKind.BeginReinforcementApproach:
                case CommandKind.Hide:
                case CommandKind.Search:
                case CommandKind.Interact:
                case CommandKind.HandlePortableEquipment:
                case CommandKind.OpenPortableContainer:
                case CommandKind.ClosePortableContainer:
                case CommandKind.HandleInventory:
                case CommandKind.PortionInventory:
                case CommandKind.EquipPortableItem:
                case CommandKind.RemovePortableItem:
                case CommandKind.HandleVessel:
                case CommandKind.StartIntake:
                case CommandKind.InterruptIntake:
                case CommandKind.UseAlchemyDose:
                case CommandKind.StartWaterFill:
                case CommandKind.PauseWaterFill:
                case CommandKind.ResumeWaterFill:
                case CommandKind.CancelWaterFill:
                case CommandKind.StartMining:
                case CommandKind.PauseMining:
                case CommandKind.ResumeMining:
                case CommandKind.StartFormulaResearch:
                case CommandKind.PauseFormulaWork:
                case CommandKind.ResumeFormulaWork:
                case CommandKind.CancelFormulaWork:
                case CommandKind.StartManufacturing:
                case CommandKind.PauseManufacturing:
                case CommandKind.ResumeManufacturing:
                case CommandKind.CancelManufacturing:
                case CommandKind.ResolveManufacturingQuality:
                case CommandKind.StartHarvestPreservationTreatment:
                case CommandKind.StartHavenAppraisal:
                case CommandKind.StartHavenSale:
                case CommandKind.PurchaseHavenMeal:
                case CommandKind.StartExpeditionBill:
                case CommandKind.CloseExpeditionEpisode:
                case CommandKind.StartNextCharterPlan:
                case CommandKind.AcceptNextCharter:
                case CommandKind.StartCharterAttempt:
                case CommandKind.ObserveCharterApproach:
                case CommandKind.StabilizeCompanion:
                case CommandKind.AwardCharacterMilestone:
                case CommandKind.AdvanceCharacterLevel:
                case CommandKind.AdvanceClock:
                case CommandKind.EndFixedEncounter:
                    return true;
                default:return false;
            }
        }

        private bool TryProjectContinuedSweepConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;
            if(origin==null||!RegisteredSeatCatalogKindsV1.Contains(c.Kind))return false;
            bool Bound(string file,int line,string token)=>origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/"+file+".cs"
                &&origin.SourceLine==line&&origin.NativeCode==token;
            bool own=OwnPhysicalActorV1(s,observation,c.Actor);
            bool ownActor=observation!=null&&observation.Controls(c.Actor)&&s.Actors.Any(a=>a.Id==c.Actor);
            bool ownTurn=ownActor&&s.InventoryCombat&&s.Encounter!=null&&s.Encounter.CurrentActor==c.Actor;
            string acting=ActingActor(s,out var decision,out var decisionId);
            bool Pending(params ExpeditionDecisionKind[] kinds)=>ownActor&&observation.Controls(acting)
                &&!string.IsNullOrEmpty(decisionId)&&kinds.Contains(decision);
            bool TacticalPending()=>Pending(ExpeditionDecisionKind.Sanctuary,ExpeditionDecisionKind.Knockout,
                ExpeditionDecisionKind.Opportunity,ExpeditionDecisionKind.Press);
            bool RecoveryPending()=>own&&s.ConnectedClericLongRest&&observation.Controls(Companion)
                &&s.ExpeditionStrainRecoveryOffers.Any(x=>x.Pending&&x.ActorId==Companion);
            bool AnyOwnedChoice()=>TacticalPending()||Pending(ExpeditionDecisionKind.ManufacturingQuality)||RecoveryPending();
            bool PublicLifeUnavailable() {
                if(!ownActor)return false;
                var life=s.Lives.Single(x=>x.ActorId==c.Actor);return life.Dead||life.Hp==0;
            }
            bool PublicWorkerUnavailable() {
                if(!ownActor)return false;if(PublicLifeUnavailable())return true;
                var clauses=TestOnlyClubAttackPolicy.CombatConditions(s,c.Actor);
                return clauses.Incapacitated||clauses.Immobile;
            }
            bool PublicActionUnavailable() {
                if(!ownActor)return false;if(PublicWorkerUnavailable())return true;
                // Dazed spending must be the same independently public WorldInterval.
                // Surprise/Strain-only causes are not inferred from native denial.
                if(!(ownTurn||acting==c.Actor)||WorldTiming.ForActor(s,c.Actor)==null
                    ||s.WorldIntervals.Count(x=>x.ActorId==c.Actor)!=1)return false;
                var ledger=s.WorldIntervals.Single(x=>x.ActorId==c.Actor);
                return !PlaytestConditions.Permissions(TestOnlyClubAttackPolicy.CombatConditions(s,c.Actor),
                    ledger.ActionSpent?1:0,ledger.MovementSpent==default?0:1).Action;
            }
            bool castingAction=c.Kind==CommandKind.CastKnownSpell||c.Kind==CommandKind.GroundCastingStrain
                ||c.Kind==CommandKind.FocusDetectedAura||c.Kind==CommandKind.UseDivineInvocation;
            bool regularAttack=c.Kind==CommandKind.AttackClub||c.Kind==CommandKind.AttackCreatureFeature;
            bool takenOpportunity=c.Kind==CommandKind.RespondOpportunityAttack&&c.Combat?.Choice==true;
            bool bodyNonResponse=regularAttack||c.Kind==CommandKind.SelectCombatStance||c.Kind==CommandKind.TacticalStep;
            bool KnownTwoHandObstruction()=>own&&(s.Clubs.Any(x=>x.HeldBy==c.Actor
                    &&PhysicalItemV1(s,observation,x.Id)?.Placement=="Held")
                ||s.ConnectedCarriedVial&&c.Actor==ConnectedVialRules.CarrierId
                    &&PhysicalItemV1(s,observation,ConnectedVialRules.SelectedId(s))?.Placement=="Carried"
                    &&s.AlchemyDoses.Any(x=>x.Id==ConnectedVialRules.SelectedId(s)
                        &&observation.MayUseInventory(x.OwnerId)&&observation.Controls(x.CustodianId)));

            // Actual Part3 response9e596332: ordinary item ownership supplies
            // no independent public physical-perception join for this Purify guard.
            if(c.Kind==CommandKind.CastKnownSpell&&c.SpellCast?.SpellId=="purify-food-and-drink"
                &&Bound("SharedSpellCasting",198,"SpellTargetNotPerceived"))return true;
            // The recovery lane is independent of ActingActor and response eligibility.
            if(RecoveryOriginCallerV1(c.Kind)&&Bound("SharedStrainRecovery",129,"ExpeditionStrainRecoveryChoicePending")) {
                if(RecoveryPending())code=ExpeditionConstraintCodeV1.ChoicePending;return true;
            }
            // Actual Part3 response22af010a: only independently published own
            // life/condition restrictions suffice. Private Surprise/Strain is not copied.
            if(Bound("TestOnlySharedWorldPolicy",423,"ConditionPreventsDash")
                &&(c.Kind==CommandKind.EncounterDash||c.Kind==CommandKind.BeginWorldStep&&c.Target=="run"
                    ||c.Kind==CommandKind.ResumeWorldStep&&c.Target==""&&s.WorldTraversals.Any(x=>x.ActorId==c.Actor&&x.Running))) {
                if(ownActor&&(PublicLifeUnavailable()
                    ||!PlaytestConditions.Permissions(TestOnlyClubAttackPolicy.CombatConditions(s,c.Actor)).Dash))
                    code=ExpeditionConstraintCodeV1.ActorUnavailable;
                return true;
            }
            // SealTear activity commitment is not an independently public fresh-request ledger.
            if(Bound("TestOnlySharedWorldPolicy",875,"OffCalendarActionAlreadySpent")
                &&TestOnlySharedWorldPolicy.StartsActivityForDiagnosticV1(c))return true;
            // The old activity Search commitment is not the scheduled own ledger.
            if(Bound("SharedExplorationSearch",198,"OffCalendarActionAlreadySpent")
                &&TestOnlySharedWorldPolicy.StartsActivityForDiagnosticV1(c))return true;
            if(Bound("TestOnlyClubAttackPolicy",255,"InvalidLivingTarget")
                &&(regularAttack||takenOpportunity||c.Kind==CommandKind.RespondSanctuary
                    &&c.SanctuaryResponse?.Kind==SanctuaryResponseKind.Retarget)) {
                if(ownActor)code=ExpeditionConstraintCodeV1.TargetUnavailable;
                return true; // Neutral target category, never self/death/existence detail.
            }
            if(Bound("SharedResonance",144,"HealingRiteTargetUnavailable")&&c.Kind==CommandKind.UseHealingRite) {
                if(own)code=ExpeditionConstraintCodeV1.TargetUnavailable;return true;
            }
            if(c.Kind==CommandKind.BeginLongRest&&Bound("SharedClericLongRest",64,"LongRestRequiresConcentrationEnded")) {
                if(OwnCastingFactAccessV1(s,observation,c.Actor)&&s.ConnectedClericLongRest
                    &&c.Target==ClericLongRestProfile.SiteId
                    &&s.SpellEffects.Any(x=>x.CasterId==c.Actor&&x.Present&&x.RequiresConcentration))
                    code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(c.Kind==CommandKind.CastKnownSpell&&Bound("SharedSpellCasting",154,"RankedCastingBlockedByDissonance")) {
                if(OwnCastingFactAccessV1(s,observation,c.Actor)&&OwnRepertoireFactAccessV1(s,observation,c.Actor)
                    &&c.SpellCast!=null&&new ExpeditionRepertoireView(s,c.Actor).KnownSpells.Any(x=>x.Id==c.SpellCast.SpellId&&x.Rank>0)) {
                    var view=new ExpeditionCastingView(s,c.Actor,Array.Empty<ExpeditionMagicAuraView>());
                    if(view.Dissonance.HasValue&&view.DissonanceLimit.HasValue&&view.Dissonance.Value>=view.DissonanceLimit.Value+6)
                        code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                }
                return true;
            }
            if(c.Kind==CommandKind.StabilizeCompanion&&Bound("SharedCompanionStabilization",49,"StabilizationTargetOutOfReach")) {
                if(OwnCareActorsV1(s,c,observation,true)) {
                    var a=s.Actors.Single(x=>x.Id==c.Actor);var b=s.Actors.Single(x=>x.Id==c.Target);
                    if(PlanarCombatGeometry.DistanceFeet(new CombatCell(a.X,a.Y),new CombatCell(b.X,b.Y))>5)
                        code=ExpeditionConstraintCodeV1.RangeConstraint;
                }
                return true; // Hidden line-of-effect cause alone remains protected.
            }
            // Exact indexed guards from the genuine continued preflight. Disclosure
            // uses independent public witnesses; a native denial is not a permission.
            if(c.Kind==CommandKind.HandleVessel&&Bound("VesselHandling",46,"HandlingHandRequired")) {
                if(PublicHandsUnavailableV1(s,observation,c.Actor))code=ExpeditionConstraintCodeV1.HandsUnavailable;
                return true;
            }
            if(c.Kind==CommandKind.TacticalStep&&Bound("TacticalMovementPolicy",125,"ContinuationCapacityReached"))
                return true; // No independent publication of all global continuation counts.
            if(Bound("TestOnlyClubAttackPolicy",164,"KnockoutChoicePending")
                &&(bodyNonResponse||c.Kind==CommandKind.RespondOpportunityAttack||c.Kind==CommandKind.RespondPress)) {
                if(Pending(ExpeditionDecisionKind.Knockout))code=ExpeditionConstraintCodeV1.ChoicePending;
                return true;
            }
            if(c.Kind==CommandKind.HandleVessel&&Bound("VesselHandling",48,"VesselHasPendingWork")) {
                if(own&&WorkControlSelected(s)&&s.WaterFills.Any(j=>j.Pending&&j.DestinationId==c.Target
                    &&observation.Controls(j.WorkerId)&&s.Vessels.Any(v=>v.Id==j.DestinationId&&observation.MayUseInventory(v.OwnerId))))
                    code=ExpeditionConstraintCodeV1.ActorBusy;
                return true; // No private contents-to-vessel reservation join.
            }
            if(c.Kind==CommandKind.CastKnownSpell&&Bound("SharedSpellCasting",144,"SpellTargetTraversalUnsupported")) {
                if(own&&OwnPhysicalActorV1(s,observation,c.Target)&&s.WorldTraversals.Any(x=>x.ActorId==c.Target))
                    code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(c.Kind==CommandKind.CastKnownSpell&&Bound("SharedSpellCasting",191,"SpellTargetTraversalUnsupported"))
                return true; // Public lot identity does not disclose the root-custodian join.
            if(Bound("SharedSanctuary",91,"SanctuaryChoicePending")&&c.Kind!=CommandKind.RespondSanctuary) {
                if(Pending(ExpeditionDecisionKind.Sanctuary))code=ExpeditionConstraintCodeV1.ChoicePending;
                return true;
            }
            if(Bound("SharedSanctuary",43,"SanctuaryTargetProhibitedThisInterval")&&(regularAttack||takenOpportunity)) {
                string target=takenOpportunity?TestOnlyClubAttackPolicy.PendingMove(s)?.ActorId:c.Target;
                if(ownActor&&AttackTargetVisibleV1(s,observation,c.Actor,target)) {
                    var turn=TestOnlySharedWorldPolicy.CastingTurnForDiagnosticV1(s,c.Actor);
                    var ward=s.SpellEffects.SingleOrDefault(x=>x.Present&&x.SpellId=="sanctuary"&&x.TargetId==target&&x.ExpiresAt>s.RuleClock);
                    if(turn!=null&&ward!=null&&s.SanctuaryAdmissions.Any(a=>a.ActorId==c.Actor&&a.OriginalTargetId==target
                        &&(OwnAdmissionSourceV1(s,observation,a)!=null||OwnAdmissionResolutionV1(s,observation,a)!=null)
                        &&s.SpellSaves.Any(save=>save.Id==a.SaveId&&save.EffectId==ward.Id&&save.SubjectId==c.Actor
                            &&save.Kind==SpellSaveKind.SanctuaryWisdom&&!save.Success&&save.AttackerTurn.SameAs(turn))))
                        code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                }
                return true;
            }
            if(c.Kind==CommandKind.RemovePortableItem&&Bound("SharedPortableEquipment",289,"PortableItemNotWorn")) {
                var item=own?PhysicalItemV1(s,observation,c.Target):null;
                if(item!=null&&item.Placement!="Worn")code=ExpeditionConstraintCodeV1.InventoryAccessUnavailable;
                return true;
            }
            if(Bound("SharedMining",626,"TwoHandsRequired")&&(c.Kind==CommandKind.StartMining||c.Kind==CommandKind.ResumeMining)
                ||Bound("TestOnlySharedWorldPolicy",1127,"TwoHandsRequired")&&(c.Kind==CommandKind.StartWaterFill||c.Kind==CommandKind.ResumeWaterFill)) {
                if(KnownTwoHandObstruction())code=ExpeditionConstraintCodeV1.HandsUnavailable;return true;
            }
            if(c.Kind==CommandKind.StartManufacturing&&Bound("SharedConnectedRecipe4Batch",71,"ConnectedRecipe4ApparatusUnavailable")) {
                var apparatus=own&&s.ConnectedBatch!=null?PhysicalItemV1(s,observation,s.ConnectedBatch.ApparatusId):null;
                if(apparatus!=null&&(apparatus.Open==true||apparatus.Placement!="Ground"))code=ExpeditionConstraintCodeV1.InventoryAccessUnavailable;
                return true;
            }
            if(Bound("TestOnlySharedWorldPolicy",879,"LongRestRequiresInterruption")
                &&c.Kind!=CommandKind.BeginLongRest&&c.Kind!=CommandKind.InterruptLongRest
                ||c.Kind==CommandKind.BeginLongRest&&Bound("SharedClericLongRest",89,"LongRestAlreadyActive")) {
                if(OwnClericFactAccessV1(s,observation,c.Actor)&&s.ConnectedClericLongRest&&ClericLongRestProfile.Active(s)!=null)
                    code=ExpeditionConstraintCodeV1.WorkStateRequired;
                return true;
            }
            if(c.Kind==CommandKind.UseHealingRite&&Bound("SharedResonance",131,"ConditionPreventsAction")
                ||castingAction&&Bound("SharedSpellCasting",99,"ConditionPreventsAction")) {
                if(own&&PublicActionUnavailable())code=ExpeditionConstraintCodeV1.ActorUnavailable;return true;
            }
            if(c.Kind==CommandKind.BeginLongRest&&Bound("SharedClericLongRest",62,"LongRestBodyUnsupported")) {
                if(OwnClericFactAccessV1(s,observation,c.Actor)&&s.ConnectedClericLongRest) {
                    var conditions=TestOnlyClubAttackPolicy.CombatConditions(s,c.Actor);
                    // Stable/debt internals do not borrow the public life/condition view.
                    if(PublicLifeUnavailable()||conditions.Has(ConditionClause.Unconscious)||conditions.Has(ConditionClause.Petrified))
                        code=ExpeditionConstraintCodeV1.ActorUnavailable;
                }
                return true;
            }
            if(c.Kind==CommandKind.EndRegularTurn&&Bound("SharedWorldCombatPolicy",386,"TacticalChoicePending")
                ||c.Kind==CommandKind.EncounterDash&&Bound("SharedWorldCombatPolicy",413,"TacticalChoicePending")
                ||(c.Kind==CommandKind.HandleInventory||c.Kind==CommandKind.HandleVessel)&&Bound("SharedWorldCombatPolicy",432,"TacticalChoicePending")
                ||(c.Kind==CommandKind.Hide||c.Kind==CommandKind.Search)&&Bound("SharedObservationActions",85,"TacticalChoicePending")
                ||c.Kind==CommandKind.UseAlchemyDose&&Bound("SharedManufacturing",500,"TacticalChoicePending")) {
                if(TacticalPending())code=ExpeditionConstraintCodeV1.ChoicePending;return true;
            }
            if(Bound("TacticalMovementPolicy",288,"OpportunityChoicePending")
                &&(bodyNonResponse||c.Kind==CommandKind.RespondPress||c.Kind==CommandKind.ResolveKnockout)) {
                if(Pending(ExpeditionDecisionKind.Opportunity))code=ExpeditionConstraintCodeV1.ChoicePending;return true;
            }
            if(Bound("TacticalMovementPolicy",304,"PressChoicePending")
                &&(bodyNonResponse||c.Kind==CommandKind.RespondOpportunityAttack||c.Kind==CommandKind.ResolveKnockout)) {
                if(Pending(ExpeditionDecisionKind.Press))code=ExpeditionConstraintCodeV1.ChoicePending;return true;
            }
            if(c.Kind==CommandKind.UseAlchemyDose&&Bound("SharedConnectedVial",74,"AlchemyRecipientOutOfReach")) {
                string recipient=c.Inventory?.Destination;
                if(own&&AttackTargetVisibleV1(s,observation,c.Actor,recipient)) {
                    var a=s.Actors.Single(x=>x.Id==c.Actor);var b=s.Actors.Single(x=>x.Id==recipient);
                    if(PlanarCombatGeometry.DistanceFeet(new CombatCell(a.X,a.Y),new CombatCell(b.X,b.Y))>5)
                        code=ExpeditionConstraintCodeV1.RangeConstraint;
                }
                return true;
            }
            if(c.Kind==CommandKind.ResolveManufacturingQuality&&Bound("SharedManufacturing",186,"ManufacturingFullYieldUnavailable")) {
                if(own&&Pending(ExpeditionDecisionKind.ManufacturingQuality)&&acting==c.Actor&&decisionId==c.Target
                    &&s.ConnectedBatch?.OrderId==c.Target) {
                    var order=s.ManufacturingOrders.SingleOrDefault(x=>x.Id==c.Target&&x.WorkerId==c.Actor);
                    if(order!=null&&ManufacturingRecipeFactAccessV1(s,observation,c.Actor,order.RecipeId)
                        &&(order.Quality!=CraftQuality.Exceptional||OwnedQualityOrder(s,observation,s.Revision,order.Id)!=null)
                        &&KnowledgeWorkOriginV1(s,observation,null,order)!=null) {
                        var recipe=ManufacturingRules.Recipe(order.RecipeId);
                        if(recipe!=null&&!recipe.CanYield(order.Quality,order.ExtraVials,c.Y-1))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                    }
                }
                return true;
            }
            if(c.Kind==CommandKind.UseHealingRite&&Bound("SharedResonance",123,"TacticalChoicePending")
                ||castingAction&&Bound("SharedSpellCasting",94,"TacticalChoicePending")
                ||c.Kind==CommandKind.UseConsecrate&&Bound("SharedConsecration",129,"TacticalChoicePending")
                ||c.Kind==CommandKind.TearExposedSeal&&Bound("SharedFerrySeal",36,"TacticalChoicePending")
                ||c.Kind==CommandKind.ConsumeDecay&&Bound("SharedConsumeDecay",32,"TacticalChoicePending")) {
                if(AnyOwnedChoice())code=ExpeditionConstraintCodeV1.ChoicePending;
                return true; // ManufacturingAdvance alone is not an authorized choice.
            }
            if(c.Kind==CommandKind.EndSpellConcentration&&Bound("SharedSpellCasting",362,"TacticalChoicePending")) {
                if(AnyOwnedChoice())code=ExpeditionConstraintCodeV1.ChoicePending;return true;
            }
            if((c.Kind==CommandKind.HandleInventory||c.Kind==CommandKind.HandleVessel)&&Bound("SharedWorldCombatPolicy",434,"WorkerCannotPerformTask")) {
                if(PublicWorkerUnavailable())code=ExpeditionConstraintCodeV1.ActorUnavailable;return true;
            }
            if((c.Kind==CommandKind.Hide||c.Kind==CommandKind.Search)&&Bound("SharedObservationActions",92,"ActorCannotAct")) {
                if(PublicLifeUnavailable())code=ExpeditionConstraintCodeV1.ActorUnavailable;return true;
            }
            if(Bound("TestOnlySharedWorldPolicy",906,"ShortRestRequiresInterruption")
                &&c.Kind!=CommandKind.BeginShortRest&&c.Kind!=CommandKind.BeginMutationShortRest&&c.Kind!=CommandKind.InterruptShortRest
                ||Bound("SharedShortRest",63,"ShortRestAlreadyActive")
                    &&(c.Kind==CommandKind.BeginShortRest||c.Kind==CommandKind.BeginMutationShortRest)) {
                if(OwnRestActorV1(s,c,observation,ShortRestBerth.Actor)&&s.ConnectedShortRest&&ShortRestBerth.Active(s)!=null)
                    code=ExpeditionConstraintCodeV1.WorkStateRequired;
                return true;
            }
            if(Bound("TestOnlySharedWorldPolicy",912,"WoundTreatmentParticipantOccupied")) {
                // Same existing own public treatment predicate as the care family;
                // patient control alone does not disclose the healer's current work.
                if(own&&observation.Controls(WoundTreatmentStation.Healer)&&s.ConnectedWoundTreatment
                    &&(c.Actor==WoundTreatmentStation.Healer||c.Actor==WoundTreatmentStation.Patient)
                    &&s.WoundTreatments.Any(x=>x.Outcome==WoundTreatmentOutcome.Active))
                    code=ExpeditionConstraintCodeV1.ActorBusy;
                return true;
            }
            if(c.Kind==CommandKind.StartWoundTreatment&&Bound("SharedWoundTreatment",78,"WoundTreatmentSupplyUnavailable"))
                return true; // Published role costs do not publish sealed basket stock/expiry.
            if(c.Kind==CommandKind.StartIntake&&Bound("TestOnlyInventoryPolicy",164,"WorkerBusy")) {
                if(PublicOrdinaryWorkerBookingV1(s,observation,c.Actor))code=ExpeditionConstraintCodeV1.ActorBusy;
                return true;
            }
            if(c.Kind==CommandKind.TacticalStep&&Bound("TacticalMovementPolicy",75,"InsufficientMovement")) {
                // The native body reads a WorldInterval for shared calendars. Fixed
                // composite or hidden-cost cases cannot borrow that public ledger.
                if(ownTurn&&WorldTiming.ForActor(s,c.Actor)!=null&&s.WorldIntervals.Count(x=>x.ActorId==c.Actor)==1
                    &&policy.TacticalStepDescriptionCostV1(s,c.Actor,c.X,c.Y).HasValue)
                    code=ExpeditionConstraintCodeV1.AllowanceUnavailable;
                return true;
            }
            if(castingAction&&Bound("SharedSpellCasting",102,"StanceRequired")) {
                if(ownTurn&&!TestOnlyClubAttackPolicy.HasStance(s))code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(c.Kind==CommandKind.ConsumeDecay&&Bound("SharedConsumeDecay",34,"WrongRegularTurn")) {
                if(own&&s.InventoryCombat&&s.Encounter!=null&&s.Encounter.CurrentActor!=c.Actor)
                    code=ExpeditionConstraintCodeV1.TurnRequired;
                return true;
            }
            if(c.Kind==CommandKind.ConsumeDecay&&Bound("SharedConsumeDecay",35,"ConsumeDecayUseSpent")) {
                if(OwnCareActorsV1(s,c,observation,false)&&s.ConnectedConsumeDecay&&c.Target==ConsumeDecaySite.Id&&s.ConsumeDecay!=null) {
                    var receipt=OwnFactReceiptV1(s,observation,s.ConsumeDecay.Revision);
                    if(receipt!=null&&receipt.Id==s.ConsumeDecay.CommandId) {
                        var original=CommandHistory.Read(receipt);
                        if(original.Kind==CommandKind.ConsumeDecay&&original.Actor==c.Actor&&original.Target==c.Target)
                            code=ExpeditionConstraintCodeV1.AllowanceUnavailable;
                    }
                }
                return true;
            }
            return false;
        }

        private static bool TryProjectConnectedReadConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;if(origin==null)return false;
            bool Bound(string file,int line,string token)=>origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/"+file+".cs"
                &&origin.SourceLine==line&&origin.NativeCode==token;
            bool own=OwnPhysicalActorV1(s,observation,c.Actor);
            bool casting=c.Kind==CommandKind.CastKnownSpell||c.Kind==CommandKind.GroundCastingStrain;
            bool physical=c.Kind==CommandKind.HandlePortableEquipment||c.Kind==CommandKind.OpenPortableContainer
                ||c.Kind==CommandKind.ClosePortableContainer||c.Kind==CommandKind.EquipPortableItem||c.Kind==CommandKind.RemovePortableItem;
            bool ownTurn=own&&s.InventoryCombat&&s.Encounter?.CurrentActor==c.Actor;
            string acting=ActingActor(s,out var decision,out var decisionId);
            bool ledger=own&&(ownTurn||acting==c.Actor)&&WorldTiming.ForActor(s,c.Actor)!=null
                &&s.WorldIntervals.Count(x=>x.ActorId==c.Actor)==1;
            if(Bound("TestOnlySharedWorldPolicy",1124,"TraversalRequiresStationaryInteraction")
                &&(c.Kind==CommandKind.PortionInventory||c.Kind==CommandKind.StartIntake||c.Kind==CommandKind.InterruptIntake
                    ||c.Kind==CommandKind.HandleInventory||c.Kind==CommandKind.HandleVessel)) {
                // This compound guard also checks a destination actor. A hidden
                // destination's traversal cannot be inferred from the native denial.
                if(own&&s.WorldTraversals.Any(t=>t.ActorId==c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(Bound("SharedPortableEquipment",168,"TraversalRequiresStationaryInteraction")&&c.Kind==CommandKind.HandlePortableEquipment) {
                if(own&&s.WorldTraversals.Any(t=>t.ActorId==c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(Bound("SharedClericLongRest",52,"LongRestRequiresSettledEncounterClosure")&&c.Kind==CommandKind.BeginLongRest) {
                // Public combat context independently proves that closure is not settled;
                // otherwise the hidden objective/closure conjunction remains protected.
                if(OwnClericFactAccessV1(s,observation,c.Actor)&&s.InventoryCombat)
                    code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(Bound("SharedSupplyCache",132,"WorkerCannotPerformTask")&&c.Kind==CommandKind.Interact&&c.Target==SupplyCacheFixture.CacheId
                ||Bound("TestOnlySharedWorldPolicy",1126,"WorkerCannotPerformTask")
                    &&(c.Kind==CommandKind.HandleVessel||c.Kind==CommandKind.PortionInventory||c.Kind==CommandKind.StartIntake)) {
                if(own)code=ExpeditionConstraintCodeV1.ActorUnavailable;return true;
            }
            if(Bound("SharedWorldCommandQueries",51,"ConditionPreventsMovement")&&c.Kind==CommandKind.BeginWorldStep) {
                if(own) {
                    var conditions=TestOnlyClubAttackPolicy.CombatConditions(s,c.Actor);
                    if(s.Lives.Any(l=>l.ActorId==c.Actor&&(l.Dead||l.Hp==0))||conditions.Immobile
                        ||conditions.Has(ConditionClause.Grappled)||conditions.Has(ConditionClause.Restrained))
                        code=ExpeditionConstraintCodeV1.ActorUnavailable;
                }
                return true;
            }
            if(Bound("SharedWorldCombatPolicy",407,"ActorOutsideEncounter")&&c.Kind==CommandKind.HandleVessel) {
                if(own&&s.InventoryCombat&&s.Encounter!=null&&!s.Encounter.Order.Contains(c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(Bound("SharedConnectedFormulaResearch",54,"ResearchParticipantInCombat")&&c.Kind==CommandKind.StartFormulaResearch) {
                if(own&&s.InventoryCombat&&s.Encounter!=null&&s.Encounter.Order.Contains(c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(Bound("SharedCompanionStabilization",37,"WrongRegularTurn")&&c.Kind==CommandKind.StabilizeCompanion
                ||Bound("SharedResonance",124,"WrongRegularTurn")&&c.Kind==CommandKind.UseHealingRite
                ||Bound("SharedSpellCasting",91,"WrongRegularTurn")&&casting
                ||Bound("SharedPortableEquipment",220,"WrongRegularTurn")&&physical
                ||Bound("SharedWorldCombatPolicy",433,"WrongRegularTurn")&&c.Kind==CommandKind.HandleVessel
                ||Bound("SharedConsecration",124,"ConsecrateOpenOwnerSlotRequired")&&c.Kind==CommandKind.UseConsecrate) {
                // Current public turn mismatch suffices. A hidden epoch/closed-slot
                // component does not gain disclosure merely from the native denial.
                if(own&&s.InventoryCombat&&s.Encounter!=null&&s.Encounter.CurrentActor!=c.Actor)
                    code=ExpeditionConstraintCodeV1.TurnRequired;
                return true;
            }
            if(Bound("SharedSpellCasting",102,"StanceRequired")&&casting) {
                if(ownTurn)code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
            }
            if(Bound("SharedFerrySeal",52,"ActionAlreadySpent")&&c.Kind==CommandKind.TearExposedSeal
                ||Bound("SharedCompanionStabilization",39,"ActionAlreadySpent")&&c.Kind==CommandKind.StabilizeCompanion
                ||Bound("SharedManufacturing",502,"ActionAlreadySpent")&&c.Kind==CommandKind.UseAlchemyDose
                ||Bound("SharedObservationActions",95,"ActionAlreadySpent")&&(c.Kind==CommandKind.Hide||c.Kind==CommandKind.Search)) {
                if(ledger&&s.WorldIntervals.Single(x=>x.ActorId==c.Actor).ActionSpent)code=ExpeditionConstraintCodeV1.AllowanceUnavailable;
                return true;
            }
            if(Bound("SharedConnectedBloodSpecimen",116,"BloodTreatmentContainerFitNotEstablished")
                &&c.Kind==CommandKind.StartHarvestPreservationTreatment) {
                // A disclosed closed vessel independently proves the prerequisite failure.
                // Ownership alone does not disclose hidden member/fit relationships.
                if(OwnPreservationRequestV1(s,c,observation)
                    &&PhysicalItemV1(s,observation,s.BloodSpecimen.VesselId)?.Open==false)
                    code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            bool manufacturing=Bound("TestOnlySharedWorldPolicy",1003,"ManufacturingChoicePending")
                &&(physical||c.Kind==CommandKind.BeginWorldStep||c.Kind==CommandKind.HandleVessel||c.Kind==CommandKind.Interact
                    ||c.Kind==CommandKind.PortionInventory||c.Kind==CommandKind.StartHarvestPreservationTreatment
                    ||c.Kind==CommandKind.StartIntake||c.Kind==CommandKind.TearExposedSeal);
            if(manufacturing||Bound("SharedClericLongRest",91,"LongRestPendingChoice")&&c.Kind==CommandKind.BeginLongRest
                ||Bound("SharedReinforcement",123,"TacticalChoicePending")&&c.Kind==CommandKind.BeginReinforcementApproach) {
                if(own&&observation.Controls(acting)&&!string.IsNullOrEmpty(decisionId)&&decision!=ExpeditionDecisionKind.None
                    &&(!manufacturing||decision==ExpeditionDecisionKind.ManufacturingQuality))code=ExpeditionConstraintCodeV1.ChoicePending;
                else if(!manufacturing&&own&&s.ConnectedClericLongRest&&observation.Controls(ClericRpProfile.Actor)
                    &&s.ExpeditionStrainRecoveryOffers.Any(o=>o.Pending&&observation.Controls(o.ActorId)))
                    code=ExpeditionConstraintCodeV1.ChoicePending;
                return true;
            }
            if(Bound("SharedShortRest",30,"ShortRestRequiresStationaryBerthAccess")
                &&(c.Kind==CommandKind.BeginShortRest||c.Kind==CommandKind.BeginMutationShortRest)) {
                if(own&&s.ConnectedShortRest&&c.Actor==ShortRestBerth.Actor
                    &&(s.Actors.Any(a=>a.Id==c.Actor&&(a.X!=ShortRestBerth.X||a.Y!=ShortRestBerth.Y))
                        ||s.WorldTraversals.Any(t=>t.ActorId==c.Actor)))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(Bound("SharedFleshWarden",38,"MutationRestCadenceUnsupported")&&c.Kind==CommandKind.BeginMutationShortRest) {
                if(own&&s.ConnectedFleshWarden&&c.Actor==FleshWardenProfile.Actor)code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(Bound("TestOnlyClubAttackPolicy",158,"ClubCommandNotImplemented")&&c.Kind==CommandKind.StartWaterFill) {
                if(own&&s.InventoryCombat)code=ExpeditionConstraintCodeV1.OperationNotSelected;return true;
            }
            if(Bound("SharedResonance",122,"HealingRiteContextUnsupported")&&c.Kind==CommandKind.UseHealingRite) {
                if(OwnClericFactAccessV1(s,observation,c.Actor)&&!s.InventoryCombat)code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(Bound("SharedConsecration",134,"ConsecrateRequiresStationaryAccess")&&c.Kind==CommandKind.UseConsecrate
                ||Bound("SharedSpellCasting",101,"SpellcastingRequiresStationaryAccess")&&(casting||c.Kind==CommandKind.UseDivineInvocation||c.Kind==CommandKind.FocusDetectedAura)
                ||Bound("SharedResonance",134,"HealingRiteRequiresStationaryAccess")&&c.Kind==CommandKind.UseHealingRite) {
                if(own&&(s.WorldTraversals.Any(t=>t.ActorId==c.Actor)||PublicOrdinaryWorkerBookingV1(s,observation,c.Actor)
                    ||c.Kind==CommandKind.UseHealingRite&&OwnPhysicalActorV1(s,observation,c.Target)
                        &&s.WorldTraversals.Any(t=>t.ActorId==c.Target)))code=ExpeditionConstraintCodeV1.ContextRequired;
                return true;
            }
            if(c.Kind==CommandKind.UseAlchemyDose&&Bound("SharedManufacturing",511,"AlchemyDoseOutOfReach")) {
                if(own&&(s.WorldTraversals.Any(t=>t.ActorId==c.Actor)
                    ||OwnPhysicalActorV1(s,observation,c.Inventory?.Destination)&&s.WorldTraversals.Any(t=>t.ActorId==c.Inventory.Destination)
                    ||c.Target==ConnectedVialRules.SelectedId(s)&&PhysicalItemV1(s,observation,c.Target)!=null
                        &&PhysicalItemV1(s,observation,c.Target).Placement!="Carried"))code=ExpeditionConstraintCodeV1.RangeConstraint;
                return true;
            }
            if(c.Kind==CommandKind.UseAlchemyDose&&Bound("SharedManufacturing",516,"AlchemyRecipientOutOfReach")) {
                string recipient=c.Inventory?.Destination;
                bool visible=OwnPhysicalActorV1(s,observation,recipient)||ownTurn&&s.Encounter.Order.Contains(recipient)
                    &&s.Actors.Any(a=>a.Id==recipient)&&ObservationRules.CanSee(s,c.Actor,recipient);
                if(own&&visible) {
                    var a=s.Actors.Single(x=>x.Id==c.Actor);var b=s.Actors.Single(x=>x.Id==recipient);
                    if(Math.Max(Math.Abs((long)a.X-b.X),Math.Abs((long)a.Y-b.Y))>1)code=ExpeditionConstraintCodeV1.RangeConstraint;
                }
                return true;
            }
            return false;
        }

        // Exact origin/operation pairs only. Native eligibility has already run; these
        // predicates authorize disclosure and never reconstruct the rejected operation.
        private static bool TryProjectCatalogConstraintV1(Snapshot s,Authority observation,Command c,
            NativeCommandConstraintV1 origin,out ExpeditionConstraintCodeV1 code)
        {
            code=ExpeditionConstraintCodeV1.RequestUnavailable;if(origin==null)return false;
            bool own=observation!=null&&observation.Controls(c.Actor)&&s.Actors.Any(x=>x.Id==c.Actor);
            bool turn=own&&s.InventoryCombat&&s.Encounter!=null&&s.Encounter.CurrentActor==c.Actor&&s.Encounter.Order.Contains(c.Actor);
            bool PublicPosition(string actor)=>observation!=null&&s.Actors.Any(x=>x.Id==actor)
                &&(observation.Controls(actor)||own&&s.InventoryCombat&&s.Encounter.Order.Contains(c.Actor)
                    &&s.Encounter.Order.Contains(actor)&&ObservationRules.CanSee(s,c.Actor,actor));
            bool Bound(int line,string token)=>origin.SourceLine==line&&origin.NativeCode==token;
            // Exact missing-origin supplements accepted in Part3 (011bc0ec).
            // Retained activity-interval overlap is not necessarily current work.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs"
                &&Bound(418,"OffCalendarLaborOverlapsActivity")
                &&(c.Kind==CommandKind.BeginWorldStep&&c.Target=="run"
                    ||c.Kind==CommandKind.ResumeWorldStep&&s.WorldTraversals.Any(x=>x.ActorId==c.Actor&&x.Running)))return true;
            // Meal identity/ownership alone does not disclose the complete purchase,
            // custody, location and positive-lineage guard. This admits no new operation.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedHavenMeal.cs"
                &&Bound(245,"HavenMealUnpackedTakeawayUnsupported")
                &&(c.Kind==CommandKind.BeginWorldStep||c.Kind==CommandKind.ResumeWorldStep
                    ||c.Kind==CommandKind.StartRouteTravel||c.Kind==CommandKind.ResumeRouteTravel
                    ||c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.TacticalRepositionStep||c.Kind==CommandKind.Move))return true;
            // Exact omitted Dash guard accepted in Part3 on 2026-12-01. Match the
            // selected native ledger and existing current-field permission; no
            // activity permission follows merely from owning a scheduled interval.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs"
                &&Bound(420,"ActionAlreadySpent")
                &&(c.Kind==CommandKind.BeginWorldStep&&c.Target=="run"
                    ||c.Kind==CommandKind.ResumeWorldStep&&s.WorldTraversals.Any(x=>x.ActorId==c.Actor&&x.Running))) {
                bool scheduled=c.Kind==CommandKind.BeginWorldStep?WorldTiming.ForActor(s,c.Actor)!=null
                    :!TestOnlySharedWorldPolicy.WorldOffCalendarDescriptionV1(s,c.Actor)&&WorldTiming.ForActor(s,c.Actor)!=null;
                bool ledgerAllowed=own&&(s.InventoryCombat&&s.Encounter.CurrentActor==c.Actor||ActingActor(s,out _,out _)==c.Actor);
                if(scheduled&&ledgerAllowed&&s.WorldIntervals.Count(x=>x.ActorId==c.Actor)==1) {
                    var ledger=s.WorldIntervals.Single(x=>x.ActorId==c.Actor);
                    if(ledger.ActionSpent&&!ledger.DashPaid)code=ExpeditionConstraintCodeV1.AllowanceUnavailable;
                }
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs") {
                // Exact219/232/226 supplement reviewed in Part3 on 2026-12-01.
                if(Bound(219,"StanceRequired")&&c.Kind==CommandKind.TacticalStep
                    ||Bound(232,"StanceRequired")&&(c.Kind==CommandKind.AttackClub||c.Kind==CommandKind.AttackCreatureFeature)
                    ||(Bound(206,"StanceAlreadySelected")||Bound(207,"NoApplicableCargoPenalty"))&&c.Kind==CommandKind.SelectCombatStance) {
                    if(turn)code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
                }
                if(Bound(226,"ActionAlreadySpent")&&(c.Kind==CommandKind.AttackClub||c.Kind==CommandKind.AttackCreatureFeature)) {
                    // Current public ledger.action_spent.current owns this exact world
                    // interval. No authority for the distinct fixed-encounter composite
                    // is inferred from current-turn identity alone.
                    if(turn&&s.WorldSchedule!=null&&s.WorldIntervals.Count(x=>x.ActorId==c.Actor)==1)
                        code=ExpeditionConstraintCodeV1.AllowanceUnavailable;
                    return true;
                }
                if(Bound(184,"ActorCannotAct")&&(c.Kind==CommandKind.SelectCombatStance||c.Kind==CommandKind.AttackClub||c.Kind==CommandKind.TacticalStep)) {
                    if(own)code=ExpeditionConstraintCodeV1.ActorUnavailable;return true;
                }
                if(Bound(260,"TargetOutOfReach")&&(c.Kind==CommandKind.AttackClub||c.Kind==CommandKind.AttackCreatureFeature)) {
                    if(own&&PublicPosition(c.Target))code=ExpeditionConstraintCodeV1.RangeConstraint;return true;
                }
            }
            // Existing accepted PENDING.SanctuaryChoicePending / OWN_PENDING binding.
            // Restrict this projection to the selected tactical callers exercised here.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs"
                &&Bound(91,"SanctuaryChoicePending")&&(c.Kind==CommandKind.EndRegularTurn
                    ||c.Kind==CommandKind.SelectCombatStance||c.Kind==CommandKind.TacticalStep||c.Kind==CommandKind.AttackCreatureFeature)) {
                var pending=TestOnlySharedWorldPolicy.PendingSanctuary(s);
                if(own&&pending!=null&&pending.ActorId==c.Actor)code=ExpeditionConstraintCodeV1.ChoicePending;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs"
                &&Bound(100,"SanctuaryRetargetOutsideOriginalSource")&&c.Kind==CommandKind.RespondSanctuary) {
                var pending=TestOnlySharedWorldPolicy.PendingSanctuary(s);
                if(own&&pending!=null&&pending.ActorId==c.Actor&&pending.Id==c.Target
                    &&pending.Source==SanctuaryAttackSource.Opportunity&&c.SanctuaryResponse?.Kind==SanctuaryResponseKind.Retarget)
                    code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs"
                &&Bound(34,"ExposedSealAlreadyTorn")&&c.Kind==CommandKind.TearExposedSeal) {
                // Direct physical observation permits Torn, not creature association or its timer.
                if(own&&c.Target==FerryWraithProfile.Seal&&TestOnlySharedWorldPolicy.CanSeeFerrySeal(s,c.Actor))
                    code=ExpeditionConstraintCodeV1.PrerequisiteRequired;
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs") {
                if(Bound(415,"ActionAlreadySpent")&&c.Kind==CommandKind.EncounterDash) {
                    if(turn&&s.WorldSchedule!=null&&s.WorldIntervals.Count(x=>x.ActorId==c.Actor)==1)
                        code=ExpeditionConstraintCodeV1.AllowanceUnavailable;
                    return true;
                }
                if(Bound(389,"StanceRequired")&&c.Kind==CommandKind.EndRegularTurn) {
                    if(turn)code=ExpeditionConstraintCodeV1.PrerequisiteRequired;return true;
                }
                if(Bound(408,"SharedMobileDistanceNotImplemented")&&c.Kind==CommandKind.SelectCombatStance&&c.Combat?.Stance==(int)CombatStance.Mobile) {
                    code=ExpeditionConstraintCodeV1.OperationNotSelected;return true;
                }
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TacticalMovementPolicy.cs"&&c.Kind==CommandKind.TacticalStep) {
                if(Bound(54,"OccupiedTacticalStep")) {
                    if(own&&(s.Actors.Any(x=>x.Id!=c.Actor&&x.X==c.X&&x.Y==c.Y&&PublicPosition(x.Id))
                        ||s.WorldTraversals.Any(x=>x.ActorId!=c.Actor&&observation.Controls(x.ActorId)&&x.ToX==c.X&&x.ToY==c.Y)))
                        code=ExpeditionConstraintCodeV1.PathUnavailable;
                    return true;
                }
                if(Bound(53,"BlockedTacticalStep")) {
                    // These selected maps are fixed public declarations. An additional
                    // observation-only obstruction is not authorized by coordinates.
                    bool KnownBlocked(int x,int y)=>DeclaredGeometryProfile.Selected(s)
                        ?s.DeclaredGeometry!=null&&DeclaredGeometryProfile.HasExpectedLayout(s)&&!DeclaredGeometryProfile.SupportsAnchorAt(s,x,y):!TestOnlyPolicy.Walkable(x,y);
                    var actor=own?s.Actors.Single(x=>x.Id==c.Actor):null;
                    if(actor!=null&&(KnownBlocked(c.X,c.Y)||KnownBlocked(c.X,actor.Y)&&KnownBlocked(actor.X,c.Y)))
                        code=ExpeditionConstraintCodeV1.PathUnavailable;
                    return true;
                }
            }
            // Existing vocabulary /nativeMappings/49 and /455. World movement
            // remains an assessed candidate in combat, not a tactical movement grant.
            if(c.Kind==CommandKind.BeginWorldStep&&s.InventoryCombat&&s.Encounter!=null) {
                if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlyClubAttackPolicy.cs"
                    &&Bound(158,"ClubCommandNotImplemented")) {
                    if(own&&s.Encounter.Order.Contains(c.Actor))code=ExpeditionConstraintCodeV1.OperationNotSelected;
                    return true;
                }
                if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs"
                    &&Bound(407,"ActorOutsideEncounter")) {
                    if(own&&!s.Encounter.Order.Contains(c.Actor))code=ExpeditionConstraintCodeV1.ContextRequired;
                    return true;
                }
            }
            // Existing physical origin /rows/3: only this actor's actual edge
            // independently permits the public busy explanation.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCommandQueries.cs"
                &&Bound(46,"TraversalAlreadyPending")&&c.Kind==CommandKind.BeginWorldStep) {
                if(own&&s.WorldTraversals.Any(x=>x.ActorId==c.Actor))code=ExpeditionConstraintCodeV1.ActorBusy;
                return true;
            }
            // Accepted physical origins /rows/11 and /rows/132. Geometry is
            // independently public only under its exact owning observation predicate.
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCommandQueries.cs"
                &&Bound(92,"Blocked")&&c.Kind==CommandKind.BeginWorldStep) {
                var actor=own?s.Actors.Single(a=>a.Id==c.Actor):null;
                if(actor!=null) {
                    long x=(long)actor.X+c.X,y=(long)actor.Y+c.Y;
                    if(x>=int.MinValue&&x<=int.MaxValue&&y>=int.MinValue&&y<=int.MaxValue) {
                        bool blocked=DeclaredGeometryProfile.Selected(s)
                            ?s.DeclaredGeometry!=null&&DeclaredGeometryProfile.HasExpectedLayout(s)&&!DeclaredGeometryProfile.SupportsAnchorAt(s,(int)x,(int)y)
                            :!TestOnlyPolicy.Walkable((int)x,(int)y);
                        if(blocked)code=ExpeditionConstraintCodeV1.PathUnavailable;
                    }
                }
                return true;
            }
            if(origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedFerrySeal.cs"
                &&Bound(40,"SealOutOfReach")&&c.Kind==CommandKind.TearExposedSeal) {
                if(own&&c.Target==FerryWraithProfile.Seal&&TestOnlySharedWorldPolicy.CanSeeFerrySeal(s,c.Actor))
                    code=ExpeditionConstraintCodeV1.RangeConstraint;
                return true;
            }
            return false;
        }

        private static bool OperatorConstraintDisclosureV1(NativeCommandConstraintV1 constraint)
        {
            if(constraint.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedLaterEncounter.cs")
                return constraint.SourceLine==62&&constraint.NativeCode=="InvalidWorldAdvance";
            if(constraint.SourcePath!="engine/com.decennium.foundation/Runtime/Core/Simulation.cs")return false;
            switch(constraint.SourceLine) {
                case 1313:return constraint.NativeCode=="InvalidCommand";
                case 1320:return constraint.NativeCode=="UnexpectedCombatPayload";
                case 1327:return constraint.NativeCode=="UnexpectedCommandPayload";
                case 1328:return constraint.NativeCode=="CommandFingerprintTooLong";
                case 1329:return constraint.NativeCode=="UnexpectedConsecratePayload";
                case 1422:return constraint.NativeCode=="NotAuthorized";
                case 1439:return constraint.NativeCode=="NotAuthorized";
                case 1563:return constraint.NativeCode=="CommandIdConflict";
                case 1564:return constraint.NativeCode=="StaleRevision";
                case 1580:case 1598:return constraint.NativeCode=="PolicyFailure";
                case 1600:return constraint.NativeCode=="SchemaChangeForbidden";
                case 1607:return constraint.NativeCode=="ClockReversal";
                case 1616:case 1619:return constraint.NativeCode=="InvalidResult";
                default:return false;
            }
        }

        private static bool ProtectedOperatorConstraintV1(Command c,NativeCommandConstraintV1 origin)
            =>origin!=null&&(c.Kind==CommandKind.AdvanceClock
                &&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs"
                &&origin.SourceLine==1003&&origin.NativeCode=="ManufacturingChoicePending"
                ||c.Kind==CommandKind.EndFixedEncounter
                &&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs"
                &&origin.SourceLine==385&&origin.NativeCode=="WrongRegularTurn"
                ||(c.Kind==CommandKind.AdvanceClock||c.Kind==CommandKind.EndFixedEncounter)
                    &&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedStrainRecovery.cs"
                    &&origin.SourceLine==129&&origin.NativeCode=="ExpeditionStrainRecoveryChoicePending"
                ||(c.Kind==CommandKind.AdvanceClock||c.Kind==CommandKind.EndFixedEncounter)
                    &&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs"
                    &&origin.SourceLine==91&&origin.NativeCode=="SanctuaryChoicePending"
                ||c.Kind==CommandKind.EndFixedEncounter
                    &&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs"
                    &&origin.SourceLine==386&&origin.NativeCode=="TacticalChoicePending"
                ||c.Kind==CommandKind.EndFixedEncounter
                    &&origin.SourcePath=="engine/com.decennium.foundation/Laboratory/Model/SharedWorldCombatPolicy.cs"
                    &&origin.SourceLine==389&&origin.NativeCode=="StanceRequired");

        /// <summary>Trusted host assessment of the existing operator routes. The embedding
        /// host must bind this separately from player seats, as with SubmitSessionCommand.
        /// Clock/world permission supplies no character, inventory or pending-choice view.</summary>
        public ExpeditionAssessmentV1 AssessSessionCommandV1(Command command,long expectedObservationRevision)
        {
            lock(gate) {
                var observed=simulation.Capture();
                string profile=observed.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
                    :observed.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                bool authorized=command!=null&&command.Actor==Hero;
                var grant=authorized?SessionCommandGrantV1(command):null;
                bool supported=grant!=null;
                bool factsCoherent=false,conflictingReceipt=false;
                long? factReceiptRevision=null;
                System.Collections.Generic.IReadOnlyList<ExpeditionFactV1> Facts(ExpeditionAssessmentDispositionV1 disposition)
                {
                    if(!authorized||!supported)return Array.Empty<ExpeditionFactV1>();
                    if(!factsCoherent||disposition==ExpeditionAssessmentDispositionV1.NotAuthorized)
                        return UnavailableOperatorFactsV1(command.Kind,ExpeditionFactAvailabilityV1.Withheld);
                    bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                        Func<Authority,Command,NativeCommandAssessmentV1> assess)=>
                            ProjectOperatorAssessmentFactsV1(current,command,factReceiptRevision,conflictingReceipt),
                        out System.Collections.Generic.IReadOnlyList<ExpeditionFactV1> facts);
                    return projected?facts:UnavailableOperatorFactsV1(command.Kind,ExpeditionFactAvailabilityV1.ProjectionUnavailable);
                }

                ExpeditionAssessmentV1 Respond(ExpeditionAssessmentDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,
                    bool? eligible=null,bool? feasible=null,long? receipt=null)
                    =>new ExpeditionAssessmentV1(observed.Revision,profile,authorized?command.Actor:"",
                        authorized?(CommandKind?)command.Kind:null,supported,disposition,
                        code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,eligible,feasible,receipt,
                        Facts(disposition),authorized&&supported&&disposition!=ExpeditionAssessmentDispositionV1.NotAuthorized
                            ?command.Kind==CommandKind.AdvanceClock?ClockObligationsV1:CloseObligationsV1:null);
                ExpeditionAssessmentV1 ProjectionFailure()
                    =>Respond(ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                        ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection);
                if(!authorized)return Respond(ExpeditionAssessmentDispositionV1.NotAuthorized,
                    ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!supported)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!ValidHostPayloadV1(observed,command))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                if(expectedObservationRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.StaleObservation,
                    ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                factsCoherent=true;
                var previous=observed.Receipts.FirstOrDefault(x=>x.Principal==grant.Principal&&x.Id==command.Id);
                conflictingReceipt=previous!=null;
                if(previous==null) {
                    if(command.ExpectedRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        ExpeditionConstraintCodeV1.CommandRevisionStale,ExpeditionDiagnosticStageV1.HostAdmission);
                    if(!SessionTargetAllowedV1(observed,command))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        ExpeditionConstraintCodeV1.TargetUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                }
                // Core retains current authority before conflict/receipt recognition and
                // owns the read context. Exact retry bypasses fresh gameplay/target checks.
                var native=simulation.AssessCommandFactsV1(grant,command,expectedObservationRevision);
                if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted) {
                    factReceiptRevision=native.MatchingReceiptRevision;conflictingReceipt=false;
                    return Respond(ExpeditionAssessmentDispositionV1.AlreadyCommitted,receipt:native.MatchingReceiptRevision);
                }
                if(native.Status==NativeAssessmentStatusV1.Available)
                    return Respond(ExpeditionAssessmentDispositionV1.Available,eligible:native.InitialEligibility,
                        feasible:native.CommitFeasibility);
                if(native.Status==NativeAssessmentStatusV1.VerificationUnavailable)
                    return Respond(ExpeditionAssessmentDispositionV1.VerificationUnavailable,
                        ExpeditionConstraintCodeV1.VerificationUnavailable,ExpeditionDiagnosticStageV1.Verification);
                if(native.Status==NativeAssessmentStatusV1.ProjectionUnavailable
                    ||native.Status==NativeAssessmentStatusV1.Unsupported)return ProjectionFailure();
                if(native.CommitImpossibilityV1.HasValue) {
                    bool disclose=DiscloseAssessedImpossibilityV1(observed,null,command,native.CommitImpossibilityV1.Value,true);
                    return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        disclose?ExpeditionConstraintCodeV1.InvalidRequest:ExpeditionConstraintCodeV1.RequestUnavailable,
                        disclose?PublicAssessmentStageV1(native.NativeEnforcementStage):null,
                        eligible:native.InitialEligibility,feasible:native.CommitFeasibility);
                }
                if(!AssessmentDiagnosticBindingsV1.TryGet(native.Constraint,out var code)) {
                    // These indexed native origins require OWN_PENDING / OWN_ACTOR.
                    // The clock/world operator has neither observation grant.
                    if(!ProtectedOperatorConstraintV1(command,native.Constraint))return ProjectionFailure();
                    code=ExpeditionConstraintCodeV1.RequestUnavailable;
                }
                // Only exact registered request/authority/identity origins below have
                // an operator disclosure predicate independent of character observation.
                // Other known origins retain their protected fallback; missing bindings
                // above remain projection defects rather than silently becoming a denial.
                if(!OperatorConstraintDisclosureV1(native.Constraint))code=ExpeditionConstraintCodeV1.RequestUnavailable;
                return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable
                    ?ExpeditionAssessmentDispositionV1.NotAuthorized:ExpeditionAssessmentDispositionV1.Unavailable,
                    code,code==ExpeditionConstraintCodeV1.RequestUnavailable?null:PublicAssessmentStageV1(native.NativeEnforcementStage),
                    native.InitialEligibility,native.CommitFeasibility);
            }
        }

        private static bool AutomaticDefenderAssessmentKindV1(CommandKind kind)
            => kind==CommandKind.SelectCombatStance || kind==CommandKind.AttackClub
                || kind==CommandKind.TacticalStep || kind==CommandKind.EndRegularTurn
                || kind==CommandKind.RespondOpportunityAttack;

        /// <summary>Trusted LaterDefender assessment. Explicit Presence/Sanctuary retain
        /// their supplied grant; automatic kinds use the controller's canonical grant.
        /// This read adds no manual dispatch route and grants no party observation.</summary>
        private ExpeditionAssessmentV1 AssessDefenderCommandBaseV1(Authority grant,Command command,
            long expectedObservationRevision)
        {
            lock(gate) {
                var observed=simulation.Capture();
                string profile=observed.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
                    :observed.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                bool authorized=LaterDefenderController.HasGrant(grant)
                    &&command?.Actor==TestOnlySharedWorldPolicy.LaterDefenderId;
                bool explicitRoute=authorized&&(command.Kind==CommandKind.UseIntimidatingPresence
                    ||command.Kind==CommandKind.RespondSanctuary);
                bool supported=authorized&&(explicitRoute
                    ?command.Kind==CommandKind.UseIntimidatingPresence?observed.ConnectedFrightened:observed.ConnectedClericCasting
                    :AutomaticDefenderAssessmentKindV1(command.Kind)
                        &&((ICommandAdmissionPolicy)policy).SupportsAdmission(command.Kind));
                ExpeditionAssessmentV1 Respond(ExpeditionAssessmentDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,
                    bool? eligible=null,bool? feasible=null,long? receipt=null)
                    =>new ExpeditionAssessmentV1(observed.Revision,profile,authorized?command.Actor:"",
                        authorized?(CommandKind?)command.Kind:null,supported,disposition,
                        code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,eligible,feasible,receipt);
                ExpeditionAssessmentV1 ProjectionFailure()
                    =>Respond(ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                        ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection);
                ExpeditionAssessmentV1 Project(NativeCommandAssessmentV1 native)
                {
                    if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted)
                        return Respond(ExpeditionAssessmentDispositionV1.AlreadyCommitted,receipt:native.MatchingReceiptRevision);
                    if(native.Status==NativeAssessmentStatusV1.Available)
                        return Respond(ExpeditionAssessmentDispositionV1.Available,
                            eligible:native.InitialEligibility,feasible:native.CommitFeasibility);
                    if(native.Status==NativeAssessmentStatusV1.StaleObservation)
                        return Respond(ExpeditionAssessmentDispositionV1.StaleObservation,
                            ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                    if(native.Status==NativeAssessmentStatusV1.VerificationUnavailable)
                        return Respond(ExpeditionAssessmentDispositionV1.VerificationUnavailable,
                            ExpeditionConstraintCodeV1.VerificationUnavailable,ExpeditionDiagnosticStageV1.Verification);
                    if(native.Status==NativeAssessmentStatusV1.ProjectionUnavailable
                        ||native.Status==NativeAssessmentStatusV1.Unsupported)return ProjectionFailure();
                    if(native.CommitImpossibilityV1.HasValue) {
                        bool disclose=DiscloseAssessedImpossibilityV1(observed,null,command,native.CommitImpossibilityV1.Value);
                        return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                            disclose?ExpeditionConstraintCodeV1.InvalidRequest:ExpeditionConstraintCodeV1.RequestUnavailable,
                            disclose?PublicAssessmentStageV1(native.NativeEnforcementStage):null,
                            eligible:native.InitialEligibility,feasible:native.CommitFeasibility);
                    }
                    if(!AssessmentDiagnosticBindingsV1.TryGet(native.Constraint,out var code)) {
                        if(!RegisteredDefenderCatalogConstraintV1(command.Kind,native.Constraint))return ProjectionFailure();
                        code=ExpeditionConstraintCodeV1.RequestUnavailable;
                    }
                    // Only the registered Core request/grant/receipt origins have an
                    // independent disclosure predicate here. Defender control is not a
                    // party inventory, target or pending-choice disclosure entitlement.
                    if(native.Constraint.SourcePath!="engine/com.decennium.foundation/Runtime/Core/Simulation.cs"
                        ||!OperatorConstraintDisclosureV1(native.Constraint))code=ExpeditionConstraintCodeV1.RequestUnavailable;
                    return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable
                        ?ExpeditionAssessmentDispositionV1.NotAuthorized:ExpeditionAssessmentDispositionV1.Unavailable,
                        code,code==ExpeditionConstraintCodeV1.RequestUnavailable?null:PublicAssessmentStageV1(native.NativeEnforcementStage),
                        native.InitialEligibility,native.CommitFeasibility);
                }
                if(!authorized)return Respond(ExpeditionAssessmentDispositionV1.NotAuthorized,
                    ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!supported)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                if(explicitRoute) {
                    if(!ValidHostPayloadV1(observed,command))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                    if(expectedObservationRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.StaleObservation,
                        ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                    var previous=observed.Receipts.FirstOrDefault(x=>x.Principal==grant.Principal&&x.Id==command.Id);
                    if(previous==null) {
                        if(command.ExpectedRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                            ExpeditionConstraintCodeV1.CommandRevisionStale,ExpeditionDiagnosticStageV1.HostAdmission);
                        bool target=command.Kind==CommandKind.UseIntimidatingPresence?command.IntimidatingPresence!=null
                            :TestOnlySharedWorldPolicy.PendingSanctuary(observed)?.Id==command.Target;
                        if(!target)return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                            ExpeditionConstraintCodeV1.TargetUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                    }
                    return Project(simulation.AssessCommandFactsV1(grant,command,expectedObservationRevision));
                }
                // Preserve automatic admission order: support above, canonical grant,
                // Core authority/shape/retry, then fresh controller context and eligibility.
                // No Plan, legacy admission resolver or fallback is invoked by this read.
                var effective=LaterDefenderController.DefenderAuthority();
                var preflight=simulation.AssessHostPreflightV1(effective,command,expectedObservationRevision);
                if(preflight.Status!=NativeAssessmentStatusV1.Available)return Project(preflight);
                bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    var failure=policy.DefenderAdmissionContextConstraintV1(current,command);
                    if(failure!=null)return Project(new NativeCommandAssessmentV1(current.Revision,false,null,failure));
                    return Project(assess(effective,command));
                },out ExpeditionAssessmentV1 result);
                return projected?result:ProjectionFailure();
            }
        }

        private ExpeditionAssessmentV1 AssessSeatCommandBaseV1(ExpeditionSeat seat, Command command,
            long expectedObservationRevision)
        {
            lock (gate) {
                var observed=simulation.Capture();
                string profile=observed.BishopEntry!=null?"TEST_ONLY.bishop-entry-v1"
                    :observed.PostRecoveryEncounter!=null?"TEST_ONLY.post-recovery-encounter-v1":Profile;
                var grant=SeatCommandGrant(observed,seat,command);
                var observationGrant=SeatGrant(seat);
                bool authorized=grant!=null && command!=null && grant.Controls(command.Actor);
                bool supported=false;
                ExpeditionAssessmentV1 Respond(ExpeditionAssessmentDispositionV1 disposition,
                    ExpeditionConstraintCodeV1? code=null,ExpeditionDiagnosticStageV1? stage=null,
                    bool? eligible=null,bool? feasible=null,long? receipt=null)
                    => new ExpeditionAssessmentV1(observed.Revision,profile,authorized?command.Actor:"",
                        authorized?(CommandKind?)command.Kind:null,supported,disposition,
                        code.HasValue?new ExpeditionDiagnosticV1(code.Value,stage):null,eligible,feasible,receipt);
                ExpeditionAssessmentV1 ProjectionFailure()
                    => Respond(ExpeditionAssessmentDispositionV1.ProjectionUnavailable,
                        ExpeditionConstraintCodeV1.ProjectionUnavailable,ExpeditionDiagnosticStageV1.Projection);
                if(!authorized)return Respond(ExpeditionAssessmentDispositionV1.NotAuthorized,
                    ExpeditionConstraintCodeV1.AuthorityUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                if(!ExposedCommand(observed,seat,command.Kind))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.OperationNotSelected,ExpeditionDiagnosticStageV1.HostAdmission);
                supported=true;
                grant=SubmissionGrantAfterHostPrefixV1(observed,seat,command,grant);
                if(!ValidHostPayloadV1(observed,command))return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                    ExpeditionConstraintCodeV1.InvalidRequest,ExpeditionDiagnosticStageV1.HostAdmission);
                if(expectedObservationRevision!=observed.Revision)return Respond(ExpeditionAssessmentDispositionV1.StaleObservation,
                    ExpeditionConstraintCodeV1.ObservationRevisionStale,ExpeditionDiagnosticStageV1.Observation);
                var previous=observed.Receipts.FirstOrDefault(x=>x.Principal==grant.Principal && x.Id==command.Id);
                if(previous==null && command.ExpectedRevision!=observed.Revision)
                    return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                        ExpeditionConstraintCodeV1.CommandRevisionStale,ExpeditionDiagnosticStageV1.HostAdmission);

                bool projected=simulation.TryReadCurrentV1((Snapshot current,NativeReadContextV1 context,
                    Func<Authority,Command,NativeCommandAssessmentV1> assess)=> {
                    using var conditions=ConditionResolutionScope.EnterRead(context,current);
                    if(previous==null && !KnownTarget(current,seat,command))
                        return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                            ExpeditionConstraintCodeV1.TargetUnavailable,ExpeditionDiagnosticStageV1.HostAdmission);
                    // Core current authority precedes disclosure of either a matching retry
                    // or a conflict. Exact retries do not run fresh gameplay eligibility.
                    var native=assess(grant,command);
                    if(native.Status==NativeAssessmentStatusV1.AlreadyCommitted)
                        return Respond(ExpeditionAssessmentDispositionV1.AlreadyCommitted,receipt:native.MatchingReceiptRevision);
                    if(native.Status==NativeAssessmentStatusV1.VerificationUnavailable)
                        return Respond(ExpeditionAssessmentDispositionV1.VerificationUnavailable,
                            ExpeditionConstraintCodeV1.VerificationUnavailable,ExpeditionDiagnosticStageV1.Verification);
                    if(native.Status==NativeAssessmentStatusV1.Available)
                        return Respond(ExpeditionAssessmentDispositionV1.Available,
                            eligible:native.InitialEligibility,feasible:native.CommitFeasibility);
                    if(native.Status==NativeAssessmentStatusV1.ProjectionUnavailable
                        ||native.Status==NativeAssessmentStatusV1.Unsupported)return ProjectionFailure();
                    if(native.CommitImpossibilityV1.HasValue) {
                        bool disclose=DiscloseAssessedImpossibilityV1(current,observationGrant,command,native.CommitImpossibilityV1.Value);
                        return Respond(ExpeditionAssessmentDispositionV1.Unavailable,
                            disclose?ExpeditionConstraintCodeV1.InvalidRequest:ExpeditionConstraintCodeV1.RequestUnavailable,
                            disclose?PublicAssessmentStageV1(native.NativeEnforcementStage):null,
                            eligible:native.InitialEligibility,feasible:native.CommitFeasibility);
                    }
                    if(!TryProjectAssessmentConstraintV1(current,grant,observationGrant,command,native.Constraint,out var code))return ProjectionFailure();
                    var stage=code==ExpeditionConstraintCodeV1.RequestUnavailable
                        ?(ExpeditionDiagnosticStageV1?)null:PublicAssessmentStageV1(native.NativeEnforcementStage);
                    return Respond(code==ExpeditionConstraintCodeV1.AuthorityUnavailable
                        ?ExpeditionAssessmentDispositionV1.NotAuthorized:ExpeditionAssessmentDispositionV1.Unavailable,
                        code,stage,native.InitialEligibility,native.CommitFeasibility);
                },out ExpeditionAssessmentV1 result);
                return projected?result:ProjectionFailure();
            }
        }
    }
    public sealed partial class TestOnlySharedWorldPolicy
    {
        // Read-only delegations preserve exact native selectors; no guard is invoked.
        internal static bool StartsActivityForDiagnosticV1(Command c)=>StartsOrResumesActivityWork(c);
        internal static SpellTurnIdentity CastingTurnForDiagnosticV1(Snapshot s,string actor)=>CurrentCastingTurn(s,actor);
    }

}
#endif
