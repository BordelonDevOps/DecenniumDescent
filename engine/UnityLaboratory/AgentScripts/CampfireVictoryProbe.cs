// Play Mode controller replay of two retained checkpoints. Never writes player slots.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Newtonsoft.Json;
public static class CampfireVictoryProbe
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo Field(string key)=>typeof(CampfireAmbushView).GetField(key,F);
    static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
    static async Task Until(Func<bool> ready,string label)
    {
        var timeout=DateTime.UtcNow.AddSeconds(40);
        while(!ready()){Check(DateTime.UtcNow<timeout,label);await Task.Delay(12);}
    }
    static async Task Capture(string folder,string title)
    {
        var file=Path.Combine(folder,title+".png");
        ScreenCapture.CaptureScreenshot(file);
        await Until(()=>File.Exists(file)&&new FileInfo(file).Length>1000,"No frame "+title);
    }
    public static async Task<string> Run()
    {
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
        var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        Check(Application.isPlaying&&v.IsPreparing&&v.Revision==0&&!v.InputBusy,"Requires fresh idle scene");
        var root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-win"));
        var source=Directory.GetDirectories(root,"run-*").Where(x=>File.Exists(Path.Combine(x,"victory.json"))
            &&File.Exists(Path.Combine(x,"r79.ddsave"))).OrderBy(x=>x,StringComparer.Ordinal).Last();
        var output=Directory.CreateDirectory(Path.Combine(root,"unity-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"))).FullName;
        var terminal=File.ReadAllBytes(Path.Combine(source,"r568.ddsave"));
        var history=new SnapshotCodec().Decode(terminal).Receipts;
        var records=new List<object>();
        var auto=(Toggle)Field("automaticEnemies").GetValue(v);
        auto.SetValueWithoutNotify(true);
        try{
            foreach(int start in new[]{79,545}){
                var bytes=File.ReadAllBytes(Path.Combine(source,"r"+start+".ddsave"));
                var owner=await Task.Run(()=>new CampfireSourceSession(saved:bytes));
                v.CancelNavigation();Field("session").SetValue(v,owner);Field("previousTurn").SetValue(v,null);
                typeof(CampfireAmbushView).GetMethod("Refresh",F).Invoke(v,new object[]{true});
                (Field("StateReplaced").GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);
                world.FocusCampsite();
                v.SetPresentationHint("");
                int visible=CampfireSourceScenario.Enemies.Count(id=>CampfireTacticalWorld.CanDisplayActor(v.Snapshot,id)&&!v.Snapshot.Lives.Single(l=>l.ActorId==id).Dead);
                if(start==79)Check(visible==6,"Sight regression");
                await Task.Delay(1900);
                await Capture(output,"round-"+v.Snapshot.Encounter.Round);
                int stop=start==79?80:568;
                for(int i=start;i<stop;++i){
                    var receipt=history[i];var cmd=CommandHistory.Read(receipt);
                    Check(v.Revision==i,"Unexpected revision at "+i);
                    bool ai=receipt.Principal=="camp.enemies";
                    if(!ai&&v.SelectedActor!=cmd.Actor)v.SelectActor(cmd.Actor);
                    if(i==566){world.FocusCampsite();await Task.Delay(1500);await Capture(output,"last-foe");}
                    var frames=Time.frameCount;var timer=System.Diagnostics.Stopwatch.StartNew();
                    if(!ai){
                        var option=v.AvailableOptions.SingleOrDefault(x=>x.Id==cmd.Id);
                        Check(option!=null,"No UI command "+i+" "+cmd.Kind);
                        v.Execute(option);
                        Check(v.InputBusy&&!v.CanIssueWorldIntent,"Not gated "+i);
                        v.Execute(option);
                    }
                    await Until(()=>!v.InputBusy&&v.Revision!=i,"No progress at "+i+" "+cmd.Kind);
                    var actual=v.Snapshot.Receipts.Last();
                    Check(v.Revision==i+1&&actual.Principal==receipt.Principal&&actual.Id==receipt.Id&&actual.Fingerprint==receipt.Fingerprint,"Unexpected transition "+i);
                    records.Add(new {revision=i+1,kind=cmd.Kind.ToString(),ai,elapsedMs=timer.ElapsedMilliseconds,frames=Time.frameCount-frames});
                    if(i==79||i==553||i==566)await Task.Delay(1200);
                }
            }
            Check(v.BattleFinished&&new SnapshotCodec().Encode(v.Snapshot).SequenceEqual(terminal),"Wrong terminal save");
            var hud=v.GetComponent<UIDocument>().rootVisualElement;
            Check(hud.Q<Label>(className:"result-title").text=="Victory","Missing victory result");
            await Task.Delay(700);await Capture(output,"victory");
            File.WriteAllText(Path.Combine(output,"report.json"),JsonConvert.SerializeObject(new{
                utc=DateTime.UtcNow,source,unity=Application.unityVersion,scope="Arranged checkpoint installs and HUD command calls, automatic enemies. AI intervals include deliberate pacing.",visibleAt79=6,records,exactVictory=true
            },Formatting.Indented));
            return output;
        }finally{if(!v.InputBusy)v.RestartEncounter();}
    }
}
