#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Linq;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireAmbushView
    {
        private void WatchStagingHint(Snapshot s)
        {
            if(selected!=CampfireOverwatchProfile.OwnerId||!CampfireCoordinatedProfile.IsSelected(s)
                ||s.SourceApproach.Phase!=CampfireApproachPhase.Approach||s.SourceApproach.PendingActivity!=null
                ||s.WorldTraversals.Length!=0)return;
            if(CampfireCoordination.OverwatchPlan(s)!=null)
                approachHint.text="Overwatch set · First Bonus Action reserved. Moving clears the zone.";
            else if(options.Any(x=>x.Kind==CommandKind.PrepareOverwatch))
                approachHint.text="Position the Soldier, then prepare Overwatch before the ambush.";
        }

        private static string WatchReason(Snapshot s,OverwatchOfferRecord offer)
        {
            if(offer.MoveId==CampfireOverwatchProfile.EventReference(true,offer.CreatedRevision))return "Enemy attack";
            if(offer.MoveId==CampfireOverwatchProfile.EventReference(false,offer.CreatedRevision))return "Enemy revealed";
            var zone=s.OverwatchDesignations.Single(z=>z.Id==offer.DesignationId);
            var move=s.TacticalMoves.Single(x=>x.Id==offer.MoveId);
            return zone.Contains(move.FromX,move.FromY)?"Moved inside":"Entered zone";
        }

        private static string WatchPrompt(Snapshot s)
        {
            var pending=s.OverwatchOffers.SingleOrDefault(o=>o.Status==OverwatchOfferStatus.Pending);
            return pending!=null&&CampfireCoordinatedProfile.IsSelected(s)
                ?"Overwatch · "+WatchReason(s,pending):"Overwatch · Soldier";
        }

        private void WatchJournal(Snapshot before,Snapshot after)
        {
            if(!CampfireCoordinatedProfile.IsSelected(after))return;
            if(before.Encounter==null&&CampfireCoordination.OverwatchPlan(before)!=null){
                if(after.Encounter!=null)Log("Soldier · Overwatch active until turn two. First Bonus Action spent.");
                else if(CampfireCoordination.OverwatchPlan(after)==null&&after.WorldTraversals.Any(w=>w.ActorId==CampfireOverwatchProfile.OwnerId))
                    Log("Soldier moved · Overwatch plan cleared.");
            }
            foreach(var offer in after.OverwatchOffers)
                if(offer.CreatedRevision==after.Revision&&offer.Status==OverwatchOfferStatus.Pending)
                    Log("Overwatch · "+Name(offer.TargetId)+" · "+WatchReason(after,offer)+".");
        }
    }

    public sealed partial class CampfireTacticalWorld
    {
        private Snapshot watchState;
        private bool watchVisible,watchStaged;
        private Vector3 watchCenter;

        private static bool WatchAim(CommandKind? kind)
            =>kind==CommandKind.PrepareOverwatch||kind==CommandKind.DesignateOverwatch;

        // A committed plan stays visible when another companion moves. Read
        // history once per snapshot. The native offer and interval decide when
        // the watch is spent, independent of the position of animated bodies.
        private bool ShowWatchZone()
        {
            var s=view.Snapshot;
            if(s==null||!CampfireCoordinatedProfile.IsSelected(s))return false;
            if(s!=watchState){
                watchState=s;watchVisible=false;watchStaged=s.Encounter==null;
                if(watchStaged){
                    var plan=CampfireCoordination.OverwatchPlan(s);
                    if(plan?.Actor==CampfireOverwatchProfile.OwnerId){watchVisible=true;watchCenter=AimCenter(plan.Kind,plan.X,plan.Y);}
                }else if(s.InventoryCombat){
                    var zone=s.OverwatchDesignations.SingleOrDefault(z=>z.Status==OverwatchDesignationStatus.Active);
                    if(zone?.OwnerId==CampfireOverwatchProfile.OwnerId&&s.OverwatchIntervals.Any(i=>i.ActorId==zone.OwnerId&&i.LastRegularStart==zone.LastRegularStart
                        &&i.ShotStatus==OverwatchShotStatus.Available)){
                        watchVisible=true;watchCenter=AimCenter(CommandKind.DesignateOverwatch,zone.X0,zone.Y0);
                    }
                }
            }
            return watchVisible&&s.SourceWard?.ShieldPending!=true&&!(view.IsGroundTargeting&&view.HasAim);
        }

        private Transform watchLabel;

        // A committed zone belongs to the Soldier even on another companion's turn.
        // Keep the text on the world layer so it cannot intercept targeting clicks.
        private void PlaceWatchLabel(Vector3 center,Vector3 x,Vector3 z)
        {
            var camera=tacticalCamera;
            float scale=Mathf.Clamp(camera.pixelHeight/800f,.95f,1.5f);
            var offset=x;
            for(int i=0;i<4;i++){
                var point=camera.WorldToScreenPoint(center+offset);
                offset=i==0?z:i==1?-x:-z;
                if(point.z<=0||point.x<72*scale||point.x>camera.pixelWidth-72*scale
                    ||point.y<166*scale||point.y>camera.pixelHeight-120*scale)continue;
                point.y+=12*scale;
                bool occupied=false;
                foreach(var body in bodies.Values){
                    if(!body.Root.gameObject.activeInHierarchy)continue;
                    var feet=camera.WorldToScreenPoint(body.Root.position);
                    if(Mathf.Abs(feet.x-point.x)>82*scale||feet.y>point.y+10*scale)continue;
                    if(camera.WorldToScreenPoint(body.Root.position+Vector3.up*2.4f).y>=point.y-12*scale){
                        occupied=true;break;
                    }
                }
                if(occupied)continue;
                if(watchLabel==null){
                    watchLabel=new GameObject("Overwatch owner").transform;
                    watchLabel.SetParent(transform,false);
                    var shadow=CampfireCombatFeedback.Text(watchLabel,"Shadow",new Vector3(1,-1.4f,.1f),24,3);
                    var face=CampfireCombatFeedback.Text(watchLabel,"Owner",Vector3.zero,24,4);
                    shadow.text=face.text=CampfireAmbushView.Name(CampfireOverwatchProfile.OwnerId)+" · Overwatch";
                    shadow.color=new Color(.02f,.04f,.07f,.95f);
                    face.color=new Color(.74f,.91f,1f);
                }
                watchLabel.SetPositionAndRotation(camera.ScreenToWorldPoint(point),camera.transform.rotation);
                watchLabel.localScale=Vector3.one*(2*camera.orthographicSize*scale/camera.pixelHeight);
                watchLabel.gameObject.SetActive(true);
                return;
            }
            if(watchLabel!=null)watchLabel.gameObject.SetActive(false);
        }

        private void DrawWatchZone(float width)
        {
            var center=watchCenter+Vector3.up*.072f;
            float extent=AimExtent(CommandKind.DesignateOverwatch);
            var x=Vector3.right*extent;
            var z=Vector3.forward*extent;
            PlaceWatchLabel(center,x,z);
            var tint=GuideColor(CommandKind.DesignateOverwatch,null);
            GuideQuad(center-x-z,center-x+z,center+x+z,center+x-z,FadeGuide(tint,.055f));
            for(int side=0;side<4;side++){
                var corner=center+x+z;
                GuideBar(corner,corner-x*.27f,width*1.6f,tint);
                GuideBar(corner,corner-z*.27f,width*1.6f,tint);
                if(watchStaged){
                    for(int dash=1;dash<=5;dash++)
                        GuideBar(corner-x*(dash*.25f+.08f),corner-x*(dash*.25f+.22f),width,FadeGuide(tint,.72f));
                }else GuideBar(corner-x*.27f,corner-x*1.73f,width,FadeGuide(tint,.76f));
                var old=x;x=z;z=-old;
            }
        }
    }
}
#endif
