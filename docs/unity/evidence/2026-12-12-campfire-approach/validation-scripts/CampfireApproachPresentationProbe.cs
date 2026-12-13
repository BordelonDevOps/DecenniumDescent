// External Play Mode API/layout smoke. Actual Windows pointer smoke is recorded separately.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfireApproachPresentationProbe
{
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    [Serializable] public class Report {public string status="FAIL",error,output,scope="Editor Play Mode view API, real commands and rendered controls; not actual pointer input.";public int checks;public bool restored;public List<string> passed=new List<string>();}
    static FieldInfo Field(string name)=>typeof(CampfireAmbushView).GetField(name,Private);
    static async Task Frames(){int start=Time.frameCount;var limit=DateTime.UtcNow.AddSeconds(8);while(Time.frameCount-start<5){if(DateTime.UtcNow>limit)throw new TimeoutException("Frame pump stalled");await Task.Delay(25);}}
    static void Check(Report r,bool ok,string name){if(!ok)throw new InvalidOperationException(name);r.passed.Add(name);r.checks++;}
    static void Install(CampfireAmbushView v,CampfireSourceSession s,string actor){v.CancelNavigation();Field("session").SetValue(v,s);Field("selected").SetValue(v,actor);typeof(CampfireAmbushView).GetMethod("Refresh",Private).Invoke(v,new object[]{false});(Field("StateReplaced").GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);}
    static async Task Capture(string path){ScreenCapture.CaptureScreenshot(path);await Frames();if(!File.Exists(path))throw new IOException("Screenshot missing");}
    static void Submit(CampfireAmbushView v,CommandKind kind,Func<Command,bool> match=null){var c=v.AvailableOptions.FirstOrDefault(x=>x.Kind==kind&&(match==null||match(x)));if(c==null)throw new InvalidOperationException("Missing HUD option "+kind);long rev=v.Revision;v.Execute(c);if(v.Revision!=rev+1)throw new InvalidOperationException("HUD command did not commit "+kind);}
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();if(v==null)throw new InvalidOperationException("Campfire view missing");
        var root=v.GetComponent<UIDocument>().rootVisualElement;var automatic=root.Q<Toggle>(className:"enemy-toggle");bool oldAuto=automatic.value;
        var original=(CampfireSourceSession)Field("session").GetValue(v);string actor=v.SelectedActor;var codec=new SnapshotCodec();var before=codec.Encode(v.Snapshot);
        var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-approach/editor-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));Directory.CreateDirectory(folder);var r=new Report{output=folder};
        try {
            automatic.SetValueWithoutNotify(false);Install(v,new CampfireSourceSession(approach:true),CampfireSourceRosterContent.Soldier);await Frames();
            Check(r,v.Snapshot.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation&&v.Snapshot.Encounter==null,"Fresh game opens in real secured preparation");
            Check(r,CampfireSourceScenario.Enemies.All(id=>!CampfireTacticalWorld.CanDisplayActor(v.Snapshot,id)),"Nonlocal enemies are not displayed in secured preparation");
            var reload=root.Q<Button>("soldier-reload-button");Check(r,reload!=null&&reload.resolvedStyle.display==DisplayStyle.Flex&&reload.worldBound.width>=38,"Persistent Soldier Reload control is visible and usable");
            Check(r,root.Q<Label>("soldier-readiness-hint")!=null,"Soldier readiness explanation is present");
            Check(r,root.Q("campfire-approach").resolvedStyle.display==DisplayStyle.Flex,"Preparation phase controls are visible");
            await Capture(Path.Combine(folder,"01-secured-soldier.png"));
            Submit(v,CommandKind.AdvanceClock);Submit(v,CommandKind.DoffPortableShield);
            Check(r,v.Snapshot.SourceApproach.PendingActivity?.Command.Kind==CommandKind.DoffPortableShield,"Remove shield starts actual timed work");
            await Capture(Path.Combine(folder,"02-shield-work.png"));Submit(v,CommandKind.AdvanceClock);
            Submit(v,CommandKind.HandlePortableEquipment,c=>c.Inventory.Handling==HandlingKind.Drop&&c.Target.Contains("shield"));Submit(v,CommandKind.AdvanceClock);
            for(int guard=0;!v.AvailableOptions.Any(c=>c.Kind==CommandKind.ReloadRepeatingCrossbow);guard++){if(guard>4)throw new InvalidOperationException("Reload did not become available at own Start");Submit(v,CommandKind.AdvanceClock);}
            Submit(v,CommandKind.ReloadRepeatingCrossbow);Submit(v,CommandKind.AdvanceClock);await Frames();
            Check(r,v.Snapshot.RepeatingCrossbows.Single(x=>x.OwnerId==CampfireSourceRosterContent.Soldier).LoadedBoltLots.Count==5
                &&v.Snapshot.AmmunitionLots.Where(x=>x.OwnerId==CampfireSourceRosterContent.Soldier).Sum(x=>x.AvailableQuantity)==25,"HUD setup completes genuine five loaded and25 reserve");
            await Capture(Path.Combine(folder,"03-loaded-soldier.png"));
            var saved=codec.Encode(v.Snapshot);Install(v,new CampfireSourceSession(saved:saved),CampfireSourceRosterContent.Soldier);await Frames();Check(r,saved.SequenceEqual(codec.Encode(v.Snapshot)),"Presentation restore preserves prepared equipment and native bytes");
            Submit(v,CommandKind.BeginCampfireApproach);v.SelectActor(CampfireSourceRosterContent.Thief);await Frames();
            Check(r,CampfireSourceScenario.Enemies.All(id=>!CampfireTacticalWorld.CanDisplayActor(v.Snapshot,id)),"Opaque approach walls withhold unseen enemy bodies");
            Check(r,v.AvailableOptions.Any(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening.Intent.Target==""),"Concealed Begin ambush offers owned target-pending intents");
            await Capture(Path.Combine(folder,"04-approach.png"));
            var declaration=v.AvailableOptions.First(c=>c.Kind==CommandKind.DeclareCampfireOpening&&c.CampfireOpening.Intent.Target=="");v.Execute(declaration);
            if(v.Snapshot.SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)Submit(v,CommandKind.ResolveCampfireInitiativeTie);
            await Frames();Check(r,v.Snapshot.SourceApproach.Draws.Count==10&&v.Snapshot.Encounter!=null,"Ambush declaration rolls the actual ten initiatives");
            Check(r,v.Snapshot.SourceApproach.Opening.Status==SourceOpeningIntentStatus.Pending,"Declaration retains intent without granting a free attack");
            await Capture(Path.Combine(folder,"05-rolled-entry.png"));r.status="PASS";
        }catch(Exception e){r.error=e.ToString();}
        finally {Install(v,original,actor);automatic.SetValueWithoutNotify(oldAuto);r.restored=before.SequenceEqual(codec.Encode(v.Snapshot));if(!r.restored){r.status="FAIL";r.error+=" | original state restoration failed";}File.WriteAllText(Path.Combine(folder,"report.json"),JsonUtility.ToJson(r,true));}
        if(r.status!="PASS")throw new InvalidOperationException(folder+" | "+r.error);return folder+" | PASS "+r.checks+" checks";
    }
}
