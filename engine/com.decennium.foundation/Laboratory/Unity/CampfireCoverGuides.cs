#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Text;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // Same collider-free mesh and draw order as the route. All grading and
        // pincer checks belong to the native party projection.
        private Snapshot laneState;
        private string laneActor;
        private long laneRevision;
        private CampfireTacticalLanes standingLanes,routeLanes,drawLanes;
        private CampfireTacticalLanes.Lane aimLane;
        private Vector2Int laneDestination;
        private string standingLegend,routeLegend,aimLegend;
        private readonly Vector3[] laneDirections=new Vector3[6];
        private readonly CombatCover[] laneGrades=new CombatCover[6];

        public int VisibleCoverGuideCount {get;private set;}
        public string CoverGuideSummary {get;private set;}="";
        public string CoverGuideMode {get;private set;}="";
        public Vector2Int CoverGuideCell {get;private set;}

        private void CacheStandingLanes()
        {
            if(laneState==view.Snapshot&&laneRevision==view.Revision&&laneActor==view.SelectedActor)return;
            laneState=view.Snapshot;laneRevision=view.Revision;laneActor=view.SelectedActor;
            standingLanes=CampfireTacticalLanes.Current(laneState,laneActor);
            standingLegend=LaneLegend(standingLanes);
            routeLanes=null;aimLane=null;
        }

        private string RouteProtectionHint()
        {
            if(!pointerRouteValid||pointerBudgetSteps<=0||pointerRoute.Count==0
                ||!CampfireTacticalProfile.IsSelected(view.Snapshot))return "";
            CacheStandingLanes();
            int funded=Mathf.Min(pointerBudgetSteps,pointerRoute.Count);
            var cell=pointerRoute[funded-1];
            if(routeLanes==null||laneDestination!=cell){
                laneDestination=cell;
                routeLanes=CampfireTacticalLanes.AtCell(laneState,laneActor,cell.x,cell.y);
                routeLegend=LaneLegend(routeLanes);
            }
            if(string.IsNullOrEmpty(routeLegend))return "";
            return (funded<pointerRoute.Count?"\nAt stop · ":"\n")+routeLegend;
        }

        private static string LaneLegend(CampfireTacticalLanes lanes,CampfireTacticalLanes.Lane focus=null)
        {
            if(lanes==null||lanes.Visible.Count==0)return "";
            var caption=new StringBuilder();
            int lineStart=0;
            void Group(string name,CombatCover? grade)
            {
                int start=caption.Length;
                for(int i=0;i<lanes.Visible.Count;i++){
                    var lane=lanes.Visible[i];
                    if(focus!=null&&lane!=focus)continue;
                    if(grade.HasValue?lane.Cover!=grade.Value:!lane.PossiblePincer)continue;
                    if(caption.Length==start)caption.Append(name).Append(" #");else caption.Append(',');
                    caption.Append(lane.Number);
                }
                if(start==0||caption.Length==start)return;
                if(!grade.HasValue||caption.Length-lineStart+3>23){
                    caption.Insert(start,'\n');lineStart=start+1;
                }else caption.Insert(start," · ");
            }
            Group("Half",CombatCover.Half);
            Group("3/4",CombatCover.ThreeQuarters);
            Group("Blocked",CombatCover.Total);
            Group("Open",CombatCover.None);
            Group("Pincer possible",null);
            return caption.ToString();
        }

        private void ResetCoverGuides()
        {
            drawLanes=null;VisibleCoverGuideCount=0;CoverGuideSummary=CoverGuideMode="";
            CoverGuideCell=default;
        }

        private bool PrepareCoverGuides(bool primary,bool aiming,bool route)
        {
            ResetCoverGuides();
            if(view.Snapshot==null||!CampfireTacticalProfile.IsSelected(view.Snapshot)||!view.CanIssueWorldIntent
                ||view.CombatLogOpen||navigation.Active||IsFollowingAttack)return false;
            CacheStandingLanes();
            if(standingLanes==null)return false;
            bool projected=route&&pointerRouteValid&&pointerRouteRevision==view.Revision
                &&pointerRouteActor==view.SelectedActor&&pointerRouteKind==view.TargetingKind
                &&pointerBudgetSteps>0&&pointerRoute.Count>0&&routeLanes!=null
                &&pointerRoute[Mathf.Min(pointerBudgetSteps,pointerRoute.Count)-1]==laneDestination;
            string target=primary&&!primaryApproach?primaryTarget.Id:
                aiming&&view.HasAim&&!view.HighlightApproach&&!view.IsGroundTargeting?view.AimedActor:null;
            var aimed=projected||target==null?null:standingLanes.Find(target);
            if(aimed!=aimLane){
                aimLane=aimed;
                if(aimed!=null)aimLegend=LaneLegend(standingLanes,aimed);
            }
            drawLanes=projected?routeLanes:standingLanes;
            if(drawLanes.Visible.Count==0)return false;
            CoverGuideMode=projected?"Route":aimed!=null?"Attack":"Selected";
            CoverGuideSummary=projected?routeLegend:aimed!=null?aimLegend:standingLegend;
            CoverGuideCell=projected?laneDestination:new Vector2Int(
                Mathf.RoundToInt((float)drawLanes.X.Numerator/drawLanes.X.Denominator),
                Mathf.RoundToInt((float)drawLanes.Y.Numerator/drawLanes.Y.Denominator));
            for(int i=0;i<drawLanes.Visible.Count;i++){
                var lane=drawLanes.Visible[i];
                if((aimed==null||aimed==lane)&&(lane.Cover!=CombatCover.None||lane.PossiblePincer))return true;
            }
            return false;
        }

        private void DrawCoverGuides(float width)
        {
            var from=Position(drawLanes.X,drawLanes.Y)+Vector3.up*.135f;
            for(int i=0;i<drawLanes.Visible.Count;i++){
                var lane=drawLanes.Visible[i];
                if(aimLane!=null&&aimLane!=lane)continue;
                var to=Position(lane.X,lane.Y)+Vector3.up*.135f;
                var direction=(to-from).normalized;
                if(direction.sqrMagnitude<.5f)continue;
                if(lane.PossiblePincer){
                    var side=Vector3.Cross(Vector3.up,direction)*.14f;
                    var tip=from+direction*.54f;
                    GuideBar(tip-side-direction*.17f,tip,width*1.25f,GuideGold);
                    GuideBar(tip+side-direction*.17f,tip,width*1.25f,GuideGold);
                }
                if(lane.Cover==CombatCover.None)continue;
                // Tight clusters share a mark only for the same protection.
                // The movement caption keeps every visible dwarf's number.
                bool duplicate=false;
                for(int j=0;j<VisibleCoverGuideCount;j++)
                    if(laneGrades[j]==lane.Cover&&Vector3.Dot(laneDirections[j],direction)>.89f)duplicate=true;
                if(duplicate)continue;
                laneDirections[VisibleCoverGuideCount]=direction;
                laneGrades[VisibleCoverGuideCount++]=lane.Cover;
                // On aim, mark the defender's near edge, clear of the reticle.
                if(aimLane!=null)DrawWard(to,-direction,1.31f,lane.Cover,width);
                else DrawWard(from,direction,.91f,lane.Cover,width);
            }
        }

        // A single angled rail, double rail, and crossed seal remain distinct
        // without colour. A dark keyline separates the marks from bright terrain.
        private void DrawWard(Vector3 center,Vector3 dir,float radius,CombatCover grade,float width)
        {
            var side=Vector3.Cross(Vector3.up,dir);
            var edge=center+dir*radius;
            var ink=new Color(.015f,.026f,.06f,.93f);
            bool blocked=grade==CombatCover.Total;
            bool strong=grade==CombatCover.ThreeQuarters;
            var tint=blocked?GuideBlocked:strong?GuideTeal:new Color(.48f,.77f,1f);
            float stroke=Mathf.Clamp(width*1.35f,.053f,.108f);
            for(int pass=0;pass<2;pass++){
                float w=stroke*(pass==0?1.88f:1);
                var color=pass==0?ink:tint;
                if(blocked){
                    var a=(side+dir)*.135f;var b=(side-dir)*.135f;
                    GuideBar(edge-a,edge+a,w,color);
                    GuideBar(edge-b,edge+b,w,color);
                    continue;
                }
                for(int row=0;row<(strong?2:1);row++){
                    var tip=edge+dir*(strong?(row==0?.09f:-.09f):0);
                    GuideBar(tip-side*.24f-dir*.08f,tip,w,color);
                    GuideBar(tip+side*.24f-dir*.08f,tip,w,color);
                }
            }
        }
    }
}
#endif
