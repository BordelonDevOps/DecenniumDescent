using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
using Newtonsoft.Json;
public static class CampfireRefinementVisualAudit
{
    public static string Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var renderers=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(x=>x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        var defaults=renderers.SelectMany(x=>x.sharedMaterials.Where(m=>m!=null&&m.name.StartsWith("Default-Material")).Select(m=>x.name+" / "+m.name)).ToArray();
        var particles=UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Select(x=>new {name=x.name,color=x.main.startColor.color.ToString(),mode=x.main.startColor.mode.ToString()}).ToArray();
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        var root=view.GetComponent<UIDocument>().rootVisualElement;
        var whitePanels=root.Query<VisualElement>().ToList().Where(x=>x.resolvedStyle.display!=DisplayStyle.None&&x.resolvedStyle.backgroundColor==Color.white).Select(x=>x.name).ToArray();
        var cameras=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Select(x=>new {x.name,x.orthographicSize,position=x.transform.position.ToString()}).ToArray();
        var result=new {at=DateTime.UtcNow.ToString("O"),frame=Time.frameCount,width=Screen.width,height=Screen.height,activeRenderers=renderers.Length,defaultMaterials=defaults,particles,whitePanels,cameras,note="UI Toolkit uses intentionally styled stock fonts; no imported TMP UI. White portrait/icon texture tint intentionally preserves original image colors."};
        string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../docs/unity/evidence/2026-12-12-campfire-refinement/VISUAL_AUDIT.json"));
        File.WriteAllText(path,JsonConvert.SerializeObject(result,Formatting.Indented));return path;
    }
}
