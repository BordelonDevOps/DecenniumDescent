#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Schema58 TEST_ONLY nonspell Ready Action slice. It persists one named target and
    /// one ordinary club/unarmed attack, then resolves completed movement triggers in the shared
    /// post-step queue. It deliberately does not implement Ready spells, movement, or class actions.</summary>
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static string ReadyIdentity(string input)
        {
            using(var sha=SHA256.Create())return "ready."+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(input)).Take(16)
                .Select(x=>x.ToString("x2",CultureInfo.InvariantCulture)));
        }

        private static ReadyOccurrenceRecord PendingReadyOccurrence(Snapshot s)
            =>s.ReadyOccurrences.Where(x=>x.Status==ReadyOccurrenceStatus.Pending)
                .OrderBy(x=>x.CreatedRevision).ThenBy(x=>x.SourceAppliedRevision).ThenBy(x=>x.Id,StringComparer.Ordinal).FirstOrDefault();

        private static RuleTime? NextReadyActionExpiry(Snapshot s)
        {
            var deadlines=s.ReadyActions.Where(x=>x.Armed&&x.ExpiresAt>s.RuleClock).Select(x=>x.ExpiresAt).ToArray();
            return deadlines.Length==0?(RuleTime?)null:deadlines.Min();
        }

        private string AssessReadyDeclaration(Snapshot s,Command c)
            => AssessReadyDeclarationFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 AssessReadyDeclarationFailureV1(Snapshot s,Command c)
            =>AssessReadyDeclarationConstraintV1(s,c);

        private NativeCommandConstraintV1 AssessReadyDeclarationConstraintV1(Snapshot s,Command c)
        {
            if(!readyActionEnabled||s.SchemaVersion!=Snapshot.ReadyActionSchema)return new NativeCommandConstraintV1("ReadyActionNotEnabled", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 33);
            if(c.Inventory!=null||c.Combat==null||c.Advancement!=null||c.Ranged!=null||c.OverwatchRider!=OverwatchRider.None
                ||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null||c.HarvestSelection!=null
                ||c.MiningSelection!=null||c.ProspectingExposure!=null||c.X!=5||c.Y!=0)return new NativeCommandConstraintV1("InvalidReadyActionRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 36);
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null)return new NativeCommandConstraintV1("ReadyActionRequiresTacticalCombat", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 37);
            if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 38);
            if(c.Actor!=s.Encounter.CurrentActor||c.Combat.TurnId!=s.Encounter.CurrentTurnId)return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 39);
            if(!s.WorldSchedule.Order.Contains(c.Target)||c.Target==c.Actor)return new NativeCommandConstraintV1("TargetOutsideEncounter", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 40);
            if(SoldierTacticalFeatures.IsAlly(s,c.Actor,c.Target))return new NativeCommandConstraintV1("TargetMustBeEnemy", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 41);
            if(s.Lives.Single(x=>x.ActorId==c.Target).Dead)return new NativeCommandConstraintV1("InvalidLivingTarget", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 42);
            if(!TestOnlyClubAttackPolicy.CanSee(s,c.Actor,c.Target))return new NativeCommandConstraintV1("ReadyTriggerNotPerceived", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 43);
            if(c.Combat.Stance!=0||c.Combat.Choice||c.Combat.PressInstruction!=PressHitInstruction.KeepExisting
                ||!Enum.IsDefined(typeof(AttackKnockoutMode),c.Combat.Knockout))return new NativeCommandConstraintV1("InvalidReadyActionRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 45);
            if(Interval(s,c.Actor).ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 46);
            if(!Permissions(s,c.Actor).Action||!ActorLifeRules.CanAct(s,c.Actor))return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 47);
            if(TestOnlyClubAttackPolicy.Aware(s,c.Actor)&&!TestOnlyClubAttackPolicy.HasStance(s))return new NativeCommandConstraintV1("StanceRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 48);
            if(TestOnlyClubAttackPolicy.PhysicalAttackFailure(s,c.Actor)!=null)return new NativeCommandConstraintV1("PhysicalAttackUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 49);
            if(c.Combat.WeaponId!="") {
                var club=s.Clubs.SingleOrDefault(x=>x.Id==c.Combat.WeaponId);
                if(club==null||club.ProfileId!=TestOnlyClubAttackPolicy.ClubProfile||club.HeldBy!=c.Actor
                    ||club.CustodianId!=c.Actor||!s.Lives.Single(x=>x.ActorId==c.Actor).HeldItems.Contains(club.Id))return new NativeCommandConstraintV1("ClubNotHeld", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 53);
            }
            if(s.ReadyActions.Length>=ReadyActionValidation.MaxActions||s.ReadyOccurrences.Length>=ReadyActionValidation.MaxOccurrences)
                return new NativeCommandConstraintV1("ReadyActionHistoryCapacityReached", "engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs", 56);
            return null;
        }

        private bool TryReadyAttack(Snapshot s,ReadyOccurrenceRecord occurrence,out string attackFailure)
        {
            attackFailure="ReadyActionUnavailable";
            var action=occurrence==null?null:s.ReadyActions.SingleOrDefault(x=>x.Id==occurrence.ReadyActionId&&x.Armed);
            if(action==null||!s.InventoryCombat||s.Encounter==null||!s.WorldSchedule.Order.Contains(action.ActorId)
                ||!s.WorldSchedule.Order.Contains(action.TargetId)||!ActorLifeRules.CanAct(s,action.ActorId)
                ||!Interval(s,action.ActorId).ReactionAvailable||!s.TacticalActors.Any(x=>x.ActorId==action.ActorId&&x.ReactionAvailable)
                ||!Permissions(s,action.ActorId).Reaction||TestOnlyClubAttackPolicy.PhysicalAttackFailure(s,action.ActorId)!=null
                ||TestOnlyClubAttackPolicy.ActiveStance(s,action.ActorId)?.Kind==CombatStance.Focused
                ||!TestOnlyClubAttackPolicy.CanSee(s,action.ActorId,action.TargetId))return false;
            var owner=s.Actors.Single(x=>x.Id==action.ActorId);var target=s.Actors.Single(x=>x.Id==action.TargetId);
            if(PlanarCombatGeometry.DistanceFeet(new CombatCell(owner.X,owner.Y),new CombatCell(target.X,target.Y))>action.TriggerDistanceFeet
                ||s.MeleeAttacks.Length>=CombatHistoryCapacity.For(s).MeleeAttacks||!TestOnlyClubAttackPolicy.DamageConditionCapacity(s,action.TargetId))return false;
            var probe=s.Copy();
            attackFailure=TestOnlyClubAttackPolicy.ResolveReadyAttack(probe,"ready-probe",action.ActorId,action.TargetId,
                action.WeaponId,action.Knockout);
            return attackFailure==null;
        }

        private string ResolveReadyDeclaration(Snapshot s,Command c)
        => ResolveReadyDeclarationFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveReadyDeclarationFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessReadyDeclarationFailureV1(s,c);if(failure!=null)return failure;
            string actionId=ReadyIdentity("action|"+c.Id);
            var current= s.ReadyActions.SingleOrDefault(x=>x.ActorId==c.Actor&&x.Armed);
            if(current!=null)s.ReadyActions=s.ReadyActions.Select(x=>x.Id==current.Id
                ?x.Resolve(ReadyActionStatus.Replaced,s.Revision+1,actionId):x).ToArray();
            int expires=checked(s.Encounter.TurnOrdinal+s.Encounter.Order.Count);
            var action=new ReadyActionRecord(actionId,c.Id,c.Actor,c.Target,c.Combat.WeaponId,5,c.Combat.Knockout,
                s.Encounter.TurnOrdinal,expires,s.WorldSchedule.Start(expires),s.Revision+1);
            s.ReadyActions=s.ReadyActions.Concat(new[]{action}).ToArray();
            SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));PauseIncompatibleWork(s);return null;
        }

        private string QueueCompletedReadyOccurrences(Snapshot s)
        => QueueCompletedReadyOccurrencesFailureV1(s)?.Code;

        private NativeResolutionFailureV1 QueueCompletedReadyOccurrencesFailureV1(Snapshot s)
        {
            if(!readyActionEnabled||s.SchemaVersion<Snapshot.ReadyActionSchema)return null;
            var completed=s.TacticalMoves.Where(x=>x.Status==TacticalMoveStatus.Completed&&x.ResolvedRevision==s.Revision+1)
                .OrderBy(x=>x.ResolvedRevision).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            foreach(var move in completed) {
                foreach(var action in s.ReadyActions.Where(x=>x.Armed&&x.TargetId==move.ActorId)
                    .OrderBy(x=>x.PreparedRevision).ThenBy(x=>x.Id,StringComparer.Ordinal)) {
                    var owner=s.Actors.Single(x=>x.Id==action.ActorId);
                    long before=PlanarCombatGeometry.DistanceFeet(new CombatCell(move.FromX,move.FromY),new CombatCell(owner.X,owner.Y));
                    long after=PlanarCombatGeometry.DistanceFeet(new CombatCell(move.ToX,move.ToY),new CombatCell(owner.X,owner.Y));
                    if(before<=action.TriggerDistanceFeet||after>action.TriggerDistanceFeet
                        ||!TestOnlyClubAttackPolicy.CanSee(s,action.ActorId,action.TargetId))continue;
                    if(s.ReadyOccurrences.Length>=ReadyActionValidation.MaxOccurrences)return NativeResolutionFailureV1.AtOrigin("ReadyActionHistoryCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs",106);
                    string id=ReadyIdentity("occurrence|"+action.Id+"|"+move.Id);
                    if(s.ReadyOccurrences.Any(x=>x.Id==id))continue;
                    s.ReadyOccurrences=s.ReadyOccurrences.Concat(new[]{new ReadyOccurrenceRecord(id,action.Id,move.Id,
                        action.ActorId,move.ActorId,owner.X,owner.Y,s.Revision+1,action.PreparedRevision)}).ToArray();
                }
            }
            return null;
        }

        private void NormalizePendingReadyOccurrences(Snapshot s)
        {
            while(NextPostStepChoice(s)==PostStepChoiceKind.Ready) {
                var occurrence=PendingReadyOccurrence(s);
                if(occurrence==null||TryReadyAttack(s,occurrence,out _))return;
                s.ReadyOccurrences=s.ReadyOccurrences.Select(x=>x.Id==occurrence.Id
                    ?x.Resolve(ReadyOccurrenceStatus.Invalidated,s.Revision+1):x).ToArray();
            }
        }

        private string AssessReadyResponse(Snapshot s,Command c,out ReadyOccurrenceRecord occurrence,out ReadyActionRecord action)
        => AssessReadyResponseFailureV1(s,c,out occurrence,out action)?.Code;

        private NativeResolutionFailureV1 AssessReadyResponseFailureV1(Snapshot s,Command c,out ReadyOccurrenceRecord occurrence,out ReadyActionRecord action)
        {
            occurrence=null;action=null;
            if(!readyActionEnabled||s.SchemaVersion!=Snapshot.ReadyActionSchema)return NativeResolutionFailureV1.AtOrigin("ReadyActionNotEnabled","engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs",129);
            if(c.Inventory!=null||c.Combat==null||c.Advancement!=null||c.Ranged!=null||c.OverwatchRider!=OverwatchRider.None
                ||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null||c.HarvestSelection!=null
                ||c.MiningSelection!=null||c.ProspectingExposure!=null||c.X!=0||c.Y!=0||c.Combat.Stance!=0
                ||c.Combat.WeaponId!=""||c.Combat.Knockout!=AttackKnockoutMode.OrdinaryOutcome
                ||c.Combat.PressInstruction!=PressHitInstruction.KeepExisting)return NativeResolutionFailureV1.AtOrigin("InvalidReadyResponse","engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs",134);
            if(!s.InventoryCombat||s.Encounter==null)return NativeResolutionFailureV1.AtOrigin("ReadyActionRequiresTacticalCombat","engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs",135);
            occurrence=s.ReadyOccurrences.SingleOrDefault(x=>x.Id==c.Target&&x.Pending);
            string readyActionId=occurrence?.ReadyActionId;
            action=readyActionId==null?null:s.ReadyActions.SingleOrDefault(x=>x.Id==readyActionId&&x.Armed);
            if(occurrence==null||action==null)return NativeResolutionFailureV1.AtOrigin("NoPendingReadyChoice","engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs",139);
            if(NextPostStepChoice(s)!=PostStepChoiceKind.Ready)return NativeResolutionFailureV1.AtOrigin("EarlierPostStepChoicePending","engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs",140);
            if(c.Actor!=action.ActorId||c.Combat.TurnId!=s.Encounter.CurrentTurnId)return NativeResolutionFailureV1.AtOrigin("WrongReactionController","engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs",141);
            if(c.Combat.Choice&&!TryReadyAttack(s,occurrence,out _))return NativeResolutionFailureV1.AtOrigin("ReadyResponseNoLongerLegal","engine/com.decennium.foundation/Laboratory/Model/SharedReadyAction.cs",142);
            return null;
        }

        private string ResolveReadyResponse(Snapshot s,Command c)
        => ResolveReadyResponseFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolveReadyResponseFailureV1(Snapshot s,Command c)
        {
            NativeResolutionFailureV1 failure=AssessReadyResponseFailureV1(s,c,out var occurrence,out var action);if(failure!=null)return failure;
            if(!TryReadyAttack(s,occurrence,out _)) {
                s.ReadyOccurrences=s.ReadyOccurrences.Select(x=>x.Id==occurrence.Id
                    ?x.Resolve(ReadyOccurrenceStatus.Invalidated,s.Revision+1):x).ToArray();return null;
            }
            if(!c.Combat.Choice) {
                s.ReadyOccurrences=s.ReadyOccurrences.Select(x=>x.Id==occurrence.Id
                    ?x.Resolve(ReadyOccurrenceStatus.Declined,s.Revision+1,c.Id):x).ToArray();return null;
            }
            var tactical=s.TacticalActors.Single(x=>x.ActorId==action.ActorId);
            s.TacticalActors=s.TacticalActors.Select(x=>x.ActorId==action.ActorId
                ?new ActorTacticalRecord(x.ActorId,x.LastRegularStart,false,x.MobileFeet,x.PressConsumed,x.DisengageTurn):x).ToArray();
            SetInterval(s,Interval(s,action.ActorId).WithReaction(false));
            NativeExecutionCaptureV1.Record(s,action.ActorId,NativeExecutionEventKindV1.Reaction,new RuleQuantity(1));
            string attackId="attack."+checked(s.Revision+1).ToString(CultureInfo.InvariantCulture);
            s.ReadyOccurrences=s.ReadyOccurrences.Select(x=>x.Id==occurrence.Id
                ?x.Resolve(ReadyOccurrenceStatus.Accepted,s.Revision+1,c.Id,attackId):x).ToArray();
            s.ReadyActions=s.ReadyActions.Select(x=>x.Id==action.Id
                ?x.Resolve(ReadyActionStatus.Released,s.Revision+1,occurrence.Id):x).ToArray();
            NativeResolutionFailureV1 attackFailure=TestOnlyClubAttackPolicy.ResolveReadyAttackFailureV1(s,c.Id,action.ActorId,action.TargetId,action.WeaponId,action.Knockout);
            return attackFailure?.AtStage(NativeAssessmentEnforcementStageV1.NativeContinuation);
        }

        private void ExpireReadyActionsAtStart(Snapshot s,Command initiating)
        {
            if(!readyActionEnabled||s.WorldSchedule==null||initiating==null)return;
            var due=s.ReadyActions.Where(x=>x.Armed&&x.ExpiresAt<=s.RuleClock
                &&x.ExpiresAfterTurnOrdinal<=s.WorldSchedule.ProcessedSlot)
                .OrderBy(x=>x.ExpiresAt).ThenBy(x=>x.PreparedRevision).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            foreach(var action in due) {
                s.ReadyOccurrences=s.ReadyOccurrences.Select(x=>x.ReadyActionId==action.Id&&x.Pending
                    ?x.Resolve(ReadyOccurrenceStatus.Invalidated,s.Revision+1):x).ToArray();
                s.ReadyActions=s.ReadyActions.Select(x=>x.Id==action.Id
                    ?x.Resolve(ReadyActionStatus.Expired,s.Revision+1,initiating.Id):x).ToArray();
            }
        }
    }
}
#endif
