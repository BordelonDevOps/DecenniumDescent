// Run only in an idle Campfire Play Mode scene. Uses independently replayed save files.
// No writes to player saves. Inputs and controller events are arranged, not mouse input.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UIElements;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Newtonsoft.Json;
public static class CampfireFinishProbe
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo Field(string name)=>typeof(CampfireAmbushView).GetField(name,F);
    static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-finish"));
    static void Check(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
    static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    static async Task WaitFor(Func<bool> ready)
    {
        var deadline=DateTime.UtcNow.AddSeconds(120);
        while(!ready()){if(DateTime.UtcNow>=deadline)throw new TimeoutException("Timed out waiting for Campfire");await Task.Delay(30);}
    }
    static Task Frames(int count=3){int stop=Time.frameCount+count;return WaitFor(()=>Time.frameCount>=stop);}
    static void Submit(Button button)
    {
        Check(button!=null&&button.enabledInHierarchy&&button.resolvedStyle.display!=DisplayStyle.None&&button.worldBound.width>0,"Missing button");
        using(var e=NavigationSubmitEvent.GetPooled()){e.target=button;button.SendEvent(e);}
    }
    static async Task<string> Test(bool close)
    {
        Check(Application.isPlaying,"Enter Campfire Play Mode first");
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        Check(v!=null&&world!=null&&v.IsPreparing&&v.Revision==0&&v.Snapshot.WireSchemaVersion==134,"Fresh idle source134 required");
        var root=v.GetComponent<UIDocument>().rootVisualElement;
        var auto=(Toggle)Field("automaticEnemies").GetValue(v);
        var folder=Path.Combine(Root,"unity-"+(close?"close-":"step-")+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));
        Directory.CreateDirectory(folder);
        var path=Path.Combine(Root,"proof-input",close?"before-close.ddsave":"r249.ddsave");
        byte[] bytes=File.ReadAllBytes(path);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var session=new CampfireSourceSession(saved:bytes);
        var state=session.Capture();
        Check(session.Save().SequenceEqual(bytes)&&!session.BattleFinished&&state.WireSchemaVersion==134,"Input did not round trip");
        auto.value=false;v.CancelNavigation();
        Field("session").SetValue(v,session);
        Field("selected").SetValue(v,CampfireSourceScenario.Party.Contains(state.Encounter.CurrentActor)?state.Encounter.CurrentActor:CampfireSourceScenario.Party[0]);
        typeof(CampfireAmbushView).GetMethod("Refresh",F).Invoke(v,new object[]{true});
        (Field("StateReplaced").GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);
        var restoreMs=watch.ElapsedMilliseconds;
        await Frames();
        string actor=state.Encounter.CurrentActor;
        var route=world.Navigation;
        string input;
        watch.Restart();
        if(close){
            if(CampfireSourceScenario.Party.Contains(actor)){
                input="Finish fight via NavigationSubmitEvent";
                Submit(root.Q<Button>("finish-fight"));
            }else{
                input="Native automatic enemy turn";auto.value=true;
            }
            await WaitFor(()=>v.BattleFinished||v.Revision!=state.Revision);
        }else{
            Check(actor==CampfireSourceRosterContent.Cleric&&state.Revision==249,"Wrong movement checkpoint");
            input="Point-and-click controller MoveToCell(3,8)";
            route.MoveToCell(3,8);
            await WaitFor(()=>v.Revision!=state.Revision||!route.Active);
        }
        var commandMs=watch.ElapsedMilliseconds;
        await Frames(6);
        var after=v.Snapshot;
        var result=session.Save();
        File.WriteAllBytes(Path.Combine(folder,"actual.ddsave"),result);
        var expected=File.ReadAllBytes(Path.Combine(Root,"proof-input",close?"terminal.ddsave":"r250.ddsave"));
        var who=after.Actors.Single(a=>a.Id==actor);
        var receipt=after.Receipts.Last();
        Check(after.Revision==state.Revision+1,"Expected one command. "+route.Status);
        Check(result.SequenceEqual(expected),"Headless mismatch "+Hash(result)+" expected "+Hash(expected));
        string title=null;
        if(close){
            var panel=root.Q<VisualElement>("campfire-result");
            title=panel?.Q<Label>(className:"result-title")?.text;
            Check(v.BattleFinished&&!v.IsPreparing&&title==session.BattleOutcome&&v.AvailableOptions.Count==0,"Wrong result HUD");
            Check(root.Q<VisualElement>("campfire-hud").resolvedStyle.display==DisplayStyle.None,"Live controls visible");
            route.MoveToCell(3,8);await Task.Delay(1200);await Frames();
            Check(!route.Active&&result.SequenceEqual(session.Save()),"Post-close gameplay mutation");
        }else Check(who.X==3&&who.Y==8,"Move did not arrive");
        string screenshot=Path.Combine(folder,"screen.png");
        ScreenCapture.CaptureScreenshot(screenshot);
        await WaitFor(()=>File.Exists(screenshot)&&new FileInfo(screenshot).Length>1000);
        if(close)Submit(root.Q<Button>("result-restart"));else v.RestartEncounter();
        await Frames();
        Check(v.IsPreparing&&!v.BattleFinished&&v.Revision==0&&v.Snapshot.WireSchemaVersion==134
            &&root.Q<VisualElement>("campfire-result")==null&&auto.value,"New ambush failed");
        var report=new {utc=DateTime.UtcNow.ToString("o"),unity=Application.unityVersion,mode="Arranged Play Mode via real restored session",input,actor,
            restoreMs,commandMs,before=state.Revision,beforeHash=Hash(bytes),after=after.Revision,afterHash=Hash(result),
            command=CommandHistory.Read(receipt).Kind.ToString(),matchesHeadless=true,title,round=after.Encounter.Round,
            x=who.X,y=who.Y,closed=close,postCloseLocked=close,restarted=true,screen=new[]{Screen.width,Screen.height}};
        File.WriteAllText(Path.Combine(folder,"proof.json"),JsonConvert.SerializeObject(report,Formatting.Indented));
        return folder;
    }
    public static Task<string> Move()=>Test(false);
    public static Task<string> Close()=>Test(true);
}
