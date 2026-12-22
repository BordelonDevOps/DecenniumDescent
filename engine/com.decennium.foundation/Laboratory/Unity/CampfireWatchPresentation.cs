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
                    if(plan!=null){watchVisible=true;watchCenter=AimCenter(plan.Kind,plan.X,plan.Y);}
                }else if(s.InventoryCombat){
                    var zone=s.OverwatchDesignations.SingleOrDefault(z=>z.Status==OverwatchDesignationStatus.Active);
                    if(zone!=null&&s.OverwatchIntervals.Any(i=>i.ActorId==zone.OwnerId&&i.LastRegularStart==zone.LastRegularStart
                        &&i.ShotStatus==OverwatchShotStatus.Available)){
                        watchVisible=true;watchCenter=AimCenter(CommandKind.DesignateOverwatch,zone.X0,zone.Y0);
                    }
                }
            }
            return watchVisible&&!(view.IsGroundTargeting&&view.HasAim);
        }

        private void DrawWatchZone(float width)
        {
            var center=watchCenter+Vector3.up*.072f;
            float extent=AimExtent(CommandKind.DesignateOverwatch);
            var x=Vector3.right*extent;
            var z=Vector3.forward*extent;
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
