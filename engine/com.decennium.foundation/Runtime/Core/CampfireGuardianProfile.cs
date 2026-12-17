using System;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    // Immutable, revision-bound records. Success always means the defender SAVED.
    public sealed class SourceChallengeUse
    {
        public long Revision { get; }
        public int TurnOrdinal { get; }
        public string TargetId { get; }
        public int Natural { get; }
        public int Modifier { get; }
        public int Dc { get; }
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public bool Success => Natural + Modifier >= Dc;

        public SourceChallengeUse(long revision, int turn, string target, int natural, int modifier,
            int dc, uint before, uint after)
        {
            var draw = DiceStream.Draw(before, 20);
            if (revision <= 0 || turn < 0 || !CampfireApproachProfile.Enemies.Contains(target)
                || modifier < -100 || modifier > 100 || dc < 1 || dc > 100
                || natural != draw.Value + 1 || after != draw.NextState)
                throw new ArgumentException("Invalid Righteous Challenge save.");
            Revision = revision; TurnOrdinal = turn; TargetId = target; Natural = natural;
            Modifier = modifier; Dc = dc; RandomBefore = before; RandomAfter = after;
        }
    }

    public sealed class SourceBolsteringUse
    {
        public long Revision { get; }
        public int TurnOrdinal { get; }
        public int Amount { get; }
        public int Mask { get; }
        public int OwnedMask { get; }
        public int SaveMask { get; }

        public SourceBolsteringUse(long revision, int turn, int amount, int mask, int ownedMask, int saveMask)
        {
            if (revision <= 0 || turn < 0 || amount < 1 || amount > 100 || !CampfireGuardianProfile.ValidMask(mask)
                || ((ownedMask | saveMask) & ~mask) != 0)
                throw new ArgumentException("Invalid Bolstering Presence grant.");
            Revision = revision; TurnOrdinal = turn; Amount = amount; Mask = mask;
            OwnedMask = ownedMask; SaveMask = saveMask;
        }

        public SourceBolsteringUse Retain(int owned, int saves) =>
            new SourceBolsteringUse(Revision, TurnOrdinal, Amount, Mask, OwnedMask & owned, SaveMask & saves);
    }

    /// <summary>A single TEST_ONLY encounter without a short rest. Inherits the entire
    /// Feint ruleset but never upgrades an earlier profile or its wire-134 save.</summary>
    public static class CampfireGuardianProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "g1-";
        public const string OwnerId = "camp.party.paladin";
        public const string Challenge = "paladin.base.righteous-challenge", Bolstering = "paladin.base.bolstering-presence";
        public const byte Marker = 0xDA;
        public const string ContentBinding = "guardian-v1|" + Challenge + "|30ft|wis|target-next-end|attack-sight|"
            + Bolstering + "|15ft|party-bits-1-3|stronger-temp-only|fear-or-charm-once|own-start|bonus-action|wire134";
        private const string Site = "engine/com.decennium.foundation/Runtime/Core/CampfireGuardianProfile.cs";
        private static readonly string ChallengePrefix = ((int)CommandKind.UseRighteousChallenge).ToString(CultureInfo.InvariantCulture) + "|";
        private static readonly string BolsterPrefix = ((int)CommandKind.UseBolsteringPresence).ToString(CultureInfo.InvariantCulture) + "|";

        public static bool SelectedFingerprint(string value) => value != null && (value.StartsWith(Prefix, StringComparison.Ordinal)
            || CampfireProtectiveProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s) && SelectedFingerprint(s.ContentFingerprint);
        public static bool IsCommand(CommandKind k) => k == CommandKind.UseRighteousChallenge || k == CommandKind.UseBolsteringPresence;
        public static bool Owns(Snapshot s, string actor, string feature) => IsSelected(s) && actor == OwnerId &&
            s.CharacterFeatureGrants.Any(g => g.ActorId == actor && g.FeatureId == feature && g.ClassName == "Paladin"
                && g.ClassLevel == 2 && g.Origin == CharacterFeatureGrantOrigin.SourceBuildAutomatic && CampfireGenesisProfile.ValidGrant(s, g));

        // Party indices are fixed by the versioned roster, never by initiative or current selection.
        public static int Mask(string id)
        {
            var party = CampfireApproachProfile.Party;
            for (int i = 0; i < party.Count; i++) if (id == party[i]) return 1 << i;
            return 0;
        }

        public static string[] Recipients(int mask) => CampfireApproachProfile.Party.Where(id => (mask & Mask(id)) != 0).ToArray();
        public static bool ValidMask(int mask) => mask > 0 && mask < 15;
        internal static bool ValidShape(Command c) => c.Actor == OwnerId && c.Y == 0 && CampfireFeintProfile.NoExtraPayload(c)
            && (c.Kind == CommandKind.UseRighteousChallenge ? c.X == 0 && CampfireApproachProfile.Enemies.Contains(c.Target)
                : c.Kind == CommandKind.UseBolsteringPresence && c.Target == "" && ValidMask(c.X));

        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s, Command c)
        {
            if (!IsCommand(c.Kind)) return null;
            if (!IsSelected(s)) return new NativeCommandConstraintV1("GuardianUnsupported", Site, 96);
            if (!ValidShape(c)) return new NativeCommandConstraintV1("UnexpectedGuardianPayload", Site, 97);
            return null;
        }

        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected = IsSelected(s);
            var challenge = s.SourceChallenge;
            var bolster = s.SourceBolstering;
            if (selected != SelectedFingerprint(s.ContentFingerprint) || (!selected && (challenge != null || bolster != null)))
                throw new ArgumentException("Guardian records require their matching profile.");
            if (selected)
            {
                var pool = s.CampfireResources.SingleOrDefault(x => x.ActorId == OwnerId && x.ResourceId == Bolstering);
                if (!Owns(s, OwnerId, Challenge) || !Owns(s, OwnerId, Bolstering)
                    || !s.CampfireGenesis.Allocations.Any(a => a.ActorId == OwnerId && a.Kind == "EncounterUseCapacity"
                        && a.ProfileId == Challenge && a.Quantity.Equals(new RuleQuantity(1)))
                    || pool == null || pool.Maximum != 1 || pool.InitialAmount != 1 || pool.Current != (bolster == null ? 1 : 0)
                    || (challenge != null || bolster != null) && s.SourceApproach?.Entry == null
                    || challenge != null && challenge.TurnOrdinal == bolster?.TurnOrdinal)
                    throw new ArgumentException("Guardian grants, encounter, payment or turn mismatch.");
                if (bolster != null)
                    foreach (var id in Recipients(bolster.OwnedMask)) {
                        var life = s.Lives.Single(x => x.ActorId == id);
                        if (life.TemporaryHp < 1 || life.TemporaryHp > bolster.Amount)
                            throw new ArgumentException("Invalid remaining Bolstering temporary HP.");
                    }
            }

            bool sawChallenge = false, sawBolster = false;
            foreach (var row in s.Receipts)
            {
                bool mark = row.Fingerprint.StartsWith(ChallengePrefix, StringComparison.Ordinal);
                if (!mark && !row.Fingerprint.StartsWith(BolsterPrefix, StringComparison.Ordinal)) continue;
                if (!selected || row.Principal != "camp.player") throw new ArgumentException("Unexpected guardian receipt.");
                var c = reader.Read(row);
                if (mark ? sawChallenge || challenge == null || row.Revision != challenge.Revision || challenge.TargetId != c.Target
                    : sawBolster || bolster == null || row.Revision != bolster.Revision || bolster.Mask != c.X)
                    throw new ArgumentException("Guardian receipt mismatch.");
                var encounter = EncounterHistory.AtRevision(s, row.Revision);
                int i = (encounter?.StartRevisions.Count ?? 0) - 1;
                while (i >= 0 && encounter.StartRevisions[i] > row.Revision) i--;
                int turn = mark ? challenge.TurnOrdinal : bolster.TurnOrdinal;
                if (i < 0 || encounter.StartRevisions[i] == row.Revision || encounter.ObservedOrdinals[i] != turn
                    || encounter.ActorAt(turn) != OwnerId)
                    throw new ArgumentException("Guardian use outside the Paladin's turn.");
                if (mark) sawChallenge = true; else sawBolster = true;
            }
            if (sawChallenge != (challenge != null) || sawBolster != (bolster != null))
                throw new ArgumentException("Guardian use lacks a paid receipt.");
            // Strict policy replay independently rederives the roll, ownership, durations and recipients.
        }
    }
}
