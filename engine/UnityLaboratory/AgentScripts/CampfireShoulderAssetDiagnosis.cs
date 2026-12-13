using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;
public static class CampfireShoulderAssetDiagnosis
{
    public static string Run()
    {
        var actor=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DecenniumCampfireModels/Models/Cleric.fbx");
        var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Cleric_Body");
        var mesh=skin.sharedMesh;
        var data=new {vertices=mesh.vertices.Select(v=>new[]{v.x,v.y,v.z}).ToArray(),weights=mesh.boneWeights.Select(w=>new[]{(float)w.boneIndex0,w.weight0,(float)w.boneIndex1,w.weight1}).ToArray(),bones=skin.bones.Select(b=>b.name).ToArray(),materials=skin.sharedMaterials.Select(m=>m.name).ToArray(),triangles=Enumerable.Range(0,mesh.subMeshCount).Select(i=>mesh.GetTriangles(i)).ToArray(),boundsSize=new[]{mesh.bounds.size.x,mesh.bounds.size.y,mesh.bounds.size.z}};
        string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-close-camera/shoulder-import-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")+".json"));
        File.WriteAllText(output,JsonConvert.SerializeObject(data));return output;
    }
}
