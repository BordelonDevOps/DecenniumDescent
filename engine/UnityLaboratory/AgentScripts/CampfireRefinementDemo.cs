// External, opt-in Editor demonstration from a retained genuine source133 checkpoint.
// Does not write the player's save slot. Start fresh Play Mode afterward to return to preparation.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfireRefinementDemo
{
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../docs/unity/evidence/2026-12-12-campfire-approach/headless-opening/approach-opening-before-smite.ddsave"));
        var session=new CampfireSourceSession(saved:File.ReadAllBytes(path));
        view.CancelNavigation();
        view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle").SetValueWithoutNotify(false);
        typeof(CampfireAmbushView).GetField("session",flags).SetValue(view,session);
        typeof(CampfireAmbushView).GetField("selected",flags).SetValue(view,CampfireSourceRosterContent.Cleric);
        typeof(CampfireAmbushView).GetMethod("Refresh",flags).Invoke(view,new object[]{false});
        (typeof(CampfireAmbushView).GetField("StateReplaced",flags).GetValue(view) as Action<Snapshot>)?.Invoke(view.Snapshot);
        view.RequestActorFocus(CampfireSourceRosterContent.Cleric);
        int start=Time.frameCount;var deadline=DateTime.UtcNow.AddSeconds(8);
        while(Time.frameCount-start<20){if(DateTime.UtcNow>deadline)throw new TimeoutException("Frame pump stalled");await Task.Delay(25);}
        return "Loaded genuine source133 before-Smite checkpoint; no owner save write. Active="+view.Snapshot.Encounter.CurrentActor+"; selected="+view.SelectedActor+"; frameAdvance="+(Time.frameCount-start);
    }
}
