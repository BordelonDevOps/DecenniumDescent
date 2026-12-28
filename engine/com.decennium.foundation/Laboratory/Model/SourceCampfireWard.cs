#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private const string WardCaster = SourceChantRules.Owner;
        private const string WardFocus = "camp.party.cleric.amulet.1";

        private static NativeCommandConstraintV1 WardFailure(string code, [CallerLineNumber] int line = 0)
            => new NativeCommandConstraintV1(code, "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireWard.cs", line);

        public static bool WardHandsAvailable(Snapshot s) => s?.SourceWard != null && SourceMeleeFreeHands(s, WardCaster) >= 1;

        public static bool WardFocusAvailable(Snapshot s)
        {
            var focus = s?.SourceWard == null ? null : s.PortableEquipment.SingleOrDefault(x => x.Id == WardFocus);
            return focus != null && focus.ProfileId == "holy-symbols.amulet" && focus.ParentId == ""
                && focus.OwnerId == WardCaster && focus.CustodianId == WardCaster
                && focus.Placement == PortablePlacement.Worn && focus.HeldHands == 0
                && PortableEquipmentRules.Accessible(s, WardCaster, focus) && !PortableEquipmentRules.HasPendingClaim(s, focus);
        }

        private static string WardSpell(CommandKind kind) => kind switch {
            CommandKind.CastArcaneWard => "arcane-ward",
            CommandKind.CastSpareTheDying => "spare-the-dying",
            CommandKind.CastSanctuary => "sanctuary",
            CommandKind.CastShield => "shield",
            _ => ""
        };

        private static int WardRank(CommandKind kind)
            => kind == CommandKind.CastShield || kind == CommandKind.CastSanctuary ? 1 : 0;

        private static bool WardKnown(Snapshot s, CommandKind kind, string spell)
        {
            // The issued repertoire binds the full playtest catalog, including Shield,
            // which is absent from the smaller connected Cleric acquisition table.
            var genesis = s.CampfireGenesis;
            string rank = WardRank(kind) == 1 ? "rank.1" : "rank.0";
            return genesis != null && genesis.Sources.Any(x => x.Id == "spell-catalog"
                && x.Revision == SpellSourceCatalog.SourceRevision && x.Sha256 == SpellSourceCatalog.CatalogSha256)
                && genesis.Allocations.Any(x => x.ActorId == WardCaster && x.Kind == "KnownSpell"
                    && x.SourceBindingId == "spell-catalog" && x.ProfileId == spell && x.Placement == rank)
                && s.Characters.Any(x => x.ActorId == WardCaster && x.Levels.Count(y => y.ClassName == "Cleric") == 4);
        }

        public static int WardCost(Snapshot s, CommandKind kind)
        {
            if (WardRank(kind) == 0 || s?.SourceWard == null) return 0;
            var facts = CharacterRuleFacts.ForActor(s, WardCaster);
            return 2 + s.SourceWard.Strain.RankedSurcharge(facts.ProficiencyBonus, facts.AbilityModifier(CharacterAbility.Wisdom));
        }

        private static NativeCommandConstraintV1 WardTargetConstraint(Snapshot s, Command c)
        {
            if (!CampfireSourceScenario.Party.Contains(c.Target) || !s.Encounter.Order.Contains(c.Target)
                || !CampfirePoisonProfile.IsLocal(s, c.Target) || !SoldierTacticalFeatures.IsAlly(s, c.Actor, c.Target))
                return WardFailure("SpellTargetUnavailable");
            var life = s.Lives.Single(x => x.ActorId == c.Target);
            if (life.Dead || s.Creatures.Any(x => x.ActorId == c.Target && x.LivingRecipient != LivingRecipientQualification.Living)
                || !SourceApproachSpatial.Within(s, s.Actors.Single(x => x.Id == c.Actor), s.Actors.Single(x => x.Id == c.Target), 30)
                || c.Actor != c.Target && !ObservationGeometry.LineOfEffectClear(s, c.Actor, c.Target))
                return WardFailure("SpellTargetUnavailable");
            if (c.Actor != c.Target && !TestOnlyClubAttackPolicy.CanSee(s, c.Actor, c.Target)
                || c.Kind == CommandKind.CastArcaneWard && View(s, c.Actor).Has(ConditionKind.Blinded))
                return WardFailure("SpellTargetNotPerceived");
            if (c.Kind == CommandKind.CastSpareTheDying && (life.Hp != 0 || life.Stable))
                return WardFailure("StabilizationTargetNotDying");
            return null;
        }

        // Shield eligibility is also queried before opening its window. The caller
        // verifies the exact pending attack and target on both cast and decline.
        internal static NativeCommandConstraintV1 WardConstraint(Snapshot s, Command c)
        {
            if (s?.SourceWard == null || !CampfireWardProfile.IsSelected(s) || c.Actor != WardCaster)
                return WardFailure("ClericDefenseUnavailable");
            if (!s.InventoryCombat || s.Encounter == null || s.WorldSchedule == null || ResolvedConflict(s))
                return WardFailure("ClericDefenseRequiresCombat");
            if (c.Kind == CommandKind.DeclineShield) return null;
            bool shield = c.Kind == CommandKind.CastShield;
            if (!shield) {
                if (PendingCalendarChoice(s) || ManufacturingChoicePending(s) || s.ExpeditionStrainRecoveryOffers.Any(x => x.Pending))
                    return WardFailure("TacticalChoicePending");
                if (s.Encounter.CurrentActor != c.Actor || s.InventoryTurnActor != c.Actor
                    || s.WorldSchedule.ProcessedSlot != s.WorldSchedule.SlotAt(s.RuleClock)
                    || s.WorldSchedule.LatestStart(c.Actor, s.WorldSchedule.ProcessedSlot) != s.Encounter.TurnOrdinal
                    || Interval(s, c.Actor).LastStart != s.Encounter.TurnOrdinal)
                    return WardFailure("WrongRegularTurn");
                if (c.Kind == CommandKind.EndSanctuary)
                    return c.Target == WardCaster && s.SourceWard.SanctuaryTarget != "" && s.RuleClock < s.SourceWard.SanctuaryUntil
                        ? null : WardFailure("SanctuaryNotActive");
                if (!TestOnlyClubAttackPolicy.HasStance(s)) return WardFailure("StanceRequired");
                if (Interval(s, c.Actor).ActionSpent) return WardFailure("ActionAlreadySpent");
                if (!Permissions(s, c.Actor).Action) return WardFailure("ConditionPreventsAction");
            } else if (TestOnlyClubAttackPolicy.ActiveStance(s, c.Actor)?.Kind == CombatStance.Focused
                || !Permissions(s, c.Actor).Reaction || !Interval(s, c.Actor).ReactionAvailable
                || !s.TacticalActors.Any(x => x.ActorId == c.Actor && x.ReactionAvailable))
                return WardFailure("ReactionUnavailable");

            if (TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s)) return WardFailure("ConditionBoundaryPending");
            string spell = WardSpell(c.Kind);
            if (spell == "" || !WardKnown(s, c.Kind, spell)) return WardFailure("SpellNotKnown");
            if (!CapableWorker(s, c.Actor) || !TestOnlyClubAttackPolicy.Aware(s, c.Actor)) return WardFailure("ActorCannotAct");
            if (OrdinaryInventory.Busy(s, c.Actor) || CharacterAdvancementRules.Busy(s, c.Actor)
                || s.WorldTraversals.Any(x => (x.ActorId == c.Actor || x.ActorId == c.Target) && !SourceApproachSpatial.RetainedEntryPose(s, x)))
                return WardFailure("SpellcastingRequiresStationaryAccess");
            if (View(s, c.Actor).BlocksAudibleFeatures) return WardFailure("SpellVerbalComponentUnavailable");
            if (c.Kind != CommandKind.CastSpareTheDying && !WardFocusAvailable(s)) return WardFailure("SpellFocusUnavailable");
            if (!WardHandsAvailable(s)) return WardFailure("SpellSomaticHandUnavailable");
            if (c.Kind == CommandKind.CastSanctuary && !Permissions(s, c.Actor).ConcentrationMayContinue)
                return WardFailure("SanctuaryCannotConcentrate");
            if (c.X != 0 && (c.X != 1 || c.Kind != CommandKind.CastSanctuary
                || TestOnlyClubAttackPolicy.ActiveStance(s, c.Actor)?.Kind != CombatStance.Focused))
                return WardFailure("FocusedSpellBenefitUnavailable");
            var target = WardTargetConstraint(s, c);
            if (target != null) return target;
            var facts = CharacterRuleFacts.ForActor(s, c.Actor);
            var strain = s.SourceWard.Strain;
            if (WardRank(c.Kind) != 0 && strain.RankedBlocked(facts.ProficiencyBonus, facts.AbilityModifier(CharacterAbility.Wisdom)))
                return WardFailure("RankedCastingBlockedByDissonance");
            var pool = s.ResonancePools.SingleOrDefault(x => x.ActorId == c.Actor);
            if (pool == null || pool.Maximum != DeriveResonanceMaximum(s.Characters.Single(x => x.ActorId == c.Actor)))
                return WardFailure("ResonancePoolUnavailable");
            if (pool.Current < WardCost(s, c.Kind)) return WardFailure("InsufficientResonance");
            if (strain.Dissonance > int.MaxValue - 4) return WardFailure("DissonanceCapacityReached");
            return null;
        }

        private NativeResolutionFailureV1 ResolveWard(Snapshot s, Command c)
        {
            var failure = WardConstraint(s, c);
            if (failure != null) return failure;
            var ward = s.SourceWard;
            if (c.Kind == CommandKind.DeclineShield) return null;
            if (c.Kind == CommandKind.EndSanctuary) {
                ward.EndSanctuary();
                return null;
            }

            int cost = WardCost(s, c.Kind);
            long revision = s.Revision + 1;
            if (c.Kind == CommandKind.CastShield) {
                s.TacticalActors = s.TacticalActors.Select(x => x.ActorId == c.Actor
                    ? new ActorTacticalRecord(x.ActorId, x.LastRegularStart, false, x.MobileFeet, x.PressConsumed, x.DisengageTurn) : x).ToArray();
                SetInterval(s, Interval(s, c.Actor).WithReaction(false));
                NativeExecutionCaptureV1.Record(s, c.Actor, NativeExecutionEventKindV1.Reaction, new RuleQuantity(1));
            } else SetInterval(s, PayActionWithEvidenceV1(s, Interval(s, c.Actor)));
            if (cost > 0) {
                s.ResonancePools = s.ResonancePools.Select(x => x.ActorId == c.Actor ? x.Pay(cost) : x).ToArray();
                ward.RpPaid = checked(ward.RpPaid + cost);
                for (int i = 0; i < cost; i++) ward.Paid.Add(revision);
            }
            ward.Strain = ward.Strain.BeginAdmittedCast(WardSpell(c.Kind), WardRank(c.Kind), revision);
            if (s.Encounter.CurrentActor == c.Actor) ward.MagicThisTurn = true;
            switch (c.Kind) {
                case CommandKind.CastArcaneWard:
                    ward.WardTarget = c.Target;
                    ward.WardRevision = revision;
                    break;
                case CommandKind.CastShield:
                    ward.ShieldTarget = c.Target;
                    ward.ShieldRevision = revision;
                    break;
                case CommandKind.CastSanctuary:
                    EndCastingConcentration(s, c.Actor, c.Id, s.RuleClock, SpellEffectEndReason.Replaced);
                    var facts = CharacterRuleFacts.ForActor(s, c.Actor);
                    ward.SanctuaryTarget = c.Target;
                    ward.SanctuaryRevision = revision;
                    ward.SanctuaryDc = 8 + facts.ProficiencyBonus + facts.AbilityModifier(CharacterAbility.Wisdom) + c.X;
                    ward.SanctuaryUntil = s.RuleClock.AddSeconds(60);
                    break;
                case CommandKind.CastSpareTheDying:
                    var before = s.Lives.Single(x => x.ActorId == c.Target);
                    var draw = DiceStream.Draw(s.RandomState, 4);
                    ward.StableD4 = draw.Value + 1;
                    s.RandomState = draw.NextState;
                    TestOnlyClubAttackPolicy.ApplyLife(s, before,
                        PlaytestLife.StabilizeAt(ActorLifeRules.ReadForResolution(s, before), ward.StableD4, s.RuleClock));
                    ReconcileDyingCadences(s);
                    break;
            }
            PauseIncompatibleWork(s);
            return null;
        }

        internal static void EndWardTurn(Snapshot s, string actor)
        {
            var ward = s.SourceWard;
            if (ward == null || actor != WardCaster) return;
            if (!ward.MagicThisTurn) ward.Strain = ward.Strain.ReduceAtSettledEnd(1);
            ward.MagicThisTurn = false;
        }

        internal static void BeginWardTurn(Snapshot s, string actor)
        {
            var ward = s.SourceWard;
            if (ward == null) return;
            if (ward.SanctuaryTarget != "" && ward.SanctuaryUntil <= s.RuleClock) ward.EndSanctuary();
            if (actor != WardCaster) return;
            ward.WardTarget = ward.ShieldTarget = "";
            ward.WardRevision = ward.ShieldRevision = 0;
        }
    }
}
#endif
