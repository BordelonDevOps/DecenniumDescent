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
        private static bool TryPresentedPosition(Snapshot snapshot,string actorId,out Vector3 position)
        {
            position=Vector3.zero;
            if(!CanDisplayActor(snapshot,actorId))return false;
            if(!CampfireApproachProfile.IsSelected(snapshot)||CampfireSourceScenario.Party.Contains(actorId)){
                position=Position(snapshot,actorId);return true;
            }
            foreach(string observer in CampfireSourceScenario.Party){
                if(!CampfireApproachProfile.IsLocal(snapshot,observer)||!ObservationRules.CanSee(snapshot,observer,actorId))continue;
                var known=ObservationRules.KnownLocations(snapshot,observer).FirstOrDefault(x=>x.ActorId==actorId);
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
            // Only party positions may influence this framing, never concealed opponents.
            manualPan=wasManualPan=false;
            if(snapshot.Revision==0){
                focus=Vector3.zero;
                foreach(string actor in CampfireSourceScenario.Party)focus+=Position(snapshot,actor);
                focus/=CampfireSourceScenario.Party.Count;focus+=Vector3.up*.3f;
                yaw=-30;zoom=4.8f;
            }else{
                var party=CampfireSourceScenario.Party;
                var target=party.OrderByDescending(id=>snapshot.Lives.Any(l=>l.ActorId==id&&l.Hp>0))
                    .ThenByDescending(id=>id==view.SelectedActor).First();
                focus=Position(snapshot,target)+Vector3.up*.3f;
                zoom=5.3f;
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
            var earth=Material("Forest loam and worn camp paths",new Color(1,.96f,.88f));
            var groundTexture=WaystationGroundTexture();earth.mainTexture=groundTexture;
            if(earth.HasProperty("_BaseMap"))earth.SetTexture("_BaseMap",groundTexture);
            var rock=new[]{Material("Mossy warm slate",new Color(.29f,.32f,.26f)),
                Material("Weathered ochre stone",new Color(.39f,.38f,.30f)),
                Material("Lichen shaded stone",new Color(.24f,.29f,.25f))};
            var stoneTexture=WaystationStoneTexture();
            foreach(var material in rock){material.mainTexture=stoneTexture;if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",stoneTexture);}
            var wood=Material("Pine bark and charred wood",new Color(.17f,.115f,.075f));
            var needles=Material("Deep forest needles",new Color(.075f,.17f,.105f));
            var needlesLight=Material("Sunlit pine tips",new Color(.17f,.27f,.125f));
            var moss=Material("Soft moss and low grass",new Color(.24f,.31f,.14f));
            var cloth=Material("Camp weathered canvas",new Color(.45f,.35f,.22f));
            var darkCloth=Material("Camp faded olive wool",new Color(.26f,.30f,.19f));
            var iron=Material("Camp blackened iron",new Color(.14f,.15f,.135f));
            BuildWaystationGround(earth);
            var contactTexture=WaystationSoftDisc();
            var contact=Material("Soft ground contact",new Color(.045f,.055f,.04f,.38f),true);contact.mainTexture=contactTexture;
            foreach(string id in CampfireSourceScenario.Party.Concat(CampfireSourceScenario.Enemies)){
                var shadow=GroundDisc("Visible actor ground contact",Vector3.zero,new Vector2(1.05f,.8f),contact);
                shadow.gameObject.SetActive(false);waystationContacts.Add(id,shadow);
            }
            BuildNaturalOutcrops(rock,moss,contact);
            var hearth=Position(CampfireApproachProfile.FireX(snapshot),CampfireApproachProfile.FireY(snapshot));
            BuildFire(hearth,rock[1],wood);
            EnhanceWaystationFire(hearth,contactTexture);
            GroundDisc("Camp hearth contact",hearth+Vector3.up*.006f,new Vector2(2.3f,2.3f),contact);
            // Low bedrolls and supplies sit between cell centers. They are traversable
            // dressing, with no colliders, inventory claims, hidden cover or light rules.
            CampBedroll(Position(10,8)+new Vector3(.65f,0,.76f),-38,cloth,darkCloth);
            CampBedroll(Position(9,10)+new Vector3(.58f,0,-.55f),19,darkCloth,cloth);
            CampBedroll(Position(6,9)+new Vector3(.62f,0,.68f),-67,cloth,darkCloth);
            CampBedroll(Position(6,10)+new Vector3(.60f,0,.50f),-51,darkCloth,cloth);
            CampBedroll(Position(10,10)+new Vector3(.56f,0,-.59f),37,cloth,darkCloth);
            CampBedroll(Position(11,8)+new Vector3(.56f,0,.65f),-24,darkCloth,cloth);
            CampSeatLog(Position(7,7)+new Vector3(-.62f,0,.65f),-34,wood,cloth);
            CampSeatLog(Position(9,8)+new Vector3(.67f,0,-.64f),28,wood,cloth);
            CampSeatLog(Position(8,9)+new Vector3(.67f,0,.64f),84,wood,cloth);
            for(int i=0;i<4;i++){
                var log=Shape("Split camp firewood",PrimitiveType.Cylinder,hearth+new Vector3(1.43f+(i%2)*.10f,.12f+(i/3)*.10f,-.47f+i*.14f),new Vector3(.13f+(i%2)*.02f,.32f+i*.035f,.13f),wood);
                log.transform.rotation=Quaternion.Euler(i*4,0,81+i*6);
            }
            var pot=Shape("Small blackened camp pot",PrimitiveType.Sphere,hearth+new Vector3(-1.12f,.19f,.86f),new Vector3(.43f,.35f,.43f),iron);
            Shape("Pot rim",PrimitiveType.Cylinder,pot.transform.position+Vector3.up*.13f,new Vector3(.45f,.025f,.45f),iron);
            var supplies=Position(10,9)+new Vector3(.59f,0,.69f);
            for(int i=0;i<3;i++){
                var sack=Shape("Low canvas provision sack",PrimitiveType.Sphere,supplies+new Vector3((i-1)*.38f,.19f,(i%2)*.28f),new Vector3(.42f,.38f,.51f),i%2==0?cloth:darkCloth);
                sack.transform.rotation=Quaternion.Euler(0,17+i*39,8-i*6);
                Shape("Tied canvas sack neck",PrimitiveType.Sphere,sack.transform.position+new Vector3(.04f,.19f,-.03f),new Vector3(.12f,.08f,.13f),darkCloth);
            }
            // These are cosmetic travel supplies for an occupied waypoint, not new items,
            // fortifications or Prepared Ground facts. Lore describes ordered expedition
            // signs; no faction insignia, trap, weapon stock or magical fixture is invented.
            for(int i=0;i<2;i++){
                var pack=Shape("Worn travel pack",PrimitiveType.Cube,supplies+new Vector3(-.68f+i*.32f,.22f,.61f),new Vector3(.28f,.40f,.22f),darkCloth);
                pack.transform.rotation=Quaternion.Euler(7,23+i*31,-9+i*14);
                var strap=Shape("Travel pack binding",PrimitiveType.Cube,pack.transform.position,new Vector3(.06f,.42f,.235f),cloth);strap.transform.rotation=pack.transform.rotation;
            }
            // A pair of flattened cloths and small bowls makes a recognizable resting camp,
            // not extra inventory or obstacles. No loose prop covers an actor anchor.
            var clothAt=hearth+new Vector3(1.5f,.015f,1.65f);
            var clothRoot=Shape("Folded camp eating cloth",PrimitiveType.Cube,clothAt,new Vector3(.63f,.025f,.46f),darkCloth);
            clothRoot.transform.rotation=Quaternion.Euler(0,-19,0);
            for(int i=0;i<2;i++)Shape("Low wooden camp bowl",PrimitiveType.Sphere,clothAt+new Vector3(i*.25f-.13f,.055f,i*.12f-.06f),new Vector3(.19f,.07f,.19f),wood);
            // Forest silhouettes live beyond the supported map. Interior grass stays
            // ankle-high and sparse, so every playable passage remains readable.
            var random=new System.Random(1331407);
            for(int i=0;i<44;i++){
                float x,y;
                if(i%3==0){x=-2.4f-(float)random.NextDouble()*2.4f;y=-1+(float)random.NextDouble()*17;}
                else if(i%3==1){x=16.2f+(float)random.NextDouble()*2.8f;y=-1+(float)random.NextDouble()*17;}
                else{x=-2+(float)random.NextDouble()*21;y=14+(float)random.NextDouble()*3;}
                float height=3.8f+(float)random.NextDouble()*3.9f;
                ForestPine(new Vector3((x-2)*Cell,-.02f,(y-2)*Cell),height,(float)random.NextDouble()*6.28f,wood,needles,needlesLight);
            }
            for(int i=0;i<120;i++){
                int x=(i*7+3)%15,y=(i*11+i/15)%13;
                if(CampfireApproachProfile.Opaque(x,y)||x==8&&y==8)continue;
                // No tall plants at anchors: these are wisps near the outer cell edges.
                var p=Position(x,y)+new Vector3((i%2==0?1:-1)*.87f,0,Mathf.Sin(i*2.39f)*.85f);
                if((p-hearth).sqrMagnitude<14)continue;
                GrassWisp(p,.14f+(i%4)*.045f,i*.73f,moss);
            }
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
            RenderSettings.ambientSkyColor=new Color(.24f,.31f,.40f);
            RenderSettings.ambientEquatorColor=new Color(.16f,.19f,.20f);
            RenderSettings.ambientGroundColor=new Color(.085f,.075f,.055f);
            foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)){
                if(light.name!="Moonlight"&&light.name!="Clearing fill")continue;
                waystationLightStates.Add(new SceneLightState{Light=light,Color=light.color,Intensity=light.intensity,Strength=light.shadowStrength,Bias=light.shadowBias,NormalBias=light.shadowNormalBias});
                bool key=light.name=="Moonlight";
                light.color=key?new Color(1,.88f,.72f):new Color(.48f,.65f,.84f);light.intensity=key?1.17f:.18f;
                if(key){light.shadowStrength=.9f;light.shadowBias=.025f;light.shadowNormalBias=.18f;}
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
                bool visible=bodies.TryGetValue(pair.Key,out var body)&&body.Root.gameObject.activeInHierarchy&&CanDisplayActor(snapshot,pair.Key);
                pair.Value.gameObject.SetActive(visible);
                if(visible)pair.Value.position=new Vector3(body.Root.position.x,.008f,body.Root.position.z);
            }
        }
        public void FocusSelectedActor()=>FocusActor(view?.SelectedActor);
        public void FocusCampsite()
        {
            if(!IsWaystation)return;
            var s=view.Snapshot;
            var firePoint=Position(CampfireApproachProfile.FireX(s),CampfireApproachProfile.FireY(s));
            // Fit once on request, using the same sight projection as the displayed models.
            // CameraPose eases to this destination and still permits free rotation and pan.
            var rotation=Quaternion.Euler(ApproachCameraPitch,yaw,0);
            var inverse=Quaternion.Inverse(rotation);
            var bounds=new Bounds(inverse*firePoint,Vector3.zero);
            bool contact=false;
            foreach(string enemy in CampfireSourceScenario.Enemies){
                if(!TryPresentedPosition(s,enemy,out var point)||s.Lives.Single(x=>x.ActorId==enemy).Dead)continue;
                bounds.Encapsulate(inverse*point);contact=true;
            }
            if(!contact){
                focus=firePoint+new Vector3(-Cell*.35f,.3f,Cell*.8f);
                zoom=5.1f;
            }else{
                foreach(string actor in CampfireSourceScenario.Party)
                    if(TryPresentedPosition(s,actor,out var point))bounds.Encapsulate(inverse*point);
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
            if(feedback!=null&&feedback.worldBound.height>0)lower=Mathf.Min(lower,feedback.worldBound.yMin);
            var frame=hud.worldBound;
            float high=(frame.yMax-header.worldBound.yMax)/frame.height-.02f;
            float low=(frame.yMax-lower)/frame.height+.02f;
            if(high-low>.2f){bottom=low;top=high;}
        }
        private void FocusActor(string actor)
        {
            var snapshot=view?.Snapshot;
            if(snapshot==null||string.IsNullOrEmpty(actor)||!CanDisplayActor(snapshot,actor)||!TryPresentedPosition(snapshot,actor,out var point))return;
            focus=point+Vector3.up*.3f;focusVelocity=Vector3.zero;manualPan=wasManualPan=false;ClampFocus();
            // CameraPose eases to the HUD-safe composition; no selection or native write.
        }
        private Texture2D WaystationStoneTexture()
        {
            const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Fine slate grain and weathering",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float n=Mathf.PerlinNoise(x*.095f+9,y*.095f+37),grain=Mathf.PerlinNoise(x*.71f+19,y*.71f+11);
                float seam=Mathf.Pow(Mathf.Abs(Mathf.Sin(y*.33f+n*5)),18);
                pixels[y*size+x]=Color.Lerp(new Color(.64f,.68f,.59f),new Color(1,.98f,.87f),n)*(.93f+grain*.14f-seam*.13f);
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
        private void EnhanceWaystationFire(Vector3 hearth,Texture2D softDisc)
        {
            var flames=environmentRoot.GetComponentsInChildren<ParticleSystem>().First(p=>p.name=="Campfire flame");
            var main=flames.main;main.startSize=new ParticleSystem.MinMaxCurve(.48f,.84f);main.startLifetime=new ParticleSystem.MinMaxCurve(.7f,1.1f);main.startSpeed=new ParticleSystem.MinMaxCurve(1.05f,1.55f);
            flames.GetComponent<ParticleSystemRenderer>().sharedMaterial.color=new Color(2.4f,1.65f,1.1f);
            var noise=flames.noise;noise.enabled=true;noise.strength=.12f;noise.frequency=.65f;noise.scrollSpeed=.4f;
            if(fire!=null){fire.range=13;fire.intensity=5.2f;fire.color=new Color(1,.44f,.12f);fire.shadowStrength=.85f;fire.shadowBias=.03f;}
            var glow=Material("Soft warm hearth bounce",new Color(1,.35f,.055f,.22f),true);glow.mainTexture=softDisc;
            GroundDisc("Warm firelight on ground",hearth+Vector3.up*.015f,new Vector2(6.5f,6.5f),glow);
            var sprite=FlameTexture();
            for(int pass=0;pass<2;pass++){
                bool smoke=pass==1;var go=new GameObject(smoke?"Thin rising camp smoke":"Drifting camp sparks");go.transform.SetParent(environmentRoot,false);go.transform.position=hearth+Vector3.up*(smoke?.75f:.35f);go.transform.rotation=Quaternion.Euler(-90,0,0);
                var particles=go.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);particles.useAutoRandomSeed=false;particles.randomSeed=(uint)(1331408+pass);
                var m=particles.main;m.startLifetime=smoke?new ParticleSystem.MinMaxCurve(2.2f,3.4f):new ParticleSystem.MinMaxCurve(.8f,1.6f);m.startSpeed=smoke?new ParticleSystem.MinMaxCurve(.45f,.8f):new ParticleSystem.MinMaxCurve(1.2f,2.1f);
                m.startSize=smoke?new ParticleSystem.MinMaxCurve(.4f,.65f):new ParticleSystem.MinMaxCurve(.025f,.06f);m.startColor=smoke?new Color(.25f,.28f,.30f,.22f):new Color(3,1.3f,.22f,.9f);m.maxParticles=smoke?18:28;m.simulationSpace=ParticleSystemSimulationSpace.World;
                var emission=particles.emission;emission.rateOverTime=smoke?3:9;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=smoke?.28f:.33f;shape.angle=smoke?9:18;
                var size=particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,smoke?AnimationCurve.Linear(0,.65f,1,2.6f):AnimationCurve.Linear(0,1,1,.1f));
                var tint=particles.colorOverLifetime;tint.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(smoke?.48f:1,.18f),new GradientAlphaKey(0,1)});tint.color=new ParticleSystem.MinMaxGradient(gradient);
                var drift=particles.velocityOverLifetime;drift.enabled=true;drift.space=ParticleSystemSimulationSpace.World;drift.x=.10f;drift.z=.06f;
                var material=Material(smoke?"Transparent smoke wisps":"Ember spark light",Color.white,true);material.mainTexture=sprite;
                particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;particles.Play();
            }
            // Particles have fixed cosmetic seeds and no collision; smoke is not a native obscurer.
        }
        private Texture2D WaystationGroundTexture()
        {
            const int size=1024;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Organic camp clearing and footpaths",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float gx=-18+50*x/(float)(size-1),gy=-19+50*y/(float)(size-1);
                float broad=Mathf.PerlinNoise(gx*.44f+73,gy*.44f+29),fine=Mathf.PerlinNoise(gx*8.5f+17,gy*8.5f+61);
                float angle=Mathf.Atan2(gy-8,gx-8),r=4.2f+.45f*Mathf.Sin(angle*3)+.25f*Mathf.Cos(angle*7);
                float camp=(1-GroundBlend(r-.7f,r+.5f,new Vector2((gx-8)*.96f,gy-8).magnitude+(broad-.5f)*.8f))*(.64f+broad*.24f);
                float prep=1-GroundBlend(2.3f,3.2f,new Vector2((gx-3.8f)*.8f,gy-1.4f).magnitude);
                float path=Mathf.Min(SegmentDistance(gx,gy,3.8f,1.4f,1,3.3f),SegmentDistance(gx,gy,1,3.3f,1.2f,8.7f));
                path=Mathf.Min(path,SegmentDistance(gx,gy,1.2f,8.7f,7.3f,9.1f));
                path=Mathf.Min(path,SegmentDistance(gx,gy,9.8f,7.5f,13,2.2f));
                // Worn approach lanes wrap the real rock barriers, and short camp paths
                // converge on the hearth. They are painted wear, never new movement data.
                float campPath=Mathf.Min(SegmentDistance(gx,gy,6.1f,9.5f,8,8),SegmentDistance(gx,gy,8,8,10.8f,8.4f));
                campPath=Mathf.Min(campPath,SegmentDistance(gx,gy,8,8,9.7f,10.1f));
                float worn=Mathf.Max(Mathf.Max(camp,prep*.85f),1-GroundBlend(.30f,.93f,path+(broad-.5f)*.42f));
                worn=Mathf.Max(worn,1-GroundBlend(.18f,.62f,campPath+(broad-.5f)*.25f));
                Color grass=Color.Lerp(new Color(.105f,.175f,.085f),new Color(.26f,.31f,.145f),broad);
                Color dirt=Color.Lerp(new Color(.235f,.18f,.105f),new Color(.48f,.375f,.23f),broad);
                Color c=Color.Lerp(grass,dirt,worn)*(.85f+fine*.27f);
                float grain=Mathf.PerlinNoise(gx*31.7f+29,gy*31.7f+81);
                float leaf=Mathf.PerlinNoise(gx*14.4f+12,gy*9.1f+23);
                if(grain>.72f)c=Color.Lerp(c,new Color(.45f,.41f,.29f),.27f);
                if(leaf>.76f)c=Color.Lerp(c,new Color(.18f,.13f,.065f),.34f);
                float ash=1-GroundBlend(.38f,.95f,new Vector2(gx-8,gy-8).magnitude);
                pixels[y*size+x]=Color.Lerp(c,new Color(.14f,.115f,.085f),ash*.7f);
            }
            texture.SetPixels(pixels);texture.Apply(true,true);textures.Add(texture);return texture;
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
            mesh.vertices=new[]{new Vector3(-20*Cell,-.035f,-21*Cell),new Vector3(-20*Cell,-.035f,29*Cell),new Vector3(30*Cell,-.035f,29*Cell),new Vector3(30*Cell,-.035f,-21*Cell)};
            mesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
            mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var go=new GameObject("Continuous dirt and grass clearing");go.transform.SetParent(environmentRoot,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        private void BuildNaturalOutcrops(Material[] stone,Material moss,Material contact)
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
                if(group.Count!=(x1-x0+1)*(y1-y0+1))foreach(var cell in group)NaturalRockGroup(cell.x,cell.y,cell.x,cell.y,stone,moss,contact);
                else NaturalRockGroup(x0,y0,x1,y1,stone,moss,contact);
            }
        }
        private void NaturalRockGroup(int x0,int y0,int x1,int y1,Material[] stone,Material moss,Material contact)
        {
            Vector3 a=Position(x0,y0),b=Position(x1,y1),center=(a+b)*.5f;
            float width=(x1-x0+1)*Cell,depth=(y1-y0+1)*Cell;
            var footprint=new Rect(a.x-Cell*.5f,a.z-Cell*.5f,width,depth);
            bool horizontal=width>=depth;float length=horizontal?width:depth;
            int seed=x0*53+y0*97,large=Mathf.Max(3,Mathf.CeilToInt(length/2.6f));
            RockScree(footprint,horizontal,stone[2],seed);
            GroundDisc("Connected outcrop contact",center+Vector3.up*.008f,new Vector2(width*1.05f,depth*1.05f),contact);
            // Overlapping masses cross former cell seams. Each is rotated, asymmetric,
            // smoothly shaded and clipped to this complete native opaque component.
            for(int i=0;i<large;i++){
                float t=(i+.48f)/large,along=(t-.5f)*length,across=Mathf.Sin(seed+i*2.17f)*.23f;
                var at=center+(horizontal?new Vector3(along,-.025f,across):new Vector3(across,-.025f,along));
                float span=length/large*(1.22f+.23f*Mathf.Sin(seed+i*1.31f));
                var size=horizontal?new Vector3(span,1.37f+(i%3)*.24f,1.78f+(i%2)*.24f):new Vector3(1.78f+(i%2)*.24f,1.37f+(i%3)*.24f,span);
                OrganicRock("Overlapping natural outcrop",at,size,Mathf.Sin(seed+i)*18,seed+i*29,stone[(i+seed)%3],footprint);
            }
            for(int i=0;i<large+2;i++){
                float along=((i+.34f)/(large+2)-.5f)*length,across=(i%2==0?-.72f:.70f);
                var at=center+(horizontal?new Vector3(along,-.025f,across):new Vector3(across,-.025f,along));
                OrganicRock("Inset broken scree boulder",at,new Vector3(.58f+(i%3)*.19f,.31f+(i%2)*.16f,.60f+(i%2)*.20f),i*37,seed+200+i,stone[(i+1)%3],footprint);
                if(i%2==0){
                    var patch=Shape("Outcrop low moss",PrimitiveType.Sphere,at+Vector3.up*.03f,new Vector3(.36f,.06f,.29f),moss);
                    patch.transform.rotation=Quaternion.Euler(0,seed+i*23,0);
                }
            }
        }
        private void RockScree(Rect footprint,bool horizontal,Material material,int seed)
        {
            float length=horizontal?footprint.width:footprint.height;int rows=Mathf.CeilToInt(length/.55f)+1;
            var vertices=new Vector3[rows*5];var uv=new Vector2[vertices.Length];var indices=new List<int>();
            for(int i=0;i<rows;i++)for(int j=0;j<5;j++){
                float t=i/(float)(rows-1),v=j*.25f;
                float x=footprint.xMin+footprint.width*(horizontal?t:v),z=footprint.yMin+footprint.height*(horizontal?v:t);
                float ridge=Mathf.Sin(v*Mathf.PI)*Mathf.Sin(t*Mathf.PI);
                int k=i*5+j;vertices[k]=new Vector3(x,-.07f+ridge*(.29f+.09f*Mathf.Sin(seed+i*1.71f+j)),z);uv[k]=new Vector2(x*.57f,z*.57f);
                if(i<rows-1&&j<4){int q=k+5;if(horizontal){indices.AddRange(new[]{k,k+1,q,q,k+1,q+1});}else{indices.AddRange(new[]{k,q,k+1,q,k+6,k+1});}}
            }
            RenderOutcropMesh("Continuous irregular scree bed",Vector3.zero,vertices,uv,indices,material);
        }
        private void OrganicRock(string name,Vector3 at,Vector3 size,float turn,int seed,Material material,Rect footprint)
        {
            const int sides=12,rings=5;
            var vertices=new Vector3[sides*rings+2];var uv=new Vector2[vertices.Length];var indices=new List<int>();
            var radius=new[]{.68f,.94f,1f,.77f,.20f};var heights=new[]{-.035f,.12f,.48f,.82f,.98f};
            float angle=turn*Mathf.Deg2Rad,co=Mathf.Cos(angle),si=Mathf.Sin(angle);
            for(int r=0;r<rings;r++)for(int i=0;i<sides;i++){
                float phi=i*Mathf.PI*2/sides;
                float grain=.94f+.08f*Mathf.Sin(seed*.31f+i*2.13f)+.035f*Mathf.Cos(i*3.7f+r);
                float dx=Mathf.Cos(phi)*size.x*.5f*radius[r]*grain,dz=Mathf.Sin(phi)*size.z*.5f*radius[r]*grain;
                float wx=Mathf.Clamp(at.x+co*dx-si*dz,footprint.xMin,footprint.xMax),wz=Mathf.Clamp(at.z+si*dx+co*dz,footprint.yMin,footprint.yMax);
                int k=r*sides+i;vertices[k]=new Vector3(wx-at.x,size.y*heights[r]*(.96f+.045f*Mathf.Sin(seed+i*1.13f)),wz-at.z);uv[k]=new Vector2(wx*.64f+vertices[k].y*.17f,wz*.64f+vertices[k].y*.39f);
                if(r<rings-1){int n=r*sides+(i+1)%sides,u=k+sides,un=n+sides;indices.AddRange(new[]{k,u,un,k,un,n});}
            }
            int top=sides*rings,bottom=top+1;vertices[top]=new Vector3(0,size.y,0);vertices[bottom]=new Vector3(0,-.05f,0);
            uv[top]=new Vector2(at.x*.64f,at.z*.64f);uv[bottom]=uv[top];
            for(int i=0;i<sides;i++){int next=(i+1)%sides;indices.AddRange(new[]{top,(rings-1)*sides+next,(rings-1)*sides+i,bottom,i,next});}
            RenderOutcropMesh(name,at,vertices,uv,indices,material);
        }
        private void RenderOutcropMesh(string name,Vector3 at,Vector3[] vertices,Vector2[] uv,List<int> triangles,Material material)
        {
            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var go=new GameObject(name);go.transform.SetParent(environmentRoot,false);go.transform.position=at;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            // Never a mesh collider: the original authoritative cell boxes above are retained.
        }
        private void CampSeatLog(Vector3 p,float turn,Material bark,Material endGrain)
        {
            var seat=Shape("Low camp resting log",PrimitiveType.Cylinder,p+Vector3.up*.17f,new Vector3(.30f,.56f,.30f),bark);
            seat.transform.rotation=Quaternion.Euler(0,turn,90);
            var axis=seat.transform.up;
            for(int side=-1;side<=1;side+=2){
                var end=Shape("Weathered cut log end",PrimitiveType.Cylinder,seat.transform.position+axis*(.55f*side),new Vector3(.275f,.008f,.275f),endGrain);
                end.transform.rotation=seat.transform.rotation;
            }
            // Low, traversable dressing between anchors; no extra cover or collision.
        }
        private void ForestPine(Vector3 p,float height,float turn,Material wood,Material shade,Material tips)
        {
            var trunk=Shape("Forest pine trunk",PrimitiveType.Cylinder,p+Vector3.up*height*.43f,new Vector3(height*.065f,height*.43f,height*.065f),wood);
            trunk.transform.rotation=Quaternion.Euler(Mathf.Sin(turn)*3,turn*30,Mathf.Cos(turn)*3);
            for(int tier=0;tier<5;tier++)PineTier(p+Vector3.up*height*(.20f+tier*.135f),height*(.29f-tier*.043f),height*(.39f-tier*.043f),turn+tier*.61f,tier%3==0?tips:shade);
        }
        private void GrassWisp(Vector3 p,float height,float turn,Material material)
        {
            var mesh=new Mesh{name="Small forest grass wisp"};var vertices=new Vector3[18];
            for(int i=0;i<3;i++){
                float a=turn+i*1.047f;var across=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.09f;
                var top=Vector3.up*height+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*.07f;
                int j=i*6;vertices[j]=-across;vertices[j+1]=top;vertices[j+2]=across;vertices[j+3]=across;vertices[j+4]=top;vertices[j+5]=-across;
            }
            mesh.vertices=vertices;mesh.triangles=Enumerable.Range(0,18).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var go=new GameObject("Ankle-high grass");go.transform.SetParent(environmentRoot,false);go.transform.position=p;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        private void CampBedroll(Vector3 p,float angle,Material blanket,Material trim)
        {
            var root=new GameObject("Low camp bedroll").transform;root.SetParent(environmentRoot,false);root.position=p;root.rotation=Quaternion.Euler(0,angle,0);
            var mat=Shape("Worn sleeping mat",PrimitiveType.Cube,p+Vector3.up*.045f,new Vector3(.73f,.09f,1.32f),blanket);
            mat.transform.SetParent(root,true);mat.transform.localPosition=Vector3.up*.045f;mat.transform.localRotation=Quaternion.identity;
            for(int i=0;i<2;i++){
                var seam=Shape("Bedroll woven edge",PrimitiveType.Cube,p,new Vector3(.022f,.014f,1.23f),trim);
                seam.transform.SetParent(root,true);seam.transform.localPosition=new Vector3(i==0?-.32f:.32f,.097f,-.01f);seam.transform.localRotation=Quaternion.identity;
            }
            var pillow=Shape("Small flattened camp pillow",PrimitiveType.Sphere,p,new Vector3(.46f,.12f,.24f),trim);
            pillow.transform.SetParent(root,true);pillow.transform.localPosition=new Vector3(.03f,.13f,-.45f);pillow.transform.localRotation=Quaternion.Euler(0,-8,0);
            var roll=Shape("Rolled wool blanket",PrimitiveType.Cylinder,p+new Vector3(0,.15f,.48f),new Vector3(.27f,.38f,.27f),trim);
            roll.transform.SetParent(root,true);roll.transform.localPosition=new Vector3(0,.15f,.48f);roll.transform.localRotation=Quaternion.Euler(0,0,90);
        }
    }
}
#endif
