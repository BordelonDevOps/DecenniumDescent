// External Editor Play Mode view-API probe; root executes. No owner save writes or standalone claim.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfirePreparationPlaybackProbe
{
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo Field(string n)=>typeof(CampfireAmbushView).GetField(n,F);
    static void Call(CampfireAmbushView v,string n,params object[] args)=>typeof(CampfireAmbushView).GetMethod(n,F).Invoke(v,args);
    static void Install(CampfireAmbushView v,CampfireSourceSession s,string actor){v.CancelNavigation();Field("session").SetValue(v,s);Field("selected").SetValue(v,actor);Call(v,"Refresh",false);(Field("StateReplaced").GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);}
    static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    static string Q(string s){var b=new StringBuilder("\"");foreach(char c in s??"")switch(c){case '\\':b.Append("\\\\");break;case '"':b.Append("\\\"");break;case '\r':b.Append("\\r");break;case '\n':b.Append("\\n");break;case '\t':b.Append("\\t");break;default:if(c<32)b.Append("\\u"+((int)c).ToString("x4"));else b.Append(c);break;}return b.Append('"').ToString();}
    static async Task Frames(int n){int start=Time.frameCount;var end=DateTime.UtcNow.AddSeconds(8);while(Time.frameCount-start<n){if(DateTime.UtcNow>end)throw new TimeoutException("Frame pump stalled");await Task.Delay(25);}}
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();if(v==null||v.PreparationPlaybackActive)throw new InvalidOperationException("Idle active view required; existing playback is preserved");
        var root=v.GetComponent<UIDocument>().rootVisualElement;var auto=root.Q<Toggle>(className:"enemy-toggle");
        var original=(CampfireSourceSession)Field("session").GetValue(v);string selected=v.SelectedActor;bool oldAuto=auto.value;
        var panel=(VisualElement)Field("panel").GetValue(v);bool oldMenu=panel.ClassListContains("menu-open");var codec=new SnapshotCodec();var originalBytes=codec.Encode(v.Snapshot);
        string engine=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));string folder=Path.Combine(engine,"artifacts/campfire-approach/playback-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));Directory.CreateDirectory(folder);
        var checks=new List<string>();var commands=new List<string>();string status="FAIL",error="";bool restored=false;
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);}
        void Submit(CommandKind kind){var c=v.AvailableOptions.FirstOrDefault(x=>x.Kind==kind);Check(c!=null,"Actual admitted "+kind+" exists");long rev=v.Revision;v.Execute(c);Check(v.Revision==rev+1,"View commits "+kind+" exactly once");commands.Add(c.Id+" | "+kind);}
        string CommonSlots(){
            var common=root.Q<VisualElement>("ability-row-common");
            Check(common!=null,"Common action tray exists");
            foreach(var kind in new[]{CommandKind.Hide,CommandKind.Search}){
                var button=root.Q<Button>("ability-"+kind);
                Check(button!=null&&button.parent==common,"Stable "+kind+" slot remains in Common");
                var card=((CampfireSourceSession)Field("session").GetValue(v)).ActionCards(v.SelectedActor).Single(c=>c.Kind==kind);
                Check(card.Available||!string.IsNullOrWhiteSpace(card.BlockedReason),kind+" retains current admission or existing unavailable reason");
                Check(button.ClassListContains("ability-unavailable")==!card.Available,kind+" visual availability follows current card");
            }
            return string.Join(",",common.Query<Button>().ToList().Select(x=>x.userData.ToString()));
        }
        void StartHide(){
            Install(v,new CampfireSourceSession(approach:true),CampfireSourceRosterContent.Thief);
            Check(!v.PreparationPlaybackActive,"Fresh installed session does not arm playback");
            var beforeCards=codec.Encode(v.Snapshot);
            foreach(var actor in CampfireSourceScenario.Party){v.SelectActor(actor);CommonSlots();}
            v.SelectActor(CampfireSourceRosterContent.Thief);string slots=CommonSlots();
            Check(beforeCards.SequenceEqual(codec.Encode(v.Snapshot)),"Inspecting stable party action slots changes no native bytes or RNG");
            Submit(CommandKind.AdvanceClock);Check(!v.PreparationPlaybackActive,"Own-Start wait does not arm playback");
            Check(slots==CommonSlots(),"Common slot order survives the paid readiness boundary");
            Submit(CommandKind.Hide);Check(v.PreparationPlaybackActive&&v.Snapshot.SourceApproach.PendingActivity?.Command.Kind==CommandKind.Hide,"Actual paid Hide commit arms only its pending activity");
            Check(slots==CommonSlots(),"Starting Hide leaves Common slots and their order unchanged");
        }
        try {
            auto.SetValueWithoutNotify(false);Call(v,"SetMenuVisible",false);
            var legacy=new CampfireSourceSession(divineSmite:true);
            foreach(var actor in CampfireSourceScenario.Party)Check(!legacy.ActionCards(actor).Any(c=>c.Kind==CommandKind.Hide||c.Kind==CommandKind.Search),"Source132 gains no source133 Hide/Search slots: "+actor);
            StartHide();
            var pendingBytes=codec.Encode(v.Snapshot);var pending=v.Snapshot.SourceApproach.PendingActivity;var clock=v.Snapshot.RuleClock;
            Check(v.Snapshot.WorldIntervals.Single(x=>x.ActorId==pending.Command.Actor).ActionSpent,"Hide Action paid at actual begin");
            Call(v,"ToggleMenu");float elapsed=(float)Field("preparationVisualElapsed").GetValue(v);await Frames(6);
            Check(panel.ClassListContains("menu-open")&&v.PreparationPlaybackActive,"Menu pauses the retained playback intent");
            Check(elapsed==(float)Field("preparationVisualElapsed").GetValue(v)&&pendingBytes.SequenceEqual(codec.Encode(v.Snapshot)),"Menu frames change neither playback progress nor any native bytes");
            v.CancelPlayerIntent();Check(!panel.ClassListContains("menu-open")&&v.PreparationPlaybackActive&&pendingBytes.SequenceEqual(codec.Encode(v.Snapshot)),"First menu Escape closes menu without cancelling activity");
            var cancel=v.AvailableOptions.Single(c=>c.Kind==CommandKind.CancelCampfireActivity&&c.Target==pending.Command.Id);
            var expected=new CampfireSourceSession(saved:pendingBytes);Check(expected.SubmitPlayer(cancel).Outcome==Outcome.Committed,"Same admitted cancellation commits in restored native oracle");
            v.CancelPlayerIntent();commands.Add(cancel.Id+" | CancelCampfireActivity");
            Check(!v.PreparationPlaybackActive&&v.Snapshot.SourceApproach.PendingActivity==null,"CancelPlayerIntent clears playback and cancels native activity");
            Check(codec.Encode(expected.Capture()).SequenceEqual(codec.Encode(v.Snapshot)),"View cancellation equals same-command native bytes exactly");
            Check(v.Snapshot.RuleClock==clock&&v.Snapshot.WorldIntervals.Single(x=>x.ActorId==pending.Command.Actor).ActionSpent,"Cancellation preserves actual clock and paid Action");
            Check(v.Snapshot.SourceApproach.Activities.Single(a=>a.Command.Id==pending.Command.Id).Status==SourceApproachActivityStatus.Cancelled,"Native cancellation status retained");
            StartHide();pendingBytes=codec.Encode(v.Snapshot);v.SelectActor(CampfireSourceRosterContent.Paladin);
            Check(!v.PreparationPlaybackActive&&pendingBytes.SequenceEqual(codec.Encode(v.Snapshot)),"Selection clears only automatic intent; native pending work remains");
            v.SelectActor(CampfireSourceRosterContent.Thief);Check(!v.PreparationPlaybackActive,"Reselecting owner does not auto-resume");
            v.ResumePreparationPlayback();Check(v.PreparationPlaybackActive&&pendingBytes.SequenceEqual(codec.Encode(v.Snapshot)),"Explicit Resume arms without native mutation");
            Install(v,new CampfireSourceSession(saved:pendingBytes),CampfireSourceRosterContent.Thief);
            Check(!v.PreparationPlaybackActive,"Different restored session invalidates prior playback token immediately");
            Call(v,"TickPreparationPlayback");await Frames(3);
            Check(!v.PreparationPlaybackActive&&pendingBytes.SequenceEqual(codec.Encode(v.Snapshot)),"Restored pending work stays unarmed through Tick and actual frames");
            v.ResumePreparationPlayback();Check(v.PreparationPlaybackActive&&pendingBytes.SequenceEqual(codec.Encode(v.Snapshot)),"Restored work requires and accepts explicit Resume");
            v.SelectActor(CampfireSourceRosterContent.Paladin);Check(!v.PreparationPlaybackActive,"Probe disarms before restoration");status="PASS";
        } catch(Exception e){error=e.ToString();}
        finally {
            try {v.SelectActor(CampfireSourceRosterContent.Paladin);Install(v,original,selected);Call(v,"SetMenuVisible",oldMenu);auto.SetValueWithoutNotify(oldAuto);restored=ReferenceEquals(Field("session").GetValue(v),original)&&originalBytes.SequenceEqual(codec.Encode(v.Snapshot))&&v.SelectedActor==selected&&auto.value==oldAuto&&panel.ClassListContains("menu-open")==oldMenu;if(!restored){status="FAIL";error+=" | Original state restore failed";}}
            catch(Exception e){status="FAIL";error+=" | Restore: "+e;}
            string script=Path.Combine(engine,"UnityLaboratory/AgentScripts/CampfirePreparationPlaybackProbe.cs"),adapter=Path.Combine(engine,"com.decennium.foundation/Laboratory/Unity/CampfirePreparationPlayback.cs");
            string json="{\"status\":"+Q(status)+",\"scope\":"+Q("Editor Play Mode API only. Genuine native Hide/cancel commands; reflected Install/Refresh/StateReplaced/menu/Tick. No owner SavePath writes; no standalone, completion, or detection claim.")+",\"checks\":"+checks.Count+",\"viewCommandCount\":"+commands.Count+",\"restored\":"+(restored?"true":"false")+",\"originalSHA256\":"+Q(Hash(originalBytes))+",\"scriptSHA256\":"+Q(Hash(File.ReadAllBytes(script)))+",\"adapterSHA256\":"+Q(Hash(File.ReadAllBytes(adapter)))+",\"passed\":["+string.Join(",",checks.Select(Q))+"],\"commands\":["+string.Join(",",commands.Select(Q))+"],\"error\":"+Q(error)+"}";
            File.WriteAllText(Path.Combine(folder,"report.json"),json);
        }
        if(status!="PASS")throw new InvalidOperationException(folder+" | "+error);return folder+" | PASS "+checks.Count+" checks / "+commands.Count+" View commands";
    }
}
