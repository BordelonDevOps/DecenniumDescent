// External, read-only Play Mode diagnostic. No scene/session install, commands or owner-save writes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
public static class CampfireShoulderProbe
{
    [Serializable] public class AnimatorInfo { public string path,controller;public bool enabled,transition;public float speed,time,length;public int state;public string[] clips; }
    [Serializable] public class BoneInfo { public string path;public Vector3 localPosition,position,scale;public Quaternion rotation; }
    [Serializable] public class RendererInfo { public string path,mesh;public bool enabled,active;public Bounds bounds;public string[] materials,bones; }
    [Serializable] public class Sample { public int frame;public float realtime;public Vector3 rootPosition;public AnimatorInfo[] animators;public BoneInfo[] bones;public RendererInfo[] renderers;public Vector3[] shoulderVertices; }
    [Serializable] public class Submesh { public int[] triangles; }
    [Serializable] public class Geometry { public string renderer,error;public Vector3[] bakedVertices,normals;public int[] dominantBones;public float[] dominantWeights;public string[] bones,materials;public Submesh[] submeshes; }
    [Serializable] public class Report { public string status,scope,beforeSHA256,afterSHA256,error;public int sampledFrames;public bool nativeUnchanged;public string[] captures;public Sample[] samples; }
    static string Quote(string s) {
        if(s==null)return "null";var b=new StringBuilder("\"");
        foreach(char c in s){switch(c){case '\\':b.Append("\\\\");break;case '"':b.Append("\\\"");break;case '\n':b.Append("\\n");break;case '\r':b.Append("\\r");break;case '\t':b.Append("\\t");break;default:if(c<32)b.Append("\\u"+((int)c).ToString("x4"));else b.Append(c);break;}}
        return b.Append('"').ToString();
    }
    static string Json(object value) {
        if(value==null)return "null";if(value is string)return Quote((string)value);if(value is bool)return (bool)value?"true":"false";
        var type=value.GetType();if(type.IsEnum)return Quote(value.ToString());
        if(type.IsPrimitive||value is decimal){string n=Convert.ToString(value,CultureInfo.InvariantCulture);return n=="NaN"||n.Contains("Infinity")?"null":n;}
        if(value is Bounds){var b=(Bounds)value;return "{\"center\":"+Json(b.center)+",\"size\":"+Json(b.size)+"}";}
        var values=value as IEnumerable;if(values!=null){var parts=new List<string>();foreach(var item in values)parts.Add(Json(item));return "["+string.Join(",",parts)+"]";}
        return "{"+string.Join(",",type.GetFields(BindingFlags.Public|BindingFlags.Instance).Select(f=>Quote(f.Name)+":"+Json(f.GetValue(value))))+"}";
    }
    static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    static string PathOf(Transform t,Transform root){string s=t.name;while(t.parent!=null&&t!=root){t=t.parent;s=t.name+"/"+s;}return s;}
    static async Task NextFrame(){int f=Time.frameCount;var end=DateTime.UtcNow.AddSeconds(10);while(Time.frameCount==f){if(DateTime.UtcNow>end)throw new TimeoutException("Editor frame pump stalled");await Task.Delay(5);}}
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(view==null||world==null||view.Snapshot.Encounter!=null||view.PreparationPlaybackActive||view.IsTargeting||world.Navigation.Active)
            throw new InvalidOperationException("Idle preparation scene required; owner state was not changed");
        var dictionary=(IDictionary)typeof(CampfireTacticalWorld).GetField("bodies",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world);
        var body=dictionary[CampfireSourceRosterContent.Cleric];if(body==null)throw new InvalidOperationException("Cleric body not initialized");
        var root=(Transform)body.GetType().GetField("Root").GetValue(body);
        var skin=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x=>x.name=="Cleric_Body");
        if(skin==null)throw new InvalidOperationException("Cleric_Body skin missing");
        var codec=new SnapshotCodec();byte[] before=codec.Encode(view.Snapshot);
        string engine=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));string output=Path.Combine(engine,"artifacts/campfire-close-camera/shoulders-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));Directory.CreateDirectory(output);
        var report=new Report{status="FAIL",scope="Read-only actual idle Cleric sampling across sixty rendered frames. No animation change, native command, scene/session install, transform write or owner save write. Screenshots reflect the existing camera.",beforeSHA256=Hash(before)};
        var rows=new List<Sample>();var captures=new List<string>();var baked=new Mesh();int[] shoulderIndices=null;
        try {
            skin.BakeMesh(baked);var vertices=baked.vertices;
            var geometry=new Geometry{renderer=skin.name,bakedVertices=vertices,normals=baked.normals,bones=skin.bones.Select(x=>x==null?"null":PathOf(x,root)).ToArray(),materials=skin.sharedMaterials.Select(x=>x==null?"null":x.name).ToArray(),submeshes=Enumerable.Range(0,baked.subMeshCount).Select(i=>new Submesh{triangles=baked.GetTriangles(i)}).ToArray()};
            try {var weights=skin.sharedMesh.boneWeights;geometry.dominantBones=weights.Select(x=>x.boneIndex0).ToArray();geometry.dominantWeights=weights.Select(x=>x.weight0).ToArray();}catch(Exception e){geometry.error=e.Message;}
            File.WriteAllText(Path.Combine(output,"body-geometry.json"),Json(geometry));
            shoulderIndices=Enumerable.Range(0,vertices.Length).Where(i=>{var p=root.InverseTransformPoint(skin.transform.TransformPoint(vertices[i]));return p.y>.9f&&p.y<1.8f&&Mathf.Abs(p.x)>.2f;}).Where((_,i)=>i%20==0).Take(48).ToArray();
            var animators=root.GetComponentsInChildren<Animator>(true);
            var bones=root.GetComponentsInChildren<Transform>(true).Where(x=>x.name.Contains("Shoulder")||x.name.Contains("UpperArm")||x.name=="Chest"||x.name=="Spine").ToArray();
            var renderers=root.GetComponentsInChildren<Renderer>(true);
            for(int i=0;i<=60;i++) {
                skin.BakeMesh(baked);vertices=baked.vertices;
                rows.Add(new Sample{frame=Time.frameCount,realtime=Time.realtimeSinceStartup,rootPosition=root.position,
                    animators=animators.Select(a=>{var st=a.GetCurrentAnimatorStateInfo(0);return new AnimatorInfo{path=PathOf(a.transform,root),controller=a.runtimeAnimatorController?.name,enabled=a.enabled,speed=a.speed,state=st.fullPathHash,time=st.normalizedTime,length=st.length,transition=a.IsInTransition(0),clips=a.GetCurrentAnimatorClipInfo(0).Select(c=>c.clip.name+" / weight "+c.weight+" / "+c.clip.length+" s").ToArray()};}).ToArray(),
                    bones=bones.Select(t=>new BoneInfo{path=PathOf(t,root),localPosition=t.localPosition,position=t.position,rotation=t.localRotation,scale=t.localScale}).ToArray(),
                    renderers=renderers.Select(r=>new RendererInfo{path=PathOf(r.transform,root),enabled=r.enabled,active=r.gameObject.activeInHierarchy,bounds=r.bounds,mesh=(r as SkinnedMeshRenderer)?.sharedMesh?.name,materials=r.sharedMaterials.Select(m=>m==null?"null":m.name).ToArray(),bones=(r as SkinnedMeshRenderer)?.bones.Select(t=>t==null?"null":t.name).ToArray()}).ToArray(),
                    shoulderVertices=shoulderIndices.Select(index=>root.InverseTransformPoint(skin.transform.TransformPoint(vertices[index]))).ToArray()});
                if(i==0||i==30||i==60){string name="frame-"+i.ToString("D2")+".png";ScreenCapture.CaptureScreenshot(Path.Combine(output,name));captures.Add(name);}
                if(i<60)await NextFrame();
            }
            await NextFrame();await NextFrame();report.status="CAPTURED";
        }catch(Exception e){report.error=e.ToString();}
        finally {
            UnityEngine.Object.Destroy(baked);report.afterSHA256=Hash(codec.Encode(view.Snapshot));report.nativeUnchanged=before.SequenceEqual(codec.Encode(view.Snapshot));
            report.samples=rows.ToArray();report.sampledFrames=rows.Count;report.captures=captures.ToArray();
            if(!report.nativeUnchanged){report.status="FAIL";report.error+=" Native state changed during sampling; no restoration attempted by this read-only probe.";}
            File.WriteAllText(Path.Combine(output,"report.json"),Json(report));
        }
        if(report.status!="CAPTURED")throw new InvalidOperationException(output+" | "+report.error);
        return output+" | sampled "+report.sampledFrames+" frames; native unchanged";
    }
}
