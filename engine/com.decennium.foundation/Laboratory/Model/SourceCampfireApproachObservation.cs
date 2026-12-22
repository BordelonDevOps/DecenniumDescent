#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static bool SourceApproachOrdinary(Snapshot s)=>CampfireApproachProfile.IsSelected(s)
            &&s.SourceApproach!=null&&!s.InventoryCombat&&(s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation
                ||s.SourceApproach.Phase==CampfireApproachPhase.Approach);
        private static bool SourceApproachObservationActivity(CommandKind kind)=>kind==CommandKind.Hide||kind==CommandKind.Search;
        private static string SourceApproachTurnId(Snapshot s,string actor)=>"camp.ordinary."+actor+"."+Interval(s,actor).LastStart.ToString(CultureInfo.InvariantCulture);
        private static NativeCommandConstraintV1 ApproachConstraint(string code)=>new NativeCommandConstraintV1(code,
            "engine/com.decennium.foundation/Laboratory/Model/SourceCampfireApproachObservation.cs",18);

        private static ActorState[] SourceApproachHideObservers(Snapshot s,string actor)
        {
            var point=ObservationGeometry.Position(s,actor);
            return s.Actors.Where(x=>x.Id!=actor&&CampfireApproachProfile.IsLocal(s,x.Id)
                &&!SoldierTacticalFeatures.IsAlly(s,actor,x.Id)&&ActorLifeRules.CanAct(s,x.Id)
                &&!View(s,x.Id).Unaware&&!View(s,x.Id).BlocksSight
                &&WithinRange(ObservationGeometry.Position(s,x.Id),point,s.ObservationProfiles.Single(p=>p.ActorId==x.Id).SightRangeFeet))
                .OrderBy(x=>x.Id,StringComparer.Ordinal).ToArray();
        }
        private static int SourceApproachHideDisadvantage(Snapshot s,string actor)
        {
            bool noisyArmor=s.PortableEquipment.Any(x=>x.OwnerId==actor&&x.CustodianId==actor&&x.Placement==PortablePlacement.Worn
                &&(x.ProfileId=="armor-and-shields.chain-mail"||x.ProfileId=="armor-and-shields.scale-mail"));
            return HideDisadvantage(s,actor)>0||noisyArmor||PortableEquipmentRules.IsBurdened(s,actor)?1:0;
        }
        private static bool SourceApproachUnchangedHideFailure(Snapshot s,string actor,ActorState[] observers)
        {
            var prior=s.ObservationActions.Where(x=>x.ActorId==actor&&x.Kind==ObservationActionKind.Hide)
                .OrderByDescending(x=>x.Revision).FirstOrDefault();
            if(prior==null||prior.Outcome!=ObservationActionOutcome.HideAttempted)return false;
            var p=ObservationGeometry.Position(s,actor);
            if(prior.X!=p.X||prior.Y!=p.Y||prior.Modifier!=HideModifier(s,actor)
                ||prior.Selection!=DieSelection(PlaytestDice.Selection(0,SourceApproachHideDisadvantage(s,actor))))return false;
            var rows=s.ObservationHideResults.Where(x=>x.AttemptId==prior.Id).OrderBy(x=>x.ObserverId,StringComparer.Ordinal).ToArray();
            return rows.Length==observers.Length&&rows.Where((row,i)=>row.ObserverId!=observers[i].Id
                ||row.ObserverX!=ObservationGeometry.Position(s,observers[i].Id).X||row.ObserverY!=ObservationGeometry.Position(s,observers[i].Id).Y
                ||row.Dc!=PassivePerception(s,observers[i].Id)).Count()==0
                &&(CampfireCoordinatedProfile.IsSelected(s)||rows.Any(x=>!x.HiddenEstablished));
        }
        private NativeCommandConstraintV1 SourceApproachObservationConstraintV1(Snapshot s,Command c)
        {
            if(!SourceApproachOrdinary(s)||!SourceApproachObservationActivity(c.Kind)||!CampfireApproachProfile.IsLocal(s,c.Actor))return ApproachConstraint("ApproachObservationUnavailable");
            var pending=s.SourceApproach.PendingActivity;
            bool completing=pending!=null&&pending.Command.Id==c.Id&&pending.Command.Fingerprint==c.Fingerprint&&pending.DueAt==s.RuleClock;
            if(!completing&&c.Target!=SourceApproachTurnId(s,c.Actor)||c.Inventory!=null||c.Combat!=null||c.Ranged!=null||c.Advancement!=null)
                return ApproachConstraint("InvalidApproachObservationRequest");
            if(!ActorLifeRules.CanAct(s,c.Actor)||!Permissions(s,c.Actor).Action)return ApproachConstraint("ConditionPreventsAction");
            if(s.WorldTraversals.Any(x=>x.ActorId==c.Actor))return ApproachConstraint("ObservationRequiresStationaryActivity");
            if(s.ObservationActions.Length>=CampfireContinuationProfile.Limit(s,ObservationValidation.MaxAttempts))return ApproachConstraint("ObservationHistoryCapacityReached");
            var position=ObservationGeometry.Position(s,c.Actor);
            if(!IsGridCell(position.X)||!IsGridCell(position.Y))return ApproachConstraint("ObservationRequiresAuthoredGridCell");
            if(c.Kind==CommandKind.Search) {
                if(!CampfireApproachProfile.SupportsAnchor(c.X,c.Y)||!WithinRange(position,new ObservationPoint(new RuleQuantity(c.X),new RuleQuantity(c.Y)),
                    s.ObservationProfiles.Single(x=>x.ActorId==c.Actor).SearchRangeFeet))return ApproachConstraint("SearchCellOutOfRange");
                return null;
            }
            if(c.X!=0||c.Y!=0)return ApproachConstraint("InvalidHideRequest");
            var observers=SourceApproachHideObservers(s,c.Actor);
            if(observers.Any(x=>ObservationRules.DirectSightAt(s,x.Id,c.Actor,ObservationGeometry.Position(s,x.Id),position)))
                return ApproachConstraint("HideWhileClearlyObserved");
            if(s.ObservationHideResults.Length+observers.Length>CampfireContinuationProfile.Limit(s,ObservationValidation.MaxHideResults))return ApproachConstraint("ObservationHideHistoryCapacityReached");
            if(SourceApproachUnchangedHideFailure(s,c.Actor,observers))return ApproachConstraint("UnchangedHideFailure");
            return null;
        }
        private NativeResolutionFailureV1 CompleteSourceApproachObservationFailureV1(Snapshot s,SourceApproachActivityRecord activity,Command clockCause)
        {
            var c=activity.Command;var position=ObservationGeometry.Position(s,c.Actor);
            if(c.Kind==CommandKind.Search)return ResolveSearchFailureV1(s,c,new ObservationPoint(new RuleQuantity(c.X),new RuleQuantity(c.Y)));
            var observers=SourceApproachHideObservers(s,c.Actor).Where(x=>!ObservationRules.DirectSightAt(s,x.Id,c.Actor,
                ObservationGeometry.Position(s,x.Id),position)).ToArray();
            if(SourceApproachUnchangedHideFailure(s,c.Actor,observers))return null;
            if(observers.Length==0) {
                s.ObservationActions=s.ObservationActions.Append(new ObservationActionRecord("observation."+(s.Revision+1).ToString(CultureInfo.InvariantCulture)+".hide",
                    c.Actor,"",ObservationActionKind.Hide,ObservationActionOutcome.NoEligibleObservers,s.RuleClock,s.Revision+1,position.X,position.Y,
                    0,0,0,0,0,ObservationDieSelection.None,s.RandomState,s.RandomState,0)).ToArray();
                return null;
            }
            RecordHideRoll(s,c.Actor,position,HideObserverFacts(s,observers.Select(x=>x.Id)),HideModifier(s,c.Actor),SourceApproachHideDisadvantage(s,c.Actor));
            return null;
        }
        private IEnumerable<Command> DiscoverSourceApproachObservation(Snapshot s,string actor)
        {
            if(!SourceApproachOrdinary(s)||s.SourceApproach.PendingActivity!=null)yield break;
            string prefix="approach.option."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+actor;
            yield return new Command(prefix+".hide",actor,s.Revision,CommandKind.Hide,SourceApproachTurnId(s,actor));
            for(int x=0;x<CampfireApproachProfile.Width;x++)for(int y=0;y<CampfireApproachProfile.Height;y++)
                if(CampfireApproachProfile.SupportsAnchor(x,y))yield return new Command(prefix+".search."+x+"."+y,actor,s.Revision,
                    CommandKind.Search,SourceApproachTurnId(s,actor),x,y);
        }
    }
}
#endif
