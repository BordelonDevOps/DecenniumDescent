#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    // Source133 keeps physical drops at the real retained pose. Legacy integer
    // fields remain the compatible anchor carrier, not a replacement position.
    internal static class SourceApproachGroundEquipment
    {
        internal static void Drop(Snapshot s,string actor,string item)
        {
            if(!CampfireApproachProfile.IsSelected(s))return;
            var point=WorldPositionResolver.Position(s,actor);
            var rows=s.SourceApproach.GroundPoses.Where(x=>x.ItemId!=item);
            if(point.X.Denominator!=1||point.Y.Denominator!=1)
                rows=rows.Append(new SourceApproachGroundPose(item,actor,s.Revision+1,s.RuleClock,point.X,point.Y));
            s.SourceApproach=s.SourceApproach.WithGroundPoses(rows);
        }
        internal static void PickUp(Snapshot s,string item)
        {
            if(CampfireApproachProfile.IsSelected(s))s.SourceApproach=s.SourceApproach.WithGroundPoses(s.SourceApproach.GroundPoses.Where(x=>x.ItemId!=item));
        }
        internal static bool WithinReach(Snapshot s,string actor,string item,int anchorX,int anchorY)
        {
            var position=WorldPositionResolver.Position(s,actor);
            var ground=s.SourceApproach.GroundPoses.SingleOrDefault(x=>x.ItemId==item);
            var x=ground?.X??new RuleQuantity(anchorX);var y=ground?.Y??new RuleQuantity(anchorY);
            var dx=position.X>=x?position.X-x:x-position.X;var dy=position.Y>=y?position.Y-y:y-position.Y;
            return dx+dy<=new RuleQuantity(1);
        }
    }
}
#endif
