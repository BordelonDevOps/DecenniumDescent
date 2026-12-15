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
public static class CampfireStageProbe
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
        Debug.Log("Staging output "+output);
        await Capture(output,"preparation");
        var navigation=UnityEngine.Object.FindFirstObjectByType<CampfirePointAndClick>();
        int fitted=world.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Count(s=>s.name.EndsWith("_Body",StringComparison.Ordinal)&&s.sharedMesh.subMeshCount==1&&s.sharedMaterials.Length==1);
        int poses=((System.Collections.IDictionary)typeof(CampfireTacticalWorld).GetField("characterMotion",F).GetValue(world)).Count;
        Check(fitted==10&&poses==10,"Character visual fallback");
        async Task Depart()
        {
            // This retained route deliberately enters without preparing poisons.
            typeof(CampfireAmbushView).GetMethod("DismissPoisonChoice",F).Invoke(v,null);
            v.SelectParty(3);
            var command=v.AvailableOptions.Single(x=>x.Kind==CommandKind.BeginCampfireApproach);
            var expected=await Task.Run(()=>{
                var reference=new CampfireSourceSession(approach:true,finish:true);
                reference.SubmitPlayer(command);
                return reference.Save();
            });
            int completed=0;
            var hud=typeof(CampfireAmbushView).GetMethod("ExecuteFromHud",F);
            var args=new object[]{command,(Action)(()=>completed++)};
            hud.Invoke(v,args);
            Check(v.InputBusy&&!v.CanIssueWorldIntent&&v.Revision==0,"Entry did not acquire UI ownership");
            hud.Invoke(v,args);
            await Until(()=>!v.InputBusy,"Campsite entry");
            Check(completed==1&&new SnapshotCodec().Encode(v.Snapshot).SequenceEqual(expected),"Duplicate or divergent campsite entry");
            Check(v.Revision==1&&v.SelectedActor==CampfireSourceScenario.Party[3],"Unexpected approach start");
            navigation.MoveToCell(6,2);
        }
        await Depart();
        await Until(()=>v.InputBusy,"Missing approach dispatch");
        Check(!v.CanIssueWorldIntent,"Route admits concurrent input");
        typeof(CampfirePointAndClick).GetMethod("StopAfterCurrentStep",F).Invoke(navigation,null);
        await Until(()=>!v.InputBusy&&!navigation.Active,"Route cancellation");
        Check(v.Revision==2&&v.Snapshot.WorldTraversals.Any(t=>t.ActorId==v.SelectedActor),"Canceled a committed step or continued the route");
        v.RestartEncounter();
        await Depart();
        await Until(()=>!v.InputBusy&&!navigation.Active,"Two tile approach");
        Check(!v.Snapshot.WorldTraversals.Any()&&v.Snapshot.Actors.Any(a=>a.Id==v.SelectedActor&&a.X==6&&a.Y==2),"Route endpoint");
        long approachRevision=v.Revision;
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
                if(start==79)world.FocusCampsite();
                v.SetPresentationHint("");
                int visible=CampfireSourceScenario.Enemies.Count(id=>CampfireTacticalWorld.CanDisplayActor(v.Snapshot,id)&&!v.Snapshot.Lives.Single(l=>l.ActorId==id).Dead);
                if(start==79)Check(visible==6,"Sight regression");
                await Task.Delay(1900);
                await Capture(output,"round-"+v.Snapshot.Encounter.Round);
                var rootUI=v.GetComponent<UIDocument>().rootVisualElement;
                var timeline=rootUI.Q<VisualElement>("turn-order");
                Check(timeline.childCount==v.Snapshot.Encounter.Order.Count(id=>CampfireTacticalWorld.CanDisplayActor(v.Snapshot,id)),"Incorrect initiative count");
                if(start==79){
                    typeof(CampfireAmbushView).GetMethod("BeginAbilityTargeting",F).Invoke(v,new object[]{CommandKind.SniperShot});
                    await Task.Delay(420);
                    Check(v.IsTargeting&&v.TargetingKind==CommandKind.SniperShot,"Aim missing");
                    await Capture(output,"aiming");
                    v.CancelNavigation();
                    Check(!v.IsTargeting&&v.Revision==79,"Aim cancel changed revision");
                }
                int stop=start==79?80:568;
                for(int i=start;i<stop;++i){
                    var receipt=history[i];var cmd=CommandHistory.Read(receipt);
                    Check(v.Revision==i,"Unexpected revision at "+i);
                    bool ai=receipt.Principal=="camp.enemies";
                    if(!ai&&v.SelectedActor!=cmd.Actor)v.SelectActor(cmd.Actor);
                    if(i==566){await Task.Delay(1500);await Capture(output,"last-foe");}
                    long prior=world.CombatPopupCount;var frames=Time.frameCount;var timer=System.Diagnostics.Stopwatch.StartNew();
                    bool down=!ai&&cmd.Kind==CommandKind.EndRegularTurn&&v.Snapshot.Lives.Single(l=>l.ActorId==cmd.Actor).Hp==0&&v.AvailableOptions.Count==1;
                    if(i==552){await Task.Delay(500);await Capture(output,"stances");}
                    if(!ai&&!down){
                        var option=v.AvailableOptions.SingleOrDefault(x=>x.Id==cmd.Id);
                        Check(option!=null,"No UI command "+i+" "+cmd.Kind);
                        v.Execute(option);
                        Check(v.InputBusy&&!v.CanIssueWorldIntent,"Not gated "+i);
                        v.Execute(option);
                    }
                    await Until(()=>!v.InputBusy&&v.Revision!=i,"No progress at "+i+" "+cmd.Kind);
                    var actual=v.Snapshot.Receipts.Last();
                    Check(v.Revision==i+1&&actual.Principal==receipt.Principal&&actual.Id==receipt.Id&&actual.Fingerprint==receipt.Fingerprint,"Unexpected transition "+i);
                    records.Add(new {revision=i+1,kind=cmd.Kind.ToString(),ai,down,elapsedMs=timer.ElapsedMilliseconds,frames=Time.frameCount-frames});
                    if(i==79||i==553){
                        await Until(()=>world.VisibleBoltCount>0,"No visible bolt");
                        Check(world.CombatPopupCount==prior,"Premature damage popup");
                        var earlier=world.CombatPopupHistory.LastOrDefault();
                        Debug.Log("Bolt in flight r"+(i+1)+" prior popup revision "+earlier?.Revision+" active "+world.ActiveCombatPopupCount);
                        await Capture(output,"flight-"+i);
                        await Until(()=>world.CombatPopupCount>prior&&world.CombatPopupHistory.Last().Revision==i+1&&world.ActiveCombatPopupCount>0,"No resolved popup");
                        Check(world.VisibleBoltCount==0,"Damage before contact");
                        await Task.Delay(170);await Capture(output,"impact-"+i);
                    }
                    if(i==79||i==553||i==566)await Task.Delay(1100);
                }
            }
            Check(v.BattleFinished&&new SnapshotCodec().Encode(v.Snapshot).SequenceEqual(terminal),"Wrong terminal save");
            var hud=v.GetComponent<UIDocument>().rootVisualElement;
            Check(hud.Q<Label>(className:"result-title").text=="Victory","Missing victory result");
            await Task.Delay(700);await Capture(output,"victory");
            File.WriteAllText(Path.Combine(output,"report.json"),JsonConvert.SerializeObject(new{
                utc=DateTime.UtcNow,source,unity=Application.unityVersion,scope="Arranged checkpoint installs and HUD command calls, automatic enemies and eligible incapacitated turns. AI intervals include deliberate pacing.",fitted,poses,duplicateEntryBlocked=true,canonicalEntry=true,canceledAfter=2,partialTraversalKept=true,approachRevision,visibleAt79=6,records,exactVictory=true
            },Formatting.Indented));
            return output;
        }finally{if(!v.InputBusy)v.RestartEncounter();}
    }
}
