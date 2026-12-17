#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public enum SoldierSniperReadStatusV1
    {
        Available, Unavailable, NotAuthorized, StaleObservation, Unsupported,
        AlreadyCommitted, ProjectionUnavailable, VerificationUnavailable, NotRetained
    }

    /// <summary>A typed transport request, not an alternate command or authority source.</summary>
    public sealed class SniperShotRequestV1
    {
        public string Id { get; }
        public string Actor { get; }
        public long ExpectedRevision { get; }
        public string Target { get; }
        public string TurnId { get; }
        public string WeaponId { get; }
        public SniperShotRequestV1(string id, string actor, long expectedRevision, string target, string turnId, string weaponId)
        {
            if (!Validation.ValidId(id) || !Validation.ValidId(actor) || expectedRevision < 0
                || !Validation.ValidId(target)) throw new ArgumentException("Invalid Sniper Shot request.");
            _ = new RangedRequest(turnId, weaponId);
            Id = id; Actor = actor; ExpectedRevision = expectedRevision; Target = target; TurnId = turnId; WeaponId = weaponId;
        }
        public Command ToCommand() => new Command(Id, Actor, ExpectedRevision, CommandKind.SniperShot, Target,
            ranged: new RangedRequest(TurnId, WeaponId));
    }

    /// <summary>Coarse public outcome. Native diagnostic origin, stage, eligibility and
    /// feasibility are deliberately absent, including on denial and exact retry.</summary>
    public sealed class SoldierSniperAssessmentV1
    {
        public SoldierSniperReadStatusV1 Status { get; }
        public long ObservedRevision { get; }
        public bool Admissible => Status == SoldierSniperReadStatusV1.Available;
        public long? MatchingReceiptRevision { get; }
        public string Reason { get; }
        internal SoldierSniperAssessmentV1(SoldierSniperReadStatusV1 status, long revision, string reason = "", long? receipt = null)
        { Status = status; ObservedRevision = revision; Reason = reason; MatchingReceiptRevision = receipt; }
    }

    public sealed class SoldierLoadedProjectileV1
    {
        public int Slot { get; }
        public string LotId { get; }
        public string ProfileId { get; }
        public bool DetailsWithheld => LotId == "";
        internal SoldierLoadedProjectileV1(int slot, AmmunitionLotRecord lot)
        { Slot = slot; LotId = lot?.Id ?? ""; ProfileId = lot?.ProfileId ?? ""; }
    }
    public sealed class SoldierSniperWeaponV1
    {
        public string WeaponId { get; }
        public int MagazineCapacity { get; }
        public ReadOnlyCollection<SoldierLoadedProjectileV1> Loaded { get; }
        internal SoldierSniperWeaponV1(string id, int capacity, IEnumerable<SoldierLoadedProjectileV1> loaded)
        { WeaponId = id; MagazineCapacity = capacity; Loaded = Array.AsReadOnly(loaded.ToArray()); }
    }
    public sealed class SoldierSniperDescriptionV1
    {
        public SoldierSniperReadStatusV1 Status { get; }
        public long ObservedRevision { get; }
        public string FeatureId => "soldier.base.sniper-shot";
        public string RuleVersion => "SOLDIER_SNIPER_SHOT_V1";
        public int ActionCost => 1;
        public int BonusActionCost => 1;
        public int ProjectileCost => 1;
        public int BaseDieSides => 12;
        public int CriticalBaseDice => 2;
        public int OrdinaryCrossbowDieSides => 10;
        public int OverwatchCrossbowDieSides => 8;
        public string Actor { get; }
        public bool? AutomaticFeaturePresent { get; }
        public string CurrentOwnTurnId { get; }
        public bool? ActionSpent { get; }
        public bool? BonusActionAvailable { get; }
        public ReadOnlyCollection<SoldierSniperWeaponV1> Weapons { get; }
        public ReadOnlyCollection<string> VisibleTargets { get; }
        internal SoldierSniperDescriptionV1(SoldierSniperReadStatusV1 status, long revision, string actor = "",
            bool? feature = null, string turn = "", bool? actionSpent = null, bool? bonusAvailable = null,
            IEnumerable<SoldierSniperWeaponV1> weapons = null, IEnumerable<string> targets = null)
        {
            Status = status; ObservedRevision = revision; Actor = actor; AutomaticFeaturePresent = feature;
            CurrentOwnTurnId = turn; ActionSpent = actionSpent; BonusActionAvailable = bonusAvailable;
            Weapons = Array.AsReadOnly((weapons ?? Array.Empty<SoldierSniperWeaponV1>()).ToArray());
            VisibleTargets = Array.AsReadOnly((targets ?? Array.Empty<string>()).ToArray());
        }
    }
    public sealed class SoldierSniperOptionV1
    {
        public SniperShotRequestV1 Request { get; }
        public SoldierSniperAssessmentV1 Assessment { get; }
        internal SoldierSniperOptionV1(SniperShotRequestV1 request, SoldierSniperAssessmentV1 assessment)
        { Request = request; Assessment = assessment; }
    }
    public sealed class SoldierSniperDiscoveryV1
    {
        public SoldierSniperReadStatusV1 Status { get; }
        public SoldierSniperDescriptionV1 Description { get; }
        public ReadOnlyCollection<SoldierSniperOptionV1> Options { get; }
        internal SoldierSniperDiscoveryV1(SoldierSniperReadStatusV1 status, SoldierSniperDescriptionV1 description,
            IEnumerable<SoldierSniperOptionV1> options = null)
        { Status = status; Description = description; Options = Array.AsReadOnly((options ?? Array.Empty<SoldierSniperOptionV1>()).ToArray()); }
    }

    /// <summary>Retained own-shot facts only; no AC, target HP, RNG state or predicted chance.
    /// Target-dependent arithmetic requires separate target control, not ownership of the shot.</summary>
    public sealed class SoldierSniperResultV1
    {
        public SoldierSniperReadStatusV1 Status { get; }
        public long ObservedRevision { get; }
        public long? CommitRevision { get; }
        public string CommandId { get; }
        public string Actor { get; }
        public string Target { get; }
        public string WeaponId { get; }
        public string AmmunitionLotId { get; }
        public string AmmunitionProfileId { get; }
        public int? ActionCostCommitted { get; }
        public int? BonusActionCostCommitted { get; }
        public int? ProjectilesCommitted { get; }
        public int? FirstAttackDie { get; }
        public int? SecondAttackDie { get; }
        public int? SelectedAttackDie { get; }
        public int? AttackModifier { get; }
        public bool? Hit { get; }
        public bool? Critical { get; }
        public ReadOnlyCollection<int> DamageDice { get; }
        public int? BaseDieSides { get; }
        public int? DexterityModifier { get; }
        public int? OtherModifier { get; }
        public int? AmmunitionModifier { get; }
        public bool? Concealed { get; }
        public long? ConcealmentBonus { get; }
        public long? InitialDamageBeforeBonus { get; }
        public long? DamageBeforeDefense { get; }
        public long? DamageAfterDefense { get; }
        public bool TargetDependentDetailsWithheld { get; }
        internal SoldierSniperResultV1(SoldierSniperReadStatusV1 status, long revision,
            Command command = null, CommandReceipt receipt = null, RangedAttackRecord attack = null,
            AmmunitionLotRecord ammunition = null, bool targetDetails = false)
        {
            Status = status; ObservedRevision = revision; CommitRevision = receipt?.Revision;
            CommandId = command?.Id ?? ""; Actor = command?.Actor ?? ""; Target = attack?.TargetId ?? "";
            WeaponId = attack?.WeaponId ?? ""; AmmunitionLotId = ammunition?.Id ?? "";
            AmmunitionProfileId = ammunition?.ProfileId ?? "";
            DamageDice = Array.AsReadOnly(attack?.Damage.Dice.ToArray() ?? Array.Empty<int>());
            if (attack == null) return;
            ActionCostCommitted = 1; BonusActionCostCommitted = 1; ProjectilesCommitted = 1;
            FirstAttackDie = attack.Attack.First; SecondAttackDie = attack.Attack.Second;
            SelectedAttackDie = attack.Attack.Selected; AttackModifier = attack.Attack.Modifier;
            Hit = attack.Attack.Hit; Critical = attack.Attack.Critical;
            var detail = attack.Damage.Amendment;
            BaseDieSides = detail.BaseDieSides; DexterityModifier = detail.DexterityModifier;
            OtherModifier = detail.OtherModifier;
            // Unconditional owned ammunition is independently known. Crush depends on
            // the target's actual worn Plate and is not disclosed from shot ownership.
            if (targetDetails || ammunition?.ProfileId == SoldierSniperShotRules.Standard
                || ammunition?.ProfileId == SoldierSniperShotRules.Bleed)
                AmmunitionModifier = detail.AmmunitionModifier;
            TargetDependentDetailsWithheld = !targetDetails;
            if (targetDetails) {
                Concealed = detail.Concealed; ConcealmentBonus = detail.ConcealmentBonus;
                InitialDamageBeforeBonus = detail.InitialDamageBeforeBonus;
                DamageBeforeDefense = attack.Damage.Total; DamageAfterDefense = attack.Damage.AfterDefense;
            }
        }
    }
    public sealed class SoldierSniperSubmissionV1
    {
        public Outcome Outcome { get; }
        public long Revision { get; }
        public SoldierSniperAssessmentV1 Assessment { get; }
        public SoldierSniperResultV1 Result { get; }
        public string Reason { get; }
        internal SoldierSniperSubmissionV1(Outcome outcome, long revision, SoldierSniperResultV1 result, string reason = "",
            SoldierSniperAssessmentV1 assessment = null)
        { Outcome = outcome; Revision = revision; Result = result; Reason = reason; Assessment = assessment; }
    }

    /// <summary>Additive typed adapter for a genuine Soldier content profile. The trusted
    /// embedding host supplies current authority and serializes use of its Simulation.
    /// No independent state, resolver, save format or command history is maintained here.</summary>
    public sealed class SoldierSniperCommandsV1
    {
        private readonly Simulation simulation;
        private readonly object gate = new object();
        public SoldierSniperCommandsV1(Simulation simulation)
        { this.simulation = simulation ?? throw new ArgumentNullException(nameof(simulation)); }
        private static bool OwnActor(Snapshot s, Authority grant, string actor)
            => grant != null && actor != null && grant.Controls(actor) && s.Actors.Any(x => x.Id == actor);
        private static bool OwnWeapon(Authority grant, RepeatingCrossbowRecord weapon)
            => grant != null && weapon != null && grant.Controls(weapon.CustodianId) && grant.MayUseInventory(weapon.OwnerId);
        private static bool OwnAmmunition(Authority grant, AmmunitionLotRecord lot)
            => grant != null && lot != null && grant.Controls(lot.CustodianId) && grant.MayUseInventory(lot.OwnerId);
        private static bool VisibleTarget(Snapshot s, Authority grant, string actor, string target)
            => s.InventoryCombat && s.Encounter != null && s.Encounter.Order.Contains(actor)
                && s.Encounter.Order.Contains(target) && (grant.Controls(target) || TestOnlyClubAttackPolicy.CanSee(s, actor, target));
        private static SoldierSniperReadStatusV1 Gate(Snapshot s, Authority grant, string actor, long revision)
            => !OwnActor(s, grant, actor) ? SoldierSniperReadStatusV1.NotAuthorized
                : revision != s.Revision ? SoldierSniperReadStatusV1.StaleObservation
                : !SoldierSniperContent.IsEnabled(s) ? SoldierSniperReadStatusV1.Unsupported : SoldierSniperReadStatusV1.Available;
        private static SoldierSniperAssessmentV1 ProjectAssessment(NativeCommandAssessmentV1 native)
        {
            var status = native.Status == NativeAssessmentStatusV1.Available ? SoldierSniperReadStatusV1.Available
                : native.Status == NativeAssessmentStatusV1.AlreadyCommitted ? SoldierSniperReadStatusV1.AlreadyCommitted
                : native.Status == NativeAssessmentStatusV1.StaleObservation ? SoldierSniperReadStatusV1.StaleObservation
                : native.Status == NativeAssessmentStatusV1.ProjectionUnavailable ? SoldierSniperReadStatusV1.ProjectionUnavailable
                : native.Status == NativeAssessmentStatusV1.VerificationUnavailable ? SoldierSniperReadStatusV1.VerificationUnavailable
                : native.Status == NativeAssessmentStatusV1.Unsupported ? SoldierSniperReadStatusV1.Unsupported
                : SoldierSniperReadStatusV1.Unavailable;
            return new SoldierSniperAssessmentV1(status, native.ObservedRevision,
                status == SoldierSniperReadStatusV1.Unavailable ? "Request unavailable under the current rules."
                : status == SoldierSniperReadStatusV1.ProjectionUnavailable || status == SoldierSniperReadStatusV1.VerificationUnavailable
                    ? "Assessment could not be completed." : "",
                status == SoldierSniperReadStatusV1.AlreadyCommitted ? native.MatchingReceiptRevision : null);
        }
        private static SoldierSniperAssessmentV1 AssessRead(Snapshot s, Authority grant, SniperShotRequestV1 request,
            long revision, Func<Authority, Command, NativeCommandAssessmentV1> assess)
        {
            var status = Gate(s, grant, request?.Actor, revision);
            if (status != SoldierSniperReadStatusV1.Available) return new SoldierSniperAssessmentV1(status, s.Revision);
            var result = ProjectAssessment(assess(grant, request.ToCommand()));
            // Exact retries do not rerun target visibility or fresh gameplay eligibility.
            if (result.Status == SoldierSniperReadStatusV1.Available && !VisibleTarget(s, grant, request.Actor, request.Target))
                return new SoldierSniperAssessmentV1(SoldierSniperReadStatusV1.Unavailable, s.Revision, "Request unavailable under the current rules.");
            return result;
        }
        public SoldierSniperAssessmentV1 Assess(Authority grant, SniperShotRequestV1 request, long expectedObservationRevision)
        {
            lock (gate) {
                bool read = simulation.TryReadCurrentV1((Snapshot s, NativeReadContextV1 context,
                    Func<Authority, Command, NativeCommandAssessmentV1> assess) => {
                    using var scope = ConditionResolutionScope.EnterRead(context, s);
                    return AssessRead(s, grant, request, expectedObservationRevision, assess);
                }, out SoldierSniperAssessmentV1 result);
                return read ? result : new SoldierSniperAssessmentV1(SoldierSniperReadStatusV1.ProjectionUnavailable, simulation.Capture().Revision,
                    "Assessment could not be completed.");
            }
        }
        private static SoldierSniperDescriptionV1 DescribeRead(Snapshot s, Authority grant, string actor, long revision)
        {
            var status = Gate(s, grant, actor, revision);
            if (status != SoldierSniperReadStatusV1.Available) return new SoldierSniperDescriptionV1(status, s.Revision);
            var weapons = s.RepeatingCrossbows.Where(w => w.HeldBy == actor && w.CustodianId == actor && OwnWeapon(grant, w))
                .OrderBy(w => w.Id, StringComparer.Ordinal).Select(w => new SoldierSniperWeaponV1(w.Id, CampfireTenShotProfile.Capacity(s,w),
                    w.LoadedBoltLots.Select((id, index) => {
                        var lot = s.AmmunitionLots.SingleOrDefault(x => x.Id == id);
                        return new SoldierLoadedProjectileV1(index, OwnAmmunition(grant, lot) ? lot : null);
                    }))).ToArray();
            var targets = s.Actors.Where(x => x.Id != actor && VisibleTarget(s, grant, actor, x.Id))
                .Select(x => x.Id).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var interval = s.WorldIntervals.SingleOrDefault(x => x.ActorId == actor);
            string turn = s.InventoryCombat && s.Encounter?.CurrentActor == actor ? s.Encounter.CurrentTurnId : "";
            return new SoldierSniperDescriptionV1(status, s.Revision, actor, SoldierSniperShotRules.Owns(s, actor), turn,
                interval?.ActionSpent, CharacterAdvancementRules.BonusActionAvailable(s, actor), weapons, targets);
        }
        public SoldierSniperDescriptionV1 Describe(Authority grant, string actor, long expectedObservationRevision)
        {
            lock (gate) {
                bool read = simulation.TryReadCurrentV1((Snapshot s, NativeReadContextV1 context,
                    Func<Authority, Command, NativeCommandAssessmentV1> assess) => {
                    using var scope = ConditionResolutionScope.EnterRead(context, s);
                    return DescribeRead(s, grant, actor, expectedObservationRevision);
                }, out SoldierSniperDescriptionV1 result);
                return read ? result : new SoldierSniperDescriptionV1(SoldierSniperReadStatusV1.ProjectionUnavailable, simulation.Capture().Revision);
            }
        }
        public SoldierSniperDiscoveryV1 Discover(Authority grant, string actor, long expectedObservationRevision)
        {
            lock (gate) {
                bool read = simulation.TryReadCurrentV1((Snapshot s, NativeReadContextV1 context,
                    Func<Authority, Command, NativeCommandAssessmentV1> assess) => {
                    using var scope = ConditionResolutionScope.EnterRead(context, s);
                    var description = DescribeRead(s, grant, actor, expectedObservationRevision);
                    var status = description.Status;
                    var options = new List<SoldierSniperOptionV1>();
                    if (status == SoldierSniperReadStatusV1.Available && description.AutomaticFeaturePresent == true
                        && description.CurrentOwnTurnId != "") {
                        var ids = new ConnectedCommandExampleIdsV1(s.Receipts, grant.Principal);
                        int ordinal = 0;
                        foreach (var weapon in description.Weapons) foreach (var target in description.VisibleTargets) {
                            var request = new SniperShotRequestV1(ids.Allocate(s.Revision, CommandKind.SniperShot, 0, ordinal++),
                                actor, s.Revision, target, description.CurrentOwnTurnId, weapon.WeaponId);
                            var assessment = AssessRead(s, grant, request, s.Revision, assess);
                            options.Add(new SoldierSniperOptionV1(request, assessment));
                            if (assessment.Status == SoldierSniperReadStatusV1.ProjectionUnavailable
                                || assessment.Status == SoldierSniperReadStatusV1.VerificationUnavailable) status = assessment.Status;
                        }
                    }
                    return new SoldierSniperDiscoveryV1(status, description, options);
                }, out SoldierSniperDiscoveryV1 result);
                return read ? result : new SoldierSniperDiscoveryV1(SoldierSniperReadStatusV1.ProjectionUnavailable,
                    new SoldierSniperDescriptionV1(SoldierSniperReadStatusV1.ProjectionUnavailable, simulation.Capture().Revision));
            }
        }
        public SoldierSniperResultV1 Explain(Authority grant, SniperShotRequestV1 request, long expectedObservationRevision)
        {
            lock (gate) {
                bool read = simulation.TryReadCurrentV1((Snapshot s, NativeReadContextV1 context,
                    Func<Authority, Command, NativeCommandAssessmentV1> assess) => {
                    using var scope = ConditionResolutionScope.EnterRead(context, s);
                    var status = Gate(s, grant, request?.Actor, expectedObservationRevision);
                    if (status != SoldierSniperReadStatusV1.Available) return new SoldierSniperResultV1(status, s.Revision);
                    var command = request.ToCommand();
                    var admission = ProjectAssessment(assess(grant, command));
                    if (admission.Status != SoldierSniperReadStatusV1.AlreadyCommitted)
                        return new SoldierSniperResultV1(admission.Status == SoldierSniperReadStatusV1.Available
                            ? SoldierSniperReadStatusV1.NotRetained : admission.Status, s.Revision);
                    var receipt = s.Receipts.SingleOrDefault(x => x.Principal == grant.Principal && x.Id == command.Id
                        && x.Fingerprint == command.Fingerprint && x.Revision == admission.MatchingReceiptRevision);
                    if (receipt == null) throw new InvalidOperationException("Exact Sniper receipt is missing.");
                    var attack = s.RangedAttacks.SingleOrDefault(x => x.Revision == receipt.Revision);
                    if (attack == null || attack.AttackerId != command.Actor || attack.TargetId != command.Target
                        || attack.WeaponId != request.WeaponId || attack.Damage.Amendment?.AttackKind != "sniper")
                        throw new InvalidOperationException("Exact Sniper attack history is missing.");
                    var weapon = s.RepeatingCrossbows.SingleOrDefault(x => x.Id == attack.WeaponId);
                    var ammunition = s.AmmunitionLots.SingleOrDefault(x => x.Id == attack.AmmunitionLotId);
                    if (!OwnWeapon(grant, weapon) || !OwnAmmunition(grant, ammunition))
                        return new SoldierSniperResultV1(SoldierSniperReadStatusV1.NotAuthorized, s.Revision);
                    if (!VisibleTarget(s, grant, command.Actor, command.Target))
                        return new SoldierSniperResultV1(SoldierSniperReadStatusV1.Unavailable, s.Revision);
                    return new SoldierSniperResultV1(SoldierSniperReadStatusV1.Available, s.Revision, command, receipt,
                        attack, ammunition, grant.Controls(command.Target));
                }, out SoldierSniperResultV1 result);
                return read ? result : new SoldierSniperResultV1(SoldierSniperReadStatusV1.ProjectionUnavailable, simulation.Capture().Revision);
            }
        }
        public SoldierSniperSubmissionV1 Execute(Authority grant, SniperShotRequestV1 request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            lock (gate) {
                var assessment = Assess(grant, request, simulation.Capture().Revision);
                if (assessment.Status != SoldierSniperReadStatusV1.Available
                    && assessment.Status != SoldierSniperReadStatusV1.AlreadyCommitted)
                    return new SoldierSniperSubmissionV1(Outcome.Rejected, assessment.ObservedRevision, null,
                        assessment.Reason, assessment);
                // Native execution owns the final authority/retry/payment decision.
                var result = simulation.Execute(grant, request.ToCommand());
                // A duplicate retains its original commit revision; the owning historical
                // read must still be authorized and observed against the current snapshot.
                var details = result.Outcome == Outcome.Rejected ? null : Explain(grant, request, simulation.Capture().Revision);
                return new SoldierSniperSubmissionV1(result.Outcome, result.Revision, details,
                    result.Outcome == Outcome.Rejected ? "Request unavailable under the current rules." : "", assessment);
            }
        }
    }
}
#endif
