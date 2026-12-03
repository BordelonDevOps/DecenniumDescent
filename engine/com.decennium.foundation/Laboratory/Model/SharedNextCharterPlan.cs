#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    public sealed class TestOnlyNextCharterPlanProfile
    {
        public const string VersionId = "TEST_ONLY.haven-approach-plan.v1";
        public const string PlannerId = TestOnlyPolicy.ActorId;
        public NextCharterPlanTerms Terms { get; }
        public bool MandateAuthorized { get; }
        public bool EvidenceAccessible { get; }
        public bool DeskPermitted { get; }
        public bool WritingFacilitiesAvailable { get; }
        public bool? ApproachAccess { get; }
        public bool ReserveWaterStartsCarried { get; }

        public TestOnlyNextCharterPlanProfile(bool mandateAuthorized = true, bool evidenceAccessible = true, bool deskPermitted = true,
            bool writingFacilitiesAvailable = true, bool? approachAccess = true, bool duplicateWaterSource = false,
            int validFrom = 0, int authorizationUntil = 48000, bool reserveWaterStartsCarried = false)
        {
            MandateAuthorized = mandateAuthorized;
            EvidenceAccessible = evidenceAccessible;
            DeskPermitted = deskPermitted;
            WritingFacilitiesAvailable = writingFacilitiesAvailable;
            ApproachAccess = approachAccess;
            ReserveWaterStartsCarried = reserveWaterStartsCarried;
            Terms = new NextCharterPlanTerms(VersionId, TestOnlyExpeditionBillProfile.EpisodeId,
                TestOnlyExpeditionBillProfile.CharterVersionId, PlannerId, "TEST_ONLY.next-charter-plan-mandate.v1",
                "TEST_ONLY.next-charter-plan-evidence-access.v1", TestOnlyHavenAppraisalProfile.DeskId,
                "TEST_ONLY.local-approach-accessibility-check.v1", TestOnlyPolicy.CompanionId,
                TestOnlyHavenAppraisalProfile.SiteX, TestOnlyHavenAppraisalProfile.SiteY, 3, 3,
                PortableKitFixture.Rations, PortableKitFixture.Water, PortableKitFixture.Skin,
                duplicateWaterSource ? PortableKitFixture.Water : TestOnlyInventoryPolicy.WaterId,
                duplicateWaterSource ? PortableKitFixture.Skin : TestOnlyFillingPolicy.ActorSkinId,
                new RuleTime(validFrom), new RuleTime(authorizationUntil));
        }

        internal string Key => string.Join("|", "FL19-FL26-46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4", Terms.BindingKey,
            MandateAuthorized, EvidenceAccessible, DeskPermitted, WritingFacilitiesAvailable, ApproachAccess, ReserveWaterStartsCarried,
            "self-service-no-fee", "own-stock-carried-proposal-only", "unresolved-hazards-and-wider-obligations");
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private TestOnlyNextCharterPlanProfile nextCharterPlanProfile;

        public TestOnlySharedWorldPolicy EnableNextCharterPlan(TestOnlyNextCharterPlanProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (initializationStarted || nextCharterPlanProfile != null || SelectedSchema != Snapshot.ExpeditionEpisodeCloseSchema)
                throw new InvalidOperationException("Select one prospective plan on the accepted episode-close host before initialization.");
            nextCharterPlanProfile = profile;
            using (var sha = SHA256.Create())
                ContentFingerprint = "TEST_ONLY.next-charter-plan-v1-" + string.Concat(sha.ComputeHash(
                    Encoding.UTF8.GetBytes(ContentFingerprint + "|" + profile.Key)).Select(x => x.ToString("x2", CultureInfo.InvariantCulture)));
            return this;
        }

        private static bool IsNextCharterPlanCommand(CommandKind kind)
            => kind == CommandKind.StartNextCharterPlan || kind == CommandKind.PauseNextCharterPlan || kind == CommandKind.ResumeNextCharterPlan
                || kind == CommandKind.CancelNextCharterPlan || kind == CommandKind.FinalizeNextCharterPlan || kind == CommandKind.InspectNextCharterPlan;

        private static NextCharterPlanRecord OpenNextCharterPlan(Snapshot state) => state.NextCharterPlans.SingleOrDefault(x => x.Open);

        private IEnumerable<Command> DiscoverNextCharterPlan(Snapshot state, string actor)
        {
            if (nextCharterPlanProfile == null || actor != TestOnlyNextCharterPlanProfile.PlannerId || state.ExpeditionEpisodeClose == null)
                yield break;
            Command Option(CommandKind kind, string target) => new Command("option."
                + state.Revision.ToString(CultureInfo.InvariantCulture) + ".next-charter." + kind, actor, state.Revision, kind, target);
            var complete = state.NextCharterPlans.SingleOrDefault(x => x.Report != null);
            if (complete != null) {
                yield return Option(CommandKind.InspectNextCharterPlan, complete.Id);
                yield break;
            }
            var job = OpenNextCharterPlan(state);
            if (job == null) {
                yield return Option(CommandKind.StartNextCharterPlan, nextCharterPlanProfile.Terms.VersionId);
                yield break;
            }
            yield return Option(CommandKind.CancelNextCharterPlan, job.Id);
            switch (job.Status) {
                case NextCharterPlanStatus.Working: yield return Option(CommandKind.PauseNextCharterPlan, job.Id); break;
                case NextCharterPlanStatus.Paused: yield return Option(CommandKind.ResumeNextCharterPlan, job.Id); break;
                case NextCharterPlanStatus.PendingCompletion: yield return Option(CommandKind.FinalizeNextCharterPlan, job.Id); break;
            }
        }

        private string NextCharterPlanBasisFailure(Snapshot state, NextCharterPlanRecord previous, out long passageRevision,
            PlanningPassage? verified = null)
            => NextCharterPlanBasisFailureFailureV1(state,previous,out passageRevision,verified)?.Code;

        private NativeResolutionFailureV1 NextCharterPlanBasisFailureFailureV1(Snapshot state, NextCharterPlanRecord previous, out long passageRevision,
            PlanningPassage? verified = null)
            => NextCharterPlanBasisFailureConstraintV1(state, previous, out passageRevision, verified);

        private NativeCommandConstraintV1 NextCharterPlanBasisFailureConstraintV1(Snapshot state, NextCharterPlanRecord previous, out long passageRevision,
            PlanningPassage? verified = null)
        {
            passageRevision = 0;
            var terms = nextCharterPlanProfile.Terms;
            if (!nextCharterPlanProfile.MandateAuthorized) return new NativeCommandConstraintV1("NextCharterPlanningMandateMissing", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 100);
            if (!nextCharterPlanProfile.EvidenceAccessible) return new NativeCommandConstraintV1("NextCharterPlanningEvidenceUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 101);
            if (!terms.DistinctWaterSources) return new NativeCommandConstraintV1("NextCharterPlanningWaterSourcesNotDistinct", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 102);
            var close = state.ExpeditionEpisodeClose;
            if (close == null || close.EpisodeId != terms.EpisodeId || close.CharterVersionId != terms.CharterVersionId)
                return new NativeCommandConstraintV1("NextCharterPlanningCloseRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 105);
            if (!close.Members.Any(x => x.ActorId == terms.PassageWitnessId)) return new NativeCommandConstraintV1("NextCharterPlanningPassageEvidenceMissing", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 106);
            if (previous != null && (previous.Terms.BindingKey != terms.BindingKey || previous.PriorCloseRevision != close.CloseRevision))
                return new NativeCommandConstraintV1("NextCharterPlanningBasisChanged", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 108);
            passageRevision = previous?.PassageRevision
                ?? (verified.HasValue && verified.Value.Covers(state, terms, close.SourceRevision)
                    ? verified.Value.StartThrough(close.SourceRevision)
                    : FindPlanningPassage(state, terms, close.SourceRevision));
            return passageRevision == 0 ? new NativeCommandConstraintV1("NextCharterPlanningPassageEvidenceMissing", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 113) : null;
        }

        private long FindPlanningPassage(Snapshot state, NextCharterPlanTerms terms, long throughRevision)
        {
            NativeReadInspectionV1.RequireExecution(NativeReadOperationV1.HistoryReplay);
            // Verify a completed prior crossing from the traversal itself, since the close may occur elsewhere.
            var replay = Initial();
            foreach (var receipt in state.Receipts.Where(x => x.Revision <= throughRevision).OrderBy(x => x.Revision)) {
                var traversal = PendingPlanningCrossing(replay, terms);
                if (!ReplayReceipt(replay, receipt)) return 0;
                var start = CompletedPlanningCrossing(replay, traversal);
                if (start != null) return start.Revision;
            }
            return 0;
        }

        private static WorldTraversalRecord PendingPlanningCrossing(Snapshot state, NextCharterPlanTerms terms)
            => state.WorldTraversals.SingleOrDefault(x => x.ActorId == terms.PassageWitnessId && !x.Running
                && x.FromX == terms.StageX && x.FromY == terms.StageY && x.ToX == terms.ApproachX && x.ToY == terms.ApproachY);

        private static CommandReceipt CompletedPlanningCrossing(Snapshot state, WorldTraversalRecord traversal)
        {
            if (traversal == null || !AtSalePosition(state, traversal.ActorId, traversal.ToX, traversal.ToY)) return null;
            var start = state.Receipts.Single(x => x.Revision == traversal.StartedRevision);
            var command = CommandHistory.Read(start);
            return command.Kind == CommandKind.BeginWorldStep && command.Target == "walk" && command.Actor == traversal.ActorId
                ? start : null;
        }

        private string NextCharterPlannerFailure(Snapshot state)
            => NextCharterPlannerFailureFailureV1(state)?.Code;

        private NativeResolutionFailureV1 NextCharterPlannerFailureFailureV1(Snapshot state)
            => NextCharterPlannerFailureConstraintV1(state);

        private NativeCommandConstraintV1 NextCharterPlannerFailureConstraintV1(Snapshot state)
        {
            var terms = nextCharterPlanProfile.Terms;
            var desk = state.Structures.SingleOrDefault(x => x.Id == terms.DeskId);
            if (!nextCharterPlanProfile.DeskPermitted || !nextCharterPlanProfile.WritingFacilitiesAvailable || desk == null
                || desk.ProfileId != AppraisalDeskStructure || desk.LocationId != AppraisalGround || desk.Broken)
                return new NativeCommandConstraintV1("NextCharterPlanningDeskUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 148);
            if (CraftingRestrictions.StationUseBlocked(state, desk.Id)) return new NativeCommandConstraintV1("NextCharterPlanningDeskUseBlocked", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 149);
            if (state.InventoryCombat || state.Encounter != null && !ResolvedConflict(state) || PendingCalendarChoice(state))
                return new NativeCommandConstraintV1("NextCharterPlanningCombatUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 151);
            if (!CapableWorker(state, terms.PlannerId) || View(state, terms.PlannerId).BlocksSight || AvailableHands(state, terms.PlannerId) < 1)
                return new NativeCommandConstraintV1("NextCharterPlanningWorkerIncapable", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 153);
            return AtSalePosition(state, terms.PlannerId, terms.StageX, terms.StageY) ? null : new NativeCommandConstraintV1("NextCharterPlanningWorkerNotAtDesk", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 154);
        }

        private static bool NextCharterCommandPayloadValid(Command command)
            => command.X == 0 && command.Y == 0 && command.Inventory == null && command.Combat == null && command.Advancement == null
                && command.Ranged == null && command.OverwatchRider == OverwatchRider.None && command.SuppressionFire == null
                && command.DefensiveFormation == null && command.ExpeditionAssignment == null && command.HarvestSelection == null
                && command.MiningSelection == null && command.ProspectingExposure == null && command.RouteMappingWork == null;

        private string AssessNextCharterPlanCommand(Snapshot state, Command command, out NextCharterPlanRecord job, out long passageRevision,
            out NextCharterPlanObservation observation, PlanningPassage? verified = null)
            => AssessNextCharterPlanCommandFailureV1(state,command,out job,out passageRevision,out observation,verified)?.Code;

        private NativeResolutionFailureV1 AssessNextCharterPlanCommandFailureV1(Snapshot state, Command command, out NextCharterPlanRecord job, out long passageRevision,
            out NextCharterPlanObservation observation, PlanningPassage? verified = null)
            => AssessNextCharterPlanCommandConstraintV1(state, command, out job, out passageRevision, out observation, verified);

        private NativeCommandConstraintV1 AssessNextCharterPlanCommandConstraintV1(Snapshot state, Command command, out NextCharterPlanRecord job, out long passageRevision,
            out NextCharterPlanObservation observation, PlanningPassage? verified = null)
        {
            job = null;
            passageRevision = 0;
            observation = null;
            if (nextCharterPlanProfile == null || state.SchemaVersion < Snapshot.NextCharterPlanSchema) return new NativeCommandConstraintV1("NextCharterPlanningNotSelected", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 169);
            if (command.Actor != TestOnlyNextCharterPlanProfile.PlannerId) return new NativeCommandConstraintV1("NextCharterPlanningWorkerUnauthorized", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 170);
            if (!NextCharterCommandPayloadValid(command)) return new NativeCommandConstraintV1("InvalidNextCharterPlanningPayload", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 171);
            if (command.Kind == CommandKind.InspectNextCharterPlan) {
                job = state.NextCharterPlans.SingleOrDefault(x => x.Id == command.Target && x.Report != null);
                if (job == null) return new NativeCommandConstraintV1("NextCharterPlanningReportMissing", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 174);
                var invalid = NextCharterPlanBasisFailureConstraintV1(state, job, out passageRevision);
                if (invalid == null) observation = ObserveNextCharterPlan(state, state.Revision);
                return invalid;
            }

            var terms = nextCharterPlanProfile.Terms;
            job = OpenNextCharterPlan(state);
            if (command.Kind == CommandKind.StartNextCharterPlan) {
                if (command.Target != terms.VersionId) return new NativeCommandConstraintV1("NextCharterPlanningDefinitionUnknown", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 183);
                if (job != null) return new NativeCommandConstraintV1("NextCharterPlanningSlotOccupied", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 184);
                if (state.NextCharterPlans.Any(x => x.Report != null)) return new NativeCommandConstraintV1("NextCharterPlanningAlreadyCompleted", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 185);
                if (state.NextCharterPlans.Length >= NextCharterPlanValidation.MaxAttempts) return new NativeCommandConstraintV1("NextCharterPlanningHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 186);
            } else {
                if (job == null || command.Target != job.Id) return new NativeCommandConstraintV1("NextCharterPlanningWorkNotOpen", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 188);
                if (command.Kind == CommandKind.CancelNextCharterPlan) return null;
                if (command.Kind == CommandKind.PauseNextCharterPlan)
                    return job.Status == NextCharterPlanStatus.Working ? null : new NativeCommandConstraintV1("NextCharterPlanningWorkNotRunning", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 191);
                if (command.Kind == CommandKind.ResumeNextCharterPlan && job.Status != NextCharterPlanStatus.Paused)
                    return new NativeCommandConstraintV1("NextCharterPlanningWorkNotPaused", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 193);
                if (command.Kind == CommandKind.FinalizeNextCharterPlan && job.Status != NextCharterPlanStatus.PendingCompletion)
                    return new NativeCommandConstraintV1("NextCharterPlanningWorkIncomplete", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 195);
            }

            var failure = NextCharterPlanBasisFailureConstraintV1(state, job, out passageRevision, verified);
            if (failure != null) return failure;
            var selectedJob=job;
            var end = GuardArithmeticV1("NextCharterPlanConstraint.endpoint",()=>CampGreens.Add(state.RuleClock, selectedJob?.Work.Remaining ?? new RuleTime(NextCharterPlanRecord.RequiredSeconds)));
            if (!terms.AuthorizedAt(state.RuleClock) || end >= terms.AuthorizationUntil) return new NativeCommandConstraintV1("NextCharterPlanningAuthorizationWindow", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 201);
            failure = NextCharterPlannerFailureConstraintV1(state);
            if (failure != null) return failure;
            if (end > state.RuleClock && IsOffCalendarActivity(state, command.Actor)) {
                var activity = ActivityInterval(state, command.Actor);
                if (activity.Action == WorldActionCommitment.Dash
                    || activity.Action == WorldActionCommitment.ActiveLabor && !CanContinueActivityLabor(state, command.Actor))
                    return new NativeCommandConstraintV1("OffCalendarActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 208);
            }
            if (WorkerHasIncompatibleLabor(state, command.Actor, end)) return new NativeCommandConstraintV1("NextCharterPlanningWorkerBusy", "engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs", 210);
            observation = ObserveNextCharterPlan(state, state.Revision);
            return null;
        }

        private void BookNextCharterPlan(Snapshot state, NextCharterPlanRecord job)
        {
            string intervalId = job.Id + ".labor." + (state.Revision + 1).ToString(CultureInfo.InvariantCulture);
            state.Work = state.Work.Reserve(job.Id, new[] { new WorkerInterval(intervalId, job.Id, job.WorkerId,
                state.RuleClock, CampGreens.Add(state.RuleClock, job.Work.Remaining)) }, Array.Empty<ResourceReservation>());
            CommitActivityLabor(state, job.WorkerId, job.Id);
        }

        private static void PutNextCharterPlan(Snapshot state, NextCharterPlanRecord job)
            => state.NextCharterPlans = state.NextCharterPlans.Select(x => x.Id == job.Id ? job : x).ToArray();

        private static void StopNextCharterPlan(Snapshot state, NextCharterPlanRecord job, NextCharterPlanStatus status, string reason)
        {
            state.Work = state.Work.CancelFutureWork(job.Id, state.RuleClock);
            PutNextCharterPlan(state, job.With(state, job.Work.Labor, status, reason));
        }

        private void CompleteNextCharterPlan(Snapshot state, NextCharterPlanRecord job)
            => PutNextCharterPlan(state, job.With(state, job.Work.Labor, NextCharterPlanStatus.CompletedConditional,
                "NextCharterPlanningCompletedConditional", ObserveNextCharterPlan(state, state.Revision + 1)));

        private string ResolveNextCharterPlan(Snapshot state, Command command, PlanningPassage? passage)
        => ResolveNextCharterPlanFailureV1(state,command,passage)?.Code;

        private NativeResolutionFailureV1 ResolveNextCharterPlanFailureV1(Snapshot state, Command command, PlanningPassage? passage)
        {
            NativeResolutionFailureV1 failure = AssessNextCharterPlanCommandFailureV1(state, command, out var job, out long passageRevision, out _, passage);
            if (failure != null) return failure;
            switch (command.Kind) {
                case CommandKind.StartNextCharterPlan:
                    long revision = state.Revision + 1;
                    job = new NextCharterPlanRecord("next-charter.plan." + revision.ToString(CultureInfo.InvariantCulture),
                        nextCharterPlanProfile.Terms, state.ExpeditionEpisodeClose.CloseRevision, passageRevision, revision,
                        revision, state.RuleClock, state.RuleClock, default, NextCharterPlanStatus.Working, "NextCharterPlanningAdmitted");
                    state.NextCharterPlans = state.NextCharterPlans.Append(job).ToArray();
                    BookNextCharterPlan(state, job);
                    break;
                case CommandKind.PauseNextCharterPlan:
                    StopNextCharterPlan(state, job, NextCharterPlanStatus.Paused, "NextCharterPlanningPausedByWorker");
                    break;
                case CommandKind.ResumeNextCharterPlan:
                    BookNextCharterPlan(state, job);
                    PutNextCharterPlan(state, job.With(state, job.Work.Labor, NextCharterPlanStatus.Working, "NextCharterPlanningResumed"));
                    break;
                case CommandKind.FinalizeNextCharterPlan:
                    CompleteNextCharterPlan(state, job);
                    break;
                case CommandKind.CancelNextCharterPlan:
                    StopNextCharterPlan(state, job, NextCharterPlanStatus.Cancelled, "NextCharterPlanningCancelled");
                    break;
                case CommandKind.InspectNextCharterPlan:
                    return NativeResolutionFailureV1.AtOrigin("NextCharterPlanningReadOnly","engine/com.decennium.foundation/Laboratory/Model/SharedNextCharterPlan.cs",263);
            }
            return null;
        }

        private static RuleTime? NextCharterPlanBoundary(Snapshot state)
        {
            var job = OpenNextCharterPlan(state);
            if (job == null) return null;
            return job.Status == NextCharterPlanStatus.Working
                ? state.Work.WorkerIntervals.Single(x => x.JobId == job.Id && x.End > state.RuleClock).End
                : job.Terms.AuthorizationUntil;
        }

        private static void CreditNextCharterPlan(Snapshot state, RuleTime elapsed)
        {
            var job = OpenNextCharterPlan(state);
            if (job?.Status != NextCharterPlanStatus.Working) return;
            var work = job.Work.Credit(elapsed);
            PutNextCharterPlan(state, job.With(state, work.Labor, work.Complete ? NextCharterPlanStatus.PendingCompletion
                : NextCharterPlanStatus.Working, work.Complete ? "NextCharterPlanningCompletionDue" : "NextCharterPlanningLaborCredited"));
        }

        private void ReconcileNextCharterPlan(Snapshot state)
        {
            var job = OpenNextCharterPlan(state);
            if (job == null) return;
            if (state.RuleClock >= job.Terms.AuthorizationUntil) {
                StopNextCharterPlan(state, job, NextCharterPlanStatus.Expired, "NextCharterPlanningAuthorizationExpired");
                return;
            }
            string invalid = NextCharterPlanBasisFailure(state, job, out _);
            if (invalid != null) {
                StopNextCharterPlan(state, job, NextCharterPlanStatus.Invalidated, invalid);
                return;
            }
            if (job.Status == NextCharterPlanStatus.Working) {
                string obstruction = NextCharterPlannerFailure(state);
                if (obstruction != null) StopNextCharterPlan(state, job, NextCharterPlanStatus.Paused, obstruction);
            }
        }

        private void FinishDueNextCharterPlan(Snapshot state)
        {
            ReconcileNextCharterPlan(state);
            var job = OpenNextCharterPlan(state);
            if (job?.Status != NextCharterPlanStatus.PendingCompletion || job.Reason != "NextCharterPlanningCompletionDue") return;
            string obstruction = NextCharterPlannerFailure(state);
            if (obstruction == null && WorkerHasIncompatibleLabor(state, job.WorkerId, state.RuleClock))
                obstruction = "NextCharterPlanningWorkerBusy";
            if (obstruction == null) CompleteNextCharterPlan(state, job);
            else PutNextCharterPlan(state, job.With(state, job.Work.Labor, NextCharterPlanStatus.PendingCompletion, obstruction));
        }

        private NextCharterPlanObservation ObserveNextCharterPlan(Snapshot state, long revision)
        {
            var terms = nextCharterPlanProfile.Terms;
            string scout = terms.ScoutId;
            bool walkable = WorldWalkable(state, terms.StageX, terms.StageY) && WorldWalkable(state, terms.ApproachX, terms.ApproachY);
            bool occupied = WorldSpatialQueries.Occupied(state, scout, terms.StageX, terms.StageY)
                || WorldSpatialQueries.Occupied(state, scout, terms.ApproachX, terms.ApproachY);
            bool pathReserved = RoutePathReserved(state, scout, terms.StageX, terms.StageY)
                || RoutePathReserved(state, scout, terms.ApproachX, terms.ApproachY);
            bool tactical = state.InventoryCombat || PendingCalendarChoice(state)
                || WorldStepWouldStartEncounter(state, scout, terms.StageX, terms.StageY, terms.ApproachX, terms.ApproachY);
            bool scoutCapable = CapableWorker(state, scout) && Permissions(state, scout).VoluntarySpeed && Speed(state, scout) > 0;

            var burden = PortableEquipmentRules.CarriedBurden(state, scout);
            var limits = PlaytestCarrying.Limits(CarrierSize.Medium, 10);
            bool? burdened = burden.Load.HasValue ? PlaytestCarrying.IsBurdened(burden.Load.Value, limits.Load) : (bool?)null;
            var cohort = state.ExpeditionPressureCohorts.SingleOrDefault(x => x.Members.Contains(scout));
            int? pressure = cohort != null ? ExpeditionPressureRules.Current(state, cohort.Id) : (int?)null;
            int? strain = dailyProvisioning != null || state.ExpeditionStrainGains.Any(x => x.ActorId == scout)
                ? ExpeditionStrainRules.Current(state, scout).Level : (int?)null;
            bool? restDebt = restDebtProfile != null || state.RestDebtEvents.Any(x => x.ActorId == scout)
                ? DebtFor(state, scout).Owed : (bool?)null;
            var supplies = new[] {
                ObserveNextCharterSupply(state, scout, terms.RationRoot, "", terms.IntendedFood + terms.ReserveFood),
                ObserveNextCharterSupply(state, scout, terms.WaterRoot, terms.WaterVessel, terms.WaterPerVessel),
                ObserveNextCharterSupply(state, scout, terms.ReserveWaterRoot, terms.ReserveWaterVessel, terms.WaterPerVessel)
            };
            return new NextCharterPlanObservation(state.RuleClock, revision, walkable, occupied, pathReserved, tactical,
                nextCharterPlanProfile.ApproachAccess, scoutCapable, AtSalePosition(state, scout, terms.StageX, terms.StageY),
                burden.Pounds, burden.Load, PlaytestCarrying.CanCarry(limits, burden), burdened, pressure, strain, restDebt, supplies);
        }

        private static NextCharterSupplyObservation ObserveNextCharterSupply(Snapshot state, string scout, string root, string vesselId,
            RuleQuantity required)
        {
            var vessel = vesselId == "" ? null : state.Vessels.Single(x => x.Id == vesselId);
            var vesselItem = vessel == null ? null : state.PortableEquipment.SingleOrDefault(x =>
                x.LinkKind == PortableLinkKind.WaterVessel && x.LinkedId == vessel.Id);
            var capacity = vessel == null ? (RuleQuantity?)null : WaterFilling.Capacity(vessel.Profile);
            bool suitableVessel = vessel != null && capacity.Value >= required && WaterFilling.Contents(state, vesselId) <= capacity.Value;
            bool vesselCarried = vessel != null && vessel.CustodianId == scout && (vesselItem == null
                ? vessel.LocationId == scout : PortableEquipmentRules.IsCarriedBy(state, scout, vesselItem));
            bool vesselAccess = vessel != null && WaterFilling.OpeningsAvailable(state, "", vesselId) && (vesselItem == null
                ? WaterFilling.Accessible(state, scout, vessel) : PortableEquipmentRules.Accessible(state, scout, vesselItem));
            var family = InventoryValidation.FamilyAt(state, root, state.RuleClock);
            var observed = state.InventoryLots.Where(x => family.Contains(x.LotId)).Select(item => {
                var lot = state.Work.Lots.Single(x => x.Id == item.LotId);
                var portable = state.PortableEquipment.SingleOrDefault(x => x.LinkKind == PortableLinkKind.InventoryLot && x.LinkedId == lot.Id);
                bool owned = item.OwnerId == scout && (vessel == null || vessel.OwnerId == scout);
                bool custody = lot.CustodianId == scout && (vessel == null || vessel.CustodianId == scout);
                bool inBoundVessel = vessel != null && lot.LocationId == vesselId && WaterFilling.SourceVessel(state, lot.Id) == vesselId;
                bool carried = vessel == null
                    ? portable == null ? lot.LocationId == scout : PortableEquipmentRules.IsCarriedBy(state, scout, portable)
                    : vesselCarried && inBoundVessel;
                bool suitable = vessel == null
                    ? item.Nutrition == NutritionKind.FoodPounds && lot.UnitId == TestOnlyInventoryPolicy.FoodUnit && OrdinaryInventory.Fresh(state, item)
                    : item.Nutrition == NutritionKind.WaterPints && lot.UnitId == TestOnlyInventoryPolicy.WaterUnit && suitableVessel && inBoundVessel;
                bool accessible = vessel == null
                    ? portable == null ? TestOnlyInventoryPolicy.Accessible(state, scout, item, lot) : PortableEquipmentRules.Accessible(state, scout, portable)
                    : vesselAccess && inBoundVessel;
                bool ready = carried && accessible && (vessel == null ? item.Access == InventoryAccess.Ready && lot.LocationId == scout
                    : WaterFilling.ReadyForIntake(state, scout, item, lot));
                return new NextCharterStockObservation(lot.Id, item.OwnerId, lot.CustodianId, lot.LocationId,
                    lot.Amount, state.Work.AvailableAmount(lot.Id), owned, custody, carried, suitable, accessible, ready);
            });
            return new NextCharterSupplyObservation(root, vesselId, capacity, vessel?.OwnerId ?? "", vessel?.CustodianId ?? "",
                vessel?.LocationId ?? "", required, observed);
        }
    }
}
#endif
