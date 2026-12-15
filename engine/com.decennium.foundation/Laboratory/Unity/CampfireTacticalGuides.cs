#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Collections.Generic;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // One collider-free, world-space mesh, rebuilt into reusable buffers. The existing
        // world picker and the source session remain the only routes to an action.
        private Mesh guideMesh;
        private MeshRenderer guideRenderer;
        private readonly List<Vector3> guideVertices=new List<Vector3>(2048);
        private readonly List<Color32> guideColors=new List<Color32>(2048);
        private readonly List<int> guideIndices=new List<int>(3072);
        private readonly List<Body> eligibleBodies=new List<Body>(10);
        private readonly List<Vector3> eligiblePoints=new List<Vector3>(195);
        private Snapshot guideState;
        private IReadOnlyList<Command> guideOptions;
        private string guideActor,guideMode;
        private CommandKind? guideKind;
        private bool pointerCrossesFire;
        private Snapshot primaryState;
        private IReadOnlyList<Command> primaryOptions;
        private string primaryActor,primaryText;
        private Body primaryTarget;
        private bool primaryEligible,primaryApproach;
        private int primaryFrame=-1;
        private static readonly Color GuideGold=new Color(1,.75f,.27f);
        private static readonly Color GuideTeal=new Color(.17f,1,.87f);
        private static readonly Color GuideBlocked=new Color(1,.27f,.17f);
        private static readonly Color GuideHostile=new Color(1,.47f,.23f);
        private static readonly Color GuidePearl=new Color(1,.95f,.73f);
        private float GuideStroke=>Mathf.Clamp(tacticalCamera.orthographicSize*3.6f/Mathf.Max(1,tacticalCamera.pixelHeight),.037f,.099f);
        private static Color FadeGuide(Color tint,float opacity){tint.a=opacity;return tint;}
        private static Color GuideColor(CommandKind? kind,Body target)
        {
            if(kind==CommandKind.UseConsecrate)return GuideGold;
            if(kind==CommandKind.DesignateOverwatch)return new Color(.45f,.8f,1);
            return target!=null&&target.HealthFlag!=null&&target.HealthFlag.gameObject.activeSelf?GuideHostile:GuideTeal;
        }
        // Overwatch commands describe the minimum corner. Consecrate commands describe
        // the center. Their respective 3x3 and 7x7 bounds must not be conflated.
        private static Vector3 AimCenter(CommandKind? kind,int x,int y)
            =>kind==CommandKind.DesignateOverwatch?Position(x+1,y+1):Position(x,y);
        private static float AimExtent(CommandKind? kind)
            =>Cell*(kind==CommandKind.UseConsecrate?3.5f:kind==CommandKind.DesignateOverwatch?1.5f:.5f);

        private void ShowPrimaryGuide(Body body,Vector2 point)
        {
            if(primaryState!=view.Snapshot||primaryOptions!=view.AvailableOptions
                ||primaryActor!=view.SelectedActor||primaryTarget!=body){
                primaryState=view.Snapshot;primaryOptions=view.AvailableOptions;
                primaryActor=view.SelectedActor;primaryTarget=body;
                primaryEligible=view.PreviewPrimaryWeapon(body.Id,out primaryApproach,out primaryText);
            }
            if(!primaryEligible){ClearPointerPreview();return;}
            primaryFrame=Time.frameCount;
            if(primaryApproach){
                // The planner uses the observed target, not the cell under the cursor.
                ShowPointerRoute(0,0,body.Id,point,true);
            }else{
                if(pointerRouteRevision>=0)ClearPointerPreview();
                view.SetWorldPointerHint(primaryText,point);
            }
        }
        private void CacheGuideChoices()
        {
            if(guideState==view.Snapshot&&guideOptions==view.AvailableOptions&&guideActor==view.SelectedActor
                &&guideKind==view.TargetingKind&&guideMode==view.TargetMode)return;
            guideState=view.Snapshot;guideOptions=view.AvailableOptions;guideActor=view.SelectedActor;
            guideKind=view.TargetingKind;guideMode=view.TargetMode;
            eligiblePoints.Clear();eligibleBodies.Clear();
            if(view.IsGroundTargeting){
                for(int i=0;i<guideOptions.Count;i++){
                    var intent=CampfireActionPresentationCatalog.Intent(guideOptions[i]);
                    if(intent.Actor!=guideActor||intent.Kind!=guideKind)continue;
                    int x=intent.X,y=intent.Y;
                    if(intent.Kind==CommandKind.UseConsecrate){
                        var request=intent.GetConsecrateRequest();x=request.X;y=request.Y;
                    }
                    eligiblePoints.Add(AimCenter(guideKind,x,y));
                }
                return;
            }
            foreach(var body in bodies.Values){
                if(!body.Dead&&body.Root.gameObject.activeInHierarchy&&view.HasSelectedTargetAttack(body.Id))
                    eligibleBodies.Add(body);
            }
        }

        private void HideTacticalGuides()
        {
            if(guideRenderer!=null)guideRenderer.enabled=false;
            if(aimOutline!=null)aimOutline.enabled=false;
            if(routeEndpoint!=null)routeEndpoint.enabled=false;
            if(routeLine!=null)routeLine.enabled=false;
            guideState=null;guideOptions=null;primaryState=null;primaryOptions=null;
        }
        private void LateUpdate()
        {
            ObservePlayback();
            PoseCharacters();
            if(view==null||!view.isActiveAndEnabled||tacticalCamera==null||navigation==null||IsFollowingAttack){
                HideTacticalGuides();return;
            }
            bool aiming=view.IsTargeting&&view.CanIssueWorldIntent&&!navigation.Active;
            bool primary=primaryFrame==Time.frameCount&&view.CanIssueWorldIntent&&!view.IsTargeting&&!navigation.Active
                &&primaryState==view.Snapshot&&primaryTarget.Root.gameObject.activeInHierarchy&&!primaryTarget.Dead;
            bool route=routeLine!=null&&routeLine.enabled;
            if(!aiming&&aimOutline!=null)aimOutline.enabled=false;
            if(!aiming&&!route&&!primary){
                if(guideRenderer!=null)guideRenderer.enabled=false;
                guideState=null;guideOptions=null;
                if(primaryState!=view.Snapshot){primaryState=null;primaryOptions=null;}
                return;
            }
            if(guideMesh==null){
                var root=new GameObject("Tactical guides");
                root.transform.SetParent(transform,false);
                guideMesh=new Mesh{name="Route and active target guides"};
                meshes.Add(guideMesh);guideMesh.MarkDynamic();
                root.AddComponent<MeshFilter>().sharedMesh=guideMesh;
                guideRenderer=root.AddComponent<MeshRenderer>();
                guideRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                guideRenderer.receiveShadows=false;
                guideRenderer.sharedMaterial=Material("Tactical ink",Color.white,true);
                guideRenderer.sortingOrder=2;
            }
            guideVertices.Clear();guideColors.Clear();guideIndices.Clear();
            float width=GuideStroke;
            if(route)DrawRouteGuides(width);
            if(primary){
                var center=primaryTarget.Root.position;
                DrawReticle(center+Vector3.up*.10f,primaryApproach?(pointerRouteValid?GuideGold:GuideBlocked):GuideHostile,true,width);
                if(!primaryApproach&&bodies.TryGetValue(primaryActor,out var attacker)&&attacker.Root.gameObject.activeInHierarchy)
                    DrawAimLine(attacker.Root.position,center,width);
            }
            if(aiming){
                CacheGuideChoices();
                for(int i=0;i<eligibleBodies.Count;i++){
                    var target=eligibleBodies[i];
                    if(!target.Root.gameObject.activeInHierarchy||target.Dead)continue;
                    bool locked=view.HasAim&&view.AimedActor==target.Id;
                    var center=target.Root.position+Vector3.up*.10f;
                    DrawReticle(center,GuideColor(guideKind,target),locked,width);
                    if(locked&&target.Id!=guideActor&&bodies.TryGetValue(guideActor,out var caster)&&caster.Root.gameObject.activeInHierarchy)
                        DrawAimLine(caster.Root.position,target.Root.position,width);
                }
                if(view.IsGroundTargeting)DrawGroundGuides(width);
                if(view.HighlightApproach&&view.HasAim&&view.AimedActor!=null&&bodies.TryGetValue(view.AimedActor,out var foe)
                    &&foe.Root.gameObject.activeInHierarchy&&!foe.Dead)
                    DrawReticle(foe.Root.position+Vector3.up*.1f,pointerRouteValid?GuideGold:GuideBlocked,true,width);
            }
            guideRenderer.enabled=guideIndices.Count>0;
            if(!guideRenderer.enabled)return;
            guideMesh.Clear();
            guideMesh.SetVertices(guideVertices);guideMesh.SetColors(guideColors);
            guideMesh.SetTriangles(guideIndices,0,true);
        }

        private void DrawGroundGuides(float width)
        {
            var tint=GuideColor(guideKind,null);
            // Mark the exact points in the current admitted set, including opening intents.
            for(int i=0;i<eligiblePoints.Count;i++)
                GuideDiamond(eligiblePoints[i]+Vector3.up*.076f,width*2.3f,FadeGuide(tint,.64f));
            if(!view.HasAim||!aimOutline.enabled)return;
            var center=AimCenter(guideKind,view.AimedX,view.AimedY)+Vector3.up*.089f;
            var extent=AimExtent(guideKind);
            if(!view.HighlightAim)tint=GuideBlocked;
            var x=Vector3.right*extent;var z=Vector3.forward*extent;
            GuideQuad(center-x-z,center-x+z,center+x+z,center+x-z,FadeGuide(tint,view.HighlightAim?.13f:.042f));
            for(int i=0;i<4;i++){
                var corner=center+x+z;
                GuideBar(corner,corner-x.normalized*Cell*.35f,width*2.3f,tint);
                GuideBar(corner,corner-z.normalized*Cell*.35f,width*2.3f,tint);
                var oldX=x;x=z;z=-oldX;
            }
            if(view.HighlightAim&&guideKind==CommandKind.DesignateOverwatch){
                for(int side=-1;side<=1;side+=2){
                    var offset=Vector3.forward*(side*.5f*Cell);
                    GuideBar(center-x+offset,center+x+offset,width*.7f,FadeGuide(tint,.54f));
                    offset=Vector3.right*(side*.5f*Cell);
                    GuideBar(center-z+offset,center+z+offset,width*.7f,FadeGuide(tint,.54f));
                }
            }
            DrawReticle(center,tint,true,width);
        }

        private void DrawReticle(Vector3 center,Color tint,bool locked,float width)
        {
            // Four open arcs and in-pointing gold nibs distinguish a legal target
            // from the permanent allegiance circle even against bright firelight.
            float radius=locked?.99f:.85f;
            float stroke=width*(locked?1.72f:1.28f);
            for(int quadrant=0;quadrant<4;quadrant++){
                float axis=quadrant*Mathf.PI*.5f;
                var dir=Polar(axis);var right=new Vector3(-dir.z,0,dir.x);
                float spread=locked?.115f:.082f;
                var point=center+dir*(radius-.085f);
                var basePoint=center+dir*(radius+.12f);
                GuideQuad(point,basePoint-right*spread,basePoint+right*spread,point,locked?GuidePearl:tint);
                var a=Polar(axis+.30f);
                for(int i=1;i<=7;i++){
                    var b=Polar(axis+.30f+(Mathf.PI*.5f-.6f)*i/7f);
                    GuideQuad(center+a*(radius-stroke*2),center+b*(radius-stroke*2),
                        center+b*(radius+stroke*2),center+a*(radius+stroke*2),FadeGuide(tint,.12f));
                    GuideQuad(center+a*(radius-stroke*.5f),center+b*(radius-stroke*.5f),
                        center+b*(radius+stroke*.5f),center+a*(radius+stroke*.5f),tint);
                    a=b;
                }
            }
        }
        private static Vector3 Polar(float angle)=>new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
        private void DrawAimLine(Vector3 start,Vector3 end,float width)
        {
            var direction=(end-start).normalized;
            var delta=end-start;
            float length=delta.magnitude;
            // A selection tether between displayed figures, never a ballistic forecast.
            var side=Vector3.Cross(tacticalCamera.transform.forward,direction).normalized*width*.44f;
            var origin=start+Vector3.up*.96f;
            for(float step=.61f;step<length-.51f;step+=.56f){
                var a=origin+step*direction;
                var b=origin+Mathf.Min(length-.48f,step+.37f)*direction;
                GuideQuad(a-side,a+side,b+side,b-side,FadeGuide(GuidePearl,.93f));
            }
        }
        private void DrawRouteGuides(float width)
        {
            // Follow the same live line during playback. No second pathfinder or
            // extrapolated command selection is involved.
            float pulse=Mathf.Repeat(Time.unscaledTime*1.15f,1);
            var tint=pointerRouteTarget!=null?GuideGold:GuideTeal;
            for(int i=1;i<routeLine.positionCount;i++){
                var from=routeLine.GetPosition(i-1);var to=routeLine.GetPosition(i);
                var step=to-from;
                if(step.sqrMagnitude<.1f)continue;
                // Only paint the hovered route. The leading tile is the currently
                // admitted step. Later tiles are faint geometry hints, never promises.
                if(!navigation.Active){
                    var center=to+Vector3.up*.009f;
                    var dx=Vector3.right*(Cell*.46f);var dz=Vector3.forward*(Cell*.46f);
                    bool endpoint=i==routeLine.positionCount-1;
                    GuideQuad(center-dx-dz,center-dx+dz,center+dx+dz,center+dx-dz,
                        FadeGuide(tint,i==1?.16f:.065f));
                    var edge=FadeGuide(tint,endpoint?.85f:i==1?.65f:.28f);
                    for(int corner=0;corner<4;corner++){
                        var p=center+dx+dz;
                        GuideBar(p,p-dx*.46f,width,edge);
                        GuideBar(p,p-dz*.46f,width,edge);
                        var old=dx;dx=dz;dz=-old;
                    }
                }
                GuideBar(from,to,width*4,FadeGuide(tint,.17f));
                GuideBar(from,to,width*.8f,FadeGuide(tint,.88f));
                if(i<routeLine.positionCount-1)GuideDiamond(to,width*2.2f,GuidePearl);
                var tip=from+step*(.32f+.43f*pulse);
                var forward=step.normalized;
                var back=tip-forward*.19f;
                var right=Vector3.Cross(Vector3.up,forward)*.14f;
                var chevron=FadeGuide(GuidePearl,Mathf.Sin(pulse*Mathf.PI));
                GuideBar(back-right,tip,width*1.12f,chevron);
                GuideBar(back+right,tip,width*1.12f,chevron);
            }
            if(routeLine.positionCount<2)return;
            var end=routeLine.GetPosition(routeLine.positionCount-1);
            var marker=pointerCrossesFire?GuideHostile:tint;
            GuideDiamond(end,.15f,GuidePearl);
            for(int i=0;i<4;i++){
                var dir=Polar(i*Mathf.PI*.5f);
                GuideBar(end+dir*.39f,end+dir*.63f,width*1.64f,marker);
            }
        }
        private void GuideDiamond(Vector3 center,float size,Color tint)
        {
            var dx=Vector3.right*size;var dz=Vector3.forward*size;
            GuideQuad(center-dx,center+dz,center+dx,center-dz,tint);
        }
        private void GuideBar(Vector3 start,Vector3 end,float width,Color tint)
        {
            var side=Vector3.Cross(Vector3.up,end-start).normalized*(width*.5f);
            GuideQuad(start-side,start+side,end+side,end-side,tint);
        }
        private void GuideQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint)
        {
            int index=guideVertices.Count;
            guideVertices.Add(a);guideVertices.Add(b);guideVertices.Add(c);guideVertices.Add(d);
            guideColors.Add(tint);guideColors.Add(tint);guideColors.Add(tint);guideColors.Add(tint);
            guideIndices.Add(index);guideIndices.Add(index+1);guideIndices.Add(index+2);
            guideIndices.Add(index);guideIndices.Add(index+2);guideIndices.Add(index+3);
        }
    }
}
#endif
