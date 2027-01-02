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
        private readonly HashSet<Vector2Int> volleyCenters=new HashSet<Vector2Int>();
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
        private Command primaryForecast;
        private int primaryFrame=-1;
        // References identify which forecast reached the pointer. The view always
        // resolves the live command on confirmation, never submits this reference.
        private struct ShotGuide
        {
            public Command Option;
            public Snapshot State;
            public IReadOnlyList<Command> Options;
            public CommandKind? Kind;
            public string Mode;
            public int Frame;
        }
        private ShotGuide pointerShot,shownShot;

        public static bool NeedsShotPreview(Command current,Command shown,int shownFrame,int frame)
        {
            if(current==null)return false;
            bool shot=current.Actor==CampfireSourceRosterContent.Soldier&&(current.Kind==CommandKind.AttackRepeatingCrossbow
                ||current.Kind==CommandKind.SniperShot||current.Kind==CommandKind.WarningShot||current.Kind==CommandKind.CoveringFire);
            if(!shot&&current.Kind!=CommandKind.AttackMeleeWeapon&&current.Kind!=CommandKind.UseDivineSmite)return false;
            return !ReferenceEquals(current,shown)||shownFrame!=frame-1;
        }

        internal static bool CanCommitAimedAttack(Command current,Command shown,int shownFrame,int frame,bool selected)
            =>selected&&current!=null&&!NeedsShotPreview(current,shown,shownFrame,frame);

        private void ObserveShotPointer(Command option,Body target)
        {
            pointerShot=default;
            if(option==null||target==null||target.Id!=option.Target||option.Actor!=view.SelectedActor
                ||option.ExpectedRevision!=view.Revision||!CampfireCommanderProfile.IsSelected(view.Snapshot))return;
            if(view.IsTargeting){
                if(view.TargetingKind!=option.Kind||!view.HighlightAim||view.AimedActor!=target.Id)return;
            }else if(option.Kind!=CommandKind.AttackRepeatingCrossbow&&option.Kind!=CommandKind.AttackMeleeWeapon)return;
            pointerShot=new ShotGuide{Option=option,State=view.Snapshot,Options=view.AvailableOptions,
                Kind=view.TargetingKind,Mode=view.TargetMode,Frame=Time.frameCount};
        }

        private bool HoldForShotPreview(Body target,Vector2 point,bool primary)
        {
            // BeginPrimaryAttackTarget changes from hover to explicit aim on this
            // click. Recheck the armed choice, including when no hover preceded it.
            var current=view.ArmedShot;
            if(current==null)return false;
            ObserveShotPointer(view.PointerForecastOption,target);
            var previous=shownShot;
            bool sameMode=primary?!previous.Kind.HasValue:
                previous.Kind==pointerShot.Kind&&previous.Mode==pointerShot.Mode;
            var shown=sameMode&&previous.State==pointerShot.State&&previous.Options==pointerShot.Options
                ?previous.Option:null;
            // A passive hover never arms a paid attack. Require a deliberate click,
            // the exact same admitted option and an uninterrupted rendered preview.
            if(CanCommitAimedAttack(current,shown,previous.Frame,Time.frameCount,!primary&&view.ShotSelected(current))
                &&ReferenceEquals(pointerShot.Option,current))return false;
            view.MarkShotPreview(current);
            view.ShowTargetHint(view.TargetingPointerHint,point,this);
            ObserveShotPointer(view.PointerForecastOption,target);
            return true;
        }

        private void PublishShotGuide()
        {
            // Only count a complete, uninterrupted pointer frame. A HUD click,
            // camera cut, new encounter, changed aim or dropped hover invalidates it.
            var shot=pointerShot;
            shownShot=default;
            if(shot.Option==null||shot.Frame!=Time.frameCount||shot.State!=view.Snapshot
                ||shot.Options!=view.AvailableOptions||view.SelectedActor!=shot.Option.Actor
                ||shot.Kind!=view.TargetingKind||shot.Mode!=view.TargetMode||view.CombatLogOpen
                ||!view.CanIssueWorldIntent||navigation.Active||!UnityEngine.Rendering.OnDemandRendering.willCurrentFrameRender)return;
            if(shot.Kind.HasValue&&(!view.HighlightAim||view.AimedActor!=shot.Option.Target))return;
            shownShot=shot;
        }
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
            if(WatchAim(kind))return new Color(.45f,.8f,1);
            if(kind==CommandKind.SuppressionFire)return GuideHostile;
            return target!=null&&target.HealthFlag!=null&&target.HealthFlag.gameObject.activeSelf?GuideHostile:GuideTeal;
        }
        // Only Overwatch uses the minimum corner. Both Suppression and Consecrate use centers.
        private static Vector3 AimCenter(CommandKind? kind,int x,int y)
            =>WatchAim(kind)?Position(x+1,y+1):Position(x,y);
        private static float AimExtent(CommandKind? kind)
            =>Cell*(kind==CommandKind.UseConsecrate?3.5f:WatchAim(kind)||kind==CommandKind.SuppressionFire?1.5f:.5f);

        private void ShowPrimaryGuide(Body body,Vector2 point)
        {
            if(primaryState!=view.Snapshot||primaryOptions!=view.AvailableOptions
                ||primaryActor!=view.SelectedActor||primaryTarget!=body){
                primaryState=view.Snapshot;primaryOptions=view.AvailableOptions;
                primaryActor=view.SelectedActor;primaryTarget=body;
                primaryEligible=view.PreviewPrimaryWeapon(body.Id,out primaryApproach,out primaryText);
                primaryForecast=primaryEligible&&!primaryApproach?view.PointerForecastOption:null;
            }
            if(!primaryEligible){ClearPointerPreview();return;}
            primaryFrame=Time.frameCount;
            if(primaryApproach){
                // The planner uses the observed target, not the cell under the cursor.
                ShowPointerRoute(0,0,body.Id,point,true);
            }else{
                if(pointerRouteRevision>=0)ClearPointerPreview();
                view.ShowTargetHint(primaryText,point,this,primaryForecast!=null);
                ObserveShotPointer(primaryForecast,body);
            }
        }
        private void CacheGuideChoices()
        {
            if(guideState==view.Snapshot&&guideOptions==view.AvailableOptions&&guideActor==view.SelectedActor
                &&guideKind==view.TargetingKind&&guideMode==view.TargetMode)return;
            guideState=view.Snapshot;guideOptions=view.AvailableOptions;guideActor=view.SelectedActor;
            guideKind=view.TargetingKind;guideMode=view.TargetMode;
            eligiblePoints.Clear();eligibleBodies.Clear();volleyCenters.Clear();
            if(view.IsGroundTargeting){
                for(int i=0;i<guideOptions.Count;i++){
                    var intent=CampfireActionPresentationCatalog.Intent(guideOptions[i]);
                    if(intent.Actor!=guideActor||intent.Kind!=guideKind)continue;
                    int x=intent.X,y=intent.Y;
                    if(intent.Kind==CommandKind.SuppressionFire&&!volleyCenters.Add(new Vector2Int(x,y)))continue;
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
            if(watchLabel!=null)watchLabel.gameObject.SetActive(false);
            ResetCoverGuides();
            if(guideRenderer!=null)guideRenderer.enabled=false;
            if(aimOutline!=null)aimOutline.enabled=false;
            if(routeLine!=null)routeLine.enabled=false;
            guideState=null;guideOptions=null;primaryState=null;primaryOptions=null;
            shownShot=pointerShot=default;primaryForecast=null;
        }
        private void LateUpdate()
        {
            ObservePlayback();
            PoseCharacters();
            if(view==null||!view.isActiveAndEnabled||tacticalCamera==null||navigation==null||IsFollowingAttack){
                HideTacticalGuides();return;
            }
            PublishShotGuide();
            bool aiming=view.IsTargeting&&view.CanIssueWorldIntent&&!navigation.Active;
            bool primary=primaryFrame==Time.frameCount&&view.CanIssueWorldIntent&&!view.IsTargeting&&!navigation.Active
                &&primaryState==view.Snapshot&&primaryTarget.Root.gameObject.activeInHierarchy&&!primaryTarget.Dead;
            bool route=routeLine!=null&&routeLine.enabled;
            if(!aiming&&aimOutline!=null)aimOutline.enabled=false;
            bool protection=PrepareCoverGuides(primary,aiming,route);
            bool watch=ShowWatchZone();
            if(!watch&&watchLabel!=null)watchLabel.gameObject.SetActive(false);
            if(!aiming&&!route&&!primary&&!protection&&!watch){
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
            if(watch)DrawWatchZone(width);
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
                    var center=target.Root.position+Vector3.up*ReticleHeight;
                    bool chosen=view.BolsterChosen(target.Id)||view.CommanderPicked(target.Id);
                    DrawReticle(center,chosen?GuideGold:GuideColor(guideKind,target),locked||chosen,width);
                    if(locked&&target.Id!=guideActor&&bodies.TryGetValue(guideActor,out var caster)&&caster.Root.gameObject.activeInHierarchy)
                        DrawAimLine(caster.Root.position,target.Root.position,width);
                }
                if(view.IsGroundTargeting||view.EditingVolley)DrawGroundGuides(width);
                if(view.HighlightApproach&&view.HasAim&&view.AimedActor!=null&&bodies.TryGetValue(view.AimedActor,out var foe)
                    &&foe.Root.gameObject.activeInHierarchy&&!foe.Dead)
                    DrawReticle(foe.Root.position+Vector3.up*.1f,pointerRouteValid?GuideGold:GuideBlocked,true,width);
            }
            if(protection)DrawCoverGuides(width);
            guideRenderer.enabled=guideIndices.Count>0;
            if(!guideRenderer.enabled)return;
            guideMesh.Clear();
            guideMesh.SetVertices(guideVertices);guideMesh.SetColors(guideColors);
            guideMesh.SetTriangles(guideIndices,0,true);
        }

        private void DrawGroundGuides(float width)
        {
            if(guideKind==CommandKind.UseCunningMovement){DrawCunningGuides(width);return;}
            var tint=GuideColor(guideKind,null);
            // Mark the exact points in the current admitted set, including opening intents.
            for(int i=0;i<eligiblePoints.Count;i++)
                GuideDiamond(eligiblePoints[i]+Vector3.up*.076f,WatchAim(guideKind)?Mathf.Max(.135f,width*3.8f):width*2.3f,
                    FadeGuide(tint,WatchAim(guideKind)?.92f:.64f));
            bool locked=view.EditingVolley;
            if(!locked&&(!view.HasAim||!aimOutline.enabled))return;
            var center=AimCenter(guideKind,locked?view.VolleyX:view.AimedX,locked?view.VolleyY:view.AimedY)+Vector3.up*.089f;
            var extent=AimExtent(guideKind);
            if(!locked&&!view.HighlightAim)tint=GuideBlocked;
            if(guideKind==CommandKind.SuppressionFire&&!locked&&view.HighlightAim){
                foreach(var body in bodies.Values)
                    if(body.Root.gameObject.activeInHierarchy&&!body.Dead&&view.CommanderPicked(body.Id))
                        DrawReticle(body.Root.position+Vector3.up*.1f,GuideGold,true,width);
            }
            var x=Vector3.right*extent;var z=Vector3.forward*extent;
            GuideQuad(center-x-z,center-x+z,center+x+z,center+x-z,FadeGuide(tint,(locked||view.HighlightAim)?.13f:.042f));
            for(int i=0;i<4;i++){
                var corner=center+x+z;
                GuideBar(corner,corner-x.normalized*Cell*.35f,width*2.3f,tint);
                GuideBar(corner,corner-z.normalized*Cell*.35f,width*2.3f,tint);
                var oldX=x;x=z;z=-oldX;
            }
            if(locked||view.HighlightAim&&(WatchAim(guideKind)||guideKind==CommandKind.SuppressionFire)){
                for(int side=-1;side<=1;side+=2){
                    var offset=Vector3.forward*(side*.5f*Cell);
                    GuideBar(center-x+offset,center+x+offset,width*.7f,FadeGuide(tint,.54f));
                    offset=Vector3.right*(side*.5f*Cell);
                    GuideBar(center-z+offset,center+z+offset,width*.7f,FadeGuide(tint,.54f));
                }
            }
            if(guideKind!=CommandKind.SuppressionFire)DrawReticle(center,tint,true,width);
        }

        private const float ReticleHeight=.10f;
        private static float ReticleRadius(bool locked)=>locked?.99f:.85f;
        private void DrawReticle(Vector3 center,Color tint,bool locked,float width)
        {
            // Four open arcs and in-pointing gold nibs distinguish a legal target
            // from the permanent allegiance circle even against bright firelight.
            float radius=ReticleRadius(locked);
            float stroke=width*(locked?1.72f:.92f);
            // Reserve the bright, complete reticle for the pointed or chosen
            // figure. A fine broken arc is enough to show other legal targets.
            if(!locked)tint=FadeGuide(tint,.73f);
            float gap=locked?.30f:.48f;
            for(int quadrant=0;quadrant<4;quadrant++){
                float axis=quadrant*Mathf.PI*.5f;
                var dir=Polar(axis);var right=new Vector3(-dir.z,0,dir.x);
                float spread=locked?.115f:.082f;
                var point=center+dir*(radius-.085f);
                var basePoint=center+dir*(radius+.12f);
                GuideQuad(point,basePoint-right*spread,basePoint+right*spread,point,locked?GuidePearl:tint);
                var a=Polar(axis+gap);
                for(int i=1;i<=7;i++){
                    var b=Polar(axis+gap+(Mathf.PI*.5f-2*gap)*i/7f);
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
            int count=routeLine.positionCount;
            if(count<2)return;
            bool moving=navigation.Active;
            bool preview=!moving&&pointerRouteValid&&pointerRoute.Count==count-1
                &&pointerRouteRevision==view.Revision&&pointerRouteActor==view.SelectedActor
                &&pointerRouteKind==view.TargetingKind;
            // Refresh the allowance with every native re-plan. A click does not
            // turn an over-budget destination into an affordable one.
            // The moving line can start with a paid vertex behind the
            // simulation. It consumes no allowance in the new plan.
            int paid=moving?Mathf.Max(0,count-1-navigation.PlannedCells.Count):0;
            int funded=preview?pointerBudgetSteps:navigation.PlannedAllowance+paid;
            bool shortfall=funded<count-1;
            var underlay=moving&&!shortfall?new Color(.025f,.075f,.09f,.7f):Color.clear;
            // Draw the underlay with the trimmed path too. An untrimmed
            // line leaves a dark tail through a translucent moving figure.
            routeLine.startColor=routeLine.endColor=Color.clear;
            routeLine.widthMultiplier=width*2.5f;
            if(!moving&&!preview)return;
            var cells=moving?navigation.PlannedCells:pointerRoute;
            var end=routeLine.GetPosition(0);
            var origin=end;
            bool lastFire=false;
            for(int i=1;i<count;i++){
                var start=end;end=routeLine.GetPosition(i);
                int cell=i-paid-1;
                lastFire=cell<0?FireCell(view.Snapshot,Mathf.RoundToInt(end.x/Cell+2),Mathf.RoundToInt(end.z/Cell+2))
                    :cell<cells.Count&&FireCell(view.Snapshot,cells[cell].x,cells[cell].y);
                bool beyond=i>funded;
                var ink=lastFire?GuideHostile:beyond?FadeGuide(GuidePearl,.58f):moving?FadeGuide(GuidePearl,.81f):GuideTeal;
                // Keep a clean silhouette inside the selection ring. In
                // particular the Thief's veil draws after the ground layer.
                if(!lastFire&&i<=funded){
                    float gap=AllegianceRadius+.09f;
                    var offset=start-origin;
                    if(offset.sqrMagnitude<gap*gap){
                        var direction=(end-start).normalized;
                        float along=Vector3.Dot(offset,direction);
                        float trim=Mathf.Sqrt(gap*gap-offset.sqrMagnitude+along*along)-along;
                        start=Vector3.MoveTowards(start,end,trim);
                    }
                }
                var delta=end-start;
                if(delta.sqrMagnitude<.01f)continue;
                if(beyond){
                    for(int j=0;j<4;j++)GuideBar(start+delta*(.05f+j*.25f),start+delta*(.18f+j*.25f),width,ink);
                }else{
                    if(underlay.a>0)GuideBar(start,end,width*2.5f,underlay);
                    GuideBar(start,end,width*3.6f,FadeGuide(ink,.15f));
                    GuideBar(start,end,width*1.08f,ink);
                    // Leave the exact corner and every paid step visible. Avoid
                    // repeating a large arrow on every tile of a straight leg.
                    bool bend=i<funded&&i+1<count&&Vector3.Dot(delta.normalized,(routeLine.GetPosition(i+1)-end).normalized)<.999f;
                    if(i<funded&&!lastFire){
                        GuideDiamond(end,width*(bend?3.35f:1.55f),ink);
                        if(bend)GuideDiamond(end,width*1.9f,GuidePearl);
                    }
                    if(delta.sqrMagnitude>.56f&&(i==1||i==funded||i%3==0||bend||lastFire)){
                        var front=start+delta*.58f;
                        var back=front-delta.normalized*width*4.3f;
                        var side=Vector3.Cross(Vector3.up,delta.normalized)*width*3.45f;
                        var light=lastFire?GuideHostile:GuidePearl;
                        GuideBar(back-side,front,width*1.55f,light);
                        GuideBar(back+side,front,width*1.55f,light);
                    }
                }
                if(i==funded&&shortfall){
                    GuideDiamond(end,width*5.8f,GuideGold);
                    GuideDiamond(end,width*3.4f,new Color(.19f,.095f,.02f));
                }
                if(lastFire)GuideDiamond(end,width*3,GuideHostile);
            }
            // Use the terminal planner cell, including approaches adjacent to a target.
            var tint=lastFire?GuideHostile:shortfall?FadeGuide(GuidePearl,.65f):moving?GuideGold:GuideTeal;
            var x=Vector3.right*(Cell*.46f);var z=Vector3.forward*(Cell*.46f);
            var center=end+Vector3.up*.009f;
            // Hand the destination over to the selection ring as the
            // actor arrives. Preserve danger and over-budget warnings.
            float marker=moving&&!lastFire&&!shortfall
                ?Mathf.SmoothStep(0,1,Mathf.InverseLerp(AllegianceRadius+.08f,Cell,(end-origin).magnitude)):1;
            if(marker<=0)return;
            tint.a*=marker;
            GuideQuad(center-x-z,center-x+z,center+x+z,center+x-z,FadeGuide(tint,(shortfall?.045f:.10f)*marker));
            for(int i=0;i<4;i++){
                var p=center+x+z;
                GuideBar(p,p-x*.47f,width*1.7f,tint);
                GuideBar(p,p-z*.47f,width*1.7f,tint);
                var old=x;x=z;z=-old;
            }
            if(shortfall||lastFire)return;
            GuideDiamond(center,width*4.25f,tint);
            GuideDiamond(center,width*2.35f,FadeGuide(GuidePearl,marker));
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
