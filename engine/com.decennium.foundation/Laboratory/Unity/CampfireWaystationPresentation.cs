#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        private Transform environmentRoot;
        private bool? environmentApproach;
        private bool? originalSceneFog;
        private readonly List<Material> environmentMaterials=new List<Material>();
        private readonly List<Texture2D> environmentTextures=new List<Texture2D>();
        private readonly List<Mesh> environmentMeshes=new List<Mesh>();
        private sealed class SceneLightState
        {
            public Light Light;public Color Color;public float Intensity,Strength,Bias,NormalBias;
        }
        private readonly List<SceneLightState> waystationLightStates=new List<SceneLightState>();
        private readonly Dictionary<string,Transform> waystationContacts=new Dictionary<string,Transform>();
        private bool waystationLightingApplied;
        private UnityEngine.Rendering.AmbientMode savedAmbientMode;
        private Color savedAmbientSky,savedAmbientEquator,savedAmbientGround;
        private bool IsWaystation=>view?.Snapshot!=null&&CampfireApproachProfile.IsSelected(view.Snapshot);

        public static Vector3 Position(Snapshot snapshot,string actorId)
        {
            // ObservationGeometry.Position delegates to this public exact resolver.
            var point=WorldPositionResolver.Position(snapshot,actorId);
            return Position(point.X,point.Y);
        }
        private static Vector3 Position(RuleQuantity x,RuleQuantity y)
            =>new Vector3(((float)((double)x.Numerator/x.Denominator)-2)*Cell,0,((float)((double)y.Numerator/y.Denominator)-2)*Cell);

        public static bool CanDisplayActor(Snapshot snapshot,string actorId)
        {
            if(snapshot==null)return false;
            if(!CampfireApproachProfile.IsSelected(snapshot))return true;
            if(!CampfireApproachProfile.IsLocal(snapshot,actorId))return false;
            return CampfireSourceScenario.Party.Contains(actorId)||CampfireSourceScenario.Party.Any(observer=>
                CampfireApproachProfile.IsLocal(snapshot,observer)&&ObservationRules.CanSee(snapshot,observer,actorId));
        }
        // The scouting overlay is a fixed briefing, separate from party vision.
        // Never use these positions for targeting, AI, route finding or combat FX.
        private static bool TryScoutedPosition(Snapshot snapshot,string actorId,out Vector3 position)
        {
            position=Vector3.zero;
            if(!CampfireScoutedProfile.Staging(snapshot)||!CampfireSourceScenario.Enemies.Contains(actorId))return false;
            position=Position(CampfireApproachProfile.StartX(actorId),CampfireApproachProfile.StartY(actorId));
            return true;
        }
        internal static bool TryPresentedPosition(Snapshot snapshot,string actorId,out Vector3 position)
            =>TryPresentedPosition(snapshot,actorId,out position,null);

        private static bool TryPresentedPosition(Snapshot snapshot,string actorId,out Vector3 position,
            Dictionary<string,IReadOnlyList<ObservationKnownLocation>> locations)
        {
            position=Vector3.zero;
            if(snapshot==null)return false;
            if(!CampfireApproachProfile.IsSelected(snapshot)||CampfireSourceScenario.Party.Contains(actorId)){
                if(!CanDisplayActor(snapshot,actorId))return false;
                position=Position(snapshot,actorId);return true;
            }
            if(!CampfireApproachProfile.IsLocal(snapshot,actorId))return false;
            foreach(string observer in CampfireSourceScenario.Party){
                if(!CampfireApproachProfile.IsLocal(snapshot,observer)||!ObservationRules.CanSee(snapshot,observer,actorId))continue;
                // This map belongs to one Synchronize call. Known locations alone
                // never authorize showing an enemy. Require direct sight above.
                if(locations==null||!locations.TryGetValue(observer,out var rows)){
                    rows=ObservationRules.KnownLocations(snapshot,observer);
                    locations?.Add(observer,rows);
                }
                var known=rows.FirstOrDefault(x=>x.ActorId==actorId);
                if(known!=null){position=Position(known.X,known.Y);return true;}
            }
            return false;
        }
        private static bool MapCell(Snapshot s,int x,int y)=>CampfireApproachProfile.IsSelected(s)
            ?x>=0&&y>=0&&x<CampfireApproachProfile.Width&&y<CampfireApproachProfile.Height:x>=0&&y>=0&&x<5&&y<5;
        private static bool FireCell(Snapshot s,int x,int y)=>CampfireApproachProfile.IsSelected(s)
            ?x==CampfireApproachProfile.FireX(s)&&y==CampfireApproachProfile.FireY(s):CampfireHazardProfile.IsCell(x,y);

        private void EnsureEnvironment(Snapshot snapshot)
        {
            bool approach=snapshot!=null&&CampfireApproachProfile.IsSelected(snapshot);
            if(!originalSceneFog.HasValue)originalSceneFog=RenderSettings.fog;
            RenderSettings.fog=approach?false:originalSceneFog.Value;
            if(environmentRoot!=null&&environmentApproach==approach)return;
            RestoreWaystationLighting();waystationContacts.Clear();
            if(environmentRoot!=null){environmentRoot.gameObject.SetActive(false);Destroy(environmentRoot.gameObject);}
            foreach(var value in environmentMaterials){materials.Remove(value);if(value!=null)Destroy(value);}environmentMaterials.Clear();
            foreach(var value in environmentTextures){textures.Remove(value);if(value!=null)Destroy(value);}environmentTextures.Clear();
            foreach(var value in environmentMeshes){meshes.Remove(value);if(value!=null)Destroy(value);}environmentMeshes.Clear();
            foreach(var marker in moveMarkers){
                foreach(var line in marker.GetComponentsInChildren<LineRenderer>(true)){var material=line.sharedMaterial;materials.Remove(material);if(material!=null)Destroy(material);}
                marker.SetActive(false);Destroy(marker);
            }
            moveMarkers.Clear();fire=null;
            environmentRoot=new GameObject(approach?"Source133 forest camp and weathered ruins":"Legacy campfire clearing").transform;
            environmentRoot.SetParent(transform,false);
            int materialStart=materials.Count,textureStart=textures.Count,meshStart=meshes.Count;
            if(approach)BuildWaystation(snapshot);else BuildLegacyEnvironment();
            environmentMaterials.AddRange(materials.Skip(materialStart));environmentTextures.AddRange(textures.Skip(textureStart));environmentMeshes.AddRange(meshes.Skip(meshStart));
            environmentApproach=approach;
            if(approach)FrameRestoredParty(snapshot);
            else {focus=new Vector3(.767f,.3f,-4.9f);yaw=35;zoom=8.2f;}
            if(routeLine!=null)routeLine.enabled=false;if(aimOutline!=null)aimOutline.enabled=false;
            UpdateFireOutline(snapshot);CameraPose(true);
        }
        private void FrameRestoredParty(Snapshot snapshot)
        {
            // Replacing a history on the same terrain can move the entire party off camera.
            // Only the scouted setup also frames the authored camp positions.
            manualPan=wasManualPan=false;
            if(snapshot.Revision==0||CampfireScoutedProfile.Staging(snapshot)){
                FrameApproach(snapshot);
            }else{
                var party=CampfireSourceScenario.Party;
                var target=party.OrderByDescending(id=>snapshot.Lives.Any(l=>l.ActorId==id&&l.Hp>0))
                    .ThenByDescending(id=>id==view.SelectedActor).First();
                focus=Position(snapshot,target)+Vector3.up*.3f;
                yaw=-58;zoom=5.1f;
            }
        }
        private void UpdateFireOutline(Snapshot snapshot)
        {
            if(fireOutline==null)return;
            int x=snapshot!=null&&CampfireApproachProfile.IsSelected(snapshot)?CampfireApproachProfile.FireX(snapshot):CampfireHazardProfile.CellX;
            int y=snapshot!=null&&CampfireApproachProfile.IsSelected(snapshot)?CampfireApproachProfile.FireY(snapshot):CampfireHazardProfile.CellY;
            var center=Position(x,y);float half=Cell*.5f;
            fireOutline.SetPositions(new[]{center+new Vector3(-half,.07f,-half),center+new Vector3(-half,.07f,half),center+new Vector3(half,.07f,half),center+new Vector3(half,.07f,-half)});
        }
        private void ClampFocus()
        {
            if(!IsWaystation){focus.x=Mathf.Clamp(focus.x,-6,6);focus.z=Mathf.Clamp(focus.z,-6,6);return;}
            var first=Position(0,0);var last=Position(CampfireApproachProfile.Width-1,CampfireApproachProfile.Height-1);
            focus.x=Mathf.Clamp(focus.x,first.x-Cell,last.x+Cell);focus.z=Mathf.Clamp(focus.z,first.z-Cell,last.z+Cell);
        }
        // Presentation palette: moss/earth/slate, worn canvas, amber hearth. These visuals
        // do not change the source133 normal-light, opaque-cell or hazard predicates.
        private void BuildWaystation(Snapshot snapshot)
        {
            var earth=Material("Forest loam and worn camp paths",Color.white);
            var shade=new ForestShade();
            var rock=new[]{Material("Cool banded slate",new Color(.389f,.419f,.405f)),
                Material("Iron in pale granite",new Color(.49f,.432f,.364f)),
                Material("Slate in deep shade",new Color(.285f,.305f,.312f))};
            var stoneTexture=WaystationStoneTexture();
            foreach(var material in rock){material.mainTexture=stoneTexture;if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",stoneTexture);}
            var wood=Material("Pine bark and charred wood",new Color(.327f,.208f,.136f));
            var needles=Material("Deep forest needles",new Color(.049f,.102f,.109f));
            var needlesLight=Material("Silver pine tips",new Color(.102f,.187f,.175f));
            var moss=Material("Cushion moss",new Color(.275f,.367f,.16f));
            var cloth=Material("Weathered canvas",new Color(.697f,.519f,.337f));
            var darkCloth=Material("Camp rust wool",new Color(.429f,.185f,.093f));
            var iron=Material("Camp blackened iron",new Color(.14f,.15f,.135f));
            // Keep separate grain directions on split pine and the reed cloth.
            wood.mainTexture=CampSurfaceTexture(true);
            cloth.mainTexture=darkCloth.mainTexture=CampSurfaceTexture(false);
            BuildWaystationGround(earth);
            var contactTexture=WaystationSoftDisc();
            var contact=Material("Soft ground contact",new Color(.009f,.01f,.016f,.93f),true);contact.mainTexture=contactTexture;
            foreach(string id in CampfireSourceScenario.Party.Concat(CampfireSourceScenario.Enemies)){
                var shadow=GroundDisc("Visible actor ground contact",Vector3.zero,new Vector2(2.08f,1.60f),contact);
                shadow.gameObject.SetActive(false);waystationContacts.Add(id,shadow);
            }
            BuildNaturalOutcrops(rock,shade);
            var hearth=Position(CampfireApproachProfile.FireX(snapshot),CampfireApproachProfile.FireY(snapshot));
            BuildFire(hearth,rock[1],wood);
            EnhanceWaystationFire(hearth,contactTexture);
            shade.Cast(hearth,1.74f,1.74f,.22f);
            // Low bedrolls and supplies sit between cell centers. They are traversable
            // dressing, with no colliders, inventory claims, hidden cover or light rules.
            CampBedroll(Position(10,8)+new Vector3(.65f,0,.76f),-38,cloth,darkCloth,shade);
            CampBedroll(Position(9,10)+new Vector3(.58f,0,-.55f),19,darkCloth,cloth,shade);
            CampBedroll(Position(6,9)+new Vector3(.62f,0,.68f),-67,cloth,darkCloth,shade);
            CampBedroll(Position(6,10)+new Vector3(.60f,0,.50f),-51,darkCloth,cloth,shade);
            CampBedroll(Position(10,10)+new Vector3(.56f,0,-.59f),37,cloth,darkCloth,shade);
            CampBedroll(Position(11,8)+new Vector3(.56f,0,.65f),-24,darkCloth,cloth,shade);
            for(int i=0;i<4;i++){
                var log=Shape("Split camp firewood",PrimitiveType.Cylinder,hearth+new Vector3(1.43f+(i%2)*.10f,.12f+(i/3)*.10f,-.47f+i*.14f),new Vector3(.13f+(i%2)*.02f,.32f+i*.035f,.13f),wood);
                log.transform.rotation=Quaternion.Euler(i*4,0,81+i*6);
            }
            var pot=Shape("Small blackened camp pot",PrimitiveType.Sphere,hearth+new Vector3(-1.12f,.19f,.86f),new Vector3(.43f,.35f,.43f),iron);
            Shape("Pot rim",PrimitiveType.Cylinder,pot.transform.position+Vector3.up*.13f,new Vector3(.45f,.025f,.45f),iron);
            var supplies=Position(10,9)+new Vector3(.86f,0,.80f);
            shade.Cast(supplies+Vector3.forward*.23f,1.31f,.84f,.36f);
            shade.Cast(hearth+new Vector3(1.49f,0,-.26f),.82f,.55f,.20f);
            for(int i=0;i<3;i++){
                var sack=Shape("Low canvas provision sack",PrimitiveType.Sphere,supplies+new Vector3((i-1)*.38f,.19f,(i%2)*.28f),new Vector3(.42f,.38f,.51f),i%2==0?cloth:darkCloth);
                sack.transform.rotation=Quaternion.Euler(0,17+i*39,8-i*6);
                Shape("Tied canvas sack neck",PrimitiveType.Sphere,sack.transform.position+new Vector3(.04f,.19f,-.03f),new Vector3(.12f,.08f,.13f),darkCloth);
            }
            // These are cosmetic travel supplies for an occupied waypoint, not new items,
            // fortifications or Prepared Ground facts. Lore describes ordered expedition
            // signs; no faction insignia, trap, weapon stock or magical fixture is invented.
            for(int i=0;i<2;i++){
                var pack=Shape("Worn travel pack",PrimitiveType.Cube,supplies+new Vector3(-.38f+i*.32f,.18f,.53f),new Vector3(.28f,.40f,.22f),darkCloth);
                pack.transform.rotation=Quaternion.Euler(7,23+i*31,-9+i*14);
                var strap=Shape("Travel pack binding",PrimitiveType.Cube,pack.transform.position,new Vector3(.06f,.42f,.235f),cloth);strap.transform.rotation=pack.transform.rotation;
            }
            // A pair of flattened cloths and small bowls makes a recognizable resting camp,
            // not extra inventory or obstacles. No loose prop covers an actor anchor.
            var clothAt=hearth+new Vector3(1.5f,.015f,1.65f);
            var clothRoot=Shape("Folded camp eating cloth",PrimitiveType.Cube,clothAt,new Vector3(.63f,.025f,.46f),darkCloth);
            clothRoot.transform.rotation=Quaternion.Euler(0,-19,0);
            for(int i=0;i<2;i++)Shape("Low wooden camp bowl",PrimitiveType.Sphere,clothAt+new Vector3(i*.25f-.13f,.055f,i*.12f-.06f),new Vector3(.19f,.07f,.19f),wood);
            // Only the existing opaque rear outcrops carry tall canvas. Nothing
            // in the travelled area creates a new movement or sight boundary.
            DressForestEdge(wood,needles,needlesLight,moss,rock[0],shade,cloth,darkCloth);
            DressHearth(hearth,wood,iron,shade);
            var groundTexture=WaystationGroundTexture(shade);earth.mainTexture=groundTexture;
            if(earth.HasProperty("_BaseMap"))earth.SetTexture("_BaseMap",groundTexture);
            ApplyWaystationLighting();
            // Existing URP ACES/bloom/vignette profile remains untouched. All temporary
            // light/ambient changes are restored on legacy profile change and destruction.
            // Visible light never changes normal-light detection, cover or knowledge.
        }
        private void ApplyWaystationLighting()
        {
            savedAmbientMode=RenderSettings.ambientMode;savedAmbientSky=RenderSettings.ambientSkyColor;
            savedAmbientEquator=RenderSettings.ambientEquatorColor;savedAmbientGround=RenderSettings.ambientGroundColor;
            waystationLightingApplied=true;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.334f,.419f,.549f);
            RenderSettings.ambientEquatorColor=new Color(.21f,.263f,.342f);
            RenderSettings.ambientGroundColor=new Color(.115f,.093f,.098f);
            foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)){
                if(light.name!="Moonlight"&&light.name!="Clearing fill")continue;
                waystationLightStates.Add(new SceneLightState{Light=light,Color=light.color,Intensity=light.intensity,Strength=light.shadowStrength,Bias=light.shadowBias,NormalBias=light.shadowNormalBias});
                bool key=light.name=="Moonlight";
                light.color=key?new Color(.665f,.842f,1):new Color(1,.835f,.658f);light.intensity=key?1.51f:.265f;
                if(key){light.shadowStrength=.89f;light.shadowBias=.018f;light.shadowNormalBias=.14f;}
            }
        }
        private void RestoreWaystationLighting()
        {
            if(!waystationLightingApplied)return;
            RenderSettings.ambientMode=savedAmbientMode;RenderSettings.ambientSkyColor=savedAmbientSky;
            RenderSettings.ambientEquatorColor=savedAmbientEquator;RenderSettings.ambientGroundColor=savedAmbientGround;
            foreach(var state in waystationLightStates)if(state.Light!=null){state.Light.color=state.Color;state.Light.intensity=state.Intensity;state.Light.shadowStrength=state.Strength;state.Light.shadowBias=state.Bias;state.Light.shadowNormalBias=state.NormalBias;}
            waystationLightStates.Clear();waystationLightingApplied=false;
        }
        private void UpdateWaystationContacts(Snapshot snapshot)
        {
            if(!IsWaystation)return;
            foreach(var pair in waystationContacts){
                bool visible=bodies.TryGetValue(pair.Key,out var body)&&body.Root.gameObject.activeInHierarchy
                    &&(body.Scouted||CanDisplayActor(snapshot,pair.Key));
                pair.Value.gameObject.SetActive(visible);
                if(visible)pair.Value.position=new Vector3(body.Root.position.x,.008f,body.Root.position.z);
            }
        }
        public void FocusSelectedActor()=>FocusActor(view?.SelectedActor);
        public void FocusCampsite()
        {
            if(!IsWaystation)return;
            ManualCamera();FitCampsite(view.Snapshot);
        }
        private void FitCampsite(Snapshot s)
        {
            var firePoint=Position(CampfireApproachProfile.FireX(s),CampfireApproachProfile.FireY(s));
            // Use the same observed or fixed scouted positions as the displayed models.
            // CameraPose eases to this destination and still permits free rotation and pan.
            var rotation=Quaternion.Euler(ApproachCameraPitch,yaw,0);
            var inverse=Quaternion.Inverse(rotation);
            var bounds=new Bounds(inverse*firePoint,Vector3.zero);
            bool contact=false;
            foreach(string enemy in CampfireSourceScenario.Enemies){
                if(TryPresentedPosition(s,enemy,out var point)){
                    if(s.Lives.Single(x=>x.ActorId==enemy).Dead)continue;
                }else if(!TryScoutedPosition(s,enemy,out point))continue;
                bounds.Encapsulate(inverse*point);contact=true;
            }
            if(!contact){
                focus=firePoint+new Vector3(-Cell*.35f,.3f,Cell*.8f);
                zoom=5.1f;
            }else{
                foreach(string actor in CampfireSourceScenario.Party)
                    if(TryPresentedPosition(s,actor,out var point)&&s.Lives.Any(l=>l.ActorId==actor&&!l.Dead))bounds.Encapsulate(inverse*point);
                // Reserve the ground rings and the space above each actor for its name and HP.
                bounds.SetMinMax(bounds.min-new Vector3(1.3f,.8f,0),bounds.max+new Vector3(1.3f,2.2f,0));
                CampsiteViewport(out float bottom,out float top);
                zoom=Mathf.Clamp(Mathf.Max(bounds.size.x/(1.9f*tacticalCamera.aspect),bounds.size.y/(2*(top-bottom))),5.1f,25f);
                // Invert CameraPose's dock shift, putting the projected mid-point in the
                // usable vertical interval. Keep focus on the normal pan plane.
                float dockOffset=Mathf.Lerp(.32f,.24f,Mathf.InverseLerp(540,900,tacticalCamera.pixelHeight));
                var center=rotation*(bounds.center+Vector3.up*(zoom*(1+dockOffset-top-bottom)));
                var forward=rotation*Vector3.forward;
                focus=center+forward*((.3f-center.y)/forward.y);
            }
            focusVelocity=Vector3.zero;zoomVelocity=0;manualPan=wasManualPan=false;ClampFocus();
        }
        private void CampsiteViewport(out float bottom,out float top)
        {
            bottom=.28f;top=.84f;
            var hud=view.GetComponent<UIDocument>()?.rootVisualElement.Q<VisualElement>("campfire-hud");
            if(hud==null||!(hud.worldBound.height>0))return;
            var header=hud.Q<VisualElement>("campfire-header");
            var dock=hud.Q<VisualElement>("campfire-bottom-dock");
            if(header==null||dock==null)return;
            var feedback=hud.Q<Label>(className:"feedback");
            float lower=dock.worldBound.yMin;
            if(feedback!=null&&feedback.resolvedStyle.opacity>.1f&&feedback.worldBound.height>0)lower=Mathf.Min(lower,feedback.worldBound.yMin);
            var frame=hud.worldBound;
            float high=(frame.yMax-header.worldBound.yMax)/frame.height-.02f;
            float low=(frame.yMax-lower)/frame.height+.02f;
            // A wrapped corner readout or a transient caption doesn't occlude
            // the entire playfield. Avoid pulling all the way out to fit it.
            if(high>low){
                bottom=Mathf.Clamp(low,.20f,.31f);
                top=Mathf.Clamp(high,.79f,.88f);
            }
        }
        private void FocusActor(string actor)
        {
            var snapshot=view?.Snapshot;
            if(snapshot==null||string.IsNullOrEmpty(actor)||!CanDisplayActor(snapshot,actor)||!TryPresentedPosition(snapshot,actor,out var point))return;
            ManualCamera();zoom=Mathf.Min(zoom,IsWaystation?3.55f:4.8f);focus=point+Vector3.up*.3f;focusVelocity=Vector3.zero;manualPan=wasManualPan=false;ClampFocus();
            // CameraPose eases to the HUD-safe composition; no selection or native write.
        }
        private Texture2D CampSurfaceTexture(bool bark)
        {
            const int size=128;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){
                name=bark?"Pine grain and knots":"Weathered, woven linen",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float broad=Mathf.PerlinNoise(71+x*.041f,59+y*.035f);
                float fleck=Mathf.PerlinNoise(11+x*.32f,17+y*.29f);
                float v;
                if(bark){
                    float furrow=Mathf.PerlinNoise(4+x*.23f+broad*1.36f,25+y*.025f);
                    v=.55f+.27f*fleck+.22f*broad+.16f*furrow-.27f*GroundBlend(.52f,.66f,furrow);
                }else{
                    float weave=((x^y)&2)==0?.055f:0;
                    v=.69f+.29f*broad+.168f*fleck-weave;
                }
                pixels[y*size+x]=new Color(v,v,v,1);
            }
            texture.SetPixels(pixels);texture.Apply(true,true);textures.Add(texture);
            return texture;
        }

        private Texture2D WaystationStoneTexture()
        {
            const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Fine slate grain and weathering",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float n=Mathf.PerlinNoise(x*.047f+9,y*.052f+37),grain=Mathf.PerlinNoise(x*.52f+19,y*.55f+11);
                // Broken fractures fade into patches of lichen.
                float seam=Mathf.Pow(Mathf.Abs(Mathf.Sin(y*.19f+x*.032f+n*2.3f)),28);
                float fleck=Mathf.PerlinNoise(x*.15f+65,y*.16f+13);
                var stone=Color.Lerp(new Color(.54f,.547f,.573f),new Color(1,.99f,.926f),n*.72f+grain*.28f);
                float lichen=GroundBlend(.53f,.74f,n*.55f+fleck*.30f+grain*.15f);
                pixels[y*size+x]=Color.Lerp(stone,new Color(.743f,.892f,.463f),lichen)*(.79f+grain*.44f-seam*fleck*.40f);
            }
            texture.SetPixels(pixels);texture.Apply(true,true);textures.Add(texture);return texture;
        }
        private Texture2D WaystationSoftDisc()
        {
            const int size=64;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Soft contact and hearth glow",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float dx=(x+.5f)/size*2-1,dy=(y+.5f)/size*2-1;
                pixels[y*size+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-dx*dx-dy*dy),2));
            }
            texture.SetPixels(pixels);texture.Apply(false,true);textures.Add(texture);return texture;
        }
        private Transform GroundDisc(string name,Vector3 at,Vector2 size,Material material)
        {
            // A shared quad supplies only a soft cosmetic contact/glow, never collision.
            var go=new GameObject(name);go.transform.SetParent(environmentRoot,false);go.transform.position=at;
            var mesh=new Mesh{name=name};mesh.vertices=new[]{new Vector3(-size.x*.5f,0,-size.y*.5f),new Vector3(-size.x*.5f,0,size.y*.5f),new Vector3(size.x*.5f,0,size.y*.5f),new Vector3(size.x*.5f,0,-size.y*.5f)};
            mesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;return go.transform;
        }
        private Texture2D HearthFlame()
        {
            // A soft, tapered tongue of flame with a pale core and a ragged rim.
            // A slight random tilt breaks up parallel edges between rising flames.
            const int size=64;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){
                name="Licked flame edge",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float t=(y+.5f)/size,u=2*(x+.5f)/size-1;
                float ripple=Mathf.PerlinNoise(18+x*.09f,13+y*.14f)-.5f;
                float width=(.59f-.44f*t)+.14f*Mathf.Sin(Mathf.PI*t);
                float edge=Mathf.Abs(u+.18f*Mathf.Sin(t*7)*t+ripple*.28f)/width;
                float mask=GroundBlend(0,.22f,t)*(1-GroundBlend(.52f,1,t));
                float alpha=(1-GroundBlend(.09f,1.05f,edge))*mask;
                pixels[y*size+x]=new Color(1,.77f+.22f*alpha,.48f+.49f*alpha,alpha*.74f);
            }
            texture.SetPixels(pixels);texture.Apply(false,true);textures.Add(texture);
            return texture;
        }

        private void EnhanceWaystationFire(Vector3 hearth,Texture2D softDisc)
        {
            var flames=environmentRoot.GetComponentsInChildren<ParticleSystem>().First(p=>p.name=="Campfire flame");
            var main=flames.main;main.startLifetime=new ParticleSystem.MinMaxCurve(.49f,1.16f);main.startSpeed=new ParticleSystem.MinMaxCurve(1.28f,1.97f);
            var tongueEmission=flames.emission;tongueEmission.rateOverTime=49;
            var tongues=flames.GetComponent<ParticleSystemRenderer>();
            tongues.renderMode=ParticleSystemRenderMode.Billboard;
            tongues.alignment=ParticleSystemRenderSpace.View;
            tongues.sharedMaterial.mainTexture=HearthFlame();
            main.startSize3D=true;
            main.startSizeX=new ParticleSystem.MinMaxCurve(.31f,.68f);
            main.startSizeY=new ParticleSystem.MinMaxCurve(.78f,1.48f);
            main.startRotation=new ParticleSystem.MinMaxCurve(-.24f,.24f);
            tongues.sharedMaterial.color=new Color(3.75f,2.16f,1.34f);
            var noise=flames.noise;noise.enabled=true;noise.strength=.18f;noise.frequency=.8f;noise.scrollSpeed=.62f;
            if(fire!=null){fire.transform.position=hearth+Vector3.up*2.1f;fire.range=15;fire.intensity=HearthIntensity();fire.color=new Color(1,.565f,.223f);fire.shadowStrength=.66f;fire.shadowBias=.022f;}
            var glow=Material("Soft warm hearth bounce",new Color(1,.414f,.084f,.115f),true);glow.mainTexture=softDisc;
            GroundDisc("Warm firelight on ground",hearth+Vector3.up*.015f,new Vector2(12.2f,12.2f),glow);
            var sprite=FlameTexture();
            for(int pass=0;pass<2;pass++){
                bool smoke=pass==1;var go=new GameObject(smoke?"Thin rising camp smoke":"Drifting camp sparks");go.transform.SetParent(environmentRoot,false);go.transform.position=hearth+Vector3.up*(smoke?.75f:.35f);go.transform.rotation=Quaternion.Euler(-90,0,0);
                var particles=go.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);particles.useAutoRandomSeed=false;particles.randomSeed=(uint)(1331408+pass);
                var m=particles.main;m.startLifetime=smoke?new ParticleSystem.MinMaxCurve(2.2f,3.4f):new ParticleSystem.MinMaxCurve(.8f,1.6f);m.startSpeed=smoke?new ParticleSystem.MinMaxCurve(.45f,.8f):new ParticleSystem.MinMaxCurve(1.2f,2.1f);
                m.startSize=smoke?new ParticleSystem.MinMaxCurve(.48f,.83f):new ParticleSystem.MinMaxCurve(.065f,.128f);m.startColor=smoke?new Color(.36f,.36f,.40f,.29f):new Color(3,1.3f,.22f,.9f);m.maxParticles=smoke?18:48;m.simulationSpace=ParticleSystemSimulationSpace.World;
                var emission=particles.emission;emission.rateOverTime=smoke?5:18;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=smoke?.28f:.33f;shape.angle=smoke?10:24;
                var size=particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,smoke?AnimationCurve.Linear(0,.65f,1,2.6f):AnimationCurve.Linear(0,1,1,.1f));
                var tint=particles.colorOverLifetime;tint.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(smoke?.48f:1,.18f),new GradientAlphaKey(0,1)});tint.color=new ParticleSystem.MinMaxGradient(gradient);
                var drift=particles.velocityOverLifetime;drift.enabled=true;drift.space=ParticleSystemSimulationSpace.World;drift.x=smoke?-.31f:-.17f;drift.z=.12f;
                var material=Material(smoke?"Transparent smoke wisps":"Ember spark light",smoke?Color.white:new Color(6,2.7f,.8f),true);material.mainTexture=smoke?sprite:softDisc;
                particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;particles.Play();
            }
            // Particles have fixed cosmetic seeds and no collision; smoke is not a native obscurer.
        }
        // Most texels cover the playable 15 x 13 cells. The outer band continues
        // below the tree line without stretching one blurry color across the arena.
        private static float ForestCoordinate(float uv,float start)
        {
            if(uv<.075f)return start+15*uv/.075f;
            if(uv>.925f)return start+35+15*(uv-.925f)/.075f;
            return start+15+20*(uv-.075f)/.85f;
        }
        private static float ClearingWear(float gx,float gy,float broad,float fine)
        {
            float x=gx-8,y=gy-8;
            float angle=Mathf.Atan2(y,x),r=3.5f+.33f*Mathf.Sin(angle*3)+.4f*Mathf.Cos(angle*7);
            float jitter=(broad-.5f)*.96f+(fine-.5f)*.38f;
            float camp=(1-GroundBlend(r-1,r+.5f,new Vector2(x*.91f,y).magnitude+jitter))*(.68f+broad*.24f);
            float prep=1-GroundBlend(.97f,2.4f,new Vector2((gx-3.5f)*.76f,gy-1.45f).magnitude+jitter);
            float path=Mathf.Min(SegmentDistance(gx,gy,3.8f,1.4f,1,3.3f),SegmentDistance(gx,gy,1,3.3f,1.2f,8.7f));
            path=Mathf.Min(path,SegmentDistance(gx,gy,1.2f,8.7f,7.3f,9.1f));
            path=Mathf.Min(path,SegmentDistance(gx,gy,9.8f,7.5f,13,2.2f));
            path=Mathf.Min(path,SegmentDistance(gx,gy,3.7f,1.5f,8.2f,2.3f));
            path=Mathf.Min(path,SegmentDistance(gx,gy,8.2f,2.3f,9.45f,5.4f));
            path=Mathf.Min(path,SegmentDistance(gx,gy,9.45f,5.4f,8.0f,8.2f));
            float campPath=Mathf.Min(SegmentDistance(gx,gy,6.1f,9.5f,8,8),SegmentDistance(gx,gy,8,8,10.8f,8.4f));
            campPath=Mathf.Min(campPath,SegmentDistance(gx,gy,8,8,9.7f,10.1f));
            float worn=Mathf.Max(Mathf.Max(camp,prep*.79f),1-GroundBlend(.20f,.73f,path+jitter*.59f));
            return Mathf.Max(worn,1-GroundBlend(.18f,.52f,campPath+jitter*.41f));
        }
        // Soft contact and directional penumbra are painted into one static
        // albedo map. Only moving actors need their own ground-contact quads.
        // Use the inverse of ForestCoordinate on its central, high-resolution band.
        private sealed class ForestShade
        {
            public const int Size=1024;
            private const float Scale=Size*.85f/20;
            private readonly byte[] shade=new byte[Size*Size];

            public void Cast(Vector3 p,float width,float depth,float height,float angle=0)
            {
                // The light in CampfireAmbush3D projects toward -X and +Z.
                var drift=new Vector3(-.48f,0,.68f)*height;
                Stamp(p+drift*.73f,width*.89f,depth*.89f,angle,.21f+height*.24f,86);
                Stamp(p+drift*.28f,width,depth,angle,.16f+height*.12f,112);
                Stamp(p,width*.95f,depth*.95f,angle,.19f,165);
            }

            public void Stamp(Vector3 p,float width,float depth,float angle,float softness,int strength)
            {
                float x0=Size*.075f+(p.x/Cell+5)*Scale-.5f;
                float y0=Size*.075f+(p.z/Cell+6)*Scale-.5f;
                float radius=(.5f*(width+depth)+softness)*Scale/Cell;
                int xMin=Mathf.Max(0,(int)(x0-radius)),xMax=Mathf.Min(Size-1,(int)(x0+radius));
                int yMin=Mathf.Max(0,(int)(y0-radius)),yMax=Mathf.Min(Size-1,(int)(y0+radius));
                float c=Mathf.Cos(angle*Mathf.Deg2Rad)*Cell/Scale,s=Mathf.Sin(angle*Mathf.Deg2Rad)*Cell/Scale;
                for(int y=yMin;y<=yMax;y++)for(int x=xMin;x<=xMax;x++){
                    float a=(x-x0)*c-(y-y0)*s,b=(x-x0)*s+(y-y0)*c;
                    float u=2*a/width,v=2*b/depth;
                    float distance=(Mathf.Sqrt(u*u+v*v)-1)*Mathf.Min(width,depth)*.5f;
                    int k=y*Size+x;
                    float weight=strength*(1-GroundBlend(-.08f,softness,distance));
                    if(weight>shade[k])shade[k]=(byte)weight;
                }
            }
            public float At(int index)=>shade[index]/255f;
        }
        private Texture2D WaystationGroundTexture(ForestShade shade)
        {
            const int size=ForestShade.Size;
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float gx=ForestCoordinate((x+.5f)/size,-18),gy=ForestCoordinate((y+.5f)/size,-19);
                float broad=Mathf.PerlinNoise(gx*.55f+73,gy*.55f+29),fine=Mathf.PerlinNoise(gx*6.5f+17,gy*6.5f+61);
                float grain=Mathf.PerlinNoise(gx*28.7f+29,gy*28.7f+81);
                float leaf=Mathf.PerlinNoise(gx*11.4f+12,gy*7.1f+23);
                float mottling=Mathf.PerlinNoise(gx*1.53f+12,gy*1.53f+41);
                float wear=ClearingWear(gx,gy,broad,fine);
                // Reuse the noise samples above for small-scale contrast at the edges of the paths.
                float turf=GroundBlend(.23f,.77f,broad*.34f+fine*.24f+leaf*.42f);
                Color grass=Color.Lerp(new Color(.102f,.154f,.142f),new Color(.316f,.353f,.197f),turf);
                Color dirt=Color.Lerp(new Color(.242f,.173f,.139f),new Color(.499f,.404f,.31f),mottling*.44f+broad*.56f);
                float track=GroundBlend(.18f,.76f,wear+(leaf-.5f)*.53f+(grain-.5f)*.27f);
                Color c=Color.Lerp(grass,dirt,track)*(.606f+fine*.29f+grain*.52f);
                // Broken highlights follow exposed aggregate and leaf fragments.
                if(grain>.70f)c=Color.Lerp(c,new Color(.52f,.47f,.376f),.32f);
                if(leaf>.65f)c=Color.Lerp(c,new Color(.169f,.109f,.069f),.27f);
                // Cool, damp grooves along the rock feet, feathered into the grass.
                if(gx>.82f&&gx<9.18f&&gy>2.82f&&gy<9.18f){
                    float east=gx-Mathf.Clamp(gx,2,8),north=gy-Mathf.Clamp(gy,6,8);
                    float cleft=Mathf.Sqrt(Mathf.Min(east*east+(gy-4)*(gy-4),north*north+(gx-4)*(gx-4)));
                    float moist=1-GroundBlend(.19f,.90f,cleft+(fine-.5f)*.55f);
                    c=Color.Lerp(c,new Color(.106f,.144f,.078f),moist*.75f);
                }
                // Cool broken patches under branches set off the ochre hearth.
                float dapple=Mathf.PerlinNoise(24+gx*.72f+gy*.36f,28+gy*.8f-gx*.39f);
                float lit=GroundBlend(.30f,.72f,dapple+.18f*(mottling-.5f)+.27f*(leaf-.5f));
                c*=Color.Lerp(new Color(.725f,.78f,.84f),new Color(1.113f,1.108f,1.12f),lit);
                float distance=new Vector2(gx-8,gy-8).magnitude;
                c=Color.Lerp(c,new Color(.495f,.28f,.123f),.28f*(1-GroundBlend(.73f,3.35f,distance)));
                c=Color.Lerp(c,new Color(.111f,.079f,.062f),.86f*(1-GroundBlend(.34f,.78f,distance+fine*.12f)));
                // Keep the forest beyond the arena in deep, uniform shadow
                // before the low-resolution edge band of the mesh begins.
                float margin=Mathf.Min(Mathf.Min(gx,14-gx),Mathf.Min(gy,12-gy));
                float fringe=GroundBlend(-2.02f,.92f,margin+.46f*(broad-.5f));
                c=Color.Lerp(new Color(.033f,.052f,.065f),c,.02f+.98f*fringe);
                float occlusion=shade.At(y*size+x);
                if(occlusion>0)c*=new Color(1-occlusion,1-.968f*occlusion,1-.84f*occlusion);
                c.a=1;
                pixels[y*size+x]=c;
            }
            return FinishedFloor(pixels);
        }

        // Keep expensive route and canopy sampling at the original resolution.
        // Fine-grained relief sits on a second, denser lattice. Its shallow
        // pits and stone lips pick up light from the same side as the moon.
        private static int[] SoilRelief()
        {
            const int size=256;
            var rng=new System.Random(512462);
            var field=new float[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                field[y*size+x]=Range(rng,-.22f,.22f);
            }
            // Flattened pebbles, compacted ruts and short pine needles.
            // Wrap each brush across the edge so the repeat has no seams.
            for(int i=0;i<3072;i++){
                int x0=rng.Next(size),y0=rng.Next(size);
                float angle=Range(rng,-Mathf.PI,Mathf.PI);
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                float length=Range(rng,1.3f,4.6f);
                float breadth=i%6==0?.61f:Range(rng,.68f,2.28f);
                float h=Range(rng,.28f,.86f)*(i%5==0?-1:1);
                int reach=Mathf.CeilToInt(Mathf.Max(length,breadth));
                for(int dy=-reach;dy<=reach;dy++)for(int dx=-reach;dx<=reach;dx++){
                    float u=(dx*c+dy*s)/length,v=(dy*c-dx*s)/breadth;
                    float t=1-u*u-v*v;
                    if(t>0)field[((y0+dy)&255)*size+((x0+dx)&255)]+=h*t;
                }
            }
            var relief=new int[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                int k=y*size+x;
                float gradient=field[((y+1)&255)*size+((x-1)&255)]-field[((y-1)&255)*size+((x+1)&255)];
                relief[k]=Mathf.Clamp(252+(int)(field[k]*47+gradient*78),153,366);
            }
            return relief;
        }

        private Texture2D FinishedFloor(Color32[] baseColor)
        {
            const int size=ForestShade.Size;
            const int width=size*2;
            var relief=SoilRelief();
            // Write directly to the texture's CPU-side level zero. Applying
            // the mip chain discards this memory, including on compact GPUs.
            var texture=new Texture2D(width,width,TextureFormat.RGBA32,true){
                name="Forest floor, split shale and compacted paths",wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,anisoLevel=2};
            var pixels=texture.GetPixelData<Color32>(0);
            // Reconstruct between the four nearest samples. Weights 9:3:3:1
            // are the bilinear weights at a quarter texel in both directions.
            for(int y=0;y<width;y++){
                int row=(y>>1)*size;
                int other=Mathf.Clamp(row+((y&1)==0?-size:size),0,size*(size-1));
                for(int x=0;x<width;x++){
                    int i=x>>1,j=Mathf.Clamp(i+((x&1)==0?-1:1),0,size-1);
                    var a=baseColor[row+i];var b=baseColor[row+j];
                    var c=baseColor[other+i];var d=baseColor[other+j];
                    int light=relief[((y&255)<<8)+(x&255)];
                    int r=(9*a.r+3*(b.r+c.r)+d.r)*light>>12;
                    int g=(9*a.g+3*(b.g+c.g)+d.g)*light>>12;
                    int blue=(9*a.b+3*(b.b+c.b)+d.b)*light>>12;
                    pixels[y*width+x]=new Color32((byte)Mathf.Min(255,r),(byte)Mathf.Min(255,g),(byte)Mathf.Min(255,blue),255);
                }
            }
            texture.Apply(true,true);textures.Add(texture);
            return texture;
        }

        private static float GroundBlend(float from,float to,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,value));
        private static float SegmentDistance(float x,float y,float ax,float ay,float bx,float by)
        {
            var p=new Vector2(x,y);var a=new Vector2(ax,ay);var ab=new Vector2(bx-ax,by-ay);
            return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude)).magnitude;
        }
        private void BuildWaystationGround(Material material)
        {
            // A single uninterrupted ground surface, never a grid of rendered tiles.
            var mesh=new Mesh{name="Continuous forest floor"};
            float[] stops={0,.075f,.925f,1};
            var vertices=new Vector3[16];var uv=new Vector2[16];var indices=new List<int>(54);
            for(int y=0;y<4;y++)for(int x=0;x<4;x++){
                int i=x+4*y;
                vertices[i]=new Vector3((ForestCoordinate(stops[x],-18)-2)*Cell,-.035f,(ForestCoordinate(stops[y],-19)-2)*Cell);
                uv[i]=new Vector2(stops[x],stops[y]);
                if(x<3&&y<3)indices.AddRange(new[]{i,i+4,i+5,i,i+5,i+1});
            }
            mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var go=new GameObject("Continuous dirt and grass clearing");go.transform.SetParent(environmentRoot,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        private void BuildNaturalOutcrops(Material[] stone,ForestShade shade)
        {
            var remaining=new List<Vector2Int>();
            for(int x=0;x<CampfireApproachProfile.Width;x++)for(int y=0;y<CampfireApproachProfile.Height;y++){
                if(!CampfireApproachProfile.Opaque(x,y))continue;
                remaining.Add(new Vector2Int(x,y));
                // Exactly the original 14 boxes, with original centers and heights.
                // Render meshes are separate so the native cell pattern is not a visual tile.
                float h=1.24f+((x*11+y*7)%7)*.145f;
                var solid=new GameObject("Native opaque footprint "+x+","+y);solid.transform.SetParent(environmentRoot,false);solid.transform.position=Position(x,y);
                var box=solid.AddComponent<BoxCollider>();box.center=new Vector3(0,h*.5f,0);box.size=new Vector3(Cell,h,Cell);
            }
            var neighbors=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
            while(remaining.Count>0){
                var group=new List<Vector2Int>{remaining[0]};remaining.RemoveAt(0);
                for(int i=0;i<group.Count;i++)foreach(var direction in neighbors){var next=group[i]+direction;if(remaining.Remove(next))group.Add(next);}
                int x0=group.Min(c=>c.x),x1=group.Max(c=>c.x),y0=group.Min(c=>c.y),y1=group.Max(c=>c.y);
                // All four accepted components are rectangles. Keep a future irregular
                // component safe rather than drawing rock over an unsupported open cell.
                if(group.Count!=(x1-x0+1)*(y1-y0+1))foreach(var cell in group)NaturalRockGroup(cell.x,cell.y,cell.x,cell.y,stone,shade);
                else NaturalRockGroup(x0,y0,x1,y1,stone,shade);
            }
        }
        // Keep the original facets and UVs, but submit one mesh per stone
        // material per outcrop. The native cell colliders are separate.
        private sealed class LedgeBatch
        {
            public readonly List<Vector3> Vertices=new List<Vector3>();
            public readonly List<Vector2> UV=new List<Vector2>();
            public readonly List<int> Triangles=new List<int>();
        }
        private void NaturalRockGroup(int x0,int y0,int x1,int y1,Material[] stone,ForestShade shade)
        {
            Vector3 a=Position(x0,y0),b=Position(x1,y1),center=(a+b)*.5f;
            float width=(x1-x0+1)*Cell,depth=(y1-y0+1)*Cell;
            var footprint=new Rect(a.x-Cell*.5f,a.z-Cell*.5f,width,depth);
            bool horizontal=width>=depth;float length=horizontal?width:depth;
            int seed=x0*53+y0*97;
            // The northern obstacles are the two low, closed canvas shelters.
            // Keep their collision exactly as authored. No stone intersects the cloth.
            if(y0==11&&(x0==6||x0==9)&&x1==x0+1)return;
            RockScree(footprint,horizontal,stone[2],seed);
            var ledges=new LedgeBatch[stone.Length];
            for(int i=0;i<ledges.Length;i++)ledges[i]=new LedgeBatch();
            var rng=new System.Random(seed);
            Vector3 At(float along,float across)
            {
                var offset=horizontal?new Vector3(along,0,across):new Vector3(across,0,along);
                return center+offset-Vector3.up*.054f;
            }
            // Read as two different ledges with an eroded saddle, irregular
            // shoulders and tapered ends.
            void Slab(float t,float shift,float span,float widthAcross,float height,float angle,int hue)
            {
                var at=At((t-.5f)*length,shift);
                var size=horizontal?new Vector3(span,height,widthAcross):new Vector3(widthAcross,height,span);
                OrganicRock(ledges[hue],at,size,angle,rng.Next(),footprint);
                if(span>1)shade.Cast(at,size.x,size.z,height,angle);
            }
            if(horizontal&&x1-x0==6){
                Slab(.078f,-.10f,2.48f,1.74f,.83f, 16,1);
                Slab(.183f, .24f,2.41f,1.38f,1.35f, 23,0);
                Slab(.292f,-.20f,3.77f,1.46f,1.69f,-12,0);
                Slab(.455f, .11f,2.91f,1.53f,.87f, 18,2);
                Slab(.608f,-.27f,3.18f,1.31f,1.18f,-10,1);
                Slab(.704f, .27f,2.65f,1.56f,1.78f, 10,0);
                Slab(.814f, .08f,3.73f,1.45f,1.38f, 15,2);
                Slab(.938f,-.24f,2.18f,1.16f,.62f,-24,1);
            }else if(!horizontal&&y1-y0==2){
                Slab(.122f,.17f,1.50f,1.74f,.65f,-19,0);
                Slab(.326f,-.16f,2.96f,1.44f,1.15f,-11,1);
                Slab(.569f,.22f,2.71f,1.52f,1.58f,13,0);
                Slab(.826f,-.12f,2.33f,1.32f,.93f,-20,2);
            }else{
                Slab(.50f,0,length,1.54f,1.02f,0,0);
            }
            // A broad shelf at the base and smaller fragments on either side
            // keep the full opaque strip readable without a straight vertical rim.
            int count=Mathf.CeilToInt(length/1.83f);
            for(int i=0;i<count;i++){
                float t=(i+Range(rng,.30f,.70f))/count;
                Slab(t,Range(rng,.39f,.64f)*(i%2==0?-1:1),Range(rng,1.13f,2.56f),
                    Range(rng,.60f,1.08f),Range(rng,.38f,.86f),Range(rng,-28,23),rng.Next(3));
            }
            for(int i=0;i<length*2.25f;i++){
                float t=Range(rng,.022f,.978f),lateral=Range(rng,.61f,.92f)*(i%2==0?-1:1);
                float scale=Range(rng,.34f,1.04f);
                Slab(t,lateral,.88f*scale,.54f*scale,.39f*scale,Range(rng,0,180),rng.Next(3));
            }
            for(int i=0;i<ledges.Length;i++){
                var ledge=ledges[i];
                if(ledge.Vertices.Count>0)RenderOutcropMesh("Weathered slate ledge",Vector3.zero,
                    ledge.Vertices.ToArray(),ledge.UV.ToArray(),ledge.Triangles,stone[i]);
            }
        }
        private void RockScree(Rect footprint,bool horizontal,Material material,int seed)
        {
            float length=horizontal?footprint.width:footprint.height;int rows=Mathf.CeilToInt(length/.55f)+1;
            var vertices=new Vector3[rows*5];var uv=new Vector2[vertices.Length];var indices=new List<int>();
            for(int i=0;i<rows;i++)for(int j=0;j<5;j++){
                float t=i/(float)(rows-1),v=j*.25f;
                float edge=Mathf.Sin(i*2.10f+seed*.12f)*.048f+.060f;
                float side=Mathf.Lerp(edge,1-edge,v);
                float x=footprint.xMin+footprint.width*(horizontal?t:side),z=footprint.yMin+footprint.height*(horizontal?side:t);
                float ridge=Mathf.Sin(v*Mathf.PI)*Mathf.Sin(t*Mathf.PI);
                int k=i*5+j;vertices[k]=new Vector3(x,-.10f+ridge*(.51f+.19f*Mathf.Sin(seed+i*1.71f+j)),z);uv[k]=new Vector2(x*.57f,z*.57f);
                if(i<rows-1&&j<4){int q=k+5;if(horizontal){indices.AddRange(new[]{k,k+1,q,q,k+1,q+1});}else{indices.AddRange(new[]{k,q,k+1,q,k+6,k+1});}}
            }
            RenderOutcropMesh("Continuous irregular scree bed",Vector3.zero,vertices,uv,indices,material);
        }
        private static void OrganicRock(LedgeBatch ledge,Vector3 at,Vector3 size,float turn,int seed,Rect footprint)
        {
            const int sides=8,rings=6;
            var vertices=new Vector3[sides*rings+1];var uv=new Vector2[vertices.Length];var indices=new List<int>();
            var random=new System.Random(seed);
            float split=Range(random,.31f,.65f);
            var radius=new[]{1.13f,.96f,.91f,.68f,.76f,.49f};
            var heights=new[]{-.12f,.14f,split,split+.036f,.80f,.918f};
            float skew=Range(random,-.17f,.17f),slope=Range(random,-.18f,.16f);
            var rotation=Quaternion.Euler(0,turn,0);
            for(int i=0;i<sides;i++){
                float phi=(i+Range(random,-.17f,.17f))*Mathf.PI*2/sides;
                float dx=Mathf.Cos(phi),dz=Mathf.Sin(phi);
                float grain=Range(random,.76f,1.11f);
                float rake=1+dx*slope+Range(random,-.08f,.08f);
                for(int r=0;r<rings;r++){
                    float half=radius[r]*.5f*grain*Range(random,.91f,1.09f);
                    float x=(dx*half+heights[r]*skew)*size.x;
                    float z=(dz*half-heights[r]*skew*.39f)*size.z;
                    float y=size.y*heights[r]*rake;
                    var p=at+rotation*new Vector3(x,y,z);
                    // Compress the outermost facets to keep their shape inside the footprint.
                    p.x=InsetRidge(p.x,footprint.xMin,footprint.xMax);
                    p.z=InsetRidge(p.z,footprint.yMin,footprint.yMax);
                    int k=r*sides+i;vertices[k]=p-at;
                    uv[k]=new Vector2((p.x-p.z*.47f)*.48f,p.y*.53f+p.z*.27f);
                    if(r<rings-1){int n=r*sides+(i+1)%sides,u=k+sides,un=n+sides;indices.AddRange(new[]{k,u,un,k,un,n});}
                }
            }
            int top=sides*rings;
            for(int i=0;i<sides;i++){
                int j=(rings-1)*sides+i;
                vertices[top]+=vertices[j]/sides;uv[top]+=uv[j]/sides;
                indices.AddRange(new[]{top,(rings-1)*sides+(i+1)%sides,j});
            }
            vertices[top]+=Vector3.up*(size.y*.094f);
            // Split the normals at the facets so these read as fractured, layered
            // stone rather than smoothly interpolated round forms.
            foreach(int index in indices){
                ledge.Triangles.Add(ledge.Vertices.Count);
                ledge.Vertices.Add(at+vertices[index]);
                ledge.UV.Add(uv[index]);
            }
        }
        private static float InsetRidge(float value,float min,float max)
        {
            const float border=.34f;
            if(value<min+border)return min+border*border/(min+2*border-value);
            if(value>max-border)return max-border*border/(value-max+2*border);
            return value;
        }
        private void RenderOutcropMesh(string name,Vector3 at,Vector3[] vertices,Vector2[] uv,List<int> triangles,Material material)
        {
            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var go=new GameObject(name);go.transform.SetParent(environmentRoot,false);go.transform.position=at;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            // Never a mesh collider: the original authoritative cell boxes above are retained.
        }
        private void CampBedroll(Vector3 p,float angle,Material blanket,Material trim,ForestShade shade)
        {
            var root=new GameObject("Low camp bedroll").transform;root.SetParent(environmentRoot,false);root.position=p;root.rotation=Quaternion.Euler(0,angle,0);
            shade.Cast(p,.84f,1.45f,.10f,angle);
            var quilt=new ForestBatch(blanket);
            var seam=new ForestBatch(trim);
            // Fold the padded bedding down to the earth. The silhouettes and
            // the direction of the folds differ from one bed to the next.
            Vector3 Stitch(int x,int z)
            {
                float u=x/6f,v=z/12f;
                float phase=angle*.35f+v*13+u*4;
                float loft=x==0||x==6||z==0||z==12?-.037f:
                    .038f+.029f*Mathf.Sin(phase)+.015f*Mathf.Sin(phase*2.73f);
                return root.TransformPoint((u-.5f)*.82f+.02f*Mathf.Cos(phase),
                    loft,(v-.5f)*1.41f+.017f*Mathf.Sin(phase));
            }
            for(int z=0;z<12;z++)for(int x=0;x<6;x++){
                var a=Stitch(x,z);var b=Stitch(x,z+1);var c=Stitch(x+1,z+1);var d=Stitch(x+1,z);
                var layer=z==2||z==9?seam:quilt;
                layer.Face(a,b,c);layer.Face(a,c,d);
            }
            quilt.Finish(this,"Worn sleeping mat");
            seam.Finish(this,"Bedroll woven edge");
            var pillow=Shape("Small flattened camp pillow",PrimitiveType.Sphere,p,new Vector3(.46f,.13f,.25f),trim);
            pillow.transform.SetParent(root,true);pillow.transform.localPosition=new Vector3(.03f,.073f,-.43f);pillow.transform.localRotation=Quaternion.Euler(0,-8,0);
            var roll=Shape("Rolled wool blanket",PrimitiveType.Cylinder,p,new Vector3(.24f,.36f,.24f),trim);
            roll.transform.SetParent(root,true);roll.transform.localPosition=new Vector3(0,.109f,.46f);roll.transform.localRotation=Quaternion.Euler(0,0,90);
        }
    }
}
#endif
