#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Linq;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // These two read-only snapshots belong to one already committed visual.
        // Never enqueue a gameplay command or feed a displayed value to the engine.
        private Snapshot impactBefore,impactAfter;
        private string impactActor;
        private const float MeleeContact=.245f,InterposeContact=.36f;
        private float impactAt;
        private bool playerFramed;
        private bool shotInFlight,shieldBlock;
        private bool IsFollowingAttack=>impactAfter!=null;
        private bool AutoCamera=>IsWaystation&&view.FollowAction;
        private void ManualCamera()
        {
            if(!IsWaystation)return;
            if(view.FollowAction){
                // Take over from what the player sees, even halfway through an
                // exchange. Discard the old destination as well as its inertia.
                StopCameraEase();
                view.SetCameraFollow(false);
            }
            playerFramed=true;
            HoldCameraAim();
            cameraInputFrame=Time.frameCount;
        }
        private void ForgetStrike()
        {
            impactBefore=null;impactAfter=null;impactActor=null;shotInFlight=shieldBlock=false;
            if(view!=null){view.FrontlineImpactTarget=null;view.InterposingActor=null;view.PendingVitals=null;}
        }
        private void ReleaseStrike()
        {
            if(!IsFollowingAttack)return;
            var before=impactBefore;var after=impactAfter;var target=impactActor;
            bool blocked=shieldBlock;
            string protector=blocked?target:view.InterposingActor;
            ForgetStrike();
            if(view.Snapshot!=null&&view.Snapshot.Revision>=after.Revision){
                Synchronize(view.Snapshot);
                view.RevealImpact(target,after);
            }
            combatFeedback?.Record(before,after);
            if(protector!=null&&bodies.TryGetValue(protector,out var guard)&&guard.Root.gameObject.activeInHierarchy
                &&characterMotion.TryGetValue(guard,out var motion)&&motion.TryShieldPoint(out var contact)){
                if(blocked)motion.BlockContactAt=Time.realtimeSinceStartup;
                StartImpact(contact);
                PlayCue(shieldSound,.42f);
                return;
            }
            if(bodies.TryGetValue(target,out var body)&&body.Root.gameObject.activeInHierarchy){
                var life=after.Lives.Single(x=>x.ActorId==target);
                var previous=before.Lives.Single(x=>x.ActorId==target);
                bool struck=life.Hp<previous.Hp||life.TemporaryHp<previous.TemporaryHp;
                if(struck)StartImpact(body.Root.position+Vector3.up*1.15f);
                PlayCue(struck?impactSound:swishSound,struck?.38f:.18f);
            }
        }
        private void PresentCommit(Snapshot before,Snapshot after)
        {
            RecordBolts(before,after);
            if(before==null||after==null||!CampfireCompletionProfile.IsSelected(after)){
                combatFeedback?.Record(before,after);return;
            }
            // During staging keep a flank that walks out of the usable viewport
            // in frame, unless the player has taken manual camera control.
            if(AutoCamera&&CampfireScoutedProfile.Staging(after)&&after.WorldTraversals.Length==0
                &&before.WorldTraversals.Length>0&&TryPresentedPosition(after,before.WorldTraversals[0].ActorId,out var staged)
                &&!OnStage(staged))KeepStagingInView(staged);
            var shot=bolts.FirstOrDefault(b=>b.Pending&&b.Line.gameObject.activeSelf);
            var swing=after.MeleeAttacks.FirstOrDefault(a=>!a.Pending&&a.ResolvedRevision==after.Revision
                &&!before.MeleeAttacks.Any(old=>old.Id==a.Id&&!old.Pending));
            string target=shot?.Target??swing?.TargetId;
            string actor=shot?.Attacker??swing?.AttackerId;
            // A fast End Turn is independent of the preceding visual. Keep the
            // outstanding flight alive, never reveal an endpoint that left sight.
            if(IsFollowingAttack&&!CanDisplayActor(after,impactActor))ForgetStrike();
            if(PresentOffer(after,false))return;
            if(target!=null&&actor!=null&&TryPresentedPosition(after,target,out var b)&&TryPresentedPosition(after,actor,out var a)){
                if(IsFollowingAttack){
                    foreach(var old in bolts)if(!old.Pending&&old.Target==impactActor)old.Line.gameObject.SetActive(false);
                    ReleaseStrike();
                }
                impactBefore=before;impactAfter=after;impactActor=target;shotInFlight=shot!=null;
                view.FrontlineImpactTarget=target;view.PendingVitals=before;
                impactAt=Time.realtimeSinceStartup+MeleeContact;
                var answer=after.SourceProtective?.Last;
                if(swing!=null&&answer?.Offer.AttackId==swing.Id){
                    PlayInterpose(after,answer.Accepted&&answer.Transferred>0,actor,a,b);
                    return;
                }
                // React to a visible swing, before its outcome is presented. The
                // same wind-up plays for a hit or a miss, regardless of Follow.
                if(!shotInFlight&&target==CampfireSourceRosterContent.Paladin&&CampfireGuardianProfile.IsSelected(after)
                    &&bodies.TryGetValue(target,out var defender)&&defender.Hp>0
                    &&characterMotion.TryGetValue(defender,out var pose)){
                    shieldBlock=CampfireAmbushView.VisibleShieldBlock(before,after,swing);
                    pose.IncomingAt=impactAt;pose.BlockContactAt=0;
                    if((a-b).sqrMagnitude>.001f)defender.Bearing=Quaternion.LookRotation(a-b);
                }
                if(!shotInFlight)PlayCue(swishSound,.18f);
                if(AutoCamera)FrameExchange(a,b,shotInFlight);
            }else{
                combatFeedback?.Record(before,after);
                string next=after.Encounter?.CurrentActor;
                bool stepping=next!=null&&before.Encounter?.CurrentActor==next&&
                    after.Actors.Any(x=>x.Id==next&&before.Actors.Any(y=>y.Id==next&&(x.X!=y.X||x.Y!=y.Y)));
                if(!IsFollowingAttack&&next!=null&&AutoCamera&&(before.Encounter?.CurrentActor!=next||stepping)&&
                    TryPresentedPosition(after,next,out var point)&&after.Lives.Any(l=>l.ActorId==next&&l.Hp>0&&!l.Dead)){
                    // Detection can precede party sight by a step. Introduce the
                    // field when opponents actually enter view, even mid-turn.
                    if(FollowParty(after))FramePartyActor(after,point);
                    else if(before.Encounter==null||(!HasVisibleEnemy(before)&&HasVisibleEnemy(after)))FrameEngagement(after,false);
                    else if(!stepping&&CampfireCommanderProfile.IsSelected(after)){
                        // A firing turn needs a readable lane, not a second Camp overview.
                        if(next==CampfireSourceRosterContent.Soldier||zoom>TurnSize+.01f||!FitsTurn(point))
                            FrameActive(after,next,point);
                    }
                    else if(!OnStage(point))FrameActive(after,next,point);
                    else if(stepping&&zoom>5.5f)FrameActive(after,next,point,true);
                }
            }
        }

        private bool PresentOffer(Snapshot s,bool replacement)
        {
            // A choice has been offered, with no decision or contact yet.
            if(s.SourceWard?.ShieldPending==true){
                if(!TryPresentedPosition(s,s.SourceWard.PendingAttacker,out var source)
                    ||!TryPresentedPosition(s,s.SourceWard.PendingTarget,out var target))return false;
                if(bodies.TryGetValue(s.SourceWard.PendingAttacker,out var caster)&&(target-source).sqrMagnitude>.001f){
                    caster.Bearing=Quaternion.LookRotation(target-source);
                    if(replacement)caster.Root.rotation=caster.Bearing;
                }
                if(AutoCamera)FrameExchange(source,target,false);
                return true;
            }
            var pending=s.SourceProtective?.Pending;
            if(pending==null||!TryPresentedPosition(s,pending.AttackerId,out var foe)
                ||!TryPresentedPosition(s,pending.TargetId,out var ally))return false;
            if(bodies.TryGetValue(pending.AttackerId,out var attacker)&&(ally-foe).sqrMagnitude>.001f){
                attacker.Bearing=Quaternion.LookRotation(ally-foe);
                if(replacement)attacker.Root.rotation=attacker.Bearing;
            }
            if(AutoCamera)FrameProtection(s,foe,ally);
            return true;
        }

        private void FrameProtection(Snapshot s,Vector3 foe,Vector3 ally)
        {
            var rotation=Quaternion.Euler(ApproachCameraPitch,yaw,0);
            var inverse=Quaternion.Inverse(rotation);
            var bounds=new Bounds(inverse*ally,Vector3.zero);
            bounds.Encapsulate(inverse*foe);
            if(TryPresentedPosition(s,CampfireSourceRosterContent.Paladin,out var p))bounds.Encapsulate(inverse*p);
            if(FollowParty(s)){FramePartyAction(s,rotation,bounds);return;}
            FrameBounds(rotation,bounds,false,true);
        }

        // The resolved blow and its protection share one contact time, including
        // after loading a pending choice. The root positions stay on their cells.
        private void PlayInterpose(Snapshot s,bool paid,string attacker,Vector3 foe,Vector3 ally)
        {
            const string paladin=CampfireSourceRosterContent.Paladin;
            Vector3 toward=ally;
            if(paid&&TryPresentedPosition(s,paladin,out var p)&&bodies.TryGetValue(paladin,out var defender)){
                view.InterposingActor=paladin;
                impactAt=Time.realtimeSinceStartup+InterposeContact;
                // Put the left shoulder in the lane between hammer and ally.
                var lane=Vector3.Lerp(foe,ally,.38f)-p;
                if(lane.sqrMagnitude<.001f)lane=ally-p;
                if(lane.sqrMagnitude>.001f){
                    defender.Bearing=Quaternion.LookRotation(lane)*Quaternion.Euler(0,22,0);
                    toward=p+lane.normalized*1.08f;
                }
                defender.ActionAnimation="Interpose";defender.ActionPending=false;
                defender.ActionUntil=impactAt-InterposeContact+.85f;
            }
            if(bodies.TryGetValue(attacker,out var striker)){
                if((toward-foe).sqrMagnitude>.001f)striker.Bearing=Quaternion.LookRotation(toward-foe);
                striker.ActionAnimation="ReleaseBlow";striker.ActionPending=false;
                striker.ActionUntil=impactAt-MeleeContact+.85f;
            }
            PlayCue(swishSound,.18f);
            if(AutoCamera)FrameProtection(s,foe,ally);
        }
        // Frame the briefing positions only for the selected scouted setup.
        // Other approaches still frame the party and the fire alone.
        private float openingAspect;
        private void FrameApproach(Snapshot s)
        {
            openingAspect=tacticalCamera.aspect;
            yaw=-47;
            if(CampfireScoutedProfile.Staging(s)){FitCampsite(s);return;}
            var turn=Quaternion.Euler(ApproachCameraPitch,yaw,0);
            var inverse=Quaternion.Inverse(turn);
            var point=Position(CampfireApproachProfile.FireX(s),CampfireApproachProfile.FireY(s));
            var bounds=new Bounds(inverse*point,Vector3.zero);
            foreach(string id in CampfireSourceScenario.Party)bounds.Encapsulate(inverse*Position(s,id));
            // Keep both the known fire and the entire party in view. A more
            // side-on bearing uses the horizontal space above the command deck.
            bounds.Expand(new Vector3(3.5f,2.7f,0));
            zoom=Mathf.Clamp(Mathf.Max(bounds.size.x/(1.86f*tacticalCamera.aspect),bounds.size.y/1.40f),4.85f,16f);
            var center=turn*(bounds.center+Vector3.up*.64f);
            var forward=turn*Vector3.forward;
            focus=center+forward*((.3f-center.y)/forward.y);
            ClampFocus();
        }

        private Quaternion InitialBearing(Snapshot s,string actor,Vector3 origin,int index)
        {
            if(!CampfireCompletionProfile.IsSelected(s))return Quaternion.identity;
            var look=Position(CampfireApproachProfile.FireX(s),CampfireApproachProfile.FireY(s));
            bool friend=CampfireSourceScenario.Party.Contains(actor);
            if(s.Encounter!=null){
                float nearest=float.MaxValue;
                foreach(string other in friend?CampfireSourceScenario.Enemies:CampfireSourceScenario.Party){
                    if(!s.Lives.Any(l=>l.ActorId==other&&l.Hp>0&&!l.Dead)||!TryPresentedPosition(s,other,out var pos))continue;
                    if((pos-origin).sqrMagnitude<nearest){nearest=(pos-origin).sqrMagnitude;look=pos;}
                }
            }
            var d=look-origin;
            return d.sqrMagnitude<.001f?Quaternion.identity:Quaternion.LookRotation(d)*Quaternion.Euler(0,(index%3-1)*9,0);
        }
        private void KeepStagingInView(Vector3 point)
        {
            // A clicked destination near the dock does not need a new overview.
            // Ease only the clipped distance, keeping zoom and bearing intact.
            var v=tacticalCamera.WorldToViewportPoint(point+Vector3.up*.8f);
            float dx=v.x-Mathf.Clamp(v.x,.085f,.915f);
            float dy=v.y-Mathf.Clamp(v.y,.29f,.81f);
            if(dx==0&&dy==0)return;
            var axis=Quaternion.Euler(0,displayedYaw,0);
            focus=displayedFocus+axis*new Vector3(dx*tacticalCamera.aspect,0,
                dy/Mathf.Sin(ApproachCameraPitch*Mathf.Deg2Rad))*(2*displayedZoom);
            ClampFocus();
        }

        private bool OnStage(Vector3 point)
        {
            var v=tacticalCamera.WorldToViewportPoint(point+Vector3.up*.8f);
            return v.x>.12f&&v.x<.88f&&v.y>.36f&&v.y<.76f;
        }

        private static bool HasVisibleEnemy(Snapshot s)
            =>CampfireSourceScenario.Enemies.Any(enemy=>CanDisplayActor(s,enemy)&&s.Lives.Any(l=>l.ActorId==enemy&&l.Hp>0&&!l.Dead));
        // Restore has no prior camera continuity to preserve. During live play
        // retain the player's bearing, even after the manual grace period ends.
        private void FrameVisibleField(Snapshot s)=>FrameEngagement(s,true);
        private void FrameEngagement(Snapshot s,bool restored)
        {
            if(!HasVisibleEnemy(s))return;
            string active=s.Encounter?.CurrentActor;
            if(!CampfireCommanderProfile.IsSelected(s)){FitCampsite(s);return;}
            if(!s.Lives.Any(l=>l.ActorId==active&&l.Hp>0&&!l.Dead)||!TryPresentedPosition(s,active,out var hero))return;
            if(FollowParty(s)){FramePartyActor(s,hero);return;}
            if(!CampfireSourceScenario.Party.Contains(active)){FrameActive(s,active,hero);return;}

            // Camp still gives a full overview. On a hero turn fit the acting
            // figure and every currently presented living foe, so a companion
            // at the entry point cannot shrink the fight to a distant map.
            var visible=new Vector3[CampfireSourceScenario.Enemies.Count];
            int count=0;
            foreach(string id in CampfireSourceScenario.Enemies){
                if(TryPresentedPosition(s,id,out var point)&&s.Lives.Any(l=>l.ActorId==id&&l.Hp>0&&!l.Dead))
                    visible[count++]=point;
            }
            if(count==0){FitCampsite(s);return;}
            Bounds Project(float bearing)
            {
                var inverse=Quaternion.Inverse(Quaternion.Euler(ApproachCameraPitch,bearing,0));
                var frame=new Bounds(inverse*hero,Vector3.zero);
                for(int i=0;i<count;i++)frame.Encapsulate(inverse*visible[i]);
                return frame;
            }
            var bounds=Project(yaw);
            if(!restored&&CombatSize(bounds)>TurnSize){FrameActive(s,active,hero);return;}
            if(restored){
                // A long shot across the narrow axis of the viewport wastes
                // most of the screen. Minimize required zoom once on load.
                float original=yaw,best=CombatSize(bounds);
                for(int step=1;step<=6;step++){
                    for(int sign=-1;sign<=1;sign+=2){
                        float bearing=original+sign*step*15;
                        var candidate=Project(bearing);
                        float size=CombatSize(candidate);
                        if(size>=best-.08f)continue;
                        best=size;yaw=bearing;bounds=candidate;
                    }
                }
            }
            FrameBounds(Quaternion.Euler(ApproachCameraPitch,yaw,0),bounds,true);
        }
        private const float TurnSize=6.35f;
        private float CombatBottom=>Mathf.Clamp(188f/Mathf.Max(1,tacticalCamera.pixelHeight),.22f,.34f);
        private float CombatTop=>Mathf.Clamp(1-108f/Mathf.Max(1,tacticalCamera.pixelHeight),.79f,.86f);
        private float CombatDock=>Mathf.Lerp(.32f,.24f,Mathf.InverseLerp(540,900,tacticalCamera.pixelHeight));
        private const float FormationMargin=1.35f,FormationFeet=.66f,FormationHead=2.14f;
        private float CombatSize(Bounds frame)=>Mathf.Max((frame.size.x+2*FormationMargin)/(1.8f*tacticalCamera.aspect),
            (frame.size.y+FormationFeet+FormationHead)/(2*(CombatTop-CombatBottom)));
        // Test the destination of the ongoing ease. Sampling the moving camera
        // here makes consecutive action/response records chase each other.
        private bool FitsTurn(Vector3 point)
        {
            var local=Quaternion.Inverse(Quaternion.Euler(ApproachCameraPitch,yaw,0))*(point-focus);
            return Mathf.Abs(local.x)+FormationMargin<=zoom*.9f*tacticalCamera.aspect+.01f
                &&local.y-FormationFeet>=zoom*(2*CombatBottom-1-CombatDock)-.01f
                &&local.y+FormationHead<=zoom*(2*CombatTop-1-CombatDock)+.01f;
        }
        private bool FollowParty(Snapshot s)=>view.AutoPartyEnabled&&s?.Encounter!=null&&CampfireCommanderProfile.IsSelected(s);
        private void FramePartyActor(Snapshot s,Vector3 point)
        {
            var rotation=Quaternion.Euler(ApproachCameraPitch,yaw,0);
            FramePartyAction(s,rotation,new Bounds(Quaternion.Inverse(rotation)*point,Vector3.zero));
        }
        // Hold one composition across turns, attacks and reactions. The visible
        // action endpoints are required, even for a long shot or a downed ally.
        // Only add other figures while the fight remains readable.
        private void FramePartyAction(Snapshot s,Quaternion rotation,Bounds action)
        {
            const float contextLimit=10f;
            var inverse=Quaternion.Inverse(rotation);
            // Automation needs room for the turn strip above and the recent
            // event and controls below, without reserving a targeting prompt.
            float height=Mathf.Max(1,tacticalCamera.pixelHeight);
            float bottom=Mathf.Clamp(212f/height,.22f,.35f),top=Mathf.Clamp(1-84f/height,.82f,.88f);
            float halfWidth=.9f*tacticalCamera.aspect;
            float Size(Bounds b)=>Mathf.Max((b.size.x+2*FormationMargin)/(2*halfWidth),
                (b.size.y+FormationFeet+FormationHead)/(2*(top-bottom)));
            var nearby=new System.Collections.Generic.List<Vector3>(CampfireApproachProfile.Actors.Count);
            foreach(string id in CampfireApproachProfile.Actors){
                if(TryPresentedPosition(s,id,out var p)&&s.Lives.Any(l=>l.ActorId==id&&l.Hp>0&&!l.Dead))
                    nearby.Add(inverse*p);
            }
            var frame=action;
            foreach(var p in nearby.OrderBy(p=>action.SqrDistance(p))){
                var wider=frame;
                wider.Encapsulate(p);
                if(Size(wider)<=contextLimit)frame=wider;
            }
            // Leave room for a step and hold the wider view through small
            // changes in spread. Never reset the ongoing camera ease.
            float size=Mathf.Clamp(Size(frame)+.12f,5.55f,25f);
            zoom=Mathf.Clamp(Mathf.Min(zoom,contextLimit),size,size+.95f);
            var center=inverse*focus;
            float reach=zoom*halfWidth-FormationMargin;
            center.x=Mathf.Clamp(center.x,frame.max.x-reach,frame.min.x+reach);
            center.y=Mathf.Clamp(center.y,frame.max.y+FormationHead-zoom*(2*top-1-CombatDock),
                frame.min.y-FormationFeet-zoom*(2*bottom-1-CombatDock));
            var target=rotation*center;
            var forward=rotation*Vector3.forward;
            focus=target+forward*((.3f-target.y)/forward.y);
            ClampFocus();
        }
        // A ranged turn needs the whole nearby firing lane. Start with the
        // nearest threat and keep a remote outlier from shrinking the camp.
        private bool FrameSoldierLane(Snapshot s,Vector3 point)
        {
            const float laneLimit=8.9f;
            var rotation=Quaternion.Euler(ApproachCameraPitch,yaw,0);
            var inverse=Quaternion.Inverse(rotation);
            var frame=new Bounds(inverse*point,Vector3.zero);
            bool fits=zoom<=laneLimit+.01f&&FitsTurn(point),found=false;
            var threats=new System.Collections.Generic.List<Vector3>(CampfireSourceScenario.Enemies.Count);
            foreach(string id in CampfireSourceScenario.Enemies){
                if(TryPresentedPosition(s,id,out var pos)&&s.Lives.Any(l=>l.ActorId==id&&l.Hp>0&&!l.Dead))
                    threats.Add(pos);
            }
            foreach(var pos in threats.OrderBy(p=>(p-point).sqrMagnitude)){
                var next=frame;
                next.Encapsulate(inverse*pos);
                if(CombatSize(next)>laneLimit)continue;
                frame=next;found=true;fits&=FitsTurn(pos);
            }
            if(found&&!fits)FrameBounds(rotation,frame,true);
            return found;
        }
        private void FrameActive(Snapshot s,string actor,Vector3 point,bool approach=false)
        {
            if(actor==CampfireSourceRosterContent.Soldier&&!view.AutoPartyEnabled&&
                CampfireCommanderProfile.IsSelected(s)&&FrameSoldierLane(s,point))return;
            bool hero=CampfireSourceScenario.Party.Contains(actor);
            float best=float.MaxValue;Vector3 nearest=point;
            foreach(string id in hero?CampfireSourceScenario.Enemies:CampfireSourceScenario.Party){
                if(!TryPresentedPosition(s,id,out var pos)||!s.Lives.Any(l=>l.ActorId==id&&l.Hp>0&&!l.Dead))continue;
                float distance=(pos-point).sqrMagnitude;
                if(distance<best){best=distance;nearest=pos;}
            }
            // Start the move into a close exchange on visible approach. Never
            // read a queued path, future target, or unobserved opponent.
            if(approach&&best>Cell*Cell*6.25f)return;
            if(CampfireCommanderProfile.IsSelected(s)){
                // Keep lead room toward the nearest visible threat. When the
                // player is aiming the crossbow, keep that foe clickable too.
                var inverse=Quaternion.Inverse(Quaternion.Euler(ApproachCameraPitch,yaw,0));
                var spread=inverse*(nearest-point);
                float width=TurnSize*1.8f*tacticalCamera.aspect-2*FormationMargin;
                float height=TurnSize*2*(CombatTop-CombatBottom)-FormationFeet-FormationHead;
                float fit=Mathf.Max(Mathf.Abs(spread.x)/Mathf.Max(.01f,width),Mathf.Abs(spread.y)/height);
                if(fit>1)
                    nearest=Vector3.Lerp(point,nearest,1/fit);
                FrameExchange(point,nearest,true);
            }
            else if(best<float.MaxValue)FrameExchange(point,nearest,true);
            else {focus=point+Vector3.up*.3f;ClampFocus();}
        }
        private void FrameExchange(Vector3 from,Vector3 to,bool ranged)
        {
            var rotation=Quaternion.Euler(ApproachCameraPitch,yaw,0);
            var inverse=Quaternion.Inverse(rotation);
            var bounds=new Bounds(inverse*from,Vector3.zero);
            bounds.Encapsulate(inverse*to);
            if(FollowParty(view.Snapshot)){FramePartyAction(view.Snapshot,rotation,bounds);return;}
            if(CampfireCommanderProfile.IsSelected(view.Snapshot)){
                if(zoom<=TurnSize+.01f&&FitsTurn(from)&&FitsTurn(to))return;
                // Keep adjacent opponents' heads and rings in shot when the
                // exchange can include them without losing the close view.
                foreach(string id in CampfireSourceScenario.Enemies){
                    if(!TryPresentedPosition(view.Snapshot,id,out var enemy)
                        ||!view.Snapshot.Lives.Any(l=>l.ActorId==id&&l.Hp>0&&!l.Dead))continue;
                    var wider=bounds;
                    wider.Encapsulate(inverse*enemy);
                    if(CombatSize(wider)<=5.6f)bounds=wider;
                }
            }
            FrameBounds(rotation,bounds,ranged);
        }

        // A healer and their patient can be separated by most of the viewport.
        // Fit only the committed, presented recipients. Preserve an already
        // readable shot so successive abilities don't tug at the camera.
        private void FrameSupportAction(Command command,Vector3 from)
        {
            var kind=command.Kind;
            bool party=FollowParty(view.Snapshot);
            if(party&&!TryPresentedPosition(view.Snapshot,command.Actor,out from))return;
            if(kind==CommandKind.UseProtectiveStance||kind==CommandKind.TakeGuard){
                if(party){FramePartyActor(view.Snapshot,from);return;}
                FrameActive(view.Snapshot,command.Actor,from);
                return;
            }
            if(!CampfireAmbushView.WardTargeted(kind)&&kind!=CommandKind.UseHealingRite&&kind!=CommandKind.UseTraumaResponse
                &&kind!=CommandKind.UseRighteousChallenge
                &&!(party&&(kind==CommandKind.UseLayOnHands||kind==CommandKind.UseDivineSmite))
                &&kind!=CommandKind.UseBolsteringPresence&&kind!=CommandKind.UseDivineInvocation)return;
            var rotation=Quaternion.Euler(ApproachCameraPitch,yaw,0);
            var inverse=Quaternion.Inverse(rotation);
            var bounds=new Bounds(inverse*from,Vector3.zero);
            bool reframe=!FitsTurn(from)||zoom>TurnSize+.01f;
            void Include(string actor)
            {
                if(!TryPresentedPosition(view.Snapshot,actor,out var p))return;
                reframe|=!FitsTurn(p);
                bounds.Encapsulate(inverse*p);
            }
            if(kind==CommandKind.UseBolsteringPresence){
                foreach(string id in CampfireGuardianProfile.Recipients(command.X))Include(id);
            }else if(kind==CommandKind.UseDivineInvocation){
                foreach(string id in command.DivineInvocation.TargetIds)Include(id);
            }else Include(command.Target);
            if(party)FramePartyAction(view.Snapshot,rotation,bounds);
            else if(reframe)FrameBounds(rotation,bounds,false);
        }

        private void FrameBounds(Quaternion rotation,Bounds bounds,bool ranged,bool protection=false)
        {
            bool combat=!protection&&CampfireCommanderProfile.IsSelected(view.Snapshot);
            float lower=protection?.46f:combat?FormationFeet:.74f,upper=protection?2.04f:combat?FormationHead:2.58f;
            bounds.SetMinMax(bounds.min-new Vector3(FormationMargin,lower,0),bounds.max+new Vector3(FormationMargin,upper,0));
            float bottom=combat?CombatBottom:.29f,top=combat?CombatTop:.86f;
            // Keep both the launch and the contact above the action bar.
            zoom=Mathf.Clamp(Mathf.Max(bounds.size.x/(1.8f*tacticalCamera.aspect),bounds.size.y/(2*(top-bottom))),protection?3.35f:ranged?4.5f:4.15f,25f);
            var center=rotation*(bounds.center+Vector3.up*(zoom*(1+CombatDock-top-bottom)));
            var forward=rotation*Vector3.forward;
            focus=center+forward*((.3f-center.y)/forward.y);
            ClampFocus();
        }

        private Vector3 BoltOrigin(BoltVisual bolt)
        {
            if(bodies.TryGetValue(bolt.Attacker,out var body)){
                var prop=body.Renderers.FirstOrDefault(r=>r!=null&&r.enabled&&r.name.EndsWith("_HeldWeapon",System.StringComparison.Ordinal));
                if(prop!=null){
                    Vector3 center=prop.bounds.center;
                    if((center-body.Root.position).sqrMagnitude<6.25f&&center.y>.42f)
                        return center+(bolt.End-center).normalized*.28f;
                }
                var hand=body.Visual.GetComponentsInChildren<Transform>().FirstOrDefault(p=>p.name=="Hand.R");
                if(hand!=null)return hand.position+(bolt.End-hand.position).normalized*.38f;
            }
            return bolt.Start;
        }

        // Short procedural cues. Fixed private noise, no draws on the gameplay stream.
        private AudioSource effects;
        private AudioClip releaseSound,impactSound,swishSound,shieldSound;
        private void BuildCampAudio()
        {
            effects=gameObject.AddComponent<AudioSource>();
            effects.playOnAwake=false;effects.spatialBlend=0;
            releaseSound=MakeCue("Release",0,.245f);
            impactSound=MakeCue("Impact",1,.34f);
            swishSound=MakeCue("Swing",2,.22f);
            shieldSound=MakeCue("Shield",3,.38f);
        }
        private static AudioClip MakeCue(string name,int mode,float length)
        {
            const int hz=24000;
            float[] data=new float[(int)(hz*length)];
            var noise=new System.Random(811+mode);
            float bass=0,air=0;
            for(int i=0;i<data.Length;i++){
                float t=i/(float)hz;
                float n=(float)noise.NextDouble()*2-1;
                bass+=(n-bass)*.092f;air+=(n-air)*.53f;
                float tone=mode==0?
                    .57f*Mathf.Sin(6.283185f*t*(410-645*t))*Mathf.Exp(-32*t)+air*Mathf.Exp(-44*t):
                    mode==1?.55f*Mathf.Sin(6.283185f*t*(114-128*t))*Mathf.Exp(-19*t)+
                    (bass+air*.54f)*Mathf.Exp(-19*t)+.19f*Mathf.Sin(10631*t)*Mathf.Exp(-30*t):
                    mode==2?(air-bass)*Mathf.Pow(Mathf.Sin(Mathf.PI*t/length),3):
                    (.71f*air+.52f*Mathf.Sin(967*t))*Mathf.Exp(-31*t)
                        +(.29f*Mathf.Sin(3642*t)+.17f*Mathf.Sin(5894*t)+.13f*Mathf.Sin(12091*t))*Mathf.Exp(-12*t);
                data[i]=Mathf.Clamp(tone,-.97f,.97f)*Mathf.Min(1,t*1800)*Mathf.Min(1,(length-t)*48);
            }
            var clip=AudioClip.Create(name,data.Length,1,hz,false);clip.SetData(data,0);return clip;
        }
        private void PlayCue(AudioClip clip,float level){if(effects!=null&&clip!=null&&effects.isActiveAndEnabled)effects.PlayOneShot(clip,level);}
        private void DisposeCampAudio()
        {
            if(releaseSound!=null)Destroy(releaseSound);
            if(impactSound!=null)Destroy(impactSound);
            if(swishSound!=null)Destroy(swishSound);
            if(shieldSound!=null)Destroy(shieldSound);
        }

        private LineRenderer[] contactRays;
        private Vector3 contactPoint;
        private float contactStart;
        private void StartImpact(Vector3 point)
        {
            if(contactRays==null){
                contactRays=new LineRenderer[9];
                var mat=Material("Strike flecks",Color.white,true);
                for(int i=0;i<contactRays.Length;i++){
                    var ray=Line("Impact spark",Vector3.zero,Vector3.zero,mat,.04f);
                    ray.startWidth=.043f;ray.endWidth=.006f;ray.numCapVertices=2;
                    contactRays[i]=ray;
                }
            }
            contactPoint=point;contactStart=Time.unscaledTime;
        }
        private bool wasSoldierAiming;
        private void TickImpact()
        {
            if(IsFollowingAttack&&!shotInFlight&&Time.realtimeSinceStartup>=impactAt)ReleaseStrike();
            // Recover the lane once after a close shot. Never chase the pointer.
            const string soldier=CampfireSourceRosterContent.Soldier;
            bool aiming=view.IsTargeting&&view.SelectedActor==soldier&&!view.AutoPartyEnabled&&
                view.Snapshot.Encounter?.CurrentActor==soldier;
            if(aiming&&!wasSoldierAiming&&!view.HasAim&&AutoCamera&&!IsFollowingAttack&&CampfireCommanderProfile.IsSelected(view.Snapshot)
                &&TryPresentedPosition(view.Snapshot,soldier,out var shooter))FrameSoldierLane(view.Snapshot,shooter);
            wasSoldierAiming=aiming;
            if(contactRays==null||contactStart<0)return;
            float t=Mathf.Clamp01((Time.unscaledTime-contactStart)/.23f);
            for(int i=0;i<contactRays.Length;i++){
                var l=contactRays[i];l.enabled=t<1;
                float angle=i*2.4f;
                Vector3 dir=(tacticalCamera.transform.right*Mathf.Cos(angle)+tacticalCamera.transform.up*Mathf.Sin(angle))*(.41f+i*.058f);
                Vector3 origin=contactPoint-Vector3.up*(t*t*.23f)-tacticalCamera.transform.forward*.34f;
                l.SetPosition(0,origin+dir*t*(.52f+.42f*t));l.SetPosition(1,origin+dir*t);
                l.startColor=new Color(1,.97f,.71f,1-t);l.endColor=new Color(1,.48f,.1f,1-t);
            }
            if(t>=1)contactStart=-1;
        }
    }
}
#endif
