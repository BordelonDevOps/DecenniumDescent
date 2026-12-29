#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy : ICommandAssessmentFactsPolicyV1
    {
        // Incremental implementation inventory, not the final INT-05 operation catalog.
        bool ICommandAssessmentFactsPolicyV1.SupportsAssessment(CommandKind kind)
            => sourceCampfireApproach&&CampfireApproachProfile.IsCommand(kind) || sourceCampfirePoison&&SourcePoisonCommand(kind) || kind == CommandKind.CastKnownSpell || kind == CommandKind.AcquireEarnedSpell
                || kind == CommandKind.AdvanceClock || kind == CommandKind.TearExposedSeal
                || kind == CommandKind.UseIntimidatingPresence
                || connectedClericCasting && (kind == CommandKind.EndSpellConcentration
                || kind == CommandKind.GroundCastingStrain || kind == CommandKind.FocusDetectedAura || kind == CommandKind.RespondSanctuary)
                || ClericLongRestProfile.IsCommand(kind) || kind == CommandKind.UseHealingRite
                || kind == CommandKind.UseDivineInvocation || kind == CommandKind.UseConsecrate || kind == CommandKind.UseLayOnHands
                || kind == CommandKind.UseDivineSmite || sourceCampfireProtective && CampfireProtectiveProfile.IsCommand(kind)
                || sourceCampfireGuardian && CampfireGuardianProfile.IsCommand(kind)
                || bulwarkCampfire && kind == CommandKind.TakeGuard
                || medicCampfire && kind == CommandKind.UseTraumaResponse
                || wardCampfire && CampfireWardProfile.Own(kind)
                || chantCampfire && CampfireChantCommands.Own(kind)
                || coordinatedCampfire && CampfireCoordinatedProfile.Own(kind)
                || sourceCampfireFeint && kind == CommandKind.UseFeint
                || kind == CommandKind.ResolveMercifulSmite || kind == CommandKind.AllocateMercifulSmiteHealing
                || ShortRestBerth.IsCommand(kind) || kind == CommandKind.ConsumeDecay
                || WoundTreatmentStation.IsCommand(kind) || kind == CommandKind.StabilizeCompanion
                || kind == CommandKind.Hide || kind == CommandKind.Search || kind == CommandKind.CancelExplorationHide
                || kind == CommandKind.CancelExplorationSearch
                || kind == CommandKind.ResolveExpeditionStrainRecovery
                || kind == CommandKind.StartHavenAppraisal || kind == CommandKind.StartExpeditionBill
                || IsHavenSaleCommand(kind) || kind == CommandKind.PurchaseHavenMeal
                || kind == CommandKind.AcceptNextCharter || kind == CommandKind.StartCharterAttempt
                || kind == CommandKind.ObserveCharterApproach
                || TestOnlyFillingPolicy.IsWaterFillCommand(kind)
                || kind==CommandKind.StartIntake || kind==CommandKind.InterruptIntake || kind==CommandKind.Interact
                || kind==CommandKind.BeginWorldStep || kind==CommandKind.SuspendWorldStep || kind==CommandKind.ResumeWorldStep
                || IsReactionAssessmentKindV1(kind) || IsFormationCommandKindV1(kind) || IsTacticalDeclarationKindV1(kind) || IsRangedAssessmentKindV1(kind) || IsRegularMeleeKindV1(kind) || IsBasicTacticalKindV1(kind) || ReinforcementValidation.IsInstruction(kind) || PortableCommand(kind) || IsPhysicalInventoryKindV1(kind)
                || sourceCampfireMelee&&(kind==CommandKind.BeginFixedEncounter||kind==CommandKind.HandleMeleeWeapon||kind==CommandKind.ReleaseMeleeGrip)
                || sourceCampfireHealing&&kind==CommandKind.SelectMercyBeneficiaries
                || sourceCampfireOverwatch&&SourceOverwatchCommand(kind)
                || kind==CommandKind.StartMining || kind==CommandKind.PauseMining || kind==CommandKind.ResumeMining
                || ManufacturingCommand(kind) || FormulaCommand(kind)
                || HarvestPreservationTreatmentCommand(kind)
                || kind == CommandKind.CloseExpeditionEpisode
                || kind == CommandKind.StartNextCharterPlan
                || kind == CommandKind.AwardCharacterMilestone || kind == CommandKind.AdvanceCharacterLevel;
        bool ICommandAssessmentFactsPolicyV1.RequiresVerifiedAssessment(CommandKind kind)
            => kind == CommandKind.StartNextCharterPlan && verifiedPlanningPassage;

        NativeCommandAssessmentV1 ICommandAssessmentFactsPolicyV1.AssessFacts(NativeReadContextV1 context,
            Snapshot current, Authority authority, Command command)
        {
            if (((ICommandAssessmentFactsPolicyV1)this).RequiresVerifiedAssessment(command.Kind))
                throw new InvalidOperationException("This operation requires its owning verified checkpoint.");
            return AssessInitialFactsV1(context,current,command);
        }

        private static bool IsFormationCommandKindV1(CommandKind kind)
            =>kind==CommandKind.OfferCommandStep||kind==CommandKind.RespondCommandStep
                ||kind==CommandKind.ActivateDefensiveFormation||kind==CommandKind.RespondDefensiveFormation;

        private static NativeCommandConstraintV1 FormationOutsideEncounterConstraintV1(Command c)
        {
            if(c.Kind==CommandKind.OfferCommandStep||c.Kind==CommandKind.RespondCommandStep)return new NativeCommandConstraintV1("CommandStepRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1053);
            if(c.Kind==CommandKind.ActivateDefensiveFormation||c.Kind==CommandKind.RespondDefensiveFormation)
                return new NativeCommandConstraintV1("DefensiveFormationRequiresEncounter", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1055);
            return null;
        }

        private static bool IsTacticalDeclarationKindV1(CommandKind kind)
            =>kind==CommandKind.TacticalStep||kind==CommandKind.TacticalRepositionStep
                ||kind==CommandKind.ActivateTacticalReposition||kind==CommandKind.Ready
                ||kind==CommandKind.DesignateOverwatch||kind==CommandKind.CurePeriodicRider;

        private static bool IsRangedAssessmentKindV1(CommandKind kind)
            =>kind==CommandKind.SniperShot||kind==CommandKind.AttackRepeatingCrossbow||kind==CommandKind.ReloadRepeatingCrossbow
                ||kind==CommandKind.WarningShot||kind==CommandKind.CoveringFire
                ||kind==CommandKind.SuppressionFire||kind==CommandKind.TacticalAssessment;

        private NativeCommandConstraintV1 RangedCalendarConstraintV1(Snapshot s,Command c)
        {
            var prefix=CalendarPendingNonResponseConstraintV1(s,c);if(prefix!=null)return prefix;
            if(c.Kind==CommandKind.TacticalAssessment)return AssessTacticalAssessmentConstraintV1(s,c,out _);
            if(c.Kind==CommandKind.SuppressionFire)return AssessSuppressionFireConstraintV1(s,c,out _);
            return AssessRepeatingCrossbowConstraintV1(s,c,out _);
        }

        private NativeCommandAssessmentV1 AssessInitialFactsV1(NativeReadContextV1 context,
            Snapshot current, Command command, PlanningPassage? passage = null)
        {
            NativeCommandAssessmentV1 initial;
            try {initial=AssessEligibilityFactsV1(context,current,command,passage);}
            catch(InitialGuardArithmeticFailureV1) {return NativeCommandAssessmentV1.GuardArithmeticImpossibleAtV1(current.Revision);}
            if(!initial.Admissible||initial.InitialEligibility!=true)return initial;
            var arithmetic=ImmediateArithmeticImpossibilityV1(current,command);
            if(arithmetic.HasValue)return NativeCommandAssessmentV1.ArithmeticImpossibleAtV1(current.Revision,arithmetic.Value);
            var schedule=MandatoryScheduleImpossibilityV1(current,command);
            if(schedule!=null)return schedule;
            if(current.Consecration==null)return initial;
            // Consecration validation unconditionally decodes every committed receipt.
            // A successful candidate cannot remove its selected envelope. Check only
            // immutable grammar, never a candidate, resolver, RNG or historical replay.
            try {
                CommandHistory.Read(new CommandReceipt {Principal="TEST_ONLY.receipt-feasibility",Id=command.Id,
                    Revision=checked(current.Revision+1),Fingerprint=command.Fingerprint});
            }
            catch(ArgumentException) {
                return NativeCommandAssessmentV1.ReceiptGrammarImpossibleAtV1(current.Revision);
            }
            return initial;
        }

        // Per-call arithmetic evidence from individually named initial-guard expressions.
        // Outside an owning inspection the original exception propagates unchanged.
        // No last-failure state, candidate, guard replay or execution callback is retained.
        private sealed class InitialGuardArithmeticFailureV1 : Exception
        {
            internal string Site { get; }
            internal InitialGuardArithmeticFailureV1(string site,OverflowException inner):base("Initial guard arithmetic is unrepresentable.",inner)
            {Site=site;}
        }
        private static T GuardArithmeticV1<T>(string site,Func<T> expression)
        {
            try {return expression();}
            catch(OverflowException ex) when(NativeReadInspectionV1.IsInspecting)
            {throw new InitialGuardArithmeticFailureV1(site,ex);}
        }

        private NativeCommandAssessmentV1 MandatoryScheduleImpossibilityV1(Snapshot s,Command c)
        {
            // Every selector below follows completed initial admission. The callbacks
            // contain only the named mandatory arithmetic, never admission or execution.
            NativeCommandAssessmentV1 Calculate(bool continuation,Action expression) {
                try {expression();return null;}
                catch(OverflowException) {return NativeCommandAssessmentV1.ArithmeticImpossibleAtV1(s.Revision,
                    continuation?NativeCommitImpossibilityV1.ContinuationScheduleArithmetic:NativeCommitImpossibilityV1.ImmediateScheduleArithmetic);}
            }
            if(c.Kind==CommandKind.StartWaterFill)
                return Calculate(true,()=>{_=CampGreens.Add(s.RuleClock,CampGreens.Subtract(new RuleTime(60),default));});
            if(c.Kind==CommandKind.ResumeWaterFill) {
                var job=s.WaterFills.Single(x=>x.Id==c.Target);
                return job.Status==WaterFillStatus.Paused?Calculate(false,()=>{_=CampGreens.Add(s.RuleClock,CampGreens.Subtract(new RuleTime(60),job.Progress));}):null;
            }
            if(c.Kind==CommandKind.StartFormulaResearch) {
                string recipe=SharedResearchFixture.RecipeForSelector(c.Y);
                long hours=SharedResearchFixture.MinimumResearchHours(recipe);
                return Calculate(false,()=>{_=CampGreens.Add(s.RuleClock,FormulaResearchRules.RequiredTime(hours));});
            }
            if(c.Kind==CommandKind.ResumeFormulaWork) {
                var job=s.FormulaWork.Single(x=>x.Id==c.Target);
                return job.Status==FormulaWorkStatus.Paused?Calculate(false,()=>{_=CampGreens.Add(s.RuleClock,job.Work.Remaining);}):null;
            }
            if(c.Kind==CommandKind.StartManufacturing) {
                var recipe=ManufacturingRules.Recipe(c.Target);
                return Calculate(true,()=>{
                    // ActiveWorkProgress.Required sums both phases before Remaining
                    // subtracts the zero retained work of the new order.
                    var required=RuleQuantity.Sum(new[]{new RuleQuantity(recipe.FirstPhase.Numerator,recipe.FirstPhase.Denominator),
                        new RuleQuantity(recipe.RemainingPhase.Numerator,recipe.RemainingPhase.Denominator)});
                    var remaining=required-default(RuleQuantity);
                    _=CampGreens.Add(s.RuleClock,new RuleTime(remaining.Numerator,remaining.Denominator));
                });
            }
            if(c.Kind==CommandKind.ResumeManufacturing) {
                var job=s.ManufacturingOrders.Single(x=>x.Id==c.Target);
                return job.Status==ManufacturingStatus.Paused?Calculate(false,()=>{_=CampGreens.Add(s.RuleClock,job.Work.Remaining);}):null;
            }
            if(c.Kind==CommandKind.ResumeMining) {
                var job=s.MiningAttempts.Single(x=>x.Id==c.Target);
                return job.Status==MiningAttemptStatus.Paused?Calculate(false,()=>{
                    _=AddMiningTime(s.RuleClock,SubtractMiningTime(new RuleTime(job.DurationSeconds),job.WorkDone));}):null;
            }
            if(!s.InventoryCombat&&(c.Kind==CommandKind.HandlePortableEquipment||c.Kind==CommandKind.OpenPortableContainer
                ||c.Kind==CommandKind.ClosePortableContainer||c.Kind==CommandKind.EquipPortableItem||c.Kind==CommandKind.RemovePortableItem
                ||c.Kind==CommandKind.HandleInventory||c.Kind==CommandKind.HandleVessel))
                return Calculate(false,()=>{_=s.RuleClock.AddSeconds(1);});
            if(s.InventoryCombat&&c.Kind==CommandKind.HandleInventory) {
                var amount=s.Work.Lots.Single(x=>x.Id==c.Target).Amount;
                return Calculate(true,()=>{_=amount-c.Inventory.Amount;});
            }
            if(c.Kind==CommandKind.Interact&&IsSupplyCacheCommand(c)&&!s.InventoryCombat
                &&(SupplyCacheInteraction)c.X==SupplyCacheInteraction.PickWithTools)
                return Calculate(false,()=>{_=s.RuleClock.AddSeconds(6);});
            if(c.Kind==CommandKind.Interact&&IsFishingTrapCommand(c)) {
                var operation=(FishingTrapInteraction)c.X;
                if(operation==FishingTrapInteraction.Set) {
                    var first=Calculate(false,()=>{_=s.RuleClock.AddSeconds(300);});
                    return first??(fishingTrapLegacy?null:Calculate(true,()=>{_=s.RuleClock.AddSeconds(3300);}));
                }
                if(operation==FishingTrapInteraction.Resume) {
                    var job=CurrentFishingTrap(s,c.Actor);
                    return Calculate(false,()=>{
                        var remaining=RuleTime.FromFraction((System.Numerics.BigInteger)300*job.SetupLabor.Denominator-job.SetupLabor.Numerator,job.SetupLabor.Denominator);
                        _=AddTime(s.RuleClock,remaining);
                    });
                }
                if(operation==FishingTrapInteraction.Retrieve)return Calculate(false,()=>{_=AddTime(s.RuleClock,new RuleTime(300));});
                if(operation==FishingTrapInteraction.ResumeRetrieval) {
                    var profile=FishingTrapProfile(c.Target);
                    var job=s.FishingTrapRetrievals.Single(x=>x.TrapId==profile.TrapIdentity&&x.Status==FishingTrapRetrievalStatus.Paused);
                    return Calculate(false,()=>{
                        var remaining=RuleTime.FromFraction((System.Numerics.BigInteger)300*job.WorkDone.Denominator-job.WorkDone.Numerator,job.WorkDone.Denominator);
                        _=AddTime(s.RuleClock,remaining);
                    });
                }
            }
            if(c.Kind==CommandKind.BeginShortRest||c.Kind==CommandKind.BeginMutationShortRest)
                return Calculate(false,()=>{_=s.RuleClock.AddSeconds(ShortRestBerth.DurationSeconds);});
            if(c.Kind==CommandKind.StartWoundTreatment)
                return Calculate(false,()=>{_=s.RuleClock.AddSeconds(WoundTreatmentStation.DurationSeconds);});
            if(c.Kind==CommandKind.ConsumeDecay)
                return Calculate(true,()=>{_=s.RuleClock.AddSeconds(3600);});
            if(CampfireBlessingProfile.IsSelected(s)&&c.Kind==CommandKind.CastKnownSpell)
                return Calculate(false,()=>{_=s.WorldSchedule.Start(checked(s.Encounter.TurnOrdinal+(long)s.WorldSchedule.Order.Count));});
            if(c.Kind==CommandKind.CastKnownSpell&&PersistentSpell(c.SpellCast.SpellId)) {
                string spell=c.SpellCast.SpellId;var turn=CurrentMagicalActionOrigin(s,c.Actor);var epoch=WorldTiming.ForActor(s,c.Actor);
                return Calculate(true,()=>{
                    // The native resolver computes local even for absolute-expiry spells.
                    long local=s.OrdinaryMagic!=null?OrdinaryMagicProfile.NextOwnerStart(s,epoch,s.RuleClock):turn.LocalStart+epoch.Order.Count;
                    if(spell=="arcane-ward") {_=epoch.Start(local);_=WorldTiming.TurnOrdinal(s,epoch.Id,local);}
                    else _=s.RuleClock.AddSeconds(spell=="detect-magic"?600:60);
                });
            }
            if(c.Kind==CommandKind.UseConsecrate) {
                if(CampfireConsecrationProfile.IsSelected(s))
                    return Calculate(false,()=>{_=s.WorldSchedule.Start(checked(s.Encounter.TurnOrdinal+3L*s.WorldSchedule.Order.Count));});
                var origin=CurrentMagicalActionOrigin(s,c.Actor);
                var epoch=s.OrdinaryMagic==null?WorldTiming.ForActor(s,c.Actor):WorldTiming.FindEpoch(s,origin.EpochId);
                return Calculate(false,()=>{
                    long local=s.OrdinaryMagic==null?epoch.LatestStart(c.Actor,epoch.ProcessedSlot):origin.LocalStart;
                    _=s.InventoryCombat?epoch.Start(checked(local+3L*epoch.Order.Count)):s.RuleClock.AddSeconds(18);
                });
            }
            return null;
        }

        // Required arithmetic after shared guards and before candidate mutation. Each
        // reduction is in native order; this is not a forecast PolicyFailure or new rule.
        private static NativeCommitImpossibilityV1? ImmediateArithmeticImpossibilityV1(Snapshot s,Command c)
        {
            NativeCommitImpossibilityV1 proof;
            switch(c.Kind) {
                case CommandKind.AdvanceClock:proof=NativeCommitImpossibilityV1.ClockEndpointArithmetic;break;
                case CommandKind.StartIntake:proof=NativeCommitImpossibilityV1.IntakeScheduleArithmetic;break;
                case CommandKind.PortionInventory:proof=NativeCommitImpossibilityV1.PortionRemainderArithmetic;break;
                default:return null;
            }
            try {
                if(c.Kind==CommandKind.AdvanceClock) {
                    // TestOnlySharedWorldPolicy: endpoint before AdvanceTo.
                    _=CampGreens.Add(s.RuleClock,new RuleTime(c.X,c.Y));
                } else if(c.Kind==CommandKind.StartIntake) {
                    // OrdinaryInventory.StartIntake: duration reduction, then end reduction.
                    var item=s.InventoryLots.Single(x=>x.LotId==c.Target);
                    var duration=OrdinaryInventory.Duration(c.Inventory.Amount,OrdinaryInventory.SecondsPerUnit(item.Nutrition));
                    _=CampGreens.Add(s.RuleClock,duration);
                } else {
                    // OrdinaryInventory.Descendant: remainder before WorkLedger creation.
                    _=s.Work.Lots.Single(x=>x.Id==c.Target).Amount-c.Inventory.Amount;
                }
            } catch(OverflowException) {return proof;}
            return null;
        }

        private NativeCommandAssessmentV1 AssessEligibilityFactsV1(NativeReadContextV1 context,
            Snapshot current, Command command, PlanningPassage? passage = null)
        {
            using var conditions = ConditionResolutionScope.EnterRead(context, current);
            if(command.Kind==CommandKind.StartNextCharterPlan && nextCharterPlanProfile!=null
                && (!passage.HasValue || !passage.Value.Covers(current,nextCharterPlanProfile.Terms,current.Revision)))
                return NativeCommandAssessmentV1.VerificationUnavailableAt(current.Revision);
            if (!((ICommandAssessmentFactsPolicyV1)this).SupportsAssessment(command.Kind))
                throw new InvalidOperationException("Native assessment extraction is incomplete for this operation.");
            if(command.Kind==CommandKind.Interact && !IsSupplyCacheCommand(command) && !IsFishingTrapCommand(command))
                return NativeCommandAssessmentV1.VerificationUnavailableAt(current.Revision);
            var failure = WorldOpeningConstraintV1(current, command);
            // Native long-rest requests return before the active-rest interruption gate,
            // Sanctuary, Guidance and physical checks. Preserve this early branch exactly.
            if (ClericLongRestProfile.IsCommand(command.Kind))
                return InitialAssessmentV1(current, failure ?? ClericLongRestConstraintV1(current, command));
            failure = failure ?? ActiveLongRestInterruptionV1(current, command);
            if (current.ConnectedClericCasting && (PendingSanctuary(current) != null || command.Kind==CommandKind.RespondSanctuary))
                return InitialAssessmentV1(current,failure??AssessSanctuaryResponseConstraintV1(current,command,out _));
            if(IsRegularMeleeKindV1(command.Kind))
                return InitialAssessmentV1(current,failure??MeleeInitialConstraintV1(current,command));
            if(IsReactionAssessmentKindV1(command.Kind))
                return ReactionAssessmentV1(current,command,failure??ReactionInitialConstraintV1(current,command));
            failure = failure ?? GuidanceChoiceConstraintV1(current, command)
                ?? SpellCastingProfile.PhysicalConstraintV1(current, command)
                ?? SelectedInitialConstraintV1(current, command, passage);
            return InitialAssessmentV1(current, failure);
        }

        private NativeCommandConstraintV1 SelectedInitialConstraintV1(Snapshot current, Command command, PlanningPassage? passage = null)
        {
            if(command.Kind==CommandKind.TakeGuard)return GuardConstraint(current,command);
            if(command.Kind==CommandKind.UseTraumaResponse)return TraumaConstraint(current,command);
            if(CampfireWardProfile.Own(command.Kind))return WardConstraint(current,command);
            if(CampfireChantCommands.Own(command.Kind))return SacredChantConstraint(current,command);
            if(CoordinatedThiefAction(current,command))return CoordinatedThiefConstraintV1(current,command);
            if(SourceApproachOwnCommand(current,command))return SourceApproachCommandConstraintV1(current,command);
            if(CampfireOverwatchProfile.IsSelected(current)&&SourceOverwatchCommand(command.Kind))return SourceOverwatchCommandConstraintV1(current,command);
            switch (command.Kind) {
                case CommandKind.BeginPoisonPreparation:
                case CommandKind.InterruptPoisonPreparation:
                case CommandKind.ApplyPreparedPoison: return SourcePoisonCommandConstraintV1(current,command);
                case CommandKind.BeginFixedEncounter:
                    return BeforeWorkBranchConstraintV1(current,command)??CalendarEntryConstraintV1(current,command);
                case CommandKind.TearExposedSeal:
                    return BeforeWorkBranchConstraintV1(current,command)??AssessFerrySealConstraintV1(current,command);
                case CommandKind.AdvanceClock:
                    if(CampfirePoisonProfile.IsSelected(current))return SourcePoisonClockConstraintV1(current,command);
                    return BeforeWorkBranchConstraintV1(current,command)
                        ??(connectedCombat!=null&&current.InventoryCombat?CalendarClockConstraintV1(command)
                            :command.Combat!=null?SharedUnimplementedConstraintV1(command):WorldAdvancePayloadConstraintV1(command));
                case CommandKind.CastKnownSpell: return CampfireBlessingProfile.IsSelected(current)
                    ? SourceBlessingConstraintV1(current,command) : current.ConnectedClericCasting
                    ? SpellCastConstraintV1(current, command) : ClericRepertoireProfile.CommandConstraintV1(current, command);
                case CommandKind.AcquireEarnedSpell: return ClericRepertoireProfile.CommandConstraintV1(current, command);
                case CommandKind.UseIntimidatingPresence: return IntimidatingPresenceConstraintV1(current, command);
                case CommandKind.UseConsecrate: return ConsecrateConstraintV1(current, command);
                case CommandKind.UseDivineInvocation: return DivineInvocationConstraintV1(current, command);
                case CommandKind.UseProtectiveStance:
                case CommandKind.RespondInterpose: return SourceProtectiveConstraintV1(current,command);
                case CommandKind.UseRighteousChallenge:
                case CommandKind.UseBolsteringPresence: return SourceGuardianConstraintV1(current,command);
                case CommandKind.UseFeint: return SourceFeintConstraintV1(current,command);
                case CommandKind.UseDivineSmite: return SourceDivineSmiteConstraintV1(current,command);
                case CommandKind.UseLayOnHands: return SourceLayOnHandsConstraintV1(current,command);
                case CommandKind.ResolveMercifulSmite:
                case CommandKind.AllocateMercifulSmiteHealing: return SourceSmiteConstraintV1(current,command);
                case CommandKind.UseHealingRite: return HealingRiteConstraintV1(current, command);
                case CommandKind.SelectMercyBeneficiaries: return MercySelectionConstraintV1(current,command);
                case CommandKind.BeginShortRest:
                case CommandKind.InterruptShortRest:
                case CommandKind.BeginMutationShortRest:
                    return ClassRecoveryConstraintV1(current, command) ?? ShortRestConstraintV1(current, command);
                case CommandKind.ConsumeDecay:
                    return ActiveShortRestInterruptionV1(current, command) ?? ConsumeDecayConstraintV1(current, command);
                case CommandKind.StartWoundTreatment:
                case CommandKind.InterruptWoundTreatment:
                    return ActiveShortRestInterruptionV1(current, command) ?? WoundTreatmentConstraintV1(current, command);
                case CommandKind.StabilizeCompanion:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? CompanionStabilizationConstraintV1(current, command);
                case CommandKind.StartHavenAppraisal:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? AssessHavenAppraisalConstraintV1(current, command, out _, out _);
                case CommandKind.StartHavenSale:
                case CommandKind.PauseHavenSale:
                case CommandKind.ResumeHavenSale:
                case CommandKind.FinalizeHavenSale:
                case CommandKind.CancelHavenSale:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? AssessHavenSaleConstraintV1(current, command, out _, out _);
                case CommandKind.PurchaseHavenMeal:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? HavenMealPurchaseConstraintV1(current, command, out _);
                case CommandKind.StartExpeditionBill:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? AssessExpeditionBillConstraintV1(current, command, out _, out _);
                case CommandKind.StartWaterFill:
                case CommandKind.PauseWaterFill:
                case CommandKind.ResumeWaterFill:
                case CommandKind.CancelWaterFill:
                    return WaterFillBranchConstraintV1(current,command);
                case CommandKind.BeginReinforcementApproach:
                case CommandKind.CancelReinforcementApproach:
                case CommandKind.BeginWorldStep:
                case CommandKind.SuspendWorldStep:
                case CommandKind.ResumeWorldStep:
                    return MovementBranchConstraintV1(current,command);
                case CommandKind.HandleMeleeWeapon:
                case CommandKind.ReleaseMeleeGrip:
                    return BeforeWorkBranchConstraintV1(current,command)??AssessSourceMeleeHandlingConstraintV1(current,command);
                case CommandKind.HandlePortableEquipment:
                case CommandKind.EquipPortableItem:
                case CommandKind.RemovePortableItem:
                case CommandKind.DoffPortableShield:
                case CommandKind.OpenPortableContainer:
                case CommandKind.ClosePortableContainer:
                    return BeforeWorkBranchConstraintV1(current,command)
                        ?? HarvestPreservationTreatmentPortableHandlingFailureConstraintV1(current,command)
                        ?? AssessPortableEquipmentConstraintV1(current,command,out _);
                case CommandKind.Interact:
                    if(IsFishingTrapCommand(command))return BeforeWorkBranchConstraintV1(current,command)
                        ?? AssessFishingTrapInteractionConstraintV1(current,command,out _);
                    if(IsSupplyCacheCommand(command))return BeforeWorkBranchConstraintV1(current,command)
                        ?? AssessSupplyCacheConstraintV1(current,command,out _,out _,out _);
                    return null; // Other native interaction families remain explicitly unavailable above.
                case CommandKind.OfferCommandStep:
                case CommandKind.RespondCommandStep:
                case CommandKind.ActivateDefensiveFormation:
                case CommandKind.RespondDefensiveFormation:
                    return BeforeWorkBranchConstraintV1(current,command)
                        ?? (connectedCombat!=null && current.InventoryCombat
                            ?FormationCommandCalendarConstraintV1(current,command):FormationOutsideEncounterConstraintV1(command));
                case CommandKind.TacticalStep:
                case CommandKind.TacticalRepositionStep:
                case CommandKind.ActivateTacticalReposition:
                case CommandKind.Ready:
                case CommandKind.DesignateOverwatch:
                case CommandKind.CurePeriodicRider:
                    return BeforeWorkBranchConstraintV1(current,command)
                        ?? (connectedCombat!=null && current.InventoryCombat
                            ?TacticalDeclarationCalendarConstraintV1(current,command):SharedUnimplementedConstraintV1(command));
                case CommandKind.SniperShot:
                case CommandKind.AttackRepeatingCrossbow:
                case CommandKind.ReloadRepeatingCrossbow:
                case CommandKind.WarningShot:
                case CommandKind.CoveringFire:
                case CommandKind.SuppressionFire:
                case CommandKind.TacticalAssessment:
                    return BeforeWorkBranchConstraintV1(current,command)
                        ?? (connectedCombat!=null && current.InventoryCombat
                            ?RangedCalendarConstraintV1(current,command):RangedOutsideEncounterConstraintV1(command));
                case CommandKind.SelectCombatStance:
                case CommandKind.Dodge:
                case CommandKind.Disengage:
                case CommandKind.StandFromProne:
                case CommandKind.DropProne:
                case CommandKind.EncounterDash:
                case CommandKind.EndRegularTurn:
                case CommandKind.EndFixedEncounter:
                    return BeforeWorkBranchConstraintV1(current,command)
                        ?? (connectedCombat!=null && current.InventoryCombat
                            ?BasicCalendarActionConstraintV1(current,command):SharedUnimplementedConstraintV1(command));
                case CommandKind.HandleInventory:
                case CommandKind.PortionInventory:
                case CommandKind.HandleVessel:
                    return PhysicalInventoryBranchConstraintV1(current,command);
                case CommandKind.StartIntake:
                case CommandKind.InterruptIntake:
                    return IntakeBranchConstraintV1(current,command);
                case CommandKind.StartMining:
                case CommandKind.PauseMining:
                case CommandKind.ResumeMining:
                    return BeforeWorkBranchConstraintV1(current,command) ?? (IsMiningCommand(command)
                        ?AssessMiningCommandConstraintV1(current,command,out _):UnimplementedBranchConstraintV1(current,command));
                case CommandKind.StartHarvestPreservationTreatment:
                    return BeforeWorkBranchConstraintV1(current,command)
                        ?? AssessHarvestPreservationTreatmentConstraintV1(current,command,out _,out _);
                case CommandKind.StartManufacturing:
                case CommandKind.PauseManufacturing:
                case CommandKind.ResumeManufacturing:
                case CommandKind.CancelManufacturing:
                case CommandKind.ResolveManufacturingQuality:
                case CommandKind.UseAlchemyDose:
                    return BeforeWorkBranchConstraintV1(current,command) ?? ManufacturingInitialConstraintV1(current,command);
                case CommandKind.StartFormulaResearch:
                case CommandKind.StartFormulaCopy:
                case CommandKind.PauseFormulaWork:
                case CommandKind.ResumeFormulaWork:
                case CommandKind.CancelFormulaWork:
                    return BeforeWorkBranchConstraintV1(current,command)
                        ?? (connectedCombat!=null && PendingCalendarChoice(current)
                            ? new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1036)
                            : FormulaWorkConstraintV1(current,command,out _,out _,out _,out _));
                case CommandKind.CloseExpeditionEpisode:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? ExpeditionCloseConstraintV1(current, command, out _, false);
                case CommandKind.StartNextCharterPlan:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? AssessNextCharterPlanCommandConstraintV1(current, command, out _, out _, out _, passage);
                case CommandKind.AcceptNextCharter:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? AssessNextCharterAgreementCommandConstraintV1(current, command, out _, out _);
                case CommandKind.StartCharterAttempt:
                case CommandKind.ObserveCharterApproach:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? AssessCharterAttemptConstraintV1(current, command, out _, out _);
                case CommandKind.ResolveExpeditionStrainRecovery:
                    return ActiveShortRestInterruptionV1(current, command) ?? WoundTreatmentOuterConstraintV1(current, command)
                        ?? SearchActivityConstraintV1(current, command) ?? HideActivityConstraintV1(current, command)
                        ?? RetreatHostileAttackConstraintV1(current, command) ?? PendingRecoveryChoiceConstraintV1(current, command)
                        ?? StrainRecoveryInitialConstraintV1(current, command);
                case CommandKind.AwardCharacterMilestone:
                case CommandKind.AdvanceCharacterLevel:
                    return BeforeStabilizationBranchConstraintV1(current, command)
                        ?? HavenMealServingConstraintV1(current, command) ?? RouteTravelOuterConstraintV1(current, command)
                        ?? (IsClericAdvancement(current, command) ? ClericAdvancementConstraintV1(current, command)
                            : CharacterAdvancementRules.InitialConstraintV1(current, command));
                case CommandKind.Hide:
                case CommandKind.Search:
                case CommandKind.CancelExplorationHide:
                case CommandKind.CancelExplorationSearch:
                    return ObservationBranchConstraintV1(current, command);
                default: return CastingUtilityConstraintV1(current, command);
            }
        }

        private NativeCommandConstraintV1 ObservationBranchConstraintV1(Snapshot current, Command command)
        {
            var failure = ActiveShortRestInterruptionV1(current, command) ?? WoundTreatmentOuterConstraintV1(current, command)
                ?? SearchActivityConstraintV1(current, command) ?? HideActivityConstraintV1(current, command);
            if (failure != null) return failure;
            if (command.Kind == CommandKind.CancelExplorationHide)
                return current.ExplorationHide == null ? new NativeCommandConstraintV1("OrdinaryHideUnavailable",
                    "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 918)
                    : CancelExplorationHideConstraintV1(current, command);
            if (current.ExplorationHide != null && !current.InventoryCombat && command.Kind == CommandKind.Hide)
                return ExplorationHideConstraintV1(current, command, out _, out _, out _);
            if(current.ExplorationSearch==null && command.Kind==CommandKind.CancelExplorationSearch)
                return BeforeWorkBranchConstraintV1(current,command) ?? UnimplementedBranchConstraintV1(current,command);
            if (current.ExplorationSearch != null && command.Kind == CommandKind.CancelExplorationSearch)
                return CancelExplorationSearchConstraintV1(current, command);
            if (current.ExplorationSearch != null && !current.InventoryCombat && command.Kind == CommandKind.Search)
                return ExplorationSearchConstraintV1(current, command, out _);
            failure = RetreatHostileAttackConstraintV1(current, command) ?? PendingRecoveryChoiceConstraintV1(current, command)
                ?? HavenCareActorConstraintV1(current, command) ?? MoraleRestingActorConstraintV1(current, command)
                ?? RestingActorConstraintV1(current, command) ?? HavenMealServingConstraintV1(current, command)
                ?? RouteTravelOuterConstraintV1(current, command) ?? ObservationActionConstraintV1(current, command, out _);
            if(failure!=null)return failure;
            if(command.Kind==CommandKind.Search) {
                failure=SearchRequestConstraintV1(current,command,out var cell);
                return failure ?? SearchCandidateConstraintV1(current,command,cell,out _);
            }
            return HideConstraintV1(current, command, out _, out _, out _, out _, out _, out _);
        }

        // Used only for stabilization, advancement, appraisal, billing and charter assent/attempts. Intervening native
        // dispatches and transition-only guards cannot match these kinds; this is not a universal prefix.
        private NativeCommandConstraintV1 BeforeStabilizationBranchConstraintV1(Snapshot current, Command command, SanctuaryAdmissionRecord completingSanctuary = null)
            => ActiveShortRestInterruptionV1(current, command) ?? WoundTreatmentOuterConstraintV1(current, command)
                ?? SearchActivityConstraintV1(current, command) ?? HideActivityConstraintV1(current, command)
                ?? RetreatHostileAttackConstraintV1(current, command, completingSanctuary) ?? PendingRecoveryChoiceConstraintV1(current, command)
                ?? HavenCareActorConstraintV1(current, command) ?? MoraleRestingActorConstraintV1(current, command)
                ?? RestingActorConstraintV1(current, command);

        private static NativeCommandAssessmentV1 InitialAssessmentV1(Snapshot current, NativeCommandConstraintV1 failure)
        {
            // Initial admission does not certify the shared post-resolution tail or
            // candidate validation. Those stages must not be predicted by running them here.
            return new NativeCommandAssessmentV1(current.Revision, failure == null, null, failure);
        }

        private NativeCommandConstraintV1 RouteTravelOuterConstraintV1(Snapshot s, Command c)
        {
            var openRoute = routeTravelFixture == null ? null : OpenRouteTravel(s, c.Actor);
            var attachedRoutePosition = routeMotionFixture == null ? null : RouteSpatial(s, c.Actor);
            if (openRoute?.Status == ExpeditionRouteTravelStatus.Paused && attachedRoutePosition != null
                && !attachedRoutePosition.Detached
                && (attachedRoutePosition.X.Denominator != 1 || attachedRoutePosition.Y.Denominator != 1)
                && c.Kind != CommandKind.BeginWorldStep && c.Kind != CommandKind.AdvanceClock
                && c.Kind != CommandKind.DispatchConditionEvent && c.Kind != CommandKind.BeginFixedEncounter)
                return new NativeCommandConstraintV1("RouteTravelerMustDetachBeforeStationaryAction", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 975);
            if (openRoute?.Status == ExpeditionRouteTravelStatus.Moving
                && c.Kind != CommandKind.AdvanceClock && c.Kind != CommandKind.DispatchConditionEvent
                && c.Kind != CommandKind.BeginFixedEncounter) return new NativeCommandConstraintV1("RouteTravelMustPauseFirst", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 978);
            return null;
        }

        private static NativeCommandConstraintV1 WoundTreatmentOuterConstraintV1(Snapshot s, Command c)
        {
            if (s.ConnectedWoundTreatment && WoundTreatmentStation.IsStationId(c.Target)) return new NativeCommandConstraintV1("WoundTreatmentStockSealed", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 909);
            if (WoundTreatmentStation.Active(s) != null && (c.Actor == WoundTreatmentStation.Healer || c.Actor == WoundTreatmentStation.Patient)
                && c.Kind != CommandKind.AdvanceClock)
                return new NativeCommandConstraintV1("WoundTreatmentParticipantOccupied", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 912);
            return null;
        }

        private static NativeCommandConstraintV1 ClassRecoveryConstraintV1(Snapshot s, Command c)
            => s.ConnectedClericRp && ShortRestBerth.IsCommand(c.Kind)
                ? new NativeCommandConstraintV1("ClassRecoveryUnsupported",
                    "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 896) : null;

        private static NativeCommandConstraintV1 ActiveShortRestInterruptionV1(Snapshot s, Command c)
            => ShortRestBerth.Active(s) != null && c.Actor == ShortRestBerth.Actor
                && c.Kind != CommandKind.AdvanceClock && c.Kind != CommandKind.BeginFixedEncounter
                && c.Kind != CommandKind.EnterInventoryCombat
                    ? new NativeCommandConstraintV1("ShortRestRequiresInterruption",
                        "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 906) : null;

        // Exact shared prefix for selected mining, formula and manufacturing commands; earlier dispatch families are excluded.
        private NativeCommandConstraintV1 BeforeWorkBranchConstraintV1(Snapshot s, Command c, SanctuaryAdmissionRecord completingSanctuary = null)
            => BeforeStabilizationBranchConstraintV1(s,c,completingSanctuary) ?? HavenMealServingConstraintV1(s,c)
                ?? WholeTenderPortionConstraintV1(s,c) ?? RouteTravelOuterConstraintV1(s,c)
                ?? (s.BloodSpecimen!=null && (c.Kind==CommandKind.HandleInventory||c.Kind==CommandKind.PortionInventory)
                    ?BloodSpecimenHandlingFailureConstraintV1(s,c):null)
                ?? OffCalendarWorkConstraintV1(s,c) ?? PeriodicMedicineOuterConstraintV1(s,c)
                ?? contentManifest?.CommandConstraintV1(s,c) ?? Recipe347WorkWatchConstraintV1(s,c)
                ?? (ManufacturingChoicePending(s) && c.Kind!=CommandKind.ResolveManufacturingQuality
                    && c.Kind!=CommandKind.ResolveRecipe347Quality ? new NativeCommandConstraintV1("ManufacturingChoicePending",
                    "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1003) : null);

        private NativeCommandConstraintV1 OffCalendarWorkConstraintV1(Snapshot s, Command c)
        {
            if (IsOffCalendarActivity(s, c.Actor) && StartsOrResumesActivityWork(c) && !IsConnectedRecipe4Check(s, c)) {
                var activity = ActivityInterval(s, c.Actor);
                if (activity.Action == WorldActionCommitment.Dash
                    || activity.Action == WorldActionCommitment.ActiveLabor && !CanContinueActivityLabor(s, c.Actor))
                    return new NativeCommandConstraintV1("OffCalendarActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 990);
            }
            return null;
        }

        private NativeCommandConstraintV1 OrdinaryManagementConstraintV1(Snapshot s,Command c)
        {
            // None of these procedures may authorize access using a stale integer grid anchor.
            if (s.WorldTraversals.Any(x => x.ActorId == c.Actor || c.Inventory?.Destination == x.ActorId)) return new NativeCommandConstraintV1("TraversalRequiresStationaryInteraction", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1124);
            bool release = c.Kind == CommandKind.PauseCrop || c.Kind == CommandKind.PauseWaterFill || c.Kind == CommandKind.CancelWaterFill || c.Kind == CommandKind.InterruptIntake || c.Kind == CommandKind.SetCropConditions;
            if (!release && !CapableWorker(s, c.Actor)) return new NativeCommandConstraintV1("WorkerCannotPerformTask", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1126);
            if ((c.Kind == CommandKind.StartWaterFill || c.Kind == CommandKind.ResumeWaterFill) && AvailableHands(s, c.Actor) < 2) return new NativeCommandConstraintV1("TwoHandsRequired", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1127);
            return null;
        }

        private static NativeCommandConstraintV1 SharedUnimplementedConstraintV1(Command c)
            => c.Combat!=null
                ?new NativeCommandConstraintV1("SharedCombatHandoffNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1060)
                :new NativeCommandConstraintV1("SharedCommandNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 1122);

        private NativeCommandConstraintV1 UnimplementedBranchConstraintV1(Snapshot s,Command c)
            => connectedCombat!=null && s.InventoryCombat ? UnimplementedCalendarConstraintV1(s,c)
                : SharedUnimplementedConstraintV1(c);

        private NativeCommandConstraintV1 WaterFillBranchConstraintV1(Snapshot s,Command c)
        {
            var failure=BeforeWorkBranchConstraintV1(s,c);
            if(failure!=null)return failure;
            if(connectedCombat!=null && s.InventoryCombat)return UnimplementedCalendarConstraintV1(s,c);
            if(c.Combat!=null)return SharedUnimplementedConstraintV1(c);
            return OrdinaryManagementConstraintV1(s,c) ?? inventory.AssessWaterFillConstraintV1(s,c,out _);
        }

        private NativeCommandConstraintV1 MovementBranchConstraintV1(Snapshot s,Command c)
        {
            if(ReinforcementValidation.IsInstruction(c.Kind))return BeforeStabilizationBranchConstraintV1(s,c)
                ?? AssessReinforcementInstructionConstraintV1(s,c,out _);
            if(IsReinforcementControl(s,c))return BeforeStabilizationBranchConstraintV1(s,c)
                ?? AssessReinforcementControlConstraintV1(s,c,out _);
            var failure=BeforeWorkBranchConstraintV1(s,c);
            if(failure!=null)return failure;
            if(connectedCombat!=null && s.InventoryCombat)return UnimplementedCalendarConstraintV1(s,c);
            if(c.Combat!=null)return SharedUnimplementedConstraintV1(c);
            if(c.Kind!=CommandKind.BeginWorldStep)return AssessTraversalControlConstraintV1(s,c,out _);
            failure=AssessWorldStepConstraintV1(s,c,out var facts);
            if(failure!=null)return failure;
            // Encounter entry and movement settlement remain execution; this is only their initial gate.
            return facts.StartsEncounter?WorldStepEncounterConstraintV1(s)
                ?? CalendarEntryConstraintV1(s,new Command(c.Id,c.Actor,c.ExpectedRevision,CommandKind.BeginFixedEncounter)):null;
        }

        private static bool IsRegularMeleeKindV1(CommandKind kind)
            =>kind==CommandKind.AttackMeleeWeapon||kind==CommandKind.AttackClub||kind==CommandKind.AttackUnarmed||kind==CommandKind.AttackCreatureFeature;

        private NativeCommandConstraintV1 MeleeUnwardedConstraintV1(Snapshot s,Command c, SanctuaryAdmissionRecord completingSanctuary = null)
            =>GuidanceChoiceConstraintV1(s,c)??SpellCastingProfile.PhysicalConstraintV1(s,c)
                ??BeforeWorkBranchConstraintV1(s,c,completingSanctuary)
                ??(connectedCombat!=null && s.InventoryCombat?MeleeCalendarConstraintV1(s,c):SharedUnimplementedConstraintV1(c));

        // The existing Sanctuary probe includes this later attack-audit gate before its save.
        // Normal melee reaches that gate only during CaptureAndConsume; leave its stage there.
        private NativeCommandConstraintV1 MeleeSanctuaryPreflightConstraintV1(Snapshot s,Command c, SanctuaryAdmissionRecord completingSanctuary = null)
            =>WorldOpeningConstraintV1(s,c)??ActiveLongRestInterruptionV1(s,c)
                ??MeleeUnwardedConstraintV1(s,c,completingSanctuary)??SoldierTacticalFeatures.AttackAuditCapacityConstraintV1(s);

        private NativeCommandConstraintV1 MeleeInitialConstraintV1(Snapshot s,Command c)
        {
            var ward=SanctuaryOn(s,c.Target);
            if(ward==null)return MeleeUnwardedConstraintV1(s,c);
            return MeleeSanctuaryPreflightConstraintV1(s,c)??SanctuaryAdmissionConstraintV1(s,c,ward,out _);
        }

        private static bool IsReactionAssessmentKindV1(CommandKind kind)
            =>kind==CommandKind.RespondOpportunityAttack||kind==CommandKind.RespondPress||kind==CommandKind.ResolveKnockout;

        private NativeCommandConstraintV1 ReactionUnwardedConstraintV1(Snapshot s,Command c,bool sanctuaryPreflight=false,SanctuaryAdmissionRecord completingSanctuary=null)
            =>GuidanceChoiceConstraintV1(s,c)??SpellCastingProfile.PhysicalConstraintV1(s,c)
                ??BeforeWorkBranchConstraintV1(s,c,completingSanctuary)
                ??(connectedCombat!=null&&s.InventoryCombat
                    ?ReactionCalendarConstraintV1(s,c,sanctuaryPreflight):SharedUnimplementedConstraintV1(c));

        private NativeCommandConstraintV1 OpportunitySanctuaryPreflightConstraintV1(Snapshot s,Command c, SanctuaryAdmissionRecord completingSanctuary = null)
            =>WorldOpeningConstraintV1(s,c)??ActiveLongRestInterruptionV1(s,c)??ReactionUnwardedConstraintV1(s,c,true,completingSanctuary);

        private NativeCommandAssessmentV1 ReactionAssessmentV1(Snapshot s,Command c,NativeCommandConstraintV1 initialFailure)
        {
            if(initialFailure!=null)return InitialAssessmentV1(s,initialFailure);
            // A Sanctuary save/continuation may precede Attack. Its successful initial
            // preflight does not establish which continuation will actually execute.
            if(c.Kind==CommandKind.RespondOpportunityAttack && c.Combat?.Choice==true
                && SanctuaryOn(s,SanctuaryAttackTarget(s,c))==null) {
                var later=bodies.OpportunityCommitPrefixConstraintV1(s,c);
                if(later!=null)return new NativeCommandAssessmentV1(s.Revision,true,false,later,
                    NativeAssessmentEnforcementStageV1.NativeContinuation);
            }
            // Audit arithmetic, effects, settlement and candidate validation remain
            // unassessed. A successful deterministic prefix is not a commit guarantee.
            return InitialAssessmentV1(s,null);
        }

        private NativeCommandConstraintV1 ReactionInitialConstraintV1(Snapshot s,Command c)
        {
            var ward=c.Kind==CommandKind.RespondOpportunityAttack&&c.Combat?.Choice==true
                ?SanctuaryOn(s,SanctuaryAttackTarget(s,c)):null;
            if(ward==null)return ReactionUnwardedConstraintV1(s,c);
            return OpportunitySanctuaryPreflightConstraintV1(s,c)??SanctuaryAdmissionConstraintV1(s,c,ward,out _);
        }

        private static bool IsBasicTacticalKindV1(CommandKind kind)
            =>kind==CommandKind.SelectCombatStance||kind==CommandKind.Dodge||kind==CommandKind.Disengage
                ||kind==CommandKind.StandFromProne||kind==CommandKind.DropProne||kind==CommandKind.EncounterDash
                ||kind==CommandKind.EndRegularTurn||kind==CommandKind.EndFixedEncounter;

        private static bool IsPhysicalInventoryKindV1(CommandKind kind)
            =>kind==CommandKind.HandleInventory||kind==CommandKind.PortionInventory||kind==CommandKind.HandleVessel;

        private NativeCommandConstraintV1 PhysicalInventoryBranchConstraintV1(Snapshot s,Command c)
        {
            var failure=BeforeWorkBranchConstraintV1(s,c);if(failure!=null)return failure;
            bool tactical=connectedCombat!=null && s.InventoryCombat;
            if(tactical) {
                failure=CalendarInventoryConstraintV1(s,c);if(failure!=null)return failure;
            } else {
                if(c.Combat!=null)return SharedUnimplementedConstraintV1(c);
                failure=OrdinaryManagementConstraintV1(s,c) ?? SynchronousHandlingConstraintV1(s,c);
                if(failure!=null)return failure;
            }
            if(c.Kind==CommandKind.HandleVessel) {
                if(!tactical && (strainRecoveryProfile!=null||s.ConnectedClericCasting))
                    return VesselHandling.AssessConstraintV1(s,c,actor=>AvailableHands(s,actor),
                        id=>s.PortableEquipment.Length==0 && TestOnlyFillingPolicy.IsBaseFixtureVessel(id)
                            ||s.ConnectedClericCasting&&id==TestOnlyFillingPolicy.FlaskId,out _);
                return inventory.AssessVesselConstraintV1(s,c);
            }
            failure=inventory.AssessPhysicalInventoryConstraintV1(s,c,out _);
            if(failure!=null)return failure;
            // Portioning reaches its primitive immediately. Handling reaches it after payment;
            // do not move that later execution check into initial eligibility.
            return c.Kind==CommandKind.PortionInventory
                ?OrdinaryInventory.DescendantConstraintV1(s,c.Target,OrdinaryInventory.Identity(s,"lot"),c.Inventory.Amount):null;
        }

        private NativeCommandConstraintV1 IntakeBranchConstraintV1(Snapshot s,Command c)
        {
            var failure=BeforeWorkBranchConstraintV1(s,c);
            if(failure!=null)return failure;
            if(connectedCombat!=null && s.InventoryCombat)return UnimplementedCalendarConstraintV1(s,c);
            if(c.Combat!=null)return SharedUnimplementedConstraintV1(c);
            return OrdinaryManagementConstraintV1(s,c) ?? inventory.AssessIntakeConstraintV1(s,c,out _)
                ?? (c.Kind==CommandKind.StartIntake?OrdinaryInventory.StartIntakeConstraintV1(s,c.Actor,c.Target,c.Inventory.Amount):null);
        }

        private NativeCommandConstraintV1 WorldOpeningConstraintV1(Snapshot s, Command c)
        {
            const string source = "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs";
            if(wardCampfire){
                var ward=WardWindowConstraint(s,c);
                if(ward!=null)return ward;
            }
            if(s.SourceProtective?.Pending!=null&&c.Kind!=CommandKind.RespondInterpose)return ProtectiveFailure("InterposePending");
            if(sourceCampfire&&!SourceCampfireCommand(c.Kind))return new NativeCommandConstraintV1("SourceCampfireCapabilityUnavailable",
                "engine/com.decennium.foundation/Laboratory/Model/CampfireSourceScenario.cs",59);
            if(sourceCampfire) {var sourceMovement=SourceCampfireMovementConstraint(s,c);if(sourceMovement!=null)return sourceMovement;}
            var poisonPhase=SourcePoisonPhaseConstraint(s,c);if(poisonPhase!=null)return poisonPhase;
            var smite=SourceSmiteOpeningConstraint(s,c);if(smite!=null)return smite;
            if(CampfireHealingProfile.IsSelected(s)&&s.MercyPending!=null&&c.Kind!=CommandKind.SelectMercyBeneficiaries)
                return SourceHealingConstraint("MercySelectionPending");
            if (!s.Actors.Any(a => a.Id == c.Actor)) return new NativeCommandConstraintV1("UnknownWorldActor", source, 866);
            if(s.FerryWraith!=null&&c.Kind==CommandKind.EncounterDash) {
                if(!FerryWraithProfile.DashPayloadValid(c))return new NativeCommandConstraintV1("InvalidFerryDashPayload", source, 868);
                if(!s.InventoryCombat||!FerryWraithProfile.Active(s)
                    ||c.Actor!=FerryWraithProfile.Hero&&c.Actor!=FerryWraithProfile.Companion)
                    return new NativeCommandConstraintV1("FerryDashRequiresPartyCombat", source, 870);
                if(c.Actor!=s.Encounter.CurrentActor||c.Target!=s.Encounter.CurrentTurnId)
                    return new NativeCommandConstraintV1("WrongRegularTurn", source, 871);
            }
            if(s.FerryWraith!=null&&IsOffCalendarActivity(s,c.Actor)
                &&ActivityInterval(s,c.Actor).Action==WorldActionCommitment.SealTear&&StartsOrResumesActivityWork(c))
                return new NativeCommandConstraintV1("OffCalendarActionAlreadySpent", source, 875);
            return null;
        }

        private static NativeCommandConstraintV1 ActiveLongRestInterruptionV1(Snapshot s, Command c)
            => ClericLongRestProfile.Active(s) != null && c.Actor == ClericRpProfile.Actor
                && c.Kind != CommandKind.AdvanceClock && c.Kind != CommandKind.BeginFixedEncounter
                && c.Kind != CommandKind.EnterInventoryCombat
                    ? new NativeCommandConstraintV1("LongRestRequiresInterruption",
                        "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 879) : null;

        private static NativeCommandConstraintV1 NonSanctuaryResponseConstraintV1(Command c)
            => c.Kind != CommandKind.RespondSanctuary
                ? new NativeCommandConstraintV1("SanctuaryChoicePending",
                    "engine/com.decennium.foundation/Laboratory/Model/SharedSanctuary.cs", 91) : null;

        private static NativeCommandConstraintV1 CastingUtilitySelectionConstraintV1(Snapshot s, Command c)
            => !s.ConnectedClericCasting || c.Actor != ClericRpProfile.Actor
                ? new NativeCommandConstraintV1("OrdinarySpellcastingUnsupported",
                    "engine/com.decennium.foundation/Laboratory/Model/SharedSpellCasting.cs", 360) : null;

        private NativeCommandConstraintV1 EndConcentrationConstraintV1(Snapshot s, Command c)
        {
            const string source = "engine/com.decennium.foundation/Laboratory/Model/SharedSpellCasting.cs";
            if(PendingCalendarChoice(s) || ManufacturingChoicePending(s) || HasPendingRecoveryOffer(s))
                return new NativeCommandConstraintV1("TacticalChoicePending", source, 362);
            return s.SpellEffects.Any(x=>x.Id==c.Target&&x.CasterId==c.Actor&&x.Present&&x.RequiresConcentration)
                ? null : new NativeCommandConstraintV1("ConcentrationUnavailable", source, 364);
        }
    }
}
#endif
