#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Party-visible geometry for the world display. This does not establish an
    /// attack, grant the hero sight through a companion, or reveal an observer's Hide result.</summary>
    public sealed class CampfireTacticalLanes
    {
        public sealed class Lane
        {
            public readonly string Enemy;
            public readonly int Number;
            public readonly RuleQuantity X,Y;
            public readonly CombatCover Cover;
            public readonly bool PossiblePincer;

            internal Lane(string enemy,int number,ObservationPoint origin,CombatCover cover,bool possible)
            {
                Enemy=enemy;Number=number;X=origin.X;Y=origin.Y;Cover=cover;PossiblePincer=possible;
            }
        }

        public readonly RuleQuantity X,Y;
        public readonly IReadOnlyList<Lane> Visible;
        public Lane Find(string enemy)
        {
            for(int i=0;i<Visible.Count;i++)if(Visible[i].Enemy==enemy)return Visible[i];
            return null;
        }

        public static CampfireTacticalLanes Current(Snapshot s,string actor)
            =>Available(s,actor)?new CampfireTacticalLanes(s,actor,ObservationGeometry.Position(s,actor)):null;

        public static CampfireTacticalLanes AtCell(Snapshot s,string actor,int x,int y)
            =>Available(s,actor)&&CampfireApproachProfile.SupportsAnchor(x,y)
                ?new CampfireTacticalLanes(s,actor,new ObservationPoint(new RuleQuantity(x),new RuleQuantity(y)),x,y):null;

        private static bool Available(Snapshot s,string actor)
            =>s!=null&&CampfireTacticalProfile.IsSelected(s)&&CampfireSourceScenario.Party.Contains(actor)
                &&CampfireApproachProfile.IsLocal(s,actor);

        private CampfireTacticalLanes(Snapshot s,string actor,ObservationPoint point,int? cellX=null,int cellY=0)
        {
            X=point.X;Y=point.Y;
            var lanes=new List<Lane>(CampfireSourceScenario.Enemies.Count);
            bool ranged=cellX.HasValue&&TestOnlySharedWorldPolicy.HasTacticalCrossbow(s,actor);
            for(int i=0;i<CampfireSourceScenario.Enemies.Count;i++){
                string enemy=CampfireSourceScenario.Enemies[i];
                // The move is hypothetical. Never acquire contacts from the proposed cell.
                if(!CampfireSourceScenario.Party.Any(observer=>ObservationRules.CanSee(s,observer,enemy)))continue;
                if(s.Lives.Single(l=>l.ActorId==enemy).Dead)continue;
                var origin=ObservationGeometry.Position(s,enemy);
                var cover=CampfireTacticalProfile.Cover(s,origin.X,origin.Y,X,Y);
                bool possible=cellX.HasValue&&cover!=CombatCover.Total
                    &&CampfirePositionRules.Potential(s,actor,enemy,ranged,cellX.Value,cellY);
                lanes.Add(new Lane(enemy,i+1,origin,cover,possible));
            }
            Visible=lanes.AsReadOnly();
        }
    }
}
#endif
