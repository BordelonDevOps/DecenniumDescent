#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlyClubAttackPolicy
    {
        // One paid weapon hit. Only life settlement waits for the Reaction.
        private static NativeResolutionFailureV1 HoldInterpose(Snapshot s, MeleeAttackRecord hit)
        {
            int required = hit.Instruction == AttackKnockoutMode.AskIfEligible ? 2 : 1;
            if (s.Receipts.Length >= CombatHistoryCapacity.For(s).ReceiptsBeforeExit - required)
                return NativeResolutionFailureV1.AtOrigin("ContinuationCapacityReached",
                    "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireInterpose.cs", 13,
                    NativeAssessmentEnforcementStageV1.NativeContinuation);
            int allySave = s.SpellEffects.Any(x => x.Present && x.RequiresConcentration && x.CasterId == hit.TargetId) ? 1 : 0;
            var capacity = TestOnlySharedWorldPolicy.SpellDamageCapacityConstraintV1(s, CampfireProtectiveProfile.OwnerId, allySave);
            if (capacity != null) return capacity;
            s.RandomState = hit.Damage.EffectsSeed;
            s.MeleeAttacks = s.MeleeAttacks.Append(hit).ToArray();
            s.SourceProtective = s.SourceProtective.Open(new SourceInterposeOffer(hit.Revision, hit.Id,
                hit.AttackerId, hit.TargetId, hit.Damage.Total, SourceProtectiveRules.Redirect(s, hit.Damage.Total),
                hit.Attack.Critical, hit.Opportunity));
            return null;
        }

        private static int InterposeSave(Snapshot s, string actor) =>
            checked(ActorNumericFacts.ForActor(s, actor).AbilityModifier(CharacterAbility.Constitution)
                + CharacterAdvancementRules.SaveProficiencyBonus(s, actor, "CON")
                + ExpeditionStrainRules.Current(s, actor).SavingThrowModifier);

        internal static void ResolveInterpose(Snapshot s, Command c)
        {
            var hit = s.MeleeAttacks.Single(x => x.Pending);
            s.SourceProtective = s.SourceProtective.Answer(c.X == 1);
            var response = s.SourceProtective.Last;
            if (response.Accepted) {
                var actor = TacticalActor(s, c.Actor);
                var reaction = new ReactionClock(actor.ReactionAvailable, lastRegularStart: actor.LastRegularStart).Spend();
                SetTactical(s, new ActorTacticalRecord(actor.ActorId, actor.LastRegularStart, reaction.Available,
                    actor.MobileFeet, actor.PressConsumed, actor.DisengageTurn));
                NativeExecutionCaptureV1.Record(s, c.Actor, NativeExecutionEventKindV1.Reaction, new RuleQuantity(1));
            }

            var target = s.Lives.Single(x => x.ActorId == hit.TargetId);
            var d = hit.Damage;
            long remaining = d.Total - response.Transferred;
            var result = AuraOfFaithRules.Damage(s, target, hit.Id, remaining, hit.At, d.EffectsSeed,
                constitutionSaveModifier: InterposeSave(s, hit.TargetId), critical: hit.Attack.Critical,
                melee: true, knockout: (KnockoutInstruction)hit.Instruction);
            s.RandomState = result.NextRandomState;
            var resolved = new MeleeAttackRecord(hit.Id, hit.Revision, result.Pending == null ? s.Revision + 1 : 0,
                hit.TurnOrdinal, hit.AttackerId, hit.TargetId, hit.WeaponId, hit.At, hit.Instruction, hit.Attack,
                DamageRecord(d.Dice.ToArray(), remaining, d.DiceWords, d.EffectsSeed, result, d.Provenance),
                hit.Opportunity, hit.PressInstruction);
            s.MeleeAttacks = s.MeleeAttacks.Select(x => x.Id == hit.Id ? resolved : x).ToArray();
            if (result.Pending != null) return; // Knockout must settle the ally first.
            ApplyLife(s, target, result.Outcome.State);
            TestOnlySharedWorldPolicy.SettleSpellDamage(s, hit.TargetId, hit.AttackerId, c.Id, remaining);
            SourcePoisonRules.ResolveAfterMelee(s, c, resolved);
            ApplyInterposeTransfer(s, c.Id, response.Transferred);
        }

        private static LifeState WithInterposeBuffer(LifeState x, long temp) =>
            new LifeState(x.MaximumHp, x.Hp, temp, x.Wounds, x.Stable, x.Dead, x.DeathSuccesses,
                x.DeathFailures, x.UsesDeathSaves, lastDeathTurn: x.LastDeathTurn, stableUntil: x.StableUntil);

        private static void ApplyInterposeTransfer(Snapshot s, string cause, int amount)
        {
            if (amount == 0) return;
            const string owner = CampfireProtectiveProfile.OwnerId;
            var before = s.Lives.Single(x => x.ActorId == owner);
            var life = ActorLifeRules.ReadForResolution(s, before);
            // Bypass mitigation and the buffer, preserving the real Wound, injury and dying rules.
            var damage = PlaytestDamageDice.Resolve(WithInterposeBuffer(life, 0), amount,
                s.RuleClock, s.RandomState, constitutionSaveModifier: InterposeSave(s, owner));
            s.RandomState = damage.NextRandomState;
            ApplyLife(s, before, WithInterposeBuffer(damage.Outcome.State, life.TemporaryHp));
            TestOnlySharedWorldPolicy.SettleSpellDamage(s, owner, "", cause, amount, intentional: false);
        }
    }
}
#endif
