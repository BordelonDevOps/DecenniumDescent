#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;
using System.Numerics;

namespace Decennium.Foundation.Laboratory
{
    // Source133 retains exact interrupted poses. Legacy profiles keep their authored
    // integer-anchor geometry; this adapter does not move bodies or spend movement.
    internal static class SourceApproachSpatial
    {
        internal static RuleQuantity DistanceFeet(Snapshot s,string from,string to)
        {
            var a=WorldPositionResolver.Position(s,from);var b=WorldPositionResolver.Position(s,to);
            return DistanceFeet(a.X,a.Y,b.X,b.Y);
        }
        private static RuleQuantity DistanceFeet(RuleQuantity ax,RuleQuantity ay,RuleQuantity bx,RuleQuantity by)
        {
            RuleQuantity Difference(RuleQuantity a,RuleQuantity b)=>RuleQuantity.FromFraction(
                BigInteger.Abs((BigInteger)a.Numerator*b.Denominator-(BigInteger)b.Numerator*a.Denominator),
                (BigInteger)a.Denominator*b.Denominator);
            var dx=Difference(ax,bx);var dy=Difference(ay,by);
            return (dx>dy?dx:dy).Scale(5);
        }
        internal static bool Within(Snapshot s,ActorState from,ActorState to,long feet)
            =>CampfireApproachProfile.IsSelected(s)?DistanceFeet(s,from.Id,to.Id)<=new RuleQuantity(feet)
                :PlanarCombatGeometry.DistanceFeet(new CombatCell(from.X,from.Y),new CombatCell(to.X,to.Y))<=feet;
        internal static bool WithinCell(Snapshot s,ActorState from,int x,int y,long feet)
        {
            if(!CampfireApproachProfile.IsSelected(s))return PlanarCombatGeometry.DistanceFeet(
                new CombatCell(from.X,from.Y),new CombatCell(x,y))<=feet;
            if(x<0||y<0)return false;
            var a=WorldPositionResolver.Position(s,from.Id);
            return DistanceFeet(a.X,a.Y,new RuleQuantity(x),new RuleQuantity(y))<=new RuleQuantity(feet);
        }
        // Existing ranged resolution accepts whole feet and only compares integer
        // thresholds. Ceiling preserves every such comparison without rounding a pose.
        internal static long RequestDistanceFeet(Snapshot s,ActorState from,ActorState to)
        {
            if(!CampfireApproachProfile.IsSelected(s))return PlanarCombatGeometry.DistanceFeet(
                new CombatCell(from.X,from.Y),new CombatCell(to.X,to.Y));
            var distance=DistanceFeet(s,from.Id,to.Id);
            return checked((long)(((BigInteger)distance.Numerator+distance.Denominator-1)/distance.Denominator));
        }
        internal static bool Contains(Snapshot s,OverwatchDesignationRecord zone,string actor)
        {
            if(!CampfireApproachProfile.IsSelected(s)) {
                var body=s.Actors.Single(x=>x.Id==actor);return zone.Contains(body.X,body.Y);
            }
            var point=WorldPositionResolver.Position(s,actor);
            return ContainsPoint(zone,point.X,point.Y);
        }
        // Authored zone: three adjacent five-foot cells with integer cell centres.
        // Compare closed outer faces exactly, including the negative half at cell0.
        internal static bool ContainsPoint(OverwatchDesignationRecord zone,RuleQuantity x,RuleQuantity y)
            =>ContainsPoint(zone.X0,zone.Y0,x,y);
        internal static bool ContainsPoint(int x0,int y0,RuleQuantity x,RuleQuantity y)
        {
            bool Axis(RuleQuantity value,int minimum)=>
                (BigInteger)value.Numerator*2>=((BigInteger)minimum*2-1)*value.Denominator
                &&(BigInteger)value.Numerator*2<=((BigInteger)minimum*2+5)*value.Denominator;
            return Axis(x,x0)&&Axis(y,y0);
        }
        internal static (int X,int Y) DirectionAway(Snapshot s,string owner,string target)
        {
            var from=WorldPositionResolver.Position(s,owner);var to=WorldPositionResolver.Position(s,target);
            return (to.X.CompareTo(from.X),to.Y.CompareTo(from.Y));
        }
        internal static bool RetainedEntryPose(Snapshot s,WorldTraversalRecord edge)
            =>CampfireApproachProfile.IsSelected(s)&&s.InventoryCombat&&s.Encounter!=null
                &&s.SourceApproach?.Phase==CampfireApproachPhase.Combat&&edge.Status==WorldTraversalStatus.Suspended
                &&s.SourceApproach.Entry?.Traversals.Any(x=>x.ActorId==edge.ActorId&&x.StartedRevision==edge.StartedRevision
                    &&x.FromX==edge.FromX&&x.FromY==edge.FromY&&x.ToX==edge.ToX&&x.ToY==edge.ToY
                    &&x.DistanceFeet==edge.DistanceFeet&&x.Running==edge.Running)==true;
    }
}
#endif
