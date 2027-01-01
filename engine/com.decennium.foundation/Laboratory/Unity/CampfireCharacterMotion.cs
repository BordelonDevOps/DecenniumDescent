#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Collections.Generic;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // Own the pose only on the supplied 22-bone rigs. The movement controller owns
        // Body.Root, facing, equipment and actor visibility. This layer never moves
        // that root, dispatches commands, reads concealed targets or advances time.
        private readonly Dictionary<Body,CharacterMotion> characterMotion = new Dictionary<Body,CharacterMotion>(10);

        private bool UsesCharacterMotion(Body body) => characterMotion.ContainsKey(body);

        private void BindCharacterMotion(Body body,int index)
        {
            var motion=CharacterMotion.Bind(body,index);
            if(motion!=null)characterMotion.Add(body,motion);
        }

        private void SyncCharacterMotion(Body body,bool prone,bool replacement)
        {
            if(!characterMotion.TryGetValue(body,out var motion))return;
            var snapshot=view!=null?view.Snapshot:null;
            motion.PreContact=snapshot!=null&&snapshot.Encounter==null;
            motion.ScoutedRig=CampfireScoutedProfile.IsSelected(snapshot);
            motion.GuardianRig=CampfireGuardianProfile.IsSelected(snapshot);
            motion.Guarded=motion.GuardianRig&&body.Id==CampfireSourceRosterContent.Paladin
                &&(TestOnlyClubAttackPolicy.ActiveStance(snapshot,body.Id)?.Kind==CombatStance.Guarded
                    ||CampfireBulwarkProfile.IsSelected(snapshot)&&SourceGuardRules.Ready(snapshot));
            motion.Protecting=body.Id==CampfireSourceRosterContent.Paladin&&CampfireProtectiveProfile.IsSelected(snapshot)
                &&SourceProtectiveRules.Active(snapshot);
            motion.HoldStrike=!body.Scouted&&(snapshot?.SourceProtective?.Pending?.AttackerId==body.Id
                ||snapshot?.SourceWard?.PendingRevision>0&&snapshot.SourceWard.PendingAttacker==body.Id);
            // A completed Hide attempt is public to its actor. Both outcomes use
            // this pose, without consulting opponent checks or Hidden status.
            motion.QuietApproach=false;
            if(body.Id==CampfireSourceRosterContent.Thief&&CampfireCoordinatedProfile.IsSelected(snapshot))
                motion.QuietApproach=thiefVeil>0;
            else if(body.Id==CampfireSourceRosterContent.Thief&&CampfireScoutedProfile.Staging(snapshot)){
                var approach=snapshot.SourceApproach;
                foreach(var activity in approach.Activities){
                    if(activity.Revision<=approach.BeginRevision||activity.Command.Actor!=body.Id
                        ||activity.Command.Kind!=CommandKind.Hide||activity.Status!=SourceApproachActivityStatus.Completed)continue;
                    motion.QuietApproach=true;break;
                }
            }
            motion.Sync(prone,replacement);
        }

        private void PoseCharacters()
        {
            float now=Time.realtimeSinceStartup;
            // Use the same displayed choice as the targeting guide. No target
            // lookup, odds calculation or independent test of admissibility.
            var guide=pointerShot;
            bool sight=guide.Option!=null&&guide.Frame==Time.frameCount&&view!=null
                &&guide.State==view.Snapshot&&guide.Options==view.AvailableOptions
                &&guide.Kind==view.TargetingKind&&guide.Mode==view.TargetMode
                &&!IsFollowingAttack&&!view.CombatLogOpen&&!navigation.Active;
            foreach(var entry in characterMotion)
                if(entry.Key.Root.gameObject.activeInHierarchy)
                    entry.Value.Pose(now,Time.unscaledDeltaTime,sight&&entry.Key.Id==guide.Option.Actor);
        }

        private void ResetCharacterMotion()
        {
            foreach(var entry in characterMotion)entry.Value.Restore();
        }

        private sealed class CharacterMotion
        {
            private readonly Body body;
            private readonly int index;
            private readonly bool cleric,soldier,thief,dwarf;
            private readonly Transform frame,hips,spine,chest,neck,head;
            private readonly Limb leftArm,rightArm,leftLeg,rightLeg;
            private readonly Renderer held,guard;
            private readonly float unit,phase;
            private readonly bool animatorEnabled;
            private readonly Vector3 hipRest;
            private readonly Transform[] bones;
            private readonly Quaternion[] rest;
            private Vector3 previous;
            private float previousYaw;
            private Vector3 stepDirection=Vector3.forward;
            private BootContact leftBoot,rightBoot;
            private Vector3 lastLeft,lastRight;
            private bool canLand,landing,leftFirst,aligning;
            private float landingTime,heelLift;
            private bool liftLeft;
            private const float RecoveryStep=.145f;
            private bool down;
            private float fall,cycle,stride,guardBlend,drive,alert,runBlend,impulse;
            public bool PreContact,ScoutedRig,QuietApproach,GuardianRig,Guarded,Protecting,HoldStrike;
            public float PushOff=>aligning?Ease(heelLift,0,1):0;
            public float IncomingAt,BlockContactAt;
            private float settle,sneak,shieldReady,protectReady,heldWindup,shouldered;
            private bool hasPose,lastCarry;
            private float lastActionEnd,lastHitEnd,blendStart,blendTime;
            private Targets last,outgoing;

            private struct Targets
            {
                public Vector3 pelvis,angles,look,right,left;
                public Quaternion shaft,offhand;
                public float lunge;
            }

            // Frame coordinates in fractions of model height. Rest hips are at 51%
            // on every supplied rig, including the smaller Thief and all six dwarves.
            private static readonly string[] Names={
                "Hips","Spine","Chest","Neck","Head",
                "UpperArm.L","LowerArm.L","Hand.L","UpperArm.R","LowerArm.R","Hand.R",
                "UpperLeg.L","LowerLeg.L","Foot.L","UpperLeg.R","LowerLeg.R","Foot.R"
            };

            public static CharacterMotion Bind(Body body,int index)
            {
                var bones=new Transform[Names.Length];
                var children=body.Visual.GetComponentsInChildren<Transform>(true);
                for(int i=0;i<Names.Length;i++){
                    foreach(var t in children)if(t.name==Names[i]){bones[i]=t;break;}
                    if(!bones[i])return null;
                }
                if(!bones[0].parent||bones[0].parent.name!="Root"||bones[0].localPosition.y<=0)return null;
                return new CharacterMotion(body,index,bones);
            }

            private CharacterMotion(Body body,int index,Transform[] bones)
            {
                this.body=body;this.index=index;this.bones=bones;
                cleric=index==1;soldier=index==2;thief=index==3;dwarf=index>=4;
                phase=index*2.39996f;
                hips=bones[0];spine=bones[1];chest=bones[2];neck=bones[3];head=bones[4];
                frame=hips.parent;hipRest=hips.localPosition;unit=hipRest.y/.51f;
                rest=new Quaternion[bones.Length];
                for(int i=0;i<bones.Length;i++)rest[i]=bones[i].localRotation;
                leftArm=new Limb(bones,5,unit,-1);rightArm=new Limb(bones,8,unit,1);
                leftLeg=new Limb(bones,11,unit,-1);rightLeg=new Limb(bones,14,unit,1);
                foreach(var renderer in body.Renderers){
                    if(!renderer)continue;
                    if(renderer.name.EndsWith("_HeldWeapon",System.StringComparison.Ordinal))held=renderer;
                    if(renderer.name.EndsWith("_Shield",System.StringComparison.Ordinal))guard=renderer;
                }
                animatorEnabled=body.Animator&&body.Animator.enabled;
                if(animatorEnabled)body.Animator.enabled=false;
            }

            public void Restore()
            {
                if(!hips)return;
                hips.localPosition=hipRest;
                for(int i=0;i<bones.Length;i++)bones[i].localRotation=rest[i];
                body.Visual.localRotation=body.VisualRotation;
                if(animatorEnabled&&body.Animator)body.Animator.enabled=true;
            }

            public bool TryShieldPoint(out Vector3 point)
            {
                point=leftArm.Forearm;
                return guard&&guard.enabled;
            }

            public void Sync(bool prone,bool replacement)
            {
                if(animatorEnabled&&body.Animator&&body.Animator.enabled)body.Animator.enabled=false;
                body.Visual.localRotation=body.VisualRotation;
                down=body.Dead||body.Hp<=0||prone;
                if(!replacement)return;
                previous=body.Root.position;
                previousYaw=body.Root.eulerAngles.y;
                canLand=landing=aligning=false;heelLift=0;
                leftBoot=rightBoot=default;
                fall=down?1:0;cycle=stride=drive=shouldered=runBlend=impulse=0;
                alert=PreContact?0:1;
                sneak=settle=QuietApproach?1:0;
                shieldReady=Guarded?1:0;
                protectReady=Protecting?1:0;
                heldWindup=HoldStrike?.118f:0;
                IncomingAt=BlockContactAt=0;
                last=outgoing=default;
                hasPose=false;blendTime=0;
                Pose(Time.realtimeSinceStartup,0);
            }

            // Analytic two-link solve. No iterative stretching, accumulated deltas,
            // or parent scale changes. The imported bones have their long axis on Y.
            private sealed class Limb
            {
                private readonly Transform upper,lower,end;
                public Vector3 Anchor=>upper.position;
                public Vector3 Forearm=>Vector3.Lerp(lower.position,end.position,.53f);
                private readonly float a,b,side;
                private readonly Quaternion restRotation;
                public Limb(Transform[] bones,int start,float unit,int side)
                {
                    upper=bones[start];lower=bones[start+1];end=bones[start+2];
                    a=lower.localPosition.magnitude/unit;b=end.localPosition.magnitude/unit;
                    this.side=side;
                    restRotation=Quaternion.Euler(-90,-90*side,0);
                }

                public void Solve(Transform frame,float unit,Vector3 goal,Vector3 pole,Quaternion tip,bool arm,Vector3 shieldFace)
                {
                    Vector3 reach=goal-frame.InverseTransformPoint(upper.position)/unit;
                    float distance=Mathf.Clamp(reach.magnitude,Mathf.Abs(a-b)+.001f,a+b-.0002f);
                    var axis=reach.sqrMagnitude>.000001f?reach.normalized:Vector3.down;
                    var bend=Vector3.ProjectOnPlane(pole,axis);
                    if(bend.sqrMagnitude<.00001f)bend=Vector3.Cross(axis,Vector3.right);
                    float along=(distance*distance+a*a-b*b)/(2*distance);
                    Vector3 near=axis*along+bend.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                    Vector3 far=axis*distance-near;
                    var basis=frame.rotation;
                    if(arm){
                        var restAxis=side*Vector3.right;
                        upper.rotation=basis*Quaternion.FromToRotation(restAxis,near)*restRotation;
                        // The shield is attached to the left forearm, with its boss on -X.
                        var forward=Vector3.Cross(-shieldFace,far);
                        if(side<0&&forward.sqrMagnitude>.0001f)
                            lower.rotation=basis*Quaternion.LookRotation(forward,far);
                        else lower.rotation=basis*Quaternion.FromToRotation(restAxis,far)*restRotation;
                    }else{
                        var bind=Quaternion.Euler(180,0,0);
                        upper.rotation=basis*Quaternion.FromToRotation(Vector3.down,near)*bind;
                        lower.rotation=basis*Quaternion.FromToRotation(Vector3.down,far)*bind;
                    }
                    end.rotation=basis*tip;
                }
            }

            private static float Ease(float t,float start,float end)
                =>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
            private static float Pulse(float t,float start,float peak,float hold,float end)
                =>Ease(t,start,peak)*(1-Ease(t,hold,end));

            // One distance-driven cycle per pair of footfalls. The stance slope
            // is -1 in root-distance units. Hermite tangents continue it through
            // toe-off and heel strike, with zero vertical velocity at both ends.
            // A running stride has a brief flight on each side. Keep roughly
            // the same grounded distance across rigs, with double support for
            // the Thief's careful, heel-to-toe approach.
            private float Period
            {
                get{
                    // Keep a short flight at a jog. A longer aerial stride leaves
                    // both boots travelling through most of a tight bend.
                    float full=thief?1.24f:dwarf?1.14f:cleric?1.16f:1.19f;
                    return Mathf.Lerp(Mathf.Lerp(.96f,full,runBlend),.906f,sneak);
                }
            }
            private struct BootContact
            {
                public bool grounded,anchored;
                public float toeOff;
                public Vector3 point,applied;
            }

            // Acquire the contact as the heel descends. Hold its horizontal
            // position through the weight transfer, including the first part
            // of toe-off. A frozen local offset would still travel with the hip.
            private Vector3 SupportFoot(ref BootContact boot,Vector3 foot,float side,float swing)
            {
                bool support=swing==0||swing>=Mathf.Lerp(.85f,.86f,sneak);
                if(support&&!boot.grounded){
                    boot.point=frame.TransformPoint(foot*unit);
                    boot.anchored=true;
                }
                boot.grounded=support;
                if(!support&&swing>=.39f)boot.anchored=false;
                if(!boot.anchored){boot.applied=Vector3.zero;return foot;}
                var anchor=frame.InverseTransformPoint(boot.point)/unit;
                // Keep each knee on its side of the hips and stay within
                // comfortable reach even if the next frame arrives late.
                anchor.x=side*Mathf.Clamp(side*anchor.x,.026f,.222f);
                anchor.y=foot.y;
                // At toe-off the folded knee makes a little more reach
                // available. Use it during the roll, never at flat contact.
                float roll=Ease(foot.y,.06f,.106f);
                anchor.z=Mathf.Clamp(anchor.z,-.25f-.042f*roll,.254f);
                float weight=support?1:1-Ease(swing,.072f,.39f);
                boot.applied=Vector3.ClampMagnitude(anchor-foot,.212f)*weight;
                return foot+boot.applied;
            }

            private Vector3 Step(ref BootContact boot,float side,float step,float lunge,float fallen,bool walking,float releaseStep,out Quaternion ankle)
            {
                float contact=Mathf.Lerp(Mathf.Lerp(.49f,.412f,runBlend),.48f,sneak)/Period;
                float swing=Mathf.InverseLerp(contact,1,step);
                // A turn can carry the supporting heel across the body’s
                // centre line before nominal toe-off. Fold that leg earlier
                // instead of dragging a clamped ankle round the corner. Keep
                // the cycle distance and the next touchdown unchanged.
                if(walking&&!landing){
                    if(boot.grounded&&step<contact&&step>.075f&&boot.toeOff==0){
                        var anchor=frame.InverseTransformPoint(boot.point)/unit;
                        if(anchor.z<Mathf.Lerp(-.158f,-.187f,sneak)
                            ||anchor.z<-.036f&&side*anchor.x<.062f)
                            boot.toeOff=step;
                    }
                    if(boot.toeOff>0){
                        if(step<boot.toeOff)boot.toeOff=0;
                        else swing=Mathf.Max(swing,Mathf.InverseLerp(boot.toeOff,1,step));
                    }
                }
                float arc=Mathf.Sin(swing*Mathf.PI);
                // Fold the shin under the thigh on recovery. The heel peaks
                // before mid-swing, then the forefoot comes up for touchdown.
                float flight=runBlend*(1-sneak);
                float lift=arc*arc*(1+.48f*Mathf.Cos(swing*Mathf.PI)*flight);
                // Ease the tangents in the air to stay inside the knee's reach
                // without forcing the hips down just before the foot lands.
                float tangent=swing*(1-swing);
                float travel=step<contact&&swing==0?contact*.5f-step:
                    contact*(swing*swing*(3-2*swing)-.5f)-(1-contact)*tangent*(1-2*swing)*(1-3.25f*tangent);
                // On early release, begin at the same stance coordinate,
                // then converge on the regular recovery through mid-swing.
                if(boot.toeOff>0&&swing>0)travel+=(contact-boot.toeOff)*(1-Ease(swing,0,.42f));
                float pitch=lift*Mathf.Lerp(37,-15,Ease(swing,.34f,.74f))*stride*(.26f+.74f*flight);
                float width=dwarf?.125f+.008f*(index%4):thief?.121f:cleric?.109f:.13f;
                float lead=thief?.065f:dwarf?-.041f-.014f*(index%3):soldier?-.081f:-.056f;
                var idle=new Vector3(side*width,.06f,side*lead);
                // Keep the toe near the ground and prolong double support when
                // creeping. The planted boot still tracks distance one-for-one.
                var run=new Vector3(side*(.085f+.014f*lift-.006f*sneak),
                    .06f+lift*Mathf.Lerp(.057f-.015f*sneak,dwarf?.111f:.124f,flight),Period*travel);
                // Shorten the inside reach during the crossover. Keep each
                // knee on its own side while the supporting ankle stays planted.
                run.x+=Mathf.Clamp(run.z*stepDirection.x,-.05f,.05f);
                run.z*=stepDirection.z;
                // Place the inside foot wider and closer to the hips on the
                // approach to a turn. Use the rendered turn, never a hidden
                // destination. Blend in during swing, before heel strike.
                float plant=Ease(swing,.24f,.74f);
                float inside=Ease(side*body.Turn,.04f,.48f)*plant;
                float outside=Ease(-side*body.Turn,.025f,.32f)*plant;
                // The outside heel needs room as it passes behind the
                // rotating hips. Work the offset into swing, never stance.
                run.x+=side*(.088f*inside+.060f*outside);
                run.z*=1-.26f*inside;
                var foot=Vector3.Lerp(idle,run,stride);
                if(landing){
                    // Finish the current swing, then transfer weight and bring
                    // the supporting foot home. Keep its world contact while
                    // the root consumes the last centimetres of braking.
                    var from=frame.InverseTransformPoint(side<0?lastLeft:lastRight)/unit;
                    from.x=side*Mathf.Clamp(side*from.x,.03f,.222f);
                    from.z=Mathf.Clamp(from.z,-.255f,.255f);
                    float start=(side<0)==leftFirst?0:RecoveryStep;
                    float t=Mathf.Clamp01((landingTime-start)/RecoveryStep);
                    float arcHeight=Mathf.Min(.05f,Vector3.Distance(from,idle)*.28f);
                    foot=Vector3.Lerp(from,idle,Ease(t,0,1));
                    foot.y+=arcHeight*Mathf.Sin(Mathf.PI*t);
                    pitch*=1-t;
                    boot=default;
                    // A response can interrupt the second footfall.
                    boot.applied=foot-idle;
                }
                else if(aligning)foot=SupportFoot(ref boot,idle,side,0);
                else if(walking)foot=SupportFoot(ref boot,foot,side,swing);
                else if(releaseStep>0&&boot.applied.sqrMagnitude>0){
                    boot.grounded=false;
                    boot.anchored=false;
                    // Recover a trailing boot with a small lift instead of
                    // dragging it along the ground into the idle stance.
                    float before=boot.applied.magnitude;
                    boot.applied=Vector3.MoveTowards(boot.applied,Vector3.zero,releaseStep);
                    foot+=boot.applied;
                    foot.y+=Mathf.Min(.021f,Mathf.Min(before-boot.applied.magnitude,boot.applied.magnitude)*.65f);
                }
                else boot=default;
                if((side>0)==thief){
                    foot.z+=(thief?.158f:cleric?.084f:.118f)*lunge;
                    foot.y+=.035f*Mathf.Sin(lunge*Mathf.PI);
                }else{
                    // Roll onto the toe of the trailing boot as weight transfers.
                    foot.y+=.025f*lunge;
                    pitch+=8*lunge;
                }
                float yaw=side*Mathf.Lerp(13,4,stride);
                ankle=Quaternion.Euler(Mathf.Lerp(pitch,-68,fallen),Mathf.Lerp(yaw,side*29,fallen),0)
                    *Quaternion.Euler(97.125f,0,0);
                return Vector3.Lerp(foot,new Vector3(side*.153f,.058f,.395f-(side>0?(body.Dead? .041f:.144f):0)),fallen);
            }

            private static float HipLimit(Vector3 center,Vector3 foot)
            {
                float x=center.x-foot.x,z=center.z-foot.z;
                return foot.y+Mathf.Sqrt(Mathf.Max(0,.448f*.448f-x*x-z*z));
            }

            public void Pose(float now,float dt,bool sight=false)
            {
                Vector3 position=body.Root.position;
                var delta=position-previous;
                float travel=delta.magnitude/Mathf.Max(.1f,frame.lossyScale.y*unit);
                // During a pivot the hips turn through a short backward or
                // lateral step. Never infer foot travel from the future route.
                stepDirection=body.PivotAngle!=0&&travel>.00001f
                    ?body.Root.InverseTransformDirection(delta.normalized):Vector3.forward;
                previous=position;
                // Never integrate stalled frame time into the acceleration curve.
                float tick=Mathf.Clamp(dt,0,.07f);
                float speed=dt>.0001f?travel/dt:0;
                settle=Mathf.MoveTowards(settle,QuietApproach&&!down?1:0,tick*3.3f);
                sneak=Ease(settle,0,1);
                // Stride length follows pace, phase follows actual distance.
                // Shorten the recovery on a slow push-off or braking step,
                // without resetting the supporting leg at a cell boundary.
                float pace=down?0:Mathf.InverseLerp(.018f,.88f,speed);
                // At rest the lead boot is already forward. Begin partway
                // through stance so the first push does not drag a rear toe
                // a full contact length. Never rephase a moving character.
                if(drive==0&&pace>0&&stride==0){
                    cycle=body.PivotAngle!=0?(body.PivotAngle>0?.09f:.59f)
                        :thief?.34f:dwarf?.20f:soldier?.16f:.19f;
                    if(!aligning)leftBoot=rightBoot=default;
                }
                runBlend=Mathf.MoveTowards(runBlend,down?0:Ease(speed,.72f,1.8f),tick*5);
                // A sharp turn travels little distance at the hips. Include
                // the arc of the turning leg so its boot lands in time to
                // support the body before the old planted heel must release.
                float yaw=body.Root.eulerAngles.y;
                float angle=Mathf.Abs(Mathf.DeltaAngle(previousYaw,yaw))*Mathf.Deg2Rad;
                previousYaw=yaw;
                float arc=body.Striding&&travel>0&&!down
                    ?.255f*angle*Mathf.InverseLerp(75,128,Mathf.Abs(body.PivotAngle)):0;
                cycle=Mathf.Repeat(cycle+(travel+arc)/Period,1);
                float change=pace-drive;
                impulse=Mathf.Lerp(impulse,change,1-Mathf.Exp(-tick*13));
                drive=Mathf.MoveTowards(drive,pace,tick*(change>0?8:5.8f));
                stride=Ease(drive,0,1);
                float pivot=down?0:body.Pivot*(1-.5f*stride);
                float turn=Mathf.Clamp(body.Turn*stride+pivot,-1,1);
                alert=Mathf.MoveTowards(alert,PreContact?0:1,tick*2.4f);
                float ready=Ease(alert,0,1);
                fall=Mathf.MoveTowards(fall,down?1:0,tick*(down?1.68f:1.35f));
                float fallen=Ease(fall,.10f,.94f);
                float breath=Mathf.Sin(now*(1.86f+.095f*(index%5))+phase);
                float footfall=2*Mathf.PI*cycle;
                float gait=-Mathf.Cos(footfall+.13f)*stride;
                float support=-Mathf.Cos(footfall-1.03f)*stride;
                float action=now-body.ActionUntil+.85f;
                float hurt=Pulse(now-body.HitUntil+.60f,0,.063f,.095f,.40f)*(1-fallen);
                var cue=action>=0&&action<.85f?body.ActionAnimation:null;
                // Hold the raised hammer indefinitely on an unresolved offer.
                // The decision releases this same wind-up exactly once. Reloading
                // an offer reconstructs the pose without simulating a first swing.
                if(HoldStrike){
                    heldWindup=Mathf.Min(.118f,heldWindup+tick*.42f);
                    cue="HeavyBlow";action=heldWindup;
                }else{
                    heldWindup=0;
                    if(body.ActionAnimation=="ReleaseBlow"&&action<.85f){
                        cue="HeavyBlow";action=Mathf.Max(.118f,action);
                    }
                }
                bool carrying=held&&held.enabled;
                // The previous target pose is retained only for interrupted cues
                // and prop changes. Blend *before* reach constraints and IK.
                bool cut=body.ActionUntil!=lastActionEnd&&now<lastActionEnd;
                bool flinch=body.HitUntil!=lastHitEnd&&now<lastHitEnd;
                if(hasPose&&(cut||flinch||carrying!=lastCarry)){
                    outgoing=last;
                    blendStart=now;
                    blendTime=flinch?.041f:cut?.075f:.107f;
                }
                lastActionEnd=body.ActionUntil;lastHitEnd=body.HitUntil;lastCarry=carrying;
                float mix=hasPose&&blendTime>0?Ease(now-blendStart,0,blendTime):1;
                bool signal=cue=="PointCommand"&&soldier&&carrying;
                bool melee=cue=="HeavyBlow"||cue=="MeleeSlash"||cue=="Smite"||cue=="PointCommand"&&!signal;
                bool shot=cue=="CrossbowFire"||cue=="SniperShot";
                bool magic=cue=="Cast"||cue=="Heal"||cue=="Consecrate"||cue=="Invocation";
                bool interact=cue=="ApplyPoison"||cue=="Interact";
                bool heavy=dwarf||cleric||cue=="Smite";
                bool thrust=ScoutedRig&&melee&&(thief||soldier&&!carrying);
                // Brace identically through the wind-up. A verified physical
                // block kicks the forearm back at contact without a hit flinch.
                bool shielded=GuardianRig&&index==0&&guard&&guard.enabled&&!down;
                shieldReady=Mathf.MoveTowards(shieldReady,shielded&&Guarded?1:0,tick*3.8f);
                float cover=shielded&&IncomingAt>0?Pulse(now-IncomingAt,-MeleeContact,-.047f,.077f,.475f):0;
                float kick=shielded&&BlockContactAt>0?Pulse(now-BlockContactAt,0,.066f,.11f,.36f):0;
                cover=Mathf.Max(cover,kick);
                float loadShield=Mathf.Max(cover*hurt,kick);
                hurt*=1-.62f*cover;
                float protect=cue=="Protect"?Pulse(action,.085f,.297f,.476f,.790f):0;
                float sink=cue=="Protect"?Pulse(action,0,.132f,.172f,.347f):0;
                float plant=cue=="Interpose"?Pulse(action,.018f,.264f,.505f,.835f):0;
                float interpose=cue=="Interpose"?Pulse(action,.051f,InterposeContact-.039f,.435f,.762f):0;
                float recoilShield=cue=="Interpose"?Pulse(action,InterposeContact,.43f,.45f,.642f):0;
                // The shield recoil already carries this hit through the torso.
                hurt*=1-.84f*interpose;
                float challenge=cue=="Challenge"?Pulse(action,.104f,.265f,.445f,.81f):0;
                float rally=cue=="Bolster"?Pulse(action,.092f,.31f,.48f,.825f):0;
                bool prayer=cleric&&cue=="Chant";
                bool restoring=GuardianRig&&cleric&&(cue=="Heal"||cue=="Invocation");
                float bless=restoring?Pulse(action,.125f,.32f,.51f,.825f):0;
                float drawIn=cue=="Challenge"||cue=="Bolster"||restoring?Pulse(action,0,.12f,.153f,.302f):0;
                const float contact=.245f,release=.19f;
                float windEnd=thrust?.128f:thief?.116f:heavy?.148f:.134f;
                float arcEnd=thrust?.372f:thief?.33f:heavy?.438f:.39f;
                float wind=melee?Pulse(action,0,windEnd*.78f,windEnd*.89f,contact):0;
                float strike=melee?Pulse(action,windEnd*.86f,contact,contact,arcEnd):0;
                float follow=melee?Pulse(action,contact,arcEnd,arcEnd+.025f,thief?.648f:.802f):0;
                float step=melee?Pulse(action,windEnd*.58f,contact,thief?.287f:.383f,thief?.607f:.742f)
                    :cue=="Challenge"?Pulse(action,.034f,.226f,.426f,.803f):plant;
                float lunge=Mathf.Lerp(outgoing.lunge,step,mix);
                // A valid preview brings the stock up before the click. Retain
                // that pose through the handoff to a committed shot. Automatic
                // shots still raise the weapon on the normal release clock.
                bool acquire=sight&&soldier&&carrying&&!down&&body.WalkDuration<=0&&(cue==null||shot);
                if(!shot||action>=release)
                    shouldered=Mathf.MoveTowards(shouldered,acquire?1:0,tick*(acquire?3.9f:3.1f));
                float aim=Mathf.Max(Ease(shouldered,0,1),shot?Pulse(action,0,release-.038f,cue=="SniperShot"?.49f:.36f,.816f):0);
                float recoil=shot?Pulse(action,release,.239f,.252f,.441f):0;
                float absorb=shot?Pulse(action,release+.023f,.295f,.31f,.513f):0;
                float reset=shot?Pulse(action,.34f,.498f,.517f,.75f):0;
                float direct=signal?Pulse(action,.08f,.272f,.445f,.793f):0;
                float cast=magic&&!restoring?Pulse(action,.108f,.345f,.475f,.811f):0;
                float gather=magic&&!restoring?Pulse(action,0,.119f,.161f,.337f):0;
                float work=interact||cue=="Reload"?Pulse(action,0,.207f,.54f,.79f):0;
                bool bait=cue=="FeintBait";
                float feint=thief&&(bait||cue=="FeintBlade")?Pulse(action,0,.164f,.216f,.476f):0;
                float recover=feint>0||bait||cue=="FeintBlade"?Pulse(action,.18f,.358f,.406f,.676f):0;
                // Compress after the boot lands. The pelvis rises as the leg
                // extends, highest in suspension rather than at heel strike.
                float bob=-Mathf.Cos(2*footfall-1.51f);
                float shift=Mathf.Sin(now*(.94f+.042f*index)+phase);
                float quiet=(1-stride)*(1-fallen)*(1-aim)*(1-Pulse(action,0,.11f,.48f,.83f));
                protectReady=Mathf.MoveTowards(protectReady,Protecting&&!down?1:0,tick*3.8f);
                // Keep an equipped, readied shield forward on the march.
                // The lead arm settles before the last boot. A visible attack
                // still drives cover and only verified contact drives recoil.
                float guardWeight=quiet;
                if(shielded&&stride>0&&cue==null){
                    float distance=Vector3.Distance(position,body.Destination);
                    float approach=body.ToBend||body.ExitDirection!=Vector3.zero?0:1-Ease(distance,0,.82f);
                    guardWeight=Mathf.Max(quiet,(.38f+.62f*approach)*(1-fallen)*(1-aim));
                }
                float vigilance=Ease(protectReady,0,1)*guardWeight*(1-cover);
                float hold=Mathf.Max(Ease(shieldReady,0,1)*guardWeight*(1-cover),vigilance);
                float watch=Mathf.Sin(.72f*now+phase)*(.5f+.5f*Mathf.Sin(1.19f*now+phase));
                float restWeight=(1-ready)*quiet;
                float restLean=dwarf?Mathf.Sin(phase)*restWeight:0;
                bool grounded=ScoutedRig&&travel<.48f&&!down&&fall==0;
                bool walking=grounded&&stride>0&&cue==null&&lunge==0&&hurt==0;
                // Between the accepted traversal and its clock result the
                // body can turn in place. Keep the boots where the player
                // last saw them, then carry the support into the first step.
                // Publication can land after World.Update and before this pose.
                // Keep the contact for that frame until the root actually moves.
                bool align=grounded&&stride==0&&cue==null&&lunge==0&&hurt==0
                    &&(body.AlignAtStart||aligning&&body.WalkDuration>0&&travel==0);
                if(align&&!aligning){
                    liftLeft=body.OpenLeft;
                    leftBoot=new BootContact{point=lastLeft,anchored=true,grounded=true};
                    rightBoot=new BootContact{point=lastRight,anchored=true,grounded=true};
                }
                aligning=align;
                // As weight shifts onto the lead leg, roll up the rear heel.
                // Keep the ankle over its contact rather than twisting both
                // boots with the body while the clock command is in flight.
                heelLift=Mathf.MoveTowards(heelLift,align?1:0,tick*10);
                // A short two-foot recovery is pose-only. No route, action or
                // mandatory response waits for either ankle to settle.
                bool arriving=grounded&&!aligning&&body.Striding&&!body.ToBend&&body.ExitDirection==Vector3.zero
                    &&(body.Destination-position).sqrMagnitude<.01f&&speed<1
                    &&cue==null&&lunge==0&&hurt==0&&pivot==0;
                if(!arriving)landing=false;
                else if(canLand&&!landing){
                    landing=true;
                    landingTime=0;
                    leftFirst=leftBoot.grounded!=rightBoot.grounded ? !leftBoot.grounded : lastLeft.y>=lastRight.y;
                }
                if(landing&&landingTime>=2*RecoveryStep)landing=false;
                if(landing)landingTime+=tick;
                float releaseStep=grounded?tick*.92f:0;
                Vector3 left=Step(ref leftBoot,-1,cycle,lunge,fallen,walking,releaseStep,out var ankleL);
                Vector3 right=Step(ref rightBoot,1,Mathf.Repeat(cycle+.5f,1),lunge,fallen,walking,releaseStep,out var ankleR);
                if(heelLift>0&&grounded&&cue==null){
                    float lift=Ease(heelLift,0,1);
                    if(liftLeft){
                        left.y+=.016f*lift;
                        ankleL*=Quaternion.Euler(9*lift,0,0);
                    }else{
                        right.y+=.016f*lift;
                        ankleR*=Quaternion.Euler(9*lift,0,0);
                    }
                }
                // Let the free boot open into the turn without displacing
                // a supporting heel. Capture these actual targets for recovery.
                if(pivot>0&&!rightBoot.grounded)right+=new Vector3(.022f,.034f,.036f)*pivot*Ease(right.y,.06f,.092f);
                else if(pivot<0&&!leftBoot.grounded)left+=new Vector3(-.022f,.034f,.036f)*-pivot*Ease(left.y,.06f,.092f);
                canLand=walking&&!landing;
                if(!landing&&!aligning){
                    lastLeft=frame.TransformPoint(left*unit);
                    lastRight=frame.TransformPoint(right*unit);
                }

                // Longer lead step, rear toe still on the ground. The feet
                // settle before contact and stay planted through compression.
                left+=new Vector3(-.016f,0,.162f)*plant*(1-fallen);
                float crouch=thief?.078f:dwarf?.05f:cleric?.02f:soldier?.042f:.03f;
                float brace=ScoutedRig&&soldier&&carrying?aim:0;
                var pelvis=new Vector3(.012f*shift*quiet+.019f*support+(thief?.029f:-.033f)*wind
                        +(thief?-.026f:.031f)*lunge+.026f*restLean,
                    .51f-crouch+.005f*breath-.025f*aim-.05f*hurt-.027f*work
                        -(thief?.049f:.021f)*lunge-.017f*wind+.017f*restWeight*(dwarf?1:.32f),
                    -.018f-.039f*wind+(thief?.163f:.121f)*lunge-.046f*hurt+.012f*cast-.019f*recoil);
                float suspension=Mathf.Lerp(.008f,thief?.013f:.014f,runBlend);
                pelvis.y=Mathf.Lerp(pelvis.y,(thief?.407f:.425f)+suspension*bob,stride);
                pelvis.x+=.022f*turn-.047f*pivot;
                pelvis.y-=.012f*Mathf.Abs(turn);
                pelvis.z+=.021f*impulse;
                pelvis.z+=.017f*stride;
                // Sink onto the supporting leg. Keep the travel phase driven by
                // distance so stopping and restarting never resets a planted foot.
                pelvis+=new Vector3(.019f*support,-.064f+.018f*stride-.012f*bob*stride,-.013f)*sneak;
                pelvis+=new Vector3(-.021f,-.009f,.026f)*brace+new Vector3(.009f,-.01f,-.022f)*absorb
                    +new Vector3(-.015f,-.007f,.008f)*direct;
                // Lead with the shield knee. Absorb through the hips without
                // moving the feet backwards or moving the authoritative root.
                pelvis+=new Vector3(-.012f,-.013f,.011f)*hold+new Vector3(-.032f,-.042f,.031f)*cover
                    +new Vector3(.017f,-.021f,-.057f)*loadShield;
                pelvis+=new Vector3(.014f,-.032f,-.029f)*drawIn+new Vector3(-.014f,.019f,.008f)*rally
                    +new Vector3(-.016f,-.009f,.036f)*bless;
                pelvis+=new Vector3(.019f,-.039f,-.035f)*sink+new Vector3(-.024f,-.031f,.041f)*protect
                    +new Vector3(-.012f,-.017f,.017f)*vigilance;
                pelvis+=new Vector3(-.083f,-.038f,.124f)*plant+new Vector3(.023f,-.019f,-.056f)*recoilShield;
                if(thrust)pelvis+=new Vector3(.012f*lunge,.009f*follow,-.024f*lunge+.013f*follow);
                if(feint+recover>0)pelvis+=new Vector3((bait?-.042f:.037f)*feint,-.021f*feint,.039f*feint-.017f*recover);
                float stance=thief?-18:soldier?15:cleric?5:dwarf?8+7*Mathf.Cos(phase):10;
                float twist=stance*(1-.65f*stride)+3*shift*quiet+12*gait+(heavy?24:thief?41:32)*wind
                    -(thief?26:40)*strike-(heavy?34:thief?11:56)*follow+14*hurt+11*gather-9*cast;
                float lean=(thief?18:dwarf?10:soldier?6:3)+1.45f*breath+8*stride
                    +(thief?6:-12)*wind+(thief?15:12)*lunge+6*follow
                    -23*hurt+10*work-9*cast+6*gather+8*aim-7*recoil-4*restWeight;
                float bank=2*shift*quiet-3.6f*support-6*wind+(thief?-8:7)*follow+10*hurt+4*restLean;
                lean+=sneak*(9-4*stride)-brace*3;
                if(prayer)lean+=13*Pulse(action,.01f,.14f,.23f,.47f)-6*Pulse(action,.26f,.45f,.55f,.82f);
                // Lead with the gaze and inside shoulder, drop into the plant,
                // and let the weight of armour settle just behind the hips.
                lean+=7*impulse-3*(1-runBlend)*stride;
                bank+=sneak*(3*support-2*gait)-brace*3-(thief?8:5)*turn;
                twist+=7*turn;
                twist+=sneak*(-6-5*gait)+brace*8;
                twist+=7*absorb-3*reset+16*direct;
                lean+=2*reset+5*direct;
                bank+=3*absorb-2*direct;
                twist+=(bait?19:-24)*feint+(bait?-9:12)*recover;
                lean+=6*feint-5*recover;
                bank+=(bait?9:-7)*feint;
                twist+=8*hold+17*cover-8*loadShield+13*drawIn-32*challenge-17*rally-23*bless;
                lean+=4*hold+9*cover-7*loadShield+10*drawIn-5*challenge-13*rally+5*bless;
                bank+=4*cover-5*loadShield-5*drawIn+6*challenge+7*rally+5*bless;
                twist+=8*vigilance-12*sink+22*protect+23*interpose-14*recoilShield;
                lean+=4*vigilance+8*sink+7*protect+11*interpose-15*recoilShield;
                bank+=5*protect+7*interpose-6*recoilShield;
                if(thrust){
                    twist+=thief?-14*wind+6*strike+6*follow:-7*wind+14*strike+39*follow;
                    lean-=4*follow;
                }
                pelvis=Vector3.Lerp(outgoing.pelvis,pelvis,mix);
                var angles=Vector3.Lerp(outgoing.angles,new Vector3(lean,twist,bank),mix);
                lean=angles.x;twist=angles.y;bank=angles.z;
                last.pelvis=pelvis;last.angles=angles;last.lunge=lunge;
                // The advancing leg brings its hip forward. Let the opposite
                // shoulder lead above it while keeping the gaze down the lane.
                float counter=10*gait*(1-.58f*sneak);
                var hipTurn=Quaternion.Euler(0,.30f*twist-counter,0);
                var hipWidth=hipTurn*(Vector3.right*.12f);
                pelvis.y=Mathf.Min(pelvis.y,Mathf.Min(HipLimit(pelvis-hipWidth,left),HipLimit(pelvis+hipWidth,right)));
                pelvis=Vector3.Lerp(pelvis,new Vector3(0,.107f,-.037f),fallen);
                float buckle=Pulse(fall,.02f,.31f,.37f,.72f);
                pelvis.y-=.085f*buckle;
                hips.localPosition=pelvis*unit;
                hips.localRotation=Quaternion.Slerp(hipTurn,Quaternion.Euler(-90,0,0),fallen);
                spine.localRotation=Quaternion.Euler(.63f*lean*(1-fallen)+14*buckle,(.36f*twist+.6f*counter)*(1-fallen),.52f*bank*(1-fallen));
                chest.localRotation=Quaternion.Euler(.37f*lean*(1-fallen)+(body.Dead?2:3+1.1f*breath)*fallen,(.36f*twist+.4f*counter)*(1-fallen),.48f*bank*(1-fallen));
                neck.localRotation=Quaternion.Euler(-.30f*lean*(1-fallen),-.35f*twist*(1-fallen),0);
                var look=new Vector3(-.33f*lean*(1-fallen)+10*work-12*hurt-6*cast+2*breath*quiet,
                    -.51f*twist*(1-fallen)+(6+11*restWeight)*watch*quiet+(index%2==0?23:-27)*fallen,
                    -4*aim-6*hurt+1.7f*shift*quiet);
                look+=new Vector3(-4*sneak-2*brace,-7*sneak*quiet*watch-3*brace,-2*brace);
                look.x+=7*drawIn-5*challenge-11*rally-6*bless-4*cover-3*impulse;
                look.y+=13*turn;
                look.z+=3*turn;
                look+=new Vector3(-3*protect-4*interpose,-8*interpose,-5*recoilShield);
                last.look=Vector3.Lerp(outgoing.look,look,mix);
                head.localRotation=Quaternion.Euler(last.look);
                var knee=Vector3.Lerp(Vector3.forward,Vector3.up,fallen);
                leftLeg.Solve(frame,unit,left,knee-Vector3.right*.2f,ankleL,false,Vector3.zero);
                rightLeg.Solve(frame,unit,right,knee+Vector3.right*.2f,ankleR,false,Vector3.zero);

                // The two limbs share a chest-relative origin. Elbows bend away
                // from the ribs. Wrist orientation stays independent of the upper
                // arm, so e.g. the Cleric's shoulder does not spin with the mace.
                var shoulders=(frame.InverseTransformPoint(leftArm.Anchor)+frame.InverseTransformPoint(rightArm.Anchor))*(.5f/unit);
                float breathe=.008f*breath;
                // Let the load lag the shoulder rotation. At speed the elbow
                // draws back, then folds as the wrist comes past the ribs.
                float swing=-Mathf.Cos(footfall-.26f)*stride*(.62f+.38f*runBlend);
                var rightHand=new Vector3(.228f,-.224f+breathe+.057f*Mathf.Max(0,-swing)+.025f*stride,.18f-.122f*swing);
                var leftHand=new Vector3(-.17f,-.113f+.012f*swing,.24f+.059f*swing);
                var shaft=index==0?Quaternion.Euler(8+3*breath,-7,-47+6*stride)
                    :Quaternion.Euler(17,-9,-21);
                var offhand=Quaternion.Euler(30,0,10);
                if(index==0){
                    // Stand tall behind the shield, let its weight drop on the march.
                    rightHand+=new Vector3(.012f*shift,-.017f*restWeight,.016f*ready);
                    leftHand+=new Vector3(-.023f,-.045f*restWeight+.009f*breath,.025f*ready);
                    if(hold+cover>0){
                        leftHand=Vector3.Lerp(leftHand,new Vector3(-.102f,-.045f+breathe,.302f),hold);
                        rightHand=Vector3.Lerp(rightHand,new Vector3(.243f,-.155f+breathe,.087f),hold);
                        shaft=Quaternion.Slerp(shaft,Quaternion.Euler(35,4,-18),hold);
                        leftHand=Vector3.Lerp(leftHand,new Vector3(-.064f,.012f,.316f),cover);
                        leftHand+=new Vector3(.014f,-.028f,-.093f)*loadShield;
                        // Let the elbow return after the shield absorbs contact.
                        // Guard and Interpose have separate authored cues.
                        if(shielded&&BlockContactAt>0){
                            float rebound=Pulse(now-BlockContactAt,.115f,.21f,.235f,.35f);
                            leftHand+=new Vector3(-.009f,.007f,.018f)*rebound;
                        }
                        leftHand+=new Vector3(-.025f,.047f,-.017f)*kick;
                        rightHand=Vector3.Lerp(rightHand,new Vector3(.272f,-.169f,.024f),cover);
                        shaft=Quaternion.Slerp(shaft,Quaternion.Euler(19,22,-31),cover);
                    }
                    if(vigilance+sink+protect+interpose>0){
                        // Raise the boss to shoulder height, tuck the sword arm
                        // out of the lane, then drive the shield across the ally.
                        leftHand+=new Vector3(.02f,.041f,.009f)*vigilance;
                        leftHand=Vector3.Lerp(leftHand,new Vector3(-.181f,-.138f,.149f),sink);
                        leftHand=Vector3.Lerp(leftHand,new Vector3(-.031f,.063f,.291f),protect);
                        rightHand=Vector3.Lerp(rightHand,new Vector3(.253f,-.188f,.087f),protect);
                        shaft=Quaternion.Slerp(shaft,Quaternion.Euler(46,13,-7),protect);
                        leftHand=Vector3.Lerp(leftHand,new Vector3(.009f,.024f,.374f),interpose);
                        leftHand+=new Vector3(.007f,-.043f,-.072f)*recoilShield;
                        rightHand=Vector3.Lerp(rightHand,new Vector3(.259f,-.132f,-.196f),interpose);
                        shaft=Quaternion.Slerp(shaft,Quaternion.Euler(33,35,-43),interpose);
                    }
                    if(cue=="Challenge"||cue=="Bolster"){
                        // Chamber beside the right pauldron. Point straight at a
                        // challenged foe, or lift the blade high to rally allies.
                        rightHand=Vector3.Lerp(rightHand,new Vector3(.222f,-.035f,.086f),drawIn);
                        leftHand=Vector3.Lerp(leftHand,new Vector3(-.11f,-.043f,.228f),drawIn);
                        shaft=Quaternion.Slerp(shaft,Quaternion.Euler(-13,12,-23),drawIn);
                        rightHand=Vector3.Lerp(rightHand,new Vector3(.103f,.004f,.342f),challenge);
                        leftHand=Vector3.Lerp(leftHand,new Vector3(-.279f,-.107f,.103f),challenge);
                        shaft=Quaternion.Slerp(shaft,Quaternion.Euler(91,-6,0),challenge);
                        rightHand=Vector3.Lerp(rightHand,new Vector3(.254f,.267f,.132f),rally);
                        leftHand=Vector3.Lerp(leftHand,new Vector3(-.256f,-.041f,.247f),rally);
                        shaft=Quaternion.Slerp(shaft,Quaternion.Euler(-10,5,-7),rally);
                    }
                }
                if(cleric){
                    rightHand+=new Vector3(.043f,.037f+.012f*shift,-.037f);
                    leftHand+=new Vector3(-.038f,-.045f+breathe,.01f);
                    shaft=Quaternion.Euler(12+3*shift,-14,-31+5*breath);
                }
                if(thief||soldier&&!carrying){
                    rightHand+=new Vector3(.024f,-.019f-.012f*shift,.022f-.052f*swing-.075f*stride);
                    leftHand=new Vector3(-.249f,-.212f+breathe+.049f*Mathf.Max(0,swing),.082f+.187f*swing);
                    shaft=Quaternion.Euler(81-12*gait,18,-22+5*shift);
                    offhand=Quaternion.Euler(109,-18,20);
                    // Low point, bent sword arm and open balancing hand.
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.231f,-.249f+breathe,.081f-.070f*gait),sneak);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.219f,-.151f+.013f*support,.18f+.077f*gait),sneak);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(99-6*gait,14,-12+3*shift),sneak);
                    offhand=Quaternion.Slerp(offhand,Quaternion.Euler(84,-13,30),sneak);
                }
                if(dwarf){
                    float bias=Mathf.Cos(phase);
                    rightHand=new Vector3(.071f+.024f*restLean,-.13f+.029f*bias+breathe-.065f*restWeight,
                        .183f-.053f*gait+.026f*restLean);
                    shaft=Quaternion.Euler(46+14*bias+5*breath+27*restWeight,6*shift,
                        -32-11*Mathf.Sin(phase)-14*restLean);
                }
                if(feint+recover>0){
                    // Break the line with the wrist or invite a guard with the open hand.
                    // Both draw back on planted feet, without a strike or impact pose.
                    rightHand=Vector3.Lerp(rightHand,bait?new Vector3(.244f,-.178f,.02f):new Vector3(.132f,-.095f,.258f),feint);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.266f,-.146f,.051f),recover);
                    leftHand=Vector3.Lerp(leftHand,bait?new Vector3(-.176f,.046f,.245f):new Vector3(-.272f,-.132f,-.056f),feint);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.217f,-.067f,.151f),recover);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(59,bait?34:-23,11),feint);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(85,29,-12),recover);
                    offhand=Quaternion.Slerp(offhand,Quaternion.Euler(40,13,33),feint);
                }
                else if(thrust){
                    // Withdraw beside the ribs, drive on the shoulder line, then
                    // pull straight back before lowering the blade into guard.
                    float load=Pulse(action,0,windEnd,contact,contact+.04f);
                    float extend=Pulse(action,windEnd,contact,contact+.022f,arcEnd+.067f);
                    float retract=Pulse(action,contact+.04f,arcEnd+.066f,.495f,.785f);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.234f,-.16f,-.046f),load);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.113f,-.084f,.329f),extend);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.182f,-.15f,.127f),retract);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.222f,-.11f,.183f),load);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.295f,-.137f,-.096f),lunge);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(76,-10,10),load);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(91,-6,1),extend);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(82,8,-12),retract);
                }
                else if(melee){
                    // Hold the loaded pose until the arc takes over. At contact
                    // only the second key contributes. The body leads the wrist.
                    float load=Pulse(action,0,windEnd,contact,contact+.02f);
                    // Continuous motion through the contact key. The shorter
                    // follow-through starts fast, then the arm brakes the load.
                    float enter=Mathf.InverseLerp(windEnd,contact,action);
                    float exit=Mathf.InverseLerp(contact,arcEnd,action);
                    float extend=enter*enter*(2.64f-1.64f*enter)*(1-Ease(action,arcEnd,arcEnd+.02f));
                    float through=exit*(2-exit)*(1-Ease(action,arcEnd+.034f,thief?.701f:.822f));
                    float cutAngle=dwarf?17*Mathf.Cos(phase):cleric?24:0;
                    var backswing=heavy?new Vector3(.126f,.162f,.11f):
                        thief?new Vector3(.237f,-.18f,-.146f):new Vector3(.326f,.044f,-.089f);
                    var contactHand=new Vector3(thief?.119f:.04f,thief?-.091f:heavy?-.059f:-.031f,.372f);
                    var finish=heavy?new Vector3(.023f+cutAngle*.003f,-.233f,.208f):
                        thief?new Vector3(.225f,-.163f,.179f):new Vector3(-.086f,-.138f,.195f);
                    rightHand=Vector3.Lerp(rightHand,backswing,load);
                    rightHand=Vector3.Lerp(rightHand,contactHand,extend);
                    rightHand=Vector3.Lerp(rightHand,finish,through);
                    var balance=thief?new Vector3(-.334f,-.07f,-.147f):
                        guard&&guard.enabled?new Vector3(-.294f,-.083f,.113f):new Vector3(-.25f,-.18f,-.135f);
                    leftHand=Vector3.Lerp(leftHand,balance,lunge);
                    shaft=Quaternion.Slerp(shaft,heavy?Quaternion.Euler(-55,cutAngle,-14):thief?
                        Quaternion.Euler(67,-9,4):Quaternion.Euler(-17,25,-47),load);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(heavy?77:91,0,0),extend);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(heavy?124:97,thief?16:heavy?-18+cutAngle:-45,0),through);
                }
                if(prayer){
                    // Bow over the upright mace, then lift it and open the shield side.
                    float bow=Pulse(action,0,.14f,.23f,.5f);
                    float rise=Pulse(action,.22f,.43f,.55f,.825f);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.105f,-.02f,.22f),bow);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.165f,.194f,.221f),rise);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.266f,-.148f,.128f),bow+rise);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(7,-13,-9),bow+rise);
                }
                else if(restoring){
                    // Lift the mace clear of the hood, then offer it out to the
                    // patient. Keep the shield low rather than mirroring the cast.
                    bool group=cue=="Invocation";
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.176f,.038f,.151f),drawIn);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.173f,-.143f,.204f),drawIn);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(-11,-12,-10),drawIn);
                    rightHand=Vector3.Lerp(rightHand,group?new Vector3(.208f,.23f,.202f):new Vector3(.121f,.029f,.337f),bless);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.276f,-.181f,.069f),bless);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(group?8:47,-9,-7),bless);
                }
                else if(magic){
                    bool high=cue=="Consecrate"||cue=="Invocation";
                    var reach=high?new Vector3(.251f,.186f,.137f):
                        new Vector3(.167f,cue=="Heal"?-.138f:.012f,.308f);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.106f,-.084f,.202f),gather);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.131f,-.12f,.208f),gather);
                    rightHand=Vector3.Lerp(rightHand,reach,cast);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-reach.x,reach.y*.69f,reach.z),cast);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(high?-25:19,0,-30),cast);
                    offhand=Quaternion.Slerp(offhand,Quaternion.Euler(high?-15:64,0,30),cast);
                }
                if(interact){
                    float sweep=Pulse(action,.14f,.35f,.41f,.658f);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.055f,-.159f,.185f),work);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.099f+.079f*sweep,-.121f,.192f+.046f*sweep),work);
                    if(cue=="ApplyPoison")shaft=Quaternion.Slerp(shaft,Quaternion.Euler(28,0,65),work);
                }
                if(soldier&&carrying){
                    rightHand=Vector3.Lerp(new Vector3(.067f,-.127f,.132f-.022f*gait),
                        new Vector3(.064f,-.008f,.122f-.063f*recoil),aim);
                    rightHand+=new Vector3(0,-.051f,.025f)*work;
                    shaft=Quaternion.Euler(Mathf.Lerp(19+5*stride,1,aim)-12*recoil-35*work,
                        -3*(1-aim),-4*(1-aim)+17*work)*Quaternion.LookRotation(Vector3.up,Vector3.forward);
                    if(ScoutedRig){
                        // Settle the stock against the shoulder. Recoil moves
                        // the weapon first, the torso follows and the muzzle
                        // returns to the original line before lowering.
                        rightHand+=new Vector3(.009f*aim,.031f*aim+breathe*.5f*(1-aim)-.009f*absorb,
                            .013f*aim+.024f*recoil+.013f*reset);
                        rightHand+=new Vector3(.048f,-.046f,-.027f)*direct;
                        shaft=Quaternion.Euler(4*(1-aim)*(1-work)+5*recoil+3*absorb-1.5f*reset-aim+8*direct,
                            6*swing*(1-aim)+17*direct,-3*support-13*direct)*shaft;
                    }
                }
                else shaft*=Quaternion.LookRotation(Vector3.right,Vector3.up);
                rightHand+=new Vector3(.041f,-.044f,-.099f)*hurt;
                leftHand+=new Vector3(.018f,.095f,.026f)*hurt;
                if(mix<1){
                    rightHand=Vector3.Lerp(outgoing.right,rightHand,mix);
                    leftHand=Vector3.Lerp(outgoing.left,leftHand,mix);
                    shaft=Quaternion.Slerp(outgoing.shaft,shaft,mix);
                    offhand=Quaternion.Slerp(outgoing.offhand,offhand,mix);
                }
                last.right=rightHand;last.left=leftHand;
                last.shaft=shaft;last.offhand=offhand;
                hasPose=true;
                rightHand+=shoulders;leftHand+=shoulders;
                // The Soldier can start with two visible props. In that idle
                // pose keep each hand on its own side. Once the shield leaves
                // the rendered loadout, ease back to the shared grip.
                float guardGoal=soldier&&guard&&guard.enabled&&carrying?1f:0f;
                guardBlend=dt<=0?guardGoal:Mathf.MoveTowards(guardBlend,guardGoal,tick*5.5f);
                if(carrying&&(dwarf||soldier)){
                    var offset=shaft*Vector3.up*(soldier? .117f:.079f);
                    rightHand=SharedGrip(rightHand,frame.InverseTransformPoint(rightArm.Anchor)/unit,
                        frame.InverseTransformPoint(leftArm.Anchor)/unit-offset);
                    leftHand=rightHand+offset;
                    offhand=shaft;
                    if(soldier&&guardBlend>0){
                        float spread=Ease(guardBlend,0,1);
                        rightHand=Vector3.Lerp(rightHand,shoulders+new Vector3(.205f,-.194f+.008f*breath,.176f-.05f*gait),spread);
                        leftHand=Vector3.Lerp(leftHand,shoulders+new Vector3(-.224f,-.098f,.234f+.04f*gait),spread);
                        shaft=Quaternion.Slerp(shaft,Quaternion.Euler(26+4*stride,20,-13)
                            *Quaternion.LookRotation(Vector3.up,Vector3.forward),spread);
                        offhand=Quaternion.Slerp(offhand,Quaternion.Euler(30,0,10),spread);
                    }
                    if(signal){
                        // Briefly carry the weapon low in the right hand while
                        // indicating the assessed position with the free hand.
                        leftHand=Vector3.Lerp(leftHand,shoulders+new Vector3(-.145f,.026f,.368f),direct);
                        offhand=Quaternion.Slerp(offhand,Quaternion.Euler(93,-4,23),direct);
                    }
                    if(cue=="Reload"){
                        float draw=Pulse(action,.055f,.19f,.237f,.446f);
                        float seat=Pulse(action,.273f,.426f,.47f,.663f);
                        leftHand=Vector3.Lerp(leftHand,shoulders+new Vector3(-.163f,-.266f,-.035f),draw);
                        leftHand=Vector3.Lerp(leftHand,shoulders+new Vector3(-.038f,-.101f,.208f),seat);
                        offhand=Quaternion.Slerp(offhand,Quaternion.Euler(104,-14,6),draw);
                    }
                }
                rightHand=Vector3.Lerp(rightHand,new Vector3(.259f,.075f,.03f),fallen);
                leftHand=Vector3.Lerp(leftHand,new Vector3(-.264f,.117f,.073f),fallen);
                shaft=Quaternion.Slerp(shaft,Quaternion.Euler(87,24,0),fallen);
                offhand=Quaternion.Slerp(offhand,Quaternion.Euler(84,-27,0),fallen);
                Vector3 elbow=Vector3.Lerp(new Vector3(0,-.77f+.23f*aim+.19f*wind,-.71f),
                    new Vector3(0,-.14f,-.85f),fallen);
                var shield=guard&&guard.enabled?Vector3.Lerp(new Vector3(-.53f-.21f*lunge,.085f+.07f*cast,1),
                    Vector3.up,fallen):Vector3.zero;
                if(shielded)shield+=new Vector3(.214f*hold+.47f*cover,.092f*cover-.123f*loadShield,0);
                if(shielded){
                    shield=Vector3.Lerp(shield,new Vector3(-.102f,.137f,1),protect);
                    shield=Vector3.Lerp(shield,new Vector3(-.126f,.114f-.16f*recoilShield,1),interpose);
                }
                leftArm.Solve(frame,unit,leftHand,elbow-Vector3.right*.68f,offhand,true,shield);
                rightArm.Solve(frame,unit,rightHand,elbow+Vector3.right*.68f,shaft,true,Vector3.zero);
            }

            // Both hands must reach the same rigid prop. Project the grip onto
            // the intersection of the two reach spheres, allowing a slight bend.
            private static Vector3 SharedGrip(Vector3 point,Vector3 a,Vector3 b)
            {
                const float radius=.346f;
                Vector3 one=a+Vector3.ClampMagnitude(point-a,radius);
                if((one-b).sqrMagnitude<=radius*radius)return one;
                Vector3 two=b+Vector3.ClampMagnitude(point-b,radius);
                if((two-a).sqrMagnitude<=radius*radius)return two;
                Vector3 center=(a+b)*.5f;
                float radiusSquared=radius*radius-(a-center).sqrMagnitude;
                Vector3 radial=Vector3.ProjectOnPlane(point-center,a-b);
                return center+radial.normalized*Mathf.Sqrt(Mathf.Max(0,radiusSquared));
            }
        }
    }
}
#endif
