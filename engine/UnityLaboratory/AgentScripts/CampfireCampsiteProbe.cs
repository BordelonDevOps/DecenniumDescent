// External Editor Play Mode probe; root executes. Genuine host states only; no owner save-slot writes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfireCampsiteProbe
{
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo VF(string n)=>typeof(CampfireAmbushView).GetField(n,F);
    static FieldInfo WF(string n)=>typeof(CampfireTacticalWorld).GetField(n,F);
    static void Call(CampfireAmbushView v,string n,params object[] args)=>typeof(CampfireAmbushView).GetMethod(n,F).Invoke(v,args);
    static void Install(CampfireAmbushView v,CampfireSourceSession s,string actor)
    {v.CancelNavigation();VF("session").SetValue(v,s);VF("selected").SetValue(v,actor);Call(v,"Refresh",false);(VF("StateReplaced").GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);}
    static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    static string N(float value)=>value.ToString("R",CultureInfo.InvariantCulture);
    static string Q(string value){var b=new StringBuilder("\"");foreach(char c in value??"")switch(c){case '\\':b.Append("\\\\");break;case '"':b.Append("\\\"");break;case '\r':b.Append("\\r");break;case '\n':b.Append("\\n");break;case '\t':b.Append("\\t");break;default:if(c<32)b.Append("\\u"+((int)c).ToString("x4"));else b.Append(c);break;}return b.Append('"').ToString();}
    static async Task Frames(int n){int start=Time.frameCount;var end=DateTime.UtcNow.AddSeconds(10);while(Time.frameCount-start<n){if(DateTime.UtcNow>end)throw new TimeoutException("Actual frame pump stalled");await Task.Delay(20);}}
    static Transform BodyTransform(object body,string field)=>(Transform)body.GetType().GetField(field).GetValue(body);
    static Rect Project(Camera camera,Bounds bounds)
    {
        var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1}){
            var p=camera.WorldToScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));
            if(p.z<=0)throw new InvalidOperationException("Measured model is behind camera");min=Vector2.Min(min,p);max=Vector2.Max(max,p);
        }
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var w=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(v==null||w==null||!w.enabled||w.Navigation.Active||v.PreparationPlaybackActive)throw new InvalidOperationException("Idle actual View/World required");
        var codec=new SnapshotCodec();var original=(CampfireSourceSession)VF("session").GetValue(v);string originalActor=v.SelectedActor;byte[] originalBytes=codec.Encode(v.Snapshot);
        var root=v.GetComponent<UIDocument>().rootVisualElement;var auto=root.Q<Toggle>(className:"enemy-toggle");bool originalAuto=auto.value;
        var panel=(VisualElement)VF("panel").GetValue(v);bool originalMenu=panel.ClassListContains("menu-open");
        var camera=(Camera)WF("tacticalCamera").GetValue(w);var cameraPosition=camera.transform.position;var cameraRotation=camera.transform.rotation;float cameraSize=camera.orthographicSize;
        var cameraFields=new[]{"focus","displayedFocus","focusVelocity","yaw","displayedYaw","yawVelocity","zoom","displayedZoom","zoomVelocity","manualPan","wasManualPan"}.Select(WF).ToDictionary(f=>f,f=>f.GetValue(w));
        string engine=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));string repository=Directory.GetParent(engine).FullName;
        string checkpointRelative="docs/unity/evidence/2026-12-12-campfire-approach/headless-opening/approach-opening-before-smite.ddsave";
        string checkpoint=Path.Combine(repository,checkpointRelative);byte[] checkpointBytes=File.ReadAllBytes(checkpoint);string checkpointHash=Hash(checkpointBytes);
        string folder=Path.Combine(engine,"artifacts/campfire-refinement/campsite-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));Directory.CreateDirectory(folder);
        var checks=new List<string>();var models=new List<string>();var colliders=new List<string>();var shots=new List<string>();var healthFlags=new List<string>();string status="FAIL",error="",freshHash="";bool restored=false;
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);}
        byte[] Bytes()=>codec.Encode(v.Snapshot);
        IDictionary Bodies()=>(IDictionary)WF("bodies").GetValue(w);
        void CheckHealthFlags(string stage,int count)
        {
            var before=Bytes();var s=v.Snapshot;
            var expected=CampfireApproachProfile.IsSelected(s)?CampfireSourceScenario.Enemies.Where(id=>CampfireTacticalWorld.CanDisplayActor(s,id)&&!s.Lives.Single(a=>a.ActorId==id).Dead).OrderBy(id=>id,StringComparer.Ordinal).ToArray():Array.Empty<string>();
            var actual=w.VisibleEnemyHealthFlagActors;
            Check(w.VisibleEnemyHealthFlagCount==count&&actual.Length==count,stage+" has exactly "+count+" visible enemy health flags");
            Check(actual.SequenceEqual(expected),stage+" flags match only actual currently disclosed living enemies");
            foreach(string id in CampfireSourceScenario.Enemies){
                var flag=BodyTransform(Bodies()[id],"Root").Find("Disclosed enemy health flag");
                if(flag==null){Check(!actual.Contains(id),stage+" has no missing visible flag: "+id);continue;}
                Check(flag.GetComponentsInChildren<Collider>(true).Length==0,stage+" flag adds no collider: "+id);
                var lines=flag.GetComponentsInChildren<LineRenderer>(true);
                Check(lines.Length==2&&lines.Any(a=>a.name=="Native HP track")&&lines.Any(a=>a.name=="Native HP fill"),stage+" flag consists only of the two intended HP lines: "+id);
                Check(flag.gameObject.activeInHierarchy==actual.Contains(id),stage+" actual flag activity agrees with public visibility: "+id);
            }
            healthFlags.Add("{\"stage\":"+Q(stage)+",\"visibleCount\":"+w.VisibleEnemyHealthFlagCount+",\"actors\":["+string.Join(",",actual.Select(Q))+"],\"expectedFromCurrentNativeVisibility\":["+string.Join(",",expected.Select(Q))+"]}");
            Check(before.SequenceEqual(Bytes()),stage+" health-flag reads preserve every native byte and RNG");
        }
        void Measure(string actor,string stage,bool minimum)
        {
            object body=Bodies()[actor];var visual=BodyTransform(body,"Visual");
            var renderers=visual.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&!(r is ParticleSystemRenderer)&&!(r is LineRenderer)).ToArray();
            Check(renderers.Length>0,stage+" has visible supplied model geometry: "+actor);
            var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);Rect pixels=Project(camera,bounds);
            float required=70f*camera.pixelHeight/709f;
            models.Add("{\"actor\":"+Q(actor)+",\"stage\":"+Q(stage)+",\"rendererCount\":"+renderers.Length+",\"worldAabb\":"+Q(bounds.ToString())+",\"screenAabb\":"+Q(pixels.ToString())+",\"heightPixels\":"+N(pixels.height)+",\"minimumHeightPixels\":"+N(required)+",\"cameraSize\":"+N(camera.orthographicSize)+",\"cameraPitch\":"+N(camera.transform.eulerAngles.x)+",\"cameraPixelHeight\":"+camera.pixelHeight+"}");
            if(minimum)Check(pixels.height>=required,stage+" model projects at least 70px per 709px viewport: "+actor);
        }
        void CheckFootprints()
        {
            var environment=(Transform)WF("environmentRoot").GetValue(w);var actual=environment.GetComponentsInChildren<Collider>(true);
            Check(actual.Length==14&&actual.All(c=>c is BoxCollider&&c.enabled&&!c.isTrigger),"Environment retains exactly 14 solid BoxColliders and no cosmetic colliders");
            for(int x=0;x<CampfireApproachProfile.Width;x++)for(int y=0;y<CampfireApproachProfile.Height;y++)if(CampfireApproachProfile.Opaque(x,y)){
                string name="Native opaque footprint "+x+","+y;var matching=actual.OfType<BoxCollider>().Where(c=>c.name==name).ToArray();
                Check(matching.Length==1,"One actual collider per native opaque cell "+x+","+y);var box=matching[0];var center=CampfireTacticalWorld.Position(x,y);
                Check(Mathf.Abs(box.bounds.center.x-center.x)<.001f&&Mathf.Abs(box.bounds.center.z-center.z)<.001f&&Mathf.Abs(box.bounds.size.x-2.15f)<.001f&&Mathf.Abs(box.bounds.size.z-2.15f)<.001f,"Opaque collider horizontal footprint matches its native cell "+x+","+y);
                colliders.Add("{\"name\":"+Q(name)+",\"bounds\":"+Q(box.bounds.ToString())+",\"size\":"+Q(box.size.ToString())+"}");
            }
        }
        async Task Shot(string name)
        {
            string path=Path.Combine(folder,name+".png");ScreenCapture.CaptureScreenshot(path);await Frames(4);Check(File.Exists(path),"Actual rendered screenshot retained: "+name);
            shots.Add("{\"path\":"+Q(path)+",\"sha256\":"+Q(Hash(File.ReadAllBytes(path)))+"}");
        }
        try
        {
            auto.SetValueWithoutNotify(false);Call(v,"SetMenuVisible",false);
            Check(checkpointHash=="bb48440823262f79b6b1e84708affb17d6fe7444392d6684539491b638b136ec","Exact accepted genuine before-Smite checkpoint is unchanged");
            // Re-enter the real profile-specific environment initializer, rather than setting camera values to pass.
            Install(v,new CampfireSourceSession(divineSmite:true),CampfireSourceRosterContent.Paladin);await Frames(3);
            CheckHealthFlags("initial-legacy132",0);
            Install(v,new CampfireSourceSession(approach:true),CampfireSourceRosterContent.Paladin);await Frames(8);
            var fresh=Bytes();freshHash=Hash(fresh);
            Check(v.Snapshot.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation&&v.Snapshot.Encounter==null,"Fresh source133 remains preinitiative secured preparation");
            Check(Bodies().Count==10,"All ten real actor model roots exist");
            CheckHealthFlags("fresh-source133",0);
            Check(Mathf.Abs(camera.orthographicSize-4.8f)<.02f&&Mathf.Abs(camera.transform.eulerAngles.x-45f)<.02f,"Actual source133 initializer uses size4.8/pitch45 (prior authored baseline size8.5/pitch52)");
            foreach(string actor in CampfireSourceScenario.Party)Measure(actor,"fresh-preparation",true);
            foreach(string enemy in CampfireSourceScenario.Enemies){
                var actor=v.Snapshot.Actors.Single(a=>a.Id==enemy);var life=v.Snapshot.Lives.Single(a=>a.ActorId==enemy);
                Check(actor.X==CampfireApproachProfile.StartX(enemy)&&actor.Y==CampfireApproachProfile.StartY(enemy)&&life.Hp==68,"Fresh actual enemy position and68HP preserved: "+enemy);
                Check(!CampfireTacticalWorld.CanDisplayActor(v.Snapshot,enemy)&&!BodyTransform(Bodies()[enemy],"Root").gameObject.activeInHierarchy,"Fresh enemy remains honestly undisclosed: "+enemy);
            }
            CheckFootprints();await Shot("preparation");Check(fresh.SequenceEqual(Bytes()),"Fresh framing, geometry inspection and screenshots preserve every native byte/RNG");
            Install(v,new CampfireSourceSession(saved:checkpointBytes),CampfireSourceRosterContent.Cleric);await Frames(8);
            Check(checkpointBytes.SequenceEqual(Bytes()),"Genuine checkpoint loads without native change");
            foreach(string enemy in CampfireSourceScenario.Enemies){
                Check(CampfireTacticalWorld.CanDisplayActor(v.Snapshot,enemy)&&BodyTransform(Bodies()[enemy],"Root").gameObject.activeInHierarchy,"Actual party knowledge reveals the real enemy model: "+enemy);
                var actor=v.Snapshot.Actors.Single(a=>a.Id==enemy);Check(actor.X==CampfireApproachProfile.StartX(enemy)&&actor.Y==CampfireApproachProfile.StartY(enemy)&&v.Snapshot.Lives.Single(a=>a.ActorId==enemy).Hp==68,"Revealed enemy remains at actual authored position and68HP: "+enemy);
            }
            CheckHealthFlags("genuine-resumed-source133",6);
            w.FocusCampsite();await Frames(45);
            foreach(string enemy in CampfireSourceScenario.Enemies)Measure(enemy,"genuine-opening-campsite",false);
            await Shot("camp-framing");Check(checkpointBytes.SequenceEqual(Bytes()),"Public campsite camera focus changes no knowledge, clock, resources, RNG or native bytes");
            w.FocusSelectedActor();await Frames(45);Measure(CampfireSourceRosterContent.Cleric,"genuine-opening-close-actor",true);await Shot("close-actor");
            Check(checkpointBytes.SequenceEqual(Bytes()),"Close-actor focus and actual render frames preserve exact checkpoint bytes");
            Install(v,new CampfireSourceSession(approach:true),CampfireSourceRosterContent.Paladin);await Frames(8);
            CheckHealthFlags("return-to-fresh-source133",0);
            Check(fresh.SequenceEqual(Bytes()),"Returning to fresh preparation clears old flags without changing fresh native bytes/RNG");
            var legacy=new CampfireSourceSession(divineSmite:true);var legacyBytes=codec.Encode(legacy.Capture());
            Install(v,legacy,CampfireSourceRosterContent.Paladin);await Frames(8);CheckHealthFlags("return-to-legacy132",0);
            Check(legacyBytes.SequenceEqual(Bytes()),"Returning to legacy clears source133 flags without native mutation");status="PASS";
        }
        catch(Exception ex){error=ex.ToString();}
        finally
        {
            try{
                Install(v,original,originalActor);Call(v,"SetMenuVisible",originalMenu);auto.SetValueWithoutNotify(originalAuto);
                foreach(var row in cameraFields)row.Key.SetValue(w,row.Value);camera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);camera.orthographicSize=cameraSize;
                restored=ReferenceEquals(VF("session").GetValue(v),original)&&originalBytes.SequenceEqual(Bytes())&&v.SelectedActor==originalActor&&auto.value==originalAuto&&panel.ClassListContains("menu-open")==originalMenu;
                Check(restored,"Original native session, selection, automatic enemies, menu and captured camera restored");
            }catch(Exception ex){status="FAIL";error+=" | Restore: "+ex;}
            var sources=new[]{"UnityLaboratory/AgentScripts/CampfireCampsiteProbe.cs","com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss","com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs","com.decennium.foundation/Laboratory/Unity/CampfireApproachControls.cs","com.decennium.foundation/Laboratory/Unity/CampfireHudLayout.cs","com.decennium.foundation/Laboratory/Unity/CampfirePreparationWindow.cs","com.decennium.foundation/Laboratory/Unity/CampfireTacticalWorld.cs","com.decennium.foundation/Laboratory/Unity/CampfireWaystationPresentation.cs","com.decennium.foundation/Runtime/Core/CampfireApproachProfile.cs","UnityLaboratory/Assets/DecenniumCampfireModels/Generated/Meshes/ClericBody.asset","UnityLaboratory/Assets/DecenniumCampfireModels/Generated/Prefabs/Cleric.prefab"};
            string json="{\"status\":"+Q(status)+",\"scope\":"+Q("Editor Play Mode visual/API probe only. Real source132 then133 host installation exercises actual camera/environment defaults. Genuine accepted headless opening checkpoint supplies disclosed occupants; no actor positions/HP/knowledge fabricated and no native commands or owner save-slot writes. Model pixel metrics project active renderer world AABB corners, not pixel segmentation. Prior8.5/52 values are authored baseline constants, not a historical screenshot measurement.")+",\"checkCount\":"+checks.Count+",\"nativeCommands\":0,\"restored\":"+(restored?"true":"false")+",\"screen\":"+Q(Screen.width+"x"+Screen.height)+",\"checkpoint\":"+Q(checkpointRelative)+",\"checkpointSHA256\":"+Q(checkpointHash)+",\"originalSHA256\":"+Q(Hash(originalBytes))+",\"freshSHA256\":"+Q(freshHash)+",\"checks\":["+string.Join(",",checks.Select(Q))+"],\"models\":["+string.Join(",",models)+"],\"colliders\":["+string.Join(",",colliders)+"],\"screenshots\":["+string.Join(",",shots)+"],\"sourceHashes\":["+string.Join(",",sources.Select(p=>"{\"path\":"+Q(p)+",\"sha256\":"+Q(Hash(File.ReadAllBytes(Path.Combine(engine,p))))+"}"))+"],\"error\":"+Q(error)+"}";
            json=json.Substring(0,json.Length-1)+",\"healthFlags\":["+string.Join(",",healthFlags)+"]}";
            File.WriteAllText(Path.Combine(folder,"report.json"),json);
        }
        if(status!="PASS")throw new InvalidOperationException(folder+" | "+error);return folder+" | PASS "+checks.Count+" checks; zero native commands";
    }
}
