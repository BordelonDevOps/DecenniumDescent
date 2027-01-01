#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private static bool SourceApproachOwnCommand(Snapshot s,Command c)=>CampfireApproachProfile.IsSelected(s)
            &&(CampfireApproachProfile.IsCommand(c.Kind)||CoordinationPlan(c.Kind)||SourceApproachOrdinary(s)
                &&(SourceApproachActivityCommand(c.Kind)||c.Kind==CommandKind.AdvanceClock&&s.SourcePoison.Active==null));

        private static NativeCommandConstraintV1 SourceApproachPhaseConstraint(Snapshot s,Command c)
        {
            if(!CampfireApproachProfile.IsSelected(s))return null;
            if(!CampfireApproachProfile.IsLocal(s,c.Actor))return ApproachConstraint("ActorNotLocalToCurrentPhase");
            if(s.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                return c.Kind==CommandKind.ResolveCampfireInitiativeTie?null:ApproachConstraint("InitiativeOrderChoicePending");
            if(s.SourceApproach.Phase==CampfireApproachPhase.Combat) {
                if(CampfireCompletionProfile.IsSelected(s)) {
                    if(!s.InventoryCombat)return ApproachConstraint("CampfireEncounterClosed");
                    if(c.Kind==CommandKind.EndFixedEncounter&&s.SourceApproach.Opening?.Status==SourceOpeningIntentStatus.Pending)
                        return ApproachConstraint("OpeningIntentMustExecuteOrBeDiscarded");
                }
                if(c.Kind==CommandKind.BeginCampfireApproach||c.Kind==CommandKind.DeclareCampfireOpening||c.Kind==CommandKind.BeginFixedEncounter
                    ||c.Kind==CommandKind.BeginPoisonPreparation||c.Kind==CommandKind.AdvanceClock
                    ||c.Kind==CommandKind.BeginWorldStep||c.Kind==CommandKind.SuspendWorldStep||c.Kind==CommandKind.ResumeWorldStep
                    ||c.Kind==CommandKind.Hide&&!CampfireCoordinatedProfile.IsSelected(s)||c.Kind==CommandKind.Search)return ApproachConstraint("ApproachWindowClosed");
                if(c.Combat?.PressInstruction==PressHitInstruction.ArmOrReplace
                    &&(c.Kind==CommandKind.AttackMeleeWeapon||c.Kind==CommandKind.AttackUnarmed)
                    &&s.WorldTraversals.Any(x=>x.ActorId==c.Target&&SourceApproachSpatial.RetainedEntryPose(s,x)))
                    return ApproachConstraint("FractionalPressDestinationUnavailable");
                return SourceApproachOpeningConstraint(s,c);
            }
            if(!CampfireSourceScenario.Party.Contains(c.Actor))return ApproachConstraint("OrdinaryApproachActorUnavailable");
            if(s.SourcePoison.Active!=null)return c.Kind==CommandKind.AdvanceClock||c.Kind==CommandKind.InterruptPoisonPreparation
                ?null:ApproachConstraint("PreparationRequiresCompletionOrInterruption");
            if(s.SourceApproach.PendingActivity!=null)return c.Kind==CommandKind.AdvanceClock||c.Kind==CommandKind.CancelCampfireActivity
                ?null:ApproachConstraint("OrdinaryActivityPending");
            if(c.Kind==CommandKind.BeginPoisonPreparation&&s.SourceApproach.Phase!=CampfireApproachPhase.SecuredPreparation)
                return ApproachConstraint("PreparationWindowClosed");
            if(c.Kind==CommandKind.BeginFixedEncounter)return ApproachConstraint("UseActualCampfireApproachEntry");
            if(c.Kind==CommandKind.DeclareCampfireOpening&&c.Actor==CampfireSourceRosterContent.Thief
                &&CampfireCoordination.BackstabPlan(s)!=null)return ApproachConstraint("CancelIndependentStrikeFirst");
            if(c.Kind==CommandKind.DesignateOverwatch)return ApproachConstraint("OverwatchRequiresCombatTurn");
            if(c.Kind==CommandKind.BeginWorldStep&&s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation) {
                var body=s.Actors.Single(x=>x.Id==c.Actor);
                long x=(long)body.X+c.X,y=(long)body.Y+c.Y;
                if(x<0||x>5||y<0||y>3)return ApproachConstraint("LeaveSecuredSiteThroughBeginApproach");
            }
            if(CoordinationPlan(c.Kind)||SourceApproachActivityCommand(c.Kind)||CampfireApproachProfile.IsCommand(c.Kind)||c.Kind==CommandKind.BeginWorldStep
                ||c.Kind==CommandKind.SuspendWorldStep||c.Kind==CommandKind.ResumeWorldStep||c.Kind==CommandKind.AdvanceClock
                ||c.Kind==CommandKind.BeginPoisonPreparation||c.Kind==CommandKind.InterruptPoisonPreparation)return null;
            return ApproachConstraint("ApproachCapabilityUnavailable");
        }

        private static SpatialStepFailure SourceApproachWorldStep(Snapshot s,string actor,int x,int y)
        {
            if(!CampfireApproachProfile.SupportsAnchor(x,y)
                ||CampfireScoutedProfile.Staging(s)&&CampfireHazardProfile.IsCell(s,x,y))return SpatialStepFailure.Blocked;
            if(s.Actors.Any(a=>a.Id!=actor&&CampfireApproachProfile.IsLocal(s,a.Id)&&a.X==x&&a.Y==y)
                ||s.WorldTraversals.Any(e=>e.ActorId!=actor&&CampfireApproachProfile.IsLocal(s,e.ActorId)&&e.ToX==x&&e.ToY==y))
                return SpatialStepFailure.Occupied;
            return SpatialStepFailure.None;
        }
        private RuleTime NextSourceApproachClockBoundary(Snapshot s,string actor)
        {
            if(s.SourceApproach.PendingActivity!=null)return s.SourceApproach.PendingActivity.DueAt;
            var epoch=s.WorldSchedule;long slot=epoch.SlotAt(s.RuleClock);int index=epoch.Order.ToList().IndexOf(actor);
            long next=index>slot?index:checked(index+((slot-index)/epoch.Order.Count+1)*epoch.Order.Count);
            RuleTime boundary=epoch.Start(next);
            var edge=s.WorldTraversals.SingleOrDefault();
            if(edge!=null) {
                int edgeIndex=epoch.Order.ToList().IndexOf(edge.ActorId);
                long edgeNext=edgeIndex>slot?edgeIndex:checked(edgeIndex+((slot-edgeIndex)/epoch.Order.Count+1)*epoch.Order.Count);
                if(epoch.Start(edgeNext)<boundary)boundary=epoch.Start(edgeNext);
                long speed=Speed(s,edge.ActorId);
                if(edge.Status==WorldTraversalStatus.Moving&&speed>0) {
                    long multiplier=CostPerFoot(s,edge);var distance=new RuleQuantity(5)-edge.DistanceFeet;
                    var available=Remaining(s,edge.ActorId).Scale(1,multiplier);if(available<distance)distance=available;
                    if(distance>default(RuleQuantity)) {
                        var duration=distance.Scale(checked(6*multiplier),checked(speed*(edge.Running?2:1)));
                        var arrival=CampGreens.Add(s.RuleClock,new RuleTime(duration.Numerator,duration.Denominator));
                        if(arrival<boundary)boundary=arrival;
                    }
                }
            }
            return boundary;
        }
        private NativeCommandConstraintV1 SourceApproachClockConstraintV1(Snapshot s,Command c)
        {
            var payload=WorldAdvancePayloadConstraintV1(c);if(payload!=null)return payload;
            if(!SourceApproachOrdinary(s)||!CampfireSourceScenario.Party.Contains(c.Actor))return ApproachConstraint("ApproachClockUnavailable");
            if(c.Inventory!=null||c.Combat!=null||c.Ranged!=null||c.Advancement!=null||c.PoisonApply!=null)return ApproachConstraint("UnexpectedApproachClockPayload");
            var target=CampGreens.Add(s.RuleClock,new RuleTime(c.X,c.Y));
            return target>NextSourceApproachClockBoundary(s,c.Actor)?ApproachConstraint("ApproachClockBeyondNextBoundary"):null;
        }
        private NativeCommandConstraintV1 SourceApproachCommandConstraintV1(Snapshot s,Command c)
        {
            var phase=SourceApproachPhaseConstraint(s,c);if(phase!=null)return phase;
            if(CoordinationPlan(c.Kind))return CoordinationPlanConstraint(s,c);
            var payload=CampfireApproachProfile.PayloadConstraintV1(s,c);if(payload!=null)return payload;
            if(SourceApproachOrdinary(s)&&SourceApproachActivityCommand(c.Kind))return SourceApproachActivityConstraintV1(s,c);
            if(c.Kind==CommandKind.AdvanceClock)return s.SourcePoison.Active!=null?SourcePoisonClockConstraintV1(s,c):SourceApproachClockConstraintV1(s,c);
            if(c.Kind==CommandKind.BeginCampfireApproach) {
                if(s.SourceApproach.Phase!=CampfireApproachPhase.SecuredPreparation||c.Target!=CampfireApproachProfile.SceneId
                    ||s.WorldTraversals.Length!=0)return ApproachConstraint("ApproachBeginUnavailable");
                return null;
            }
            if(c.Kind==CommandKind.DeclareCampfireOpening||c.Kind==CommandKind.ResolveCampfireInitiativeTie||c.Kind==CommandKind.DiscardCampfireOpening)
                return SourceApproachEntryConstraintV1(s,c);
            return ApproachConstraint("ApproachCommandUnavailable");
        }
        private NativeResolutionFailureV1 ResolveSourceApproachFailureV1(Snapshot s,Command c)
        {
            var failure=SourceApproachCommandConstraintV1(s,c);if(failure!=null)return failure;
            if(CoordinationPlan(c.Kind))return null;
            if(SourceApproachOrdinary(s)&&SourceApproachActivityCommand(c.Kind))return BeginSourceApproachActivityFailureV1(s,c);
            if(c.Kind==CommandKind.AdvanceClock) {
                var advanced=AdvanceToFailureV1(s,CampGreens.Add(s.RuleClock,new RuleTime(c.X,c.Y)),initiating:c);
                if(advanced!=null)return advanced;
                return CompleteSourceApproachActivitiesFailureV1(s,c);
            }
            if(c.Kind==CommandKind.BeginCampfireApproach) {
                s.SourceApproach=s.SourceApproach.WithBegin(c.Id,s.Revision+1,s.RuleClock);
                ObservationRules.Refresh(s,s.RuleClock,s.Revision+1);
                RefreshSourceApproachAwareness(s,c);
                if(SourceApproachEnemyAware(s))StartSourceApproachInitiative(s,c);
                return null;
            }
            return ResolveSourceApproachEntryFailureV1(s,c);
        }
        private static IEnumerable<string[]> SourceApproachPcOrders(string[] remaining)
        {
            if(remaining.Length==0){yield return Array.Empty<string>();yield break;}
            foreach(string first in remaining)
                foreach(var tail in SourceApproachPcOrders(remaining.Where(x=>x!=first).ToArray()))
                    yield return new[]{first}.Concat(tail).ToArray();
        }
        private IEnumerable<Command> DiscoverSourceApproach(Snapshot s,Authority authority,string actor,bool clocksOnly)
        {
            if(!CampfireApproachProfile.IsLocal(s,actor))yield break;
            string prefix="approach."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+actor;
            if(s.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice) {
                if(CampfireSourceScenario.Party.Contains(actor)) {
                    int choice=0;
                    foreach(var order in SourceApproachPcOrders(CampfireSourceScenario.Party.ToArray()))
                        yield return new Command(prefix+".tie."+(choice++).ToString(CultureInfo.InvariantCulture),actor,s.Revision,
                            CommandKind.ResolveCampfireInitiativeTie,CampfireApproachProfile.SceneId,
                            campfireInitiativeTie:new CampfireInitiativeTieRequest(order));
                }
                yield break;
            }
            if(!SourceApproachOrdinary(s))yield break;
            if(s.SourcePoison.Active!=null) {foreach(var c in DiscoverSourcePoison(s,authority,actor))yield return c;yield break;}
            if(s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation) {
                foreach(var c in DiscoverSourcePoison(s,authority,actor))yield return c;
                yield return new Command(prefix+".begin",actor,s.Revision,CommandKind.BeginCampfireApproach,CampfireApproachProfile.SceneId);
            }
            // The separate clock grant requests only AdvanceClock. During ordinary
            // approach the party pass already enumerates every non-clock activity.
            // Leave active poison, secured preparation and initiative paths intact.
            bool ordinaryClock=clocksOnly&&s.SourceApproach.Phase==CampfireApproachPhase.Approach;
            if(!ordinaryClock)foreach(var c in DiscoverSourceApproachActivities(s,actor))yield return c;
            if(authority.CanAdvanceClock&&CampfireSourceScenario.Party.Contains(actor)) {
                var remaining=CampGreens.Subtract(NextSourceApproachClockBoundary(s,actor),s.RuleClock);
                if(remaining.Numerator>0&&remaining.Numerator<=int.MaxValue&&remaining.Denominator<=int.MaxValue)
                    yield return new Command(prefix+".clock",actor,s.Revision,CommandKind.AdvanceClock,x:(int)remaining.Numerator,y:(int)remaining.Denominator);
            }
            if(ordinaryClock||s.SourceApproach.PendingActivity!=null)yield break;
            foreach(var plan in DiscoverCoordinatedPlans(s,actor,prefix))yield return plan;
            if(s.SourceApproach.Phase==CampfireApproachPhase.Approach)
                foreach(var opening in DiscoverSourceApproachDeclarations(s,actor))yield return opening;
            var edge=s.WorldTraversals.SingleOrDefault(x=>x.ActorId==actor);
            if(edge!=null) {
                yield return new Command(prefix+".suspend",actor,s.Revision,CommandKind.SuspendWorldStep);
                yield return new Command(prefix+".resume",actor,s.Revision,CommandKind.ResumeWorldStep);yield break;
            }
            foreach(var delta in new[]{(1,0),(-1,0),(0,1),(0,-1)})
                yield return new Command(prefix+".walk."+delta.Item1+"."+delta.Item2,actor,s.Revision,CommandKind.BeginWorldStep,"walk",delta.Item1,delta.Item2);
        }
    }
}
#endif
