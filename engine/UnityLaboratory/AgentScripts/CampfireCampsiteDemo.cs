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
public static class CampfireCampsiteDemo
{
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(view==null||world==null)throw new InvalidOperationException("Actual Campfire View and World required.");
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../docs/unity/evidence/2026-12-12-campfire-approach/headless-opening/approach-opening-before-smite.ddsave"));
        var session=new CampfireSourceSession(saved:File.ReadAllBytes(path));
        view.CancelNavigation();
        // This is a playable resumed encounter: View.Update reads the toggle directly,
        // so normal enemy turns continue after the owner ends the current Cleric turn.
        view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle").SetValueWithoutNotify(true);
        typeof(CampfireAmbushView).GetField("session",flags).SetValue(view,session);
        typeof(CampfireAmbushView).GetField("selected",flags).SetValue(view,CampfireSourceRosterContent.Cleric);
        typeof(CampfireAmbushView).GetMethod("Refresh",flags).Invoke(view,new object[]{false});
        (typeof(CampfireAmbushView).GetField("StateReplaced",flags).GetValue(view) as Action<Snapshot>)?.Invoke(view.Snapshot);
        typeof(CampfireAmbushView).GetMethod("SetMenuVisible",flags).Invoke(view,new object[]{false});
        string message="Resumed genuine encounter · Cleric's turn · choose an opening target. Initiative and movement are already recorded.";
        view.SetPresentationHint(message);
        typeof(CampfireAmbushView).GetMethod("Log",flags).Invoke(view,new object[]{message});
        world.FocusCampsite();
        int start=Time.frameCount;var deadline=DateTime.UtcNow.AddSeconds(8);
        while(Time.frameCount-start<40){if(DateTime.UtcNow>deadline)throw new TimeoutException("Frame pump stalled");await Task.Delay(25);}
        return "Resumed genuine source133 before-Smite checkpoint and focused campsite; initiative/movement already recorded, no attack executed and no owner save write. Active="+view.Snapshot.Encounter.CurrentActor+"; selected="+view.SelectedActor+"; currently visible enemies="+CampfireSourceScenario.Enemies.Count(id=>CampfireTacticalWorld.CanDisplayActor(view.Snapshot,id))+"; frameAdvance="+(Time.frameCount-start);
    }
}
