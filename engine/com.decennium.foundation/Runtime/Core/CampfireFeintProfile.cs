using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>One paid Feint check. The revision identifies its actual command and actor.
    /// A zero second die means the shared roll selected a single d20.</summary>
    public sealed class SourceFeintUse
    {
        public long Revision { get; }
        public long TurnOrdinal { get; }
        public string TargetId { get; }
        public CharacterAbility Ability { get; }
        public int Modifier { get; }
        public int Dc { get; }
        public int First { get; }
        public int Second { get; }
        public int Natural { get; }
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public bool Success { get; }

        public SourceFeintUse(long revision, long turnOrdinal, string targetId, CharacterAbility ability,
            int modifier, int dc, int first, int second, int natural, uint randomBefore, uint randomAfter, bool success)
        {
            if (revision < 1 || turnOrdinal < 0 || turnOrdinal > int.MaxValue
                || !CampfireApproachProfile.Enemies.Contains(targetId) || !CampfireFeintProfile.IsAbility(ability)
                || modifier < -100 || modifier > 100 || dc < 0 || dc > 100 || first < 1 || first > 20
                || second < 0 || second > 20 || natural < 1 || natural > 20 || natural != first && natural != second)
                throw new ArgumentException("Invalid Campfire Feint check.");

            var draw = DiceStream.Draw(randomBefore, 20);
            if (first != draw.Value + 1) throw new ArgumentException("Invalid first Feint die.");
            if (second != 0) {
                draw = DiceStream.Draw(draw.NextState, 20);
                if (second != draw.Value + 1) throw new ArgumentException("Invalid second Feint die.");
            }
            // Only the success boundary is recorded. A natural 20 promotes Failure,
            // a natural 1 demotes Success. Critical Success still succeeds after demotion.
            int margin = natural + modifier - dc;
            bool succeeded = natural == 20 ? margin > -10 : natural == 1 ? margin >= 10 : margin >= 0;
            if (randomAfter != draw.NextState || success != succeeded)
                throw new ArgumentException("Inconsistent Feint roll trace or outcome.");

            Revision = revision; TurnOrdinal = turnOrdinal; TargetId = targetId; Ability = ability;
            Modifier = modifier; Dc = dc; First = first; Second = second; Natural = natural;
            RandomBefore = randomBefore; RandomAfter = randomAfter; Success = success;
        }
    }

    /// <summary>Opt-in TEST_ONLY extension of the scouted encounter. Older wire 134
    /// saves have neither a Feint trailer nor authority to submit this command.</summary>
    public static class CampfireFeintProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "f1-";
        public const string OwnerId = "camp.party.thief", FeatureId = "thief.base.feint";
        public const string ContentBinding = "campfire-feint-v1|" + FeatureId
            + "|bonus-action|recharge=2|perceiving-enemy-within-10ft|dex-or-cha-plus-pb|passive-insight|next-weapon-attack-same-target-this-turn";
        public const byte Marker = 0xD9;
        private const string Site = "engine/com.decennium.foundation/Runtime/Core/CampfireFeintProfile.cs";
        private static readonly string ReceiptPrefix = ((int)CommandKind.UseFeint).ToString(CultureInfo.InvariantCulture) + "|";

        public static bool SelectedFingerprint(string value) => value != null && (value.StartsWith(Prefix, StringComparison.Ordinal)
            || CampfireGuardianProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s) && SelectedFingerprint(s.ContentFingerprint);
        public static bool Owns(Snapshot s, string actor) => IsSelected(s) && actor == OwnerId &&
            s.CharacterFeatureGrants.Any(g => g.ActorId == actor && g.FeatureId == FeatureId && g.ClassName == "Thief"
                && g.ClassLevel == 1 && g.Origin == CharacterFeatureGrantOrigin.SourceBuildSelection && CampfireGenesisProfile.ValidGrant(s, g));
        internal static bool IsAbility(CharacterAbility ability) => ability == CharacterAbility.Dexterity || ability == CharacterAbility.Charisma;

        // The common six-field command already fingerprints X and Y. No auxiliary
        // payload, caller-supplied DC, roll selection or success flag is accepted.
        internal static bool ValidShape(Command c) =>
            c.Actor == OwnerId && CampfireApproachProfile.Enemies.Contains(c.Target) && IsAbility((CharacterAbility)c.X) && c.Y == 0 && NoExtraPayload(c);

        internal static bool NoExtraPayload(Command c) =>
            c.Inventory == null && c.Combat == null && c.Advancement == null && c.Ranged == null && c.OverwatchRider == OverwatchRider.None
            && c.SuppressionFire == null && c.DefensiveFormation == null && c.ExpeditionAssignment == null && c.HarvestSelection == null
            && c.MiningSelection == null && c.ProspectingExposure == null && c.RouteMappingWork == null && c.IntimidatingPresence == null
            && c.HealingRite == null && c.SpellCast == null && c.Guidance == null && c.SanctuaryResponse == null && c.DivineInvocation == null
            && c.GetConsecrateRequest() == null && c.MercySelection == null && c.LayOnHands == null && c.MercifulSmite == null
            && c.SmiteHealing == null && c.PoisonApply == null && c.CampfireOpening == null && c.CampfireInitiativeTie == null;

        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s, Command c)
        {
            if (c.Kind != CommandKind.UseFeint) return null;
            if (!IsSelected(s)) return new NativeCommandConstraintV1("FeintUnsupported", Site, 85);
            if (!ValidShape(c)) return new NativeCommandConstraintV1("UnexpectedFeintPayload", Site, 86);
            return null;
        }

        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected = IsSelected(s);
            if (s.SourceFeints == null || selected != SelectedFingerprint(s.ContentFingerprint)
                || s.SourceFeints.Length > (selected ? CombatHistoryCapacity.For(s).Turns : 0))
                throw new ArgumentException("Feint history requires the matching TEST_ONLY profile.");
            if (selected && (!Owns(s, OwnerId) || s.SourceFeints.Length > 0 && s.SourceApproach?.Entry == null))
                throw new ArgumentException("Feint requires its source-built Thief and a real encounter.");

            int index = 0;
            long lastTurn = -1;
            foreach (var row in s.Receipts) {
                if (!row.Fingerprint.StartsWith(ReceiptPrefix, StringComparison.Ordinal)) continue;
                if (!selected || index >= s.SourceFeints.Length || row.Principal != "camp.player")
                    throw new ArgumentException("Unexpected or unauthorized Feint receipt.");
                var command = reader.Read(row);
                var use = s.SourceFeints[index++];
                if (use == null || use.Revision != row.Revision || command.Kind != CommandKind.UseFeint
                    || command.Target != use.TargetId || command.X != (int)use.Ability || use.TurnOrdinal <= lastTurn
                    || !s.Creatures.Any(x => x.ActorId == use.TargetId && x.SourceId == "deep-dwarf"))
                    throw new ArgumentException("Feint use lost its receipt, target or ability selection.");

                var encounter = EncounterHistory.AtRevision(s, row.Revision);
                int start = (encounter?.StartRevisions.Count ?? 0) - 1;
                while (start >= 0 && encounter.StartRevisions[start] > row.Revision) start--;
                if (start < 0 || encounter.StartRevisions[start] == row.Revision
                    || encounter.ObservedOrdinals[start] != use.TurnOrdinal || encounter.ActorAt((int)use.TurnOrdinal) != OwnerId)
                    throw new ArgumentException("Feint was not paid on the recorded Thief turn.");
                lastTurn = use.TurnOrdinal;
            }
            if (index != s.SourceFeints.Length) throw new ArgumentException("Missing Feint command receipt.");
            // Canonical replay derives passive Insight and verifies each historical modifier, selection, perception,
            // distance, action payment, recharge and first qualifying attack.
        }
    }
}
