#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public static class SourceThiefRules
    {
        private const string Owner=CampfireThiefValidation.Owner, Vanish=CampfireThiefValidation.Vanish;

        public static int CunningRecharge(Snapshot s)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||s.Encounter==null)return 0;
            var use=s.TacticalMoves.LastOrDefault(x=>x.Kind==TacticalMoveKind.CunningMovement);
            if(use==null)return 0;
            return Math.Max(0,2-s.Encounter.ObservedOrdinals.Count(i=>i>use.TurnOrdinal&&s.Encounter.ActorAt(i)==Owner));
        }

        public static long CunningBudget(Snapshot s)=>CampfireThiefValidation.Owns(s,CampfireThiefValidation.Cunning)
            ?TestOnlyClubAttackPolicy.WalkingSpeed(s,Owner)/2:0;

        public static bool VanishAvailable(Snapshot s)=>CampfireThiefValidation.Owns(s,Vanish)
            &&s.CampfireResources.Any(x=>x.ActorId==Owner&&x.ResourceId==Vanish&&x.Current>0);

        public static bool Vanished(Snapshot s)=>CampfireCoordinatedProfile.IsSelected(s)
            &&TestOnlyClubAttackPolicy.ConditionsFor(s,Owner).View().Sources(ConditionKind.Invisible)
                .Any(x=>x.StartsWith("vanish.",StringComparison.Ordinal));

        // Public HUD state records the attempt, never its result or a private
        // observer's current knowledge. Revealing attacks retire the cue.
        public static bool AttemptedHide(Snapshot s)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s))return false;
            var action=s.ObservationActions.LastOrDefault(x=>x.ActorId==Owner&&x.Kind==ObservationActionKind.Hide);
            return action!=null&&action.Outcome==ObservationActionOutcome.HideAttempted
                &&!s.MeleeAttacks.Any(x=>x.AttackerId==Owner&&x.Revision>action.Revision);
        }

        internal static bool Redact(Snapshot s,string attacker)
            =>attacker==Owner&&CampfireCoordinatedProfile.IsSelected(s)&&(AttemptedHide(s)||Vanished(s));

        internal static bool HiddenAdvantage(Snapshot s,string actor,string target)
            =>actor==Owner&&CampfireCoordinatedProfile.IsSelected(s)&&ObservationRules.HiddenTo(s,target,actor);

        internal static void BreakVanish(Snapshot s,string actor,string reason)
        {
            if(actor!=Owner||!Vanished(s))return;
            string id=TestOnlyClubAttackPolicy.ConditionsFor(s,actor).View().Sources(ConditionKind.Invisible)
                .Single(x=>x.StartsWith("vanish.",StringComparison.Ordinal));
            TestOnlyClubAttackPolicy.AppendCondition(s,actor,ConditionOperation.End(id+".end",
                new ConditionStamp(s.RuleClock),id,reason));
        }

        // A melee attack, including a miss or opportunity, uses pre-reveal
        // facts. Reveal only to witnesses with actual visual evidence.
        internal static void AfterAttack(Snapshot s,string actor)
        {
            if(actor!=Owner||!CampfireCoordinatedProfile.IsSelected(s))return;
            BreakVanish(s,actor,"owner-attack");
            var at=ObservationGeometry.Position(s,actor);
            foreach(var observer in s.Actors.Where(b=>b.Id!=actor).OrderBy(b=>b.Id,StringComparer.Ordinal))
                if(ObservationRules.DirectSightAt(s,observer.Id,actor,ObservationGeometry.Position(s,observer.Id),at))
                    ObservationRules.DiscloseLocation(s,observer.Id,actor,ObservationEvidenceKind.AttackEvidence,
                        s.RuleClock,s.Revision+1);
        }
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static NativeCommandConstraintV1 ThiefFailure(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireThief.cs",line);

        private NativeCommandConstraintV1 CoordinatedThiefConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||!CampfireThiefValidation.Shape(c))
                return ThiefFailure("InvalidThiefRequest");
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null)return ThiefFailure("ThiefActionRequiresCombat");
            if(PendingCalendarChoice(s)||s.MercyPending!=null||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return ThiefFailure("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor||s.Encounter.CurrentTurnId!=c.Target
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal)return ThiefFailure("WrongRegularTurn");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))return ThiefFailure("ConditionBoundaryPending");
            if(!CapableWorker(s,c.Actor)||!TestOnlyClubAttackPolicy.Aware(s,c.Actor))return ThiefFailure("ActorCannotAct");
            if(!TestOnlyClubAttackPolicy.HasStance(s))return ThiefFailure("StanceRequired");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>x.ActorId==c.Actor))return ThiefFailure("ThiefRequiresStationaryAccess");
            if(c.Kind==CommandKind.Hide)return CombatHideConstraint(s,c);
            if(!Permissions(s,c.Actor).BonusAction)return ThiefFailure("ConditionPreventsBonusAction");
            if(!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor))return ThiefFailure("BonusActionUnavailable");
            if(c.Kind==CommandKind.UseVanish){
                if(!SourceThiefRules.VanishAvailable(s))return ThiefFailure("VanishUseUnavailable");
                if(s.Conditions.Single(x=>x.Target==c.Actor).Operations.Count>CampfireContinuationProfile.Limit(s,ConditionJournal.MaxOperations)-4)
                    return ThiefFailure("ConditionHistoryCapacityReached");
                return null;
            }
            if(!CampfireThiefValidation.Owns(s,CampfireThiefValidation.Cunning))return ThiefFailure("CunningMovementNotOwned");
            if(!Permissions(s,c.Actor).VoluntarySpeed)return ThiefFailure("ConditionPreventsMovement");
            if(SourceThiefRules.CunningRecharge(s)>0)return ThiefFailure("CunningMovementRecharging");
            var path=bodies.CunningPath(s,c.X,c.Y);
            if(path==null)return ThiefFailure("InvalidCunningDestination");
            if(!CombatHistoryCapacity.For(s).CanReserveStep(s,path.Count,0))return ThiefFailure("ContinuationCapacityReached");
            return null;
        }

        // Use the same observer set for discovery, capacity, and resolution.
        // A clear view prevents Hide against that dwarf alone. Never read the
        // check's degree, success flag, or live Hidden state to offer a retry.
        private static ActorState[] CombatHideObservers(Snapshot s,string actor,ObservationPoint at)
        {
            var attempts=s.ObservationActions.Where(x=>x.ActorId==actor&&x.Kind==ObservationActionKind.Hide)
                .Reverse().TakeWhile(x=>x.X==at.X&&x.Y==at.Y).ToArray();
            bool Eligible(ActorState observer)
            {
                string id=observer.Id;
                var eye=ObservationGeometry.Position(s,id);
                if(ObservationRules.DirectSightAt(s,id,actor,eye,at))return false;
                // Partial rolls have no result row for observers with clear sight.
                // Keep each prior participant locked until its own opportunity changes.
                var prior=attempts.FirstOrDefault(a=>s.ObservationHideResults.Any(x=>x.AttemptId==a.Id&&x.ObserverId==id));
                if(prior==null)return true;
                if(SourceThiefRules.Vanished(s))
                    return s.Receipts.Any(r=>r.Revision>prior.Revision
                        &&CampfireCoordinatedProfile.ReceiptKind(r)==CommandKind.UseVanish);

                // A return to cover can finish on the same tile. Walk committed
                // endpoints backwards to distinguish a genuine sight break from
                // shuffling behind the same obstruction or merely passing time.
                var subject=at;
                foreach(var step in s.TacticalMoves.Reverse()){
                    if(step.ResolvedRevision<=prior.Revision||step.Status!=TacticalMoveStatus.Completed)continue;
                    if(step.ActorId!=actor&&step.ActorId!=id)continue;
                    var from=new ObservationPoint(new RuleQuantity(step.FromX),new RuleQuantity(step.FromY));
                    if(step.ActorId==actor)subject=from;else eye=from;
                    if(ObservationRules.DirectSightAt(s,id,actor,eye,subject))return true;
                }
                return false;
            }
            return SourceApproachHideObservers(s,actor).Where(Eligible).ToArray();
        }

        private static NativeCommandConstraintV1 CombatHideConstraint(Snapshot s,Command c)
        {
            if(!Permissions(s,c.Actor).Action)return ThiefFailure("ConditionPreventsAction");
            if(Interval(s,c.Actor).ActionSpent)return ThiefFailure("ActionAlreadySpent");
            var p=ObservationGeometry.Position(s,c.Actor);
            if(!IsGridCell(p.X)||!IsGridCell(p.Y))return ThiefFailure("HideRequiresAuthoredGridCell");
            var observers=CombatHideObservers(s,c.Actor,p);
            if(observers.Length==0)return ThiefFailure("NoNewHidingOpportunity");
            if(s.ObservationActions.Length>=CampfireContinuationProfile.Limit(s,ObservationValidation.MaxAttempts)
                ||s.ObservationHideResults.Length+observers.Length>CampfireContinuationProfile.Limit(s,ObservationValidation.MaxHideResults)
                ||s.ObserverKnowledge.Length+observers.Count(x=>!s.ObserverKnowledge.Any(k=>k.ObserverId==x.Id&&k.TargetId==c.Actor))
                    >ObservationValidation.MaxKnowledgePairs)return ThiefFailure("ObservationHistoryCapacityReached");
            return null;
        }

        private NativeResolutionFailureV1 ResolveCoordinatedThiefFailureV1(Snapshot s,Command c)
        {
            var error=CoordinatedThiefConstraintV1(s,c);
            if(error!=null)return error;
            if(c.Kind==CommandKind.Hide){
                var observers=CombatHideObservers(s,c.Actor,ObservationGeometry.Position(s,c.Actor));
                RecordHideRoll(s,c.Actor,ObservationGeometry.Position(s,c.Actor),HideObserverFacts(s,observers.Select(x=>x.Id)),
                    HideModifier(s,c.Actor),SourceApproachHideDisadvantage(s,c.Actor));
                SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
                PauseIncompatibleWork(s);
                return null;
            }
            if(!CharacterAdvancementRules.SpendBonusAction(s,c.Actor))throw new InvalidOperationException("Thief payment lost.");
            if(c.Kind==CommandKind.UseVanish){
                const string source=CampfireThiefValidation.Vanish;
                string id=CampfireThiefValidation.Episode(s.Revision+1);
                // The Campfire calendar is fixed. The exclusive boundary is the
                // start immediately following the Thief's NEXT regular turn.
                var end=s.Encounter.StartAt(checked(s.Encounter.TurnOrdinal+s.Encounter.Order.Count+1));
                s.CampfireResources=s.CampfireResources.Select(x=>x.ActorId==c.Actor&&x.ResourceId==source?x.Pay(1):x).ToArray();
                TestOnlyClubAttackPolicy.AppendCondition(s,c.Actor,ConditionOperation.Apply(id,new ConditionStamp(s.RuleClock),
                    new ConditionApplicationData(id,c.Actor,source,"Invisible",new ConditionStamp(end),"vanish-expiry",false)));
                return null;
            }
            bodies.CommitCunningPath(s,c.X,c.Y);
            return null;
        }

        private IEnumerable<Command> DiscoverCoordinatedThief(Snapshot s,string actor)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||!s.InventoryCombat||actor!=CampfireThiefValidation.Owner
                ||s.Encounter?.CurrentActor!=actor)yield break;
            string id="camp.thief."+s.Revision.ToString(CultureInfo.InvariantCulture)+".";
            Command Option(CommandKind kind,int x=0,int y=0)=>new Command(id+kind+"."+x.ToString(CultureInfo.InvariantCulture)
                +"."+y.ToString(CultureInfo.InvariantCulture),actor,s.Revision,kind,s.Encounter.CurrentTurnId,x,y);
            foreach(var kind in new[]{CommandKind.Hide,CommandKind.UseVanish}){
                var c=Option(kind);
                if(CoordinatedThiefConstraintV1(s,c)==null)yield return c;
            }
            if(!CharacterAdvancementRules.BonusActionAvailable(s,actor)||SourceThiefRules.CunningRecharge(s)>0
                ||!TestOnlyClubAttackPolicy.HasStance(s))yield break;
            var from=s.Actors.Single(x=>x.Id==actor);
            int reach=checked((int)(SourceThiefRules.CunningBudget(s)/5));
            for(int x=from.X-reach;x<=from.X+reach;x++)
                for(int y=from.Y-reach;y<=from.Y+reach;y++){
                    if((x==from.X&&y==from.Y)||!CampfireApproachProfile.SupportsAnchor(x,y))continue;
                    var c=Option(CommandKind.UseCunningMovement,x,y);
                    if(CoordinatedThiefConstraintV1(s,c)==null)yield return c;
                }
        }
    }
}
#endif
