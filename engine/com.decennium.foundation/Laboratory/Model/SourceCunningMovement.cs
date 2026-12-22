#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlyClubAttackPolicy
    {
        // One payment and one chosen destination. Search the short half-Speed
        // radius on the same grid as ordinary movement. The endpoint must be
        // vacant, including traversal reservations. Occupancy is waived only
        // for intermediate, enemy-occupied cells.
        internal List<(int X,int Y)> CunningPath(Snapshot s,int x,int y)
        {
            const string actor=CampfireThiefValidation.Owner;
            if(!CampfireCoordinatedProfile.IsSelected(s)||WorldSpatialQueries.Occupied(s,actor,x,y)
                ||!CampfireApproachProfile.SupportsAnchor(x,y))return null;
            var body=s.Actors.Single(a=>a.Id==actor);
            if(body.X==x&&body.Y==y)return null;
            long budget=SourceThiefRules.CunningBudget(s);
            long Lower(int a,int b)=>5L*Math.Max(Math.Abs(x-a),Math.Abs(y-b));
            if(Lower(body.X,body.Y)>budget)return null;
            bool crawl=EffectiveProne(s,actor);
            var route=new List<(int X,int Y)>();
            List<(int X,int Y)> best=null;
            long limit=budget+1;
            var seen=new Dictionary<(int,int),long>();
            void Visit(int fromX,int fromY,long paid)
            {
                if(paid+Lower(fromX,fromY)>=limit)return;
                if(fromX==x&&fromY==y){best=route.ToList();limit=paid;return;}
                if(seen.TryGetValue((fromX,fromY),out long prior)&&prior<=paid)return;
                seen[(fromX,fromY)]=paid;
                // Prefer a direct line among equal-cost routes. Fixed neighbor
                // order breaks exact ties and never depends on visual facing.
                int dx=Math.Sign(x-fromX),dy=Math.Sign(y-fromY);
                for(int j=-1;j<9;j++){
                    int a=fromX+(j<0?dx:j%3-1),b=fromY+(j<0?dy:j/3-1);
                    if(j>=0&&(j==4||a==fromX+dx&&b==fromY+dy))continue;
                    if(paid+5+Lower(a,b)>=limit||!CampfireApproachProfile.SupportsAnchor(a,b))continue;
                    var step=WorldSpatialQueries.Step(s,actor,fromX,fromY,a,b,true,true,CampfireApproachProfile.SupportsAnchor);
                    if(step!=SpatialStepFailure.None&&(step!=SpatialStepFailure.Occupied
                        ||!s.Actors.Any(o=>o.X==a&&o.Y==b&&CampfireApproachProfile.Enemies.Contains(o.Id))
                        ||s.WorldTraversals.Any(t=>t.ActorId!=actor&&t.ToX==a&&t.ToY==b)))continue;
                    // Entering fire may drop the mover. Demand an explicit fire
                    // destination so we never auto-route into it or stop on a foe.
                    if(CampfireHazardProfile.IsCell(s,a,b)&&(a!=x||b!=y)
                        ||SourceCampfireHazardRules.EntryCapacity(s,actor,a,b)!=null
                        ||HuntingTrapValidation.BlocksGridMove(s,actor,a,b)
                        ||FrightenedRules.WillingStepFailureConstraintV1(s,actor,(new RuleQuantity(a),new RuleQuantity(b)))!=null)
                        continue;
                    long cost=PlaytestCombatBudgets.MovementCost(5,SharedDeclaredGeometry.TerrainAt(s,tactical,a,b),crawl);
                    route.Add((a,b));Visit(a,b,paid+cost);route.RemoveAt(route.Count-1);
                }
            }
            Visit(body.X,body.Y,0);
            return best;
        }

        internal void CommitCunningPath(Snapshot s,int x,int y)
        {
            var path=CunningPath(s,x,y)??throw new InvalidOperationException("Admitted Cunning Movement lost its route.");
            foreach(var point in path){
                BeginStep(s,CampfireThiefValidation.Owner,point.X,point.Y,TacticalMoveKind.CunningMovement);
                AdvanceTacticalFlow(s);
                // This source roster gives neither Press nor Overwatch to the
                // dwarves. Ordinary opportunity attacks alone are waived.
                if(s.TacticalMoves.Last().Status!=TacticalMoveStatus.Completed)
                    throw new InvalidOperationException("Admitted Cunning Movement lost a committed step.");
            }
        }
    }
}
#endif
