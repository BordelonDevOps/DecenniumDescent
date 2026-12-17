#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Editor proof only. Bake visible poses at the opening and during the exchange.
// No prefabs, controllers, gameplay objects or world-space UI are cloned.
public static class CampfireCastFrame
{
    const int Width=1500, Height=750, Layer=30;

    static bool Finite(Vector3 value)=>Mathf.Abs(value.x)<=float.MaxValue
        &&Mathf.Abs(value.y)<=float.MaxValue&&Mathf.Abs(value.z)<=float.MaxValue;

    static void CheckBounds(Bounds bounds,string name)
    {
        if(!Finite(bounds.min)||!Finite(bounds.max)||!Finite(bounds.size))
            throw new InvalidOperationException("Non-finite party bounds for "+name);
    }

    public static void Capture(bool opponents=false,bool prepared=false)
    {
        if(!Application.isBatchMode||!Application.isPlaying)throw new InvalidOperationException("Batch Play Mode only.");
        var world=Object.FindFirstObjectByType<CampfireTacticalWorld>();
        var view=Object.FindFirstObjectByType<CampfireAmbushView>();
        if(!world||!view||(!opponents&&!prepared&&view.Revision!=0))throw new InvalidOperationException("Expected a fresh Campfire scene.");
        var actors=new List<string>(4);
        if(opponents){
            foreach(string id in world.VisibleEnemyHealthFlagActors){
                if(CampfireTacticalWorld.CanDisplayActor(view.Snapshot,id))actors.Add(id);
                if(actors.Count==4)break;
            }
        }else actors.AddRange(CampfireSourceScenario.Party);
        if(actors.Count==0)throw new InvalidOperationException("No visible character to study.");
        var label=opponents?"Observed":prepared?"Prepared":"Party";

        var temporary=new List<Object>();
        var stage=new GameObject("Transient party study"){hideFlags=HideFlags.HideAndDontSave};
        stage.transform.position=Vector3.up*512;
        GameObject Node(string name,Transform parent=null)
        {
            var result=new GameObject(name){layer=Layer,hideFlags=HideFlags.HideAndDontSave};
            result.transform.SetParent(parent?parent:stage.transform,false);
            return result;
        }
        void Lamp(string name,Vector3 direction,Color color,float intensity,bool key)
        {
            var light=Node(name).AddComponent<Light>();
            light.type=LightType.Directional;
            light.transform.rotation=Quaternion.LookRotation(direction);
            light.cullingMask=1<<Layer;
            light.color=color;
            light.intensity=intensity;
            if(!key)return;
            light.shadows=LightShadows.Hard;
            light.shadowBias=.035f;
            light.shadowNormalBias=.13f;
            light.shadowStrength=.72f;
            RenderSettings.sun=light;
        }

        var savedSun=RenderSettings.sun;
        var savedFog=RenderSettings.fog;
        var savedActive=RenderTexture.active;
        bool savedAsync=ShaderUtil.allowAsyncCompilation;
        RenderTexture large=null,output=null;
        Camera camera=null;
        try {
            ShaderUtil.allowAsyncCompilation=false;
            RenderSettings.fog=false;
            var cast=new Transform[actors.Count];
            var widths=new float[actors.Count];
            float highest=0,total=0;
            for(int i=0;i<cast.Length;i++){
                string name=CampfireAmbushView.Name(actors[i]);
                var visual=world.transform.Find(name+"/Supplied rigged model");
                if(!visual||!visual.gameObject.activeInHierarchy)throw new InvalidOperationException("Missing party model "+name);
                if(!opponents&&actors[i]==CampfireSourceRosterContent.Soldier){
                    var visible=visual.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&!r.forceRenderingOff).ToArray();
                    bool shield=visible.Any(r=>r.name.EndsWith("_Shield",StringComparison.Ordinal));
                    bool held=visible.Any(r=>r.name.EndsWith("_HeldWeapon",StringComparison.Ordinal));
                    bool ten=Decennium.Foundation.CampfireTenShotProfile.IsSelected(view.Snapshot);
                    if(shield==(prepared||ten)||!held)throw new InvalidOperationException("Soldier presentation disagrees with the fresh setup path.");
                    Debug.Log($"Soldier study PASS prepared={prepared} shieldVisible={shield} heldVisible={held}");
                }
                var pivot=cast[i]=Node(name).transform;
                pivot.localRotation=Quaternion.Euler(0,180+(i-1.5f)*14,0);
                // Work in world units relative to the visual's origin. Preserve the
                // relative stature of the party, including smaller rigs.
                var inverse=Quaternion.Inverse(visual.rotation);
                Bounds all=default,body=default;
                int bodyVertices=0,skinnedVertices=0;
                bool first=true;
                foreach(var source in visual.GetComponentsInChildren<Renderer>()){
                    if(!source.enabled||source.forceRenderingOff)continue;
                    Mesh mesh;
                    if(source is SkinnedMeshRenderer skin&&skin.sharedMesh){
                        mesh=new Mesh{name=source.name+" pose"};
                        temporary.Add(mesh);
                        // The supplied FBX skins already bake in world units, including their import scale.
                        skin.BakeMesh(mesh,false);
                        if(!mesh.isReadable||mesh.vertexCount<=0||mesh.vertexCount!=skin.sharedMesh.vertexCount)
                            throw new InvalidOperationException("Incomplete party skin "+source.name);
                        skinnedVertices+=mesh.vertexCount;
                        if(source.name.EndsWith("_Body",StringComparison.Ordinal))bodyVertices=mesh.vertexCount;
                    }else if(source is MeshRenderer&&source.TryGetComponent<MeshFilter>(out var filter)&&filter.sharedMesh)
                        mesh=filter.sharedMesh;
                    else continue;
                    var proxy=Node(source.name,pivot);
                    proxy.transform.localPosition=inverse*(source.transform.position-visual.position);
                    proxy.transform.localRotation=inverse*source.transform.rotation;
                    proxy.transform.localScale=source is SkinnedMeshRenderer?Vector3.one:source.transform.lossyScale;
                    proxy.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=proxy.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials=source.sharedMaterials;
                    renderer.shadowCastingMode=ShadowCastingMode.On;
                    renderer.receiveShadows=true;
                    // Use actual vertices rather than rotated box corners when framing.
                    if(!mesh.isReadable)continue;
                    var transform=stage.transform.worldToLocalMatrix*proxy.transform.localToWorldMatrix;
                    var vertices=mesh.vertices;
                    if(vertices.Length==0)continue;
                    var bounds=new Bounds(transform.MultiplyPoint3x4(vertices[0]),Vector3.zero);
                    foreach(var vertex in vertices){
                        var point=transform.MultiplyPoint3x4(vertex);
                        if(!Finite(point))throw new InvalidOperationException("Non-finite vertex in "+source.name);
                        bounds.Encapsulate(point);
                    }
                    CheckBounds(bounds,source.name);
                    if(first){all=bounds;first=false;}else all.Encapsulate(bounds);
                    if(source.name.EndsWith("_Body",StringComparison.Ordinal))body=bounds;
                }
                CheckBounds(all,name);
                if(bodyVertices==0||body.size.y<.1f)throw new InvalidOperationException("No live skinned body for "+name);
                highest=Mathf.Max(highest,all.max.y-body.min.y);
                widths[i]=all.size.x;
                total+=widths[i];
                pivot.localPosition=new Vector3(-all.center.x,-body.min.y,0);
                Debug.Log($"Party study {name} body height {body.size.y:F3} m, {pivot.childCount} visible mesh parts.");
                Debug.Log($"{label} mesh {name} PASS bodyVertices={bodyVertices} materials={pivot.GetComponentsInChildren<MeshRenderer>().SelectMany(part=>part.sharedMaterials).Distinct().Count()} skinnedVertices={skinnedVertices} finiteBounds={all.min:F3} to {all.max:F3}");
            }
            float gap=highest*.105f;
            total+=(cast.Length-1)*gap;
            float x=-total*.5f;
            for(int i=0;i<cast.Length;i++){
                cast[i].localPosition+=Vector3.right*(x+widths[i]*.5f);
                x+=widths[i]+gap;
            }

            float half=Mathf.Max(highest*.61f,total*.277f);
            float extent=half*12;
            var floor=Node("Slate cyclorama");
            var ground=new Mesh();
            temporary.Add(ground);
            ground.vertices=new[]{new Vector3(-extent,0,-extent),new Vector3(-extent,0,extent),
                new Vector3(extent,0,extent),new Vector3(extent,0,-extent)};
            ground.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            ground.triangles=new[]{0,1,2,0,2,3};
            ground.RecalculateNormals();
            floor.AddComponent<MeshFilter>().sharedMesh=ground;
            var slate=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            temporary.Add(slate);
            slate.SetFloat("_Smoothness",.06f);
            slate.SetColor("_BaseColor",new Color(.06f,.072f,.087f));
            floor.AddComponent<MeshRenderer>().sharedMaterial=slate;

            Lamp("Portrait key",new Vector3(.67f,-1,.88f),new Color(1,.85f,.69f),1.12f,true);
            Lamp("Edge light",new Vector3(-.54f,-.17f,-1),new Color(.66f,.79f,1),.95f,false);
            camera=Node("Study").AddComponent<Camera>();
            camera.enabled=false;
            camera.cullingMask=1<<Layer;
            camera.orthographic=true;
            camera.orthographicSize=half;
            camera.aspect=2;
            camera.allowMSAA=camera.allowHDR=false;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.08f,.1f,.12f);
            camera.transform.localRotation=Quaternion.Euler(9,0,0);
            camera.transform.localPosition=Vector3.up*highest*.5f-camera.transform.forward*half*6;
            large=RenderTexture.GetTemporary(Width*2,Height*2,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            output=RenderTexture.GetTemporary(Width,Height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            camera.targetTexture=large;
            camera.Render();
            large.filterMode=FilterMode.Bilinear;
            Graphics.Blit(large,output);
            RenderTexture.active=output;
            var readback=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            temporary.Add(readback);
            readback.ReadPixels(new Rect(0,0,Width,Height),0,0);
            readback.Apply(false,false);
            string path=Path.GetFullPath("../artifacts/campfire-polish/"+(opponents?"Dwarves":prepared?"Prepared":"Cast")+".png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path,readback.EncodeToPNG());
            if(prepared)return;
            for(int i=0;i<cast.Length;i++){
                float top=0;
                foreach(var r in cast[i].GetComponentsInChildren<MeshRenderer>())
                    if(r.name.EndsWith("_Body",StringComparison.Ordinal))top=r.bounds.max.y-stage.transform.position.y;
                if(top<.1f)throw new InvalidOperationException("Missing actor bounds.");
                camera.orthographicSize=top*.31f;
                camera.transform.localPosition=new Vector3(cast[i].localPosition.x,top*.762f,0)-camera.transform.forward*half*6;
                camera.Render();
                Graphics.Blit(large,output);
                RenderTexture.active=output;
                var detail=new Texture2D(670,Height,TextureFormat.RGB24,false);
                temporary.Add(detail);
                detail.ReadPixels(new Rect(415,0,670,Height),0,0);
                detail.Apply(false,false);
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(path),cast[i].name+".png"),detail.EncodeToPNG());
            }
            if(opponents)return;
            // Turn only the baked replicas. Measure the new silhouettes in the
            // elevated camera's axes so capes, shields and outstretched hands fit.
            camera.transform.localRotation=Quaternion.Euler(31,0,0);
            var toView=Matrix4x4.Rotate(Quaternion.Inverse(camera.transform.localRotation))*stage.transform.worldToLocalMatrix;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            total=3*gap;
            for(int i=0;i<cast.Length;i++){
                var pivot=cast[i];
                pivot.localRotation=Quaternion.Euler(0,i<2?33:-33,0);
                var bounds=new Bounds(toView.MultiplyPoint3x4(pivot.position),Vector3.zero);
                foreach(var part in pivot.GetComponentsInChildren<MeshFilter>()){
                    var mesh=part.sharedMesh;
                    var projection=toView*part.transform.localToWorldMatrix;
                    if(mesh.isReadable){
                        foreach(var vertex in mesh.vertices)bounds.Encapsulate(projection.MultiplyPoint3x4(vertex));
                    }else{
                        var box=mesh.bounds;
                        for(int corner=0;corner<8;corner++){
                            var signs=new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1);
                            bounds.Encapsulate(projection.MultiplyPoint3x4(box.center+Vector3.Scale(box.extents,signs)));
                        }
                    }
                }
                CheckBounds(bounds,pivot.name);
                low=Mathf.Min(low,bounds.min.y);
                high=Mathf.Max(high,bounds.max.y);
                widths[i]=bounds.size.x;
                total+=widths[i];
                pivot.localPosition-=Vector3.right*bounds.center.x;
            }
            x=-total*.5f;
            for(int i=0;i<cast.Length;i++){
                cast[i].localPosition+=Vector3.right*(x+widths[i]*.5f);
                x+=widths[i]+gap;
            }
            camera.orthographicSize=Mathf.Max((high-low)*.57f,total*.277f);
            camera.transform.localPosition=camera.transform.up*((high+low)*.5f)-camera.transform.forward*half*6;
            camera.Render();
            Graphics.Blit(large,output);
            RenderTexture.active=output;
            readback.ReadPixels(new Rect(0,0,Width,Height),0,0);
            readback.Apply(false,false);
            var rear=Path.Combine(Path.GetDirectoryName(path),"Rear.png");
            File.WriteAllBytes(rear,readback.EncodeToPNG());
            Debug.Log("Party study "+rear);
            Debug.Log("Party study "+path);
        }finally{
            if(camera)camera.targetTexture=null;
            RenderTexture.active=savedActive;
            RenderSettings.sun=savedSun;
            RenderSettings.fog=savedFog;
            ShaderUtil.allowAsyncCompilation=savedAsync;
            if(large)RenderTexture.ReleaseTemporary(large);
            if(output)RenderTexture.ReleaseTemporary(output);
            Object.DestroyImmediate(stage);
            foreach(var item in temporary)if(item)Object.DestroyImmediate(item);
        }
    }
}
#endif
