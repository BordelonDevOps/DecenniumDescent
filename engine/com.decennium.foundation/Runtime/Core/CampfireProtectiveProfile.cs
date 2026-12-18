using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    // The sole melee record owns the dice, damage provenance and effects RNG.
    // The offer binds those facts to an optional reaction, without another attack.
    public sealed class SourceInterposeOffer
    {
        public long Revision { get; }
        public string AttackId { get; }
        public string AttackerId { get; }
        public string TargetId { get; }
        public long Damage { get; }
        public int Amount { get; }
        public bool Critical { get; }
        public bool Opportunity { get; }

        public SourceInterposeOffer(long revision, string attackId, string attacker, string target,
            long damage, int amount, bool critical, bool opportunity)
        {
            if (revision < 1 || attackId != "attack." + revision.ToString(CultureInfo.InvariantCulture)
                || !CampfireApproachProfile.Enemies.Contains(attacker) || !CampfireApproachProfile.Party.Contains(target)
                || target == CampfireProtectiveProfile.OwnerId || damage < 1 || amount != Math.Min(3L, damage))
                throw new ArgumentException("Invalid level-four Interpose offer.");
            Revision = revision; AttackId = attackId; AttackerId = attacker; TargetId = target;
            Damage = damage; Amount = amount; Critical = critical; Opportunity = opportunity;
        }
    }

    public sealed class SourceInterposeResult
    {
        public long Revision { get; }
        public SourceInterposeOffer Offer { get; }
        public bool Accepted { get; }
        public int Transferred => Accepted ? Offer.Amount : 0;

        public SourceInterposeResult(long revision, SourceInterposeOffer offer, bool accepted)
        {
            if (offer == null || revision != offer.Revision + 1) throw new ArgumentException("Wrong Interpose response.");
            Revision = revision; Offer = offer; Accepted = accepted;
        }
    }

    public sealed class SourceProtectiveUse
    {
        public long Revision { get; }
        public int TurnOrdinal { get; }
        public long EndedRevision { get; }
        public SourceInterposeOffer Pending { get; }
        public IReadOnlyList<SourceInterposeResult> Answers { get; }
        public SourceInterposeResult Last => Answers.Count == 0 ? null : Answers[Answers.Count-1];

        public SourceProtectiveUse(long revision, int turn, long ended = 0, SourceInterposeOffer pending = null,
            IEnumerable<SourceInterposeResult> answers = null)
        {
            Revision = revision; TurnOrdinal = turn; EndedRevision = ended; Pending = pending;
            Answers = Array.AsReadOnly((answers ?? Array.Empty<SourceInterposeResult>()).ToArray());
            long previous = revision;
            bool used = false;
            foreach (var response in Answers) {
                if (used || response == null || response.Offer.Revision <= previous)
                    throw new ArgumentException("Invalid Protective Stance response history.");
                used = response.Accepted; previous = response.Revision;
            }
            if (revision < 1 || turn < 0 || ended != 0 && ended < previous
                || pending != null && (used || ended != 0 || pending.Revision <= previous))
                throw new ArgumentException("Invalid Protective Stance activation.");
        }

        public SourceProtectiveUse Open(SourceInterposeOffer offer) =>
            new SourceProtectiveUse(Revision, TurnOrdinal, EndedRevision, offer, Answers);
        public SourceProtectiveUse Answer(bool accept) =>
            new SourceProtectiveUse(Revision, TurnOrdinal, EndedRevision, null,
                Answers.Append(new SourceInterposeResult(Pending.Revision + 1, Pending, accept)));
        public SourceProtectiveUse End(long revision) =>
            new SourceProtectiveUse(Revision, TurnOrdinal, revision, Pending, Answers);
    }

    public static class CampfireProtectiveProfile
    {
        public const string Prefix = CampfireCompletionProfile.Prefix + "p1-";
        public const string OwnerId = CampfireGuardianProfile.OwnerId;
        public const string FeatureId = "paladin.base.protective-stance";
        public const string Binding = "protective-v1|" + FeatureId + "|bonus-short-rest|own-start-or-unconscious|best-paladin-ac|"
            + "adjacent-seen-weapon-hit|optional-reaction|after-defense-before-temp|S+M|direct-hp|wire134";
        public const byte Marker = 0xDB;
        private const string Site = "engine/com.decennium.foundation/Runtime/Core/CampfireProtectiveProfile.cs";
        private static readonly string Activate = ((int)CommandKind.UseProtectiveStance).ToString(CultureInfo.InvariantCulture) + "|";
        private static readonly string Respond = ((int)CommandKind.RespondInterpose).ToString(CultureInfo.InvariantCulture) + "|";

        public static bool SelectedFingerprint(string value) => value != null && (value.StartsWith(Prefix, StringComparison.Ordinal)
            || CampfireCommanderProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s) => CampfireCompletionProfile.IsSelected(s) && SelectedFingerprint(s.ContentFingerprint);
        public static bool IsCommand(CommandKind k) => k == CommandKind.UseProtectiveStance || k == CommandKind.RespondInterpose;
        public static bool Owns(Snapshot s, string actor) => IsSelected(s) && actor == OwnerId &&
            s.CharacterFeatureGrants.Any(g => g.ActorId == actor && g.FeatureId == FeatureId && g.ClassName == "Paladin"
                && g.ClassLevel == 1 && g.Origin == CharacterFeatureGrantOrigin.SourceBuildAutomatic && CampfireGenesisProfile.ValidGrant(s, g));

        internal static bool ValidShape(Command c) => c.Actor == OwnerId && c.Y == 0 && CampfireFeintProfile.NoExtraPayload(c)
            && (c.Kind == CommandKind.UseProtectiveStance ? c.X == 0 && c.Target == ""
                : c.Kind == CommandKind.RespondInterpose && c.Target.StartsWith("attack.", StringComparison.Ordinal) && (c.X == 0 || c.X == 1));

        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s, Command c)
        {
            if (!IsCommand(c.Kind)) return null;
            if (!IsSelected(s)) return new NativeCommandConstraintV1("ProtectiveStanceUnsupported", Site, 103);
            if (!ValidShape(c)) return new NativeCommandConstraintV1("InvalidProtectivePayload", Site, 104);
            return null;
        }

        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected = IsSelected(s);
            var use = s.SourceProtective;
            if (selected != SelectedFingerprint(s.ContentFingerprint) || !selected && use != null)
                throw new ArgumentException("Protective Stance requires the p1 profile.");
            if (selected) {
                var pool = s.CampfireResources.SingleOrDefault(x => x.ActorId == OwnerId && x.ResourceId == FeatureId);
                if (!Owns(s, OwnerId) || pool == null || pool.Maximum != 1 || pool.InitialAmount != 1
                    || pool.Current != (use == null ? 1 : 0))
                    throw new ArgumentException("Invalid Protective Stance funding.");
            }
            if (use != null) {
                var encounter = EncounterHistory.AtRevision(s, use.Revision);
                int i = (encounter?.StartRevisions.Count ?? 0) - 1;
                while (i >= 0 && encounter.StartRevisions[i] > use.Revision) i--;
                if (s.SourceApproach?.Entry == null || i < 0 || encounter.StartRevisions[i] == use.Revision
                    || encounter.ObservedOrdinals[i] != use.TurnOrdinal || encounter.ActorAt(use.TurnOrdinal) != OwnerId
                    || use.EndedRevision > s.Revision || use.Answers.Count > s.MeleeAttacks.Length)
                    throw new ArgumentException("Invalid Protective Stance timing.");
                if (use.Pending != null) CheckHit(s, use.Pending, null);
                foreach (var answer in use.Answers) CheckHit(s, answer.Offer, answer);
            }
            int answers = 0;
            bool paid = false;
            foreach (var row in s.Receipts) {
                bool activation = row.Fingerprint.StartsWith(Activate, StringComparison.Ordinal);
                if (!activation && !row.Fingerprint.StartsWith(Respond, StringComparison.Ordinal)) continue;
                if (use == null || row.Principal != "camp.player") throw new ArgumentException("Unauthorized stance receipt.");
                var command = reader.Read(row);
                if (activation) {
                    if (paid || use.Revision != row.Revision) throw new ArgumentException("Invalid stance payment.");
                    paid = true;
                } else {
                    if (!paid || answers >= use.Answers.Count) throw new ArgumentException("Unexpected Interpose receipt.");
                    var result = use.Answers[answers++];
                    if (result.Revision != row.Revision || command.Target != result.Offer.AttackId || (command.X == 1) != result.Accepted)
                        throw new ArgumentException("Interpose receipt mismatch.");
                }
            }
            if (paid != (use != null) || answers != (use?.Answers.Count ?? 0))
                throw new ArgumentException("Missing Protective Stance receipt.");
        }

        private static void CheckHit(Snapshot s, SourceInterposeOffer o, SourceInterposeResult answer)
        {
            var a = s.MeleeAttacks.SingleOrDefault(x => x.Id == o.AttackId);
            if (a == null || !a.Attack.Hit || a.Revision != o.Revision || a.WeaponId != CampfireMeleeProfile.HeavyBlowFeature
                || a.AttackerId != o.AttackerId || a.TargetId != o.TargetId || a.Attack.Critical != o.Critical
                || a.Opportunity != o.Opportunity || a.Damage.Total != o.Damage - (answer?.Transferred ?? 0)
                || answer == null && (!a.Pending || o.Revision != s.Revision || a.Damage.EffectsSeed != s.RandomState)
                || answer != null && !a.Pending && a.ResolvedRevision < answer.Revision)
                throw new ArgumentException("Interpose lost the original hit.");
        }
    }
}
