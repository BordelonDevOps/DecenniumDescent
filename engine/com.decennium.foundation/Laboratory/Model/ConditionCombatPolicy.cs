#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlyClubAttackPolicy
    {
        private readonly ConditionCombatFixture conditions;
        public static ConditionLedger ConditionsFor(Snapshot s, string actor)
        {
            ConditionResolutionScope.RequireReadSnapshot(s);
            var journal = s.Conditions.Single(x => x.Target == actor);
            return ConditionResolutionScope.Project(journal, s.SchemaVersion >= Snapshot.ExpeditionRouteSchema,
                new EffectClockMarker(s.RuleClock));
        }
        private static bool WithConditions(Snapshot s) => s.SchemaVersion >= Snapshot.ConditionSchema;
        internal static bool Aware(Snapshot s, string actor) => ActorLifeRules.CanAct(s, actor)
            && (!WithConditions(s) || !ConditionsFor(s, actor).View().Unaware);
        internal static ConditionClauses CombatConditions(Snapshot s, string actor)
        {
            var result = WithConditions(s) ? ConditionsFor(s, actor).View().Clauses.Active.ToList() : new System.Collections.Generic.List<ConditionClause>();
            if (!WithConditions(s) && s.Lives.Single(x => x.ActorId == actor).Prone) result.Add(ConditionClause.Prone);
            // The external-condition ledger cannot remove the independently owned zero-HP cause.
            if (ActorLifeRules.ZeroHpUnconscious(s, actor)) { result.Add(ConditionClause.Unconscious); result.Add(ConditionClause.Incapacitated); }
            return ConditionClauses.FromResolved(result);
        }
        internal static ConditionPermissions CurrentPermissions(Snapshot s, string actor)
        {
            bool ownTurn = s.Encounter?.CurrentActor == actor;
            long spent = ownTurn ? s.ActorMovement.Single(x => x.ActorId == actor).Spent
                + s.TacticalMoves.Where(x => x.ActorId == actor && x.TurnOrdinal == s.Encounter.TurnOrdinal && EncounterHistory.InCurrent(s,x.Revision) && x.Kind == TacticalMoveKind.Press && x.Status == TacticalMoveStatus.Completed).Sum(x => x.CostPaid) : 0;
            if(ownTurn&&s.WorldSchedule!=null&&s.WorldIntervals.Single(x=>x.ActorId==actor).MovementSpent!=default)spent=Math.Max(1,spent);
            var permissions = PlaytestConditions.Permissions(CombatConditions(s, actor), ownTurn && ActionSpent(s) ? 1 : 0, spent);
            return SurprisePermissions.Restrict(s, actor, ExpeditionStrainRules.RestrictPermissions(s, actor, permissions));
        }
        private static bool EffectiveProne(Snapshot s, string actor) => WithConditions(s)
            ? ConditionsFor(s, actor).View().Has(ConditionKind.Prone) : s.Lives.Single(x => x.ActorId == actor).Prone;
        internal static bool CanSee(Snapshot s, string observer, string target)
        {
            if(!CampfirePoisonProfile.IsLocal(s,observer)||!CampfirePoisonProfile.IsLocal(s,target))return false;
            if (ObservationRules.Enabled(s)) return ObservationRules.CanSee(s, observer, target);
            bool conditionSight = !WithConditions(s)
                || Aware(s, observer) && !ConditionsFor(s, observer).View().BlocksSight
                    && !ConditionsFor(s, target).View().Has(ConditionKind.Invisible);
            return conditionSight;
        }
        internal static bool DamageConditionCapacity(Snapshot s, string target)
        {
            if (!WithConditions(s)) return true;
            var journal = s.Conditions.Single(x => x.Target == target);
            return journal.Operations.Count < CampfireContinuationProfile.Limit(s, ConditionJournal.MaxOperations)
                && ConditionsFor(s, target).Applications.Count < CampfireContinuationProfile.Limit(s, ConditionLedger.MaxApplications);
        }
        internal static void CommitCondition(Snapshot s, ConditionHistoryTransition result)
        {
            var ledger = result.State.Ledger; string actor = ledger.Target;
            s.Conditions = s.Conditions.Select(x => x.Target == actor ? result.State.Journal : x).ToArray();
            bool prone = ledger.Applications.Any(x => x.Application.Kind == ConditionKind.Prone && x.Present(ledger.Now));
            var before = s.Lives.Single(x => x.ActorId == actor);
            bool drop = result.Consequences.Any(x => x.Kind == ConditionConsequenceKind.DropHeldItems);
            s.Lives = s.Lives.Select(x => x.ActorId == actor ? ActorLifeRules.Record(actor, ActorLifeRules.Read(before), prone,
                drop&&!CampfireMeleeProfile.IsSelected(s)?Array.Empty<string>():before.HeldItems) : x).ToArray();
            if (drop) DropConditionEquipment(s, actor);
            foreach(var consequence in result.Consequences.Where(x=>x.Kind==ConditionConsequenceKind.EndConcentration))
                TestOnlySharedWorldPolicy.EndCastingConcentration(s,actor,result.State.Journal.Operations.Last().Id,
                    consequence.At.Time,SpellEffectEndReason.Incapacitated);
        }
        private static void DropConditionEquipment(Snapshot s, string actor)
        {
            var body = s.Actors.Single(x => x.Id == actor);
            TestOnlySharedWorldPolicy.DropSourceMeleeEquipment(s, body);
            TestOnlySharedWorldPolicy.DropConnectedVial(s, body);
            TestOnlySharedWorldPolicy.DropCastingFocus(s, body);
            s.Clubs = s.Clubs.Select(x => x.HeldBy == actor ? new ClubInstance(x.Id, x.ProfileId, x.OwnerId, x.CustodianId, "", body.X, body.Y) : x).ToArray();
            s.RepeatingCrossbows=s.RepeatingCrossbows.Select(x=>x.HeldBy==actor?x.DropAt(body.X,body.Y):x).ToArray();
        }
        private static void SynchronizeConditionJournal(Snapshot s, string actor, ConditionStamp at)
        {
            var journal = s.Conditions.Single(x => x.Target == actor);
            if (journal.Now.Equals(at)) return;
            if (journal.Now.Time > at.Time) throw new ArgumentException("Condition journal is ahead of the shared clock.");
            string id = "host.clock." + N(s.Revision + 1) + ".sync." + actor;
            if (s.ConnectedFrightened) id += "." + N(at.Time.Numerator) + "." + N(at.Time.Denominator);
            CommitCondition(s, ConditionResolutionScope.Read(journal).Append(ConditionOperation.Advance(id, at)));
        }
        internal static void AppendCondition(Snapshot s, string actor, ConditionOperation operation)
        {
            var at = new ConditionStamp(s.RuleClock);
            if (operation.Kind != ConditionOperationKind.Advance && operation.At.Equals(at))
                SynchronizeConditionJournal(s, actor, at);
            CommitCondition(s, ConditionResolutionScope.Read(s.Conditions.Single(x => x.Target == actor)).Append(operation));
        }
        private static void AddPhysicalProne(Snapshot s, string actor, string cause)
        {
            var journal = s.Conditions.Single(x => x.Target == actor);
            string id = "host." + cause + "." + N(s.Revision + 1);
            AppendCondition(s, actor, ConditionOperation.Apply(id, new ConditionStamp(s.RuleClock),
                new ConditionApplicationData(id, actor, "TEST_ONLY." + cause, "Prone", null, "stand-or-explicit-cure", true)));
        }
        private void InitializeConditions(Snapshot s)
        {
            s.SchemaVersion = Snapshot.ConditionSchema;
            if (conditions.Events.Any(x => (!s.Actors.Any(a => a.Id == x.Target) && !deferredConditionTargets.Contains(x.Target))
                || x.Operation.At.Time < s.RuleClock))
                throw new ArgumentException("Condition event target or timing is outside the fixture.");
            s.Conditions = s.Actors.Select(x => new ConditionJournal(ConditionHistory.PolicyId, x.Id, new ConditionStamp(s.RuleClock))).ToArray();
            foreach (var body in s.Lives.Where(x => x.Prone).ToArray()) AddPhysicalProne(s, body.ActorId, "initial-prone");
        }
        internal static void AdvanceConditions(Snapshot s, string subevent = "", bool force = false,bool onlyAtExpiry = false)
        {
            if (!WithConditions(s)) return;
            TestOnlySharedWorldPolicy.ProcessFrightenedRepeatMarkers(s);
            foreach (var journal in s.Conditions.ToArray()) {
                if (journal.Now.Time >= s.RuleClock) continue;
                var ledger=ConditionResolutionScope.Read(journal).Ledger;
                bool deadlineDue=ledger.Applications.Any(x=>!x.EndedAt.HasValue&&x.Application.Expires.HasValue
                        &&x.Application.Expires.Value.Time<=s.RuleClock)
                    ||ledger.Immunities.Any(x=>!x.EndedAt.HasValue&&x.Grant.Expires.HasValue
                        &&x.Grant.Expires.Value.Time<=s.RuleClock);
                // World advances may cross many unrelated calendar/work boundaries. Preserve
                // exact expiry transitions, but do not spend journal entries on unchanged clocks.
                if(force||!onlyAtExpiry||deadlineDue)AppendCondition(s,journal.Target,ConditionOperation.Advance(
                    "host.clock."+N(s.Revision+1)+subevent,new ConditionStamp(s.RuleClock)));
            }
        }
        internal static bool HasUnprocessedConditionDeadline(Snapshot s)
            => s.Conditions.Any(journal => {
                var ledger = ConditionResolutionScope.Read(journal).Ledger;
                return ledger.Applications.Any(x => !x.EndedAt.HasValue && x.Application.Expires.HasValue
                        && x.Application.Expires.Value.Time <= s.RuleClock)
                    || ledger.Immunities.Any(x => !x.EndedAt.HasValue && x.Grant.Expires.HasValue
                        && x.Grant.Expires.Value.Time <= s.RuleClock);
            });
        private string DispatchCondition(Snapshot s, Command c)
        => DispatchConditionFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 DispatchConditionFailureV1(Snapshot s, Command c)
        {
            if (c.X != 0 || c.Y != 0 || c.Inventory != null || c.Combat != null) return NativeResolutionFailureV1.AtOrigin("InvalidConditionEvent","engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs",132);
            int actors = s.Actors.Length;
            if ((PendingMove(s) != null || CurrentPressOffer(s) != null)
                && s.Receipts.Length + 1 + 3 * (actors + 1) * (actors - 1) > CombatHistoryCapacity.For(s).ReceiptsBeforeExit)
                return NativeResolutionFailureV1.AtOrigin("ContinuationCapacityReached","engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs",136);
            var fact = conditions.Events.SingleOrDefault(x => x.Operation.Id == c.Target && x.Target == c.Actor);
            if (fact == null) return NativeResolutionFailureV1.AtOrigin("UnknownConditionEvent","engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs",138);
            if (!fact.Operation.At.Equals(new ConditionStamp(s.RuleClock))) return NativeResolutionFailureV1.AtOrigin("WrongConditionEventTime","engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs",139);
            SynchronizeConditionJournal(s, fact.Target, fact.Operation.At);
            var journal = s.Conditions.Single(x => x.Target == fact.Target);
            if (journal.Operations.Any(x => x.Id == fact.Operation.Id)) return NativeResolutionFailureV1.AtOrigin("ConditionEventAlreadyResolved","engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs",142);
            if (!journal.Now.Equals(fact.Operation.At)) return NativeResolutionFailureV1.AtOrigin("WrongConditionEventTime","engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs",143);
            AppendCondition(s, fact.Target, fact.Operation);
            if ((PendingMove(s) != null || CurrentPressOffer(s) != null) && s.Actors.Any(x => !DamageConditionCapacity(s, x.Id)))
                return NativeResolutionFailureV1.AtOrigin("ConditionContinuationCapacityReached","engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs",146);
            AdvanceTacticalFlow(s); return null;
        }
        private static string ConditionActionFailure(Snapshot s, CommandKind kind, string actor)
            => ConditionActionFailureFailureV1(s,kind,actor)?.Code;

        private static NativeResolutionFailureV1 ConditionActionFailureFailureV1(Snapshot s, CommandKind kind, string actor)
            =>ConditionActionConstraintV1(s,kind,actor);
        private static NativeCommandConstraintV1 ConditionActionConstraintV1(Snapshot s, CommandKind kind, string actor)
        {
            if (!WithConditions(s)) return null;
            if (!Aware(s, actor)) return new NativeCommandConstraintV1("ActorUnaware", "engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs", 152);
            var permissions = CurrentPermissions(s, actor);
            if (kind == CommandKind.SelectCombatStance) return null;
            if (kind == CommandKind.DropProne) {
                var ledger = ConditionsFor(s, actor);
                if (ledger.ImmuneTo(ConditionKind.Prone)) return new NativeCommandConstraintV1("PronePrevented", "engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs", 157);
                return CombatConditions(s, actor).Immobile ? new NativeCommandConstraintV1("BodyCannotMove", "engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs", 158) : null;
            }
            if (kind == CommandKind.StandFromProne || kind == CommandKind.TacticalStep || kind==CommandKind.TacticalRepositionStep)
                return permissions.VoluntarySpeed ? null : new NativeCommandConstraintV1("ConditionPreventsMovement", "engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs", 161);
            if (kind == CommandKind.EncounterDash) return permissions.Dash ? null : new NativeCommandConstraintV1("ConditionPreventsDash", "engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs", 162);
            return permissions.Action ? null : new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs", 163);
        }
        internal static string PhysicalAttackFailure(Snapshot s, string actor)
            => PhysicalAttackFailureFailureV1(s,actor)?.Code;

        internal static NativeResolutionFailureV1 PhysicalAttackFailureFailureV1(Snapshot s, string actor)
            =>PhysicalAttackConstraintV1(s,actor);
        internal static NativeCommandConstraintV1 PhysicalAttackConstraintV1(Snapshot s,string actor)
        {
            if (!WithConditions(s)) return null;
            if (!Aware(s, actor)) return new NativeCommandConstraintV1("ActorUnaware", "engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs", 168);
            // Delegated prototype completion: residual Stunned/Paralyzed prevents the bodily
            // execution of an ordinary Club/unarmed attack even without its Incapacitated component.
            return CombatConditions(s, actor).Immobile ? new NativeCommandConstraintV1("ConditionPreventsPhysicalAttack", "engine/com.decennium.foundation/Laboratory/Model/ConditionCombatPolicy.cs", 171) : null;
        }
    }
}
#endif
