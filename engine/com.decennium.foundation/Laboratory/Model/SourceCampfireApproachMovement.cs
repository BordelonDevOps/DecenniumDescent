#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlyClubAttackPolicy
    {
        private static WorldTraversalRecord SourceApproachEntryEdge(Snapshot s,string actor)
            =>CampfireApproachProfile.IsSelected(s)?s.WorldTraversals.SingleOrDefault(x=>x.ActorId==actor&&SourceApproachSpatial.RetainedEntryPose(s,x)):null;
        internal RuleQuantity ExactTacticalMovementCost(Snapshot s,Command c)
        {
            long nominal=StepCost(s,c.Actor,c.X,c.Y);var edge=SourceApproachEntryEdge(s,c.Actor);
            if(edge==null)return new RuleQuantity(nominal);
            var distance=c.X==edge.FromX&&c.Y==edge.FromY?edge.DistanceFeet:new RuleQuantity(5)-edge.DistanceFeet;
            return distance.Scale(nominal,5);
        }
        private SourceApproachMoveContext SourceApproachStepContext(Snapshot s,string actor,int x,int y)
        {
            var edge=SourceApproachEntryEdge(s,actor);if(edge==null)return null;
            var point=WorldPositionResolver.Position(s,actor);
            var distance=x==edge.FromX&&y==edge.FromY?edge.DistanceFeet:new RuleQuantity(5)-edge.DistanceFeet;
            return new SourceApproachMoveContext(point.X,point.Y,distance.Scale(StepCost(s,actor,x,y),5));
        }
        private static void SpendExactApproachMovement(Snapshot s,string actor,RuleQuantity cost)
        {
            if(!CampfireApproachProfile.IsSelected(s)||s.WorldSchedule==null||cost>RemainingMovement(s,actor))
                throw new ArgumentException("Invalid exact approach movement debit.");
            s.WorldIntervals=s.WorldIntervals.Select(x=>x.ActorId==actor?x.Spend(cost):x).ToArray();
            NativeExecutionCaptureV1.Record(s,actor,NativeExecutionEventKindV1.MovementFeet,cost);
        }
    }
}
#endif
