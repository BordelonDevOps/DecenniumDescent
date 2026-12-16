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
            if(characterMotion.TryGetValue(body,out var motion))motion.Sync(prone,replacement);
        }

        private void PoseCharacters()
        {
            float now=Time.realtimeSinceStartup;
            foreach(var entry in characterMotion)
                if(entry.Key.Root.gameObject.activeInHierarchy)entry.Value.Pose(now,Time.unscaledDeltaTime);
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
            private bool down;
            private float fall,cycle,stride,guardBlend;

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

            public void Sync(bool prone,bool replacement)
            {
                if(animatorEnabled&&body.Animator&&body.Animator.enabled)body.Animator.enabled=false;
                body.Visual.localRotation=body.VisualRotation;
                down=body.Dead||body.Hp<=0||prone;
                if(!replacement)return;
                previous=body.Root.position;
                fall=down?1:0;cycle=stride=0;
                Pose(Time.realtimeSinceStartup,0);
            }

            // Analytic two-link solve. No iterative stretching, accumulated deltas,
            // or parent scale changes. The imported bones have their long axis on Y.
            private sealed class Limb
            {
                private readonly Transform upper,lower,end;
                public Vector3 Anchor=>upper.position;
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

            // Distance drives the gait. During stance the foot travels backwards
            // relative to the hips by the exact forward travel of the moving root.
            private Vector3 Step(float side,float step,float lunge,float fallen,out Quaternion ankle)
            {
                const float contact=.42f,period=1.04f;
                float swing=Mathf.InverseLerp(contact,1,step);
                float lift=Mathf.Sin(swing*Mathf.PI);
                float travel=step<contact?contact*.5f-step:contact*(Ease(swing,0,1)-.5f);
                float pitch=lift*Mathf.Lerp(28,10,Ease(swing,.35f,.70f))*stride;
                float width=dwarf?.127f+.007f*(index%4):thief?.121f:cleric?.109f:.13f;
                float lead=thief?.065f:dwarf?-.041f-.014f*(index%3):soldier?-.081f:-.056f;
                var idle=new Vector3(side*width,.06f,side*lead);
                var run=new Vector3(side*.098f,.06f+lift*.138f,period*travel);
                var foot=Vector3.Lerp(idle,run,stride);
                if((side>0)==thief){
                    foot.z+=.114f*lunge;
                    foot.y+=.025f*Mathf.Sin(lunge*Mathf.PI);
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

            public void Pose(float now,float dt)
            {
                Vector3 position=body.Root.position;
                float travel=Vector3.Distance(previous,position)/Mathf.Max(.1f,frame.lossyScale.y*unit);
                previous=position;
                float speed=dt>.0001f?travel/dt:0;
                cycle=Mathf.Repeat(cycle+travel/1.04f,1);
                stride=Mathf.MoveTowards(stride,down?0:Mathf.Clamp01(speed/.94f),dt*9);
                fall=Mathf.MoveTowards(fall,down?1:0,dt*(down?1.68f:1.35f));
                float fallen=Ease(fall,.10f,.94f);
                float breath=Mathf.Sin(now*(2.05f+.08f*(index%5))+phase);
                // At phase zero the left boot lands opposite the advancing right
                // arm. Weight passes over that boot at mid-stance (phase .21).
                float footfall=2*Mathf.PI*(cycle+.04f);
                float gait=-Mathf.Cos(footfall)*stride;
                float support=-Mathf.Sin(footfall)*stride;
                float action=now-body.ActionUntil+.85f;
                float hurt=Pulse(now-body.HitUntil+.60f,0,.063f,.095f,.40f)*(1-fallen);
                var cue=action>=0&&action<.85f?body.ActionAnimation:null;
                bool melee=cue=="HeavyBlow"||cue=="MeleeSlash"||cue=="Smite"||cue=="PointCommand";
                bool shot=cue=="CrossbowFire"||cue=="SniperShot";
                bool magic=cue=="Cast"||cue=="Heal"||cue=="Consecrate"||cue=="Invocation";
                bool interact=cue=="ApplyPoison"||cue=="Interact";
                float wind=melee?Pulse(action,0,.115f,.144f,.245f):0;
                float strike=melee?Pulse(action,.144f,.245f,.273f,.46f):0;
                float follow=melee?Pulse(action,.266f,.405f,.456f,.81f):0;
                float lunge=melee?Pulse(action,.124f,.245f,.352f,.74f):0;
                float aim=shot?Pulse(action,0,.153f,.415f,.763f):0;
                float recoil=shot?Pulse(action,.19f,.24f,.26f,.438f):0;
                float cast=magic?Pulse(action,0,.225f,.446f,.805f):0;
                float work=interact||cue=="Reload"?Pulse(action,0,.207f,.54f,.79f):0;
                float bob=Mathf.Cos(2*footfall)*stride;
                float shift=Mathf.Sin(now*1.46f+phase);
                Vector3 left=Step(-1,cycle,lunge,fallen,out var ankleL);
                Vector3 right=Step(1,Mathf.Repeat(cycle+.5f,1),lunge,fallen,out var ankleR);
                float crouch=thief? .078f:dwarf? .049f:.028f;
                var pelvis=new Vector3(.011f*shift+.016f*support-.027f*wind,
                    .51f-crouch+.0045f*breath-.026f*aim-.055f*hurt-.028f*work-.026f*lunge,
                    -.022f-.037f*wind+.139f*lunge-.046f*hurt);
                pelvis.y=Mathf.Lerp(pelvis.y,.417f+.019f*bob,stride);
                float twist=(thief?-17:soldier?16:10)+3*shift+10*gait+35*wind-40*strike-57*follow+14*hurt;
                var hipTurn=Quaternion.Euler(0,.28f*twist,0);
                var hipWidth=hipTurn*(Vector3.right*.12f);
                pelvis.y=Mathf.Min(pelvis.y,Mathf.Min(HipLimit(pelvis-hipWidth,left),HipLimit(pelvis+hipWidth,right)));
                pelvis=Vector3.Lerp(pelvis,new Vector3(0,.107f,-.037f),fallen);
                float buckle=Pulse(fall,.02f,.31f,.37f,.72f);
                pelvis.y-=.085f*buckle;
                float lean=(thief?18:dwarf?10:soldier?6:3)+1.45f*breath+9*stride-14*wind+19*lunge
                    -23*hurt+9*work-12*cast+8*aim-7*recoil;
                float bank=2*shift+4*gait-7*wind+9*follow+10*hurt;
                hips.localPosition=pelvis*unit;
                hips.localRotation=Quaternion.Slerp(hipTurn,Quaternion.Euler(-90,0,0),fallen);
                spine.localRotation=Quaternion.Euler(.63f*lean*(1-fallen)+14*buckle,.36f*twist*(1-fallen),.52f*bank*(1-fallen));
                chest.localRotation=Quaternion.Euler(.37f*lean*(1-fallen)+(body.Dead?2:3+1.1f*breath)*fallen,.36f*twist*(1-fallen),.48f*bank*(1-fallen));
                neck.localRotation=Quaternion.Euler(-.30f*lean*(1-fallen),-.35f*twist*(1-fallen),0);
                head.localRotation=Quaternion.Euler(-.33f*lean*(1-fallen)+7*work-12*hurt,
                    -.51f*twist*(1-fallen)+5*Mathf.Sin(phase+.84f*now)*(1-fallen)+(index%2==0?23:-27)*fallen,
                    -4*aim-6*hurt);
                var knee=Vector3.Lerp(Vector3.forward,Vector3.up,fallen);
                leftLeg.Solve(frame,unit,left,knee-Vector3.right*.2f,ankleL,false,Vector3.zero);
                rightLeg.Solve(frame,unit,right,knee+Vector3.right*.2f,ankleR,false,Vector3.zero);

                // The two limbs share a chest-relative origin. Elbows bend away
                // from the ribs. Wrist orientation stays independent of the upper
                // arm, so e.g. the Cleric's shoulder does not spin with the mace.
                var shoulders=(frame.InverseTransformPoint(leftArm.Anchor)+frame.InverseTransformPoint(rightArm.Anchor))*(.5f/unit);
                var rightHand=new Vector3(.228f,-.224f+.009f*breath,.18f-.125f*gait);
                var leftHand=new Vector3(-.17f,-.113f,.24f+.061f*gait);
                // Keep the Paladin's high guard clear of the cloak and present
                // the flat of the blade across the tactical camera's sightline.
                var shaft=index==0?Quaternion.Euler(8+3*breath,-7,-47+6*stride)
                    :Quaternion.Euler(17,-9,-21);
                var offhand=Quaternion.Euler(30,0,10);
                bool carrying=held&&held.enabled;
                if(thief||soldier&&!carrying){
                    rightHand+=new Vector3(.013f,-.02f,.01f);
                    leftHand=new Vector3(-.236f,-.225f,.07f+.172f*gait);
                    shaft=Quaternion.Euler(83,21,-22);
                    offhand=Quaternion.Euler(109,-18,20);
                }
                if(dwarf){
                    // Stagger resting silhouettes without moving the root or
                    // changing the shared grip, strike keys or animation clock.
                    rightHand=new Vector3(.078f,.021f*Mathf.Sin(phase)-.139f,.171f-.035f*gait);
                    shaft=Quaternion.Euler(57+10*Mathf.Cos(phase)+4*breath,4,-32-5*Mathf.Sin(phase));
                }
                if(melee){
                    // Sequential hand blends hold the previous key until the next
                    // is fully weighted. The torso can unwind ahead of the hand.
                    wind=Pulse(action,0,.115f,.245f,.25f);
                    strike=Pulse(action,.144f,.245f,.405f,.415f);
                    bool heavy=dwarf||cleric||cue=="Smite";
                    // Load the rear hip, extend at the impact beat, travel
                    // through the strike, then bring the guard back up.
                    rightHand=Vector3.Lerp(rightHand,heavy?new Vector3(.144f,.155f,.119f):
                        thief?new Vector3(.255f,-.19f,-.132f):new Vector3(.326f,.026f,-.079f),wind);
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.039f,thief?-.078f:-.027f,.372f),strike);
                    rightHand=Vector3.Lerp(rightHand,heavy?new Vector3(.057f,-.215f,.249f):
                        thief?new Vector3(.192f,-.159f,.142f):new Vector3(-.092f,-.137f,.212f),follow);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.271f,-.19f,-.126f),lunge);
                    shaft=Quaternion.Slerp(shaft,heavy?Quaternion.Euler(-55,0,-14):thief?
                        Quaternion.Euler(84,5,-3):Quaternion.Euler(-17,25,-47),wind);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(heavy?77:91,0,0),strike);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(heavy?124:97,thief?16:-45,0),follow);
                }
                if(cast>0){
                    bool high=cue=="Consecrate"||cue=="Invocation";
                    var reach=high?new Vector3(.266f,.189f,.127f):
                        new Vector3(.181f,cue=="Heal"?-.144f:.012f,.297f);
                    rightHand=Vector3.Lerp(rightHand,reach,cast);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-reach.x,reach.y,reach.z),cast);
                    shaft=Quaternion.Slerp(shaft,Quaternion.Euler(high?-25:19,0,-30),cast);
                    offhand=Quaternion.Slerp(offhand,Quaternion.Euler(high?-15:64,0,30),cast);
                }
                if(interact){
                    rightHand=Vector3.Lerp(rightHand,new Vector3(.046f,-.161f,.141f),work);
                    leftHand=Vector3.Lerp(leftHand,new Vector3(-.054f,-.14f,.167f+.05f*Mathf.Sin(action*21)),work);
                }
                if(soldier&&carrying){
                    rightHand=Vector3.Lerp(new Vector3(.067f,-.127f,.132f-.022f*gait),
                        new Vector3(.064f,-.008f,.122f-.063f*recoil),aim);
                    rightHand+=new Vector3(0,-.051f,.025f)*work;
                    shaft=Quaternion.Euler(Mathf.Lerp(19+5*stride,1,aim)-12*recoil-35*work,
                        -3*(1-aim),-4*(1-aim)+17*work)*Quaternion.LookRotation(Vector3.up,Vector3.forward);
                }
                else shaft*=Quaternion.LookRotation(Vector3.right,Vector3.up);
                rightHand+=new Vector3(.041f,-.044f,-.099f)*hurt;
                leftHand+=new Vector3(.018f,.095f,.026f)*hurt;
                rightHand+=shoulders;leftHand+=shoulders;
                // The Soldier can start with two visible props. In that idle
                // pose keep each hand on its own side. Once the shield leaves
                // the rendered loadout, ease back to the shared grip.
                float guardGoal=soldier&&guard&&guard.enabled&&carrying?1f:0f;
                guardBlend=dt<=0?guardGoal:Mathf.MoveTowards(guardBlend,guardGoal,dt*5.5f);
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
                    if(cue=="Reload")leftHand=Vector3.Lerp(leftHand,shoulders+
                        new Vector3(-.163f,-.266f,-.035f),Pulse(action,.06f,.204f,.31f,.635f));
                }
                rightHand=Vector3.Lerp(rightHand,new Vector3(.259f,.075f,.03f),fallen);
                leftHand=Vector3.Lerp(leftHand,new Vector3(-.264f,.117f,.073f),fallen);
                shaft=Quaternion.Slerp(shaft,Quaternion.Euler(87,24,0),fallen);
                offhand=Quaternion.Slerp(offhand,Quaternion.Euler(84,-27,0),fallen);
                Vector3 elbow=Vector3.Lerp(new Vector3(0,-.77f,-.71f),new Vector3(0,-.14f,-.85f),fallen);
                var shield=guard&&guard.enabled?Vector3.Lerp(new Vector3(-.53f,.085f,1),Vector3.up,fallen):Vector3.zero;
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
