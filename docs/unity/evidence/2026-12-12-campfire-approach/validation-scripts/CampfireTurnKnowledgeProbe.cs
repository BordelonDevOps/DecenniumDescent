// External Editor Play Mode presentation probe. Root executes; no owner save-file writes.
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
public static class CampfireTurnKnowledgeProbe
{
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo Field(string name)=>typeof(CampfireAmbushView).GetField(name,F);
    static void Call(CampfireAmbushView view,string name,params object[] args)=>typeof(CampfireAmbushView).GetMethod(name,F).Invoke(view,args);
    static string Hash(byte[] data){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();}
    static string Q(string value){var b=new StringBuilder("\"");foreach(char c in value??"")switch(c){case '\\':b.Append("\\\\");break;case '"':b.Append("\\\"");break;case '\n':b.Append("\\n");break;case '\r':b.Append("\\r");break;case '\t':b.Append("\\t");break;default:if(c<32)b.Append("\\u"+((int)c).ToString("x4"));else b.Append(c);break;}return b.Append('"').ToString();}
    sealed class Witness {public string Kind,Path,InputHash,CommandId;public Snapshot Before,After;}
    static async Task Frames(int count){int first=Time.frameCount;var limit=DateTime.UtcNow.AddSeconds(10);while(Time.frameCount-first<count){if(DateTime.UtcNow>limit)throw new TimeoutException("Editor frame pump stalled");await Task.Delay(25);}}
    static void Install(CampfireAmbushView view,CampfireSourceSession session,string selected)
    {
        Call(view,"ClearPreparationPlayback");view.CancelNavigation();Field("session").SetValue(view,session);Field("selected").SetValue(view,selected);Field("previousTurn").SetValue(view,null);
        Call(view,"Refresh",false);(Field("StateReplaced").GetValue(view) as Action<Snapshot>)?.Invoke(view.Snapshot);
    }
    static Authority Grant(Snapshot state,Command command)
        =>command.Kind==CommandKind.AdvanceClock?(state.SourcePoison?.Active!=null?CampfireSourceScenario.PreparationClockAuthority():CampfireSourceScenario.ApproachClockAuthority())
          :CampfireSourceScenario.Enemies.Contains(command.Actor)?CampfireSourceScenario.EnemyAuthority():CampfireSourceScenario.PlayerAuthority();
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Editor Play Mode required");
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(view==null||view.PreparationPlaybackActive||view.IsTargeting||world?.Navigation.Active==true)throw new InvalidOperationException("Idle view required; existing user intent was not changed");
        var auto=view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");
        var original=(CampfireSourceSession)Field("session").GetValue(view);string selected=view.SelectedActor;bool originalAuto=auto.value;
        var panel=(VisualElement)Field("panel").GetValue(view);bool originalMenu=panel.ClassListContains("menu-open");
        var history=(Queue<string>)Field("history").GetValue(view);string[] originalHistory=history.ToArray();string originalFeedback=((Label)Field("feedback").GetValue(view)).text;
        var codec=new SnapshotCodec();byte[] originalBytes=codec.Encode(view.Snapshot);
        string engine=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));string evidence=Path.GetFullPath(Path.Combine(engine,"../docs/unity/evidence/2026-12-12-campfire-approach"));
        string output=Path.Combine(engine,"artifacts/campfire-approach/turn-knowledge-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));Directory.CreateDirectory(output);
        var checks=new List<string>();var inputFacts=new List<string>();var rows=new List<string>();string status="FAIL",error="";bool restored=false;
        void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);checks.Add(name);}
        try {
            auto.SetValueWithoutNotify(false);Call(view,"SetMenuVisible",false);
            var witnesses=new Dictionary<string,Witness>();
            var paths=new[]{Path.Combine(evidence,"headless-opening/approach-opening-full-round.ddsave"),Path.Combine(evidence,"windows-v2-checkpoints/05-player-continued.ddsave")};
            foreach(string path in paths){
                if(witnesses.Count==3)break;
                var bytes=File.ReadAllBytes(path);string inputHash=Hash(bytes);var final=codec.Decode(bytes);
                Check(CampfireApproachProfile.IsSelected(final),"Retained input selects source133: "+Path.GetFileName(path));
                var policy=CampfireSourceScenario.CreateApproachPolicy(1);var replay=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory);int committed=0;
                Check(final.Receipts.Length<=200,"Retained history stays within the focused200-command bound");
                foreach(var receipt in final.Receipts){
                    var before=replay.Capture();var command=CommandHistory.Read(receipt);var result=replay.Execute(Grant(before,command),command);
                    if(result.Outcome!=Outcome.Committed)throw new InvalidOperationException("Genuine receipt replay failed: "+command.Id+" / "+result.Code);
                    committed++;var after=replay.Capture();string active=after.Encounter?.CurrentActor;
                    if(active==null||before.Encounter?.CurrentActor==active)continue;
                    bool party=CampfireSourceScenario.Party.Contains(active);bool visible=CampfireTacticalWorld.CanDisplayActor(after,active);
                    string kind=party?"party":visible?"disclosed-enemy":"concealed-enemy";
                    if(!witnesses.ContainsKey(kind))witnesses.Add(kind,new Witness{Kind=kind,Path=path,InputHash=inputHash,CommandId=command.Id,Before=before,After=after});
                }
                Check(bytes.SequenceEqual(codec.Encode(replay.Capture())),"Retained input replays byte-exact from genuine genesis: "+Path.GetFileName(path));
                Check(inputHash==Hash(File.ReadAllBytes(path)),"Original retained input remains unchanged: "+Path.GetFileName(path));
                inputFacts.Add("{\"path\":"+Q(path)+",\"bytes\":"+bytes.Length+",\"sha256\":"+Q(inputHash)+",\"replayedCommands\":"+committed+"}");
            }
            Check(witnesses.Count==3,"Genuine histories supply concealed, disclosed and party turn transitions");
            foreach(string kind in new[]{"concealed-enemy","disclosed-enemy","party"}){
                var witness=witnesses[kind];var bytes=codec.Encode(witness.After);string actor=witness.After.Encounter.CurrentActor;
                var session=new CampfireSourceSession(saved:bytes);Install(view,session,CampfireSourceRosterContent.Paladin);history.Clear();
                var beforeRender=codec.Encode(view.Snapshot);uint random=view.Snapshot.RandomState;
                string expected=kind=="concealed-enemy"?"Unseen enemy":CampfireAmbushView.Name(actor);
                for(int i=0;i<3;i++)Call(view,"Refresh",false);
                string turn=((Label)Field("turn").GetValue(view)).text;
                Check(turn=="ROUND "+witness.After.Encounter.Round+"  /  "+expected+"'s turn",kind+" header uses the qualified actor label");
                Call(view,"RecordChanges",witness.Before,witness.After);
                string journal=((Label)Field("journal").GetValue(view)).text;
                Check(journal.Split('\n').Last()==expected+" begins their turn.",kind+" journal uses the event-time qualified actor label");
                if(kind=="concealed-enemy")Check(!turn.Contains(CampfireAmbushView.Name(actor))&&!journal.Contains(CampfireAmbushView.Name(actor))&&!turn.Contains(actor)&&!journal.Contains(actor),"Concealed enemy name and native identity are absent from turn/journal output");
                await Frames(3);
                Check(beforeRender.SequenceEqual(codec.Encode(view.Snapshot))&&random==view.Snapshot.RandomState,kind+" repeated render and Editor frames preserve all native bytes and RNG");
                string checkpoint=Path.Combine(output,kind+".ddsave");File.WriteAllBytes(checkpoint,bytes);
                rows.Add("{\"kind\":"+Q(kind)+",\"inputPath\":"+Q(witness.Path)+",\"inputSHA256\":"+Q(witness.InputHash)+",\"transitionCommandId\":"+Q(witness.CommandId)+",\"revision\":"+witness.After.Revision+",\"actor\":"+Q(actor)+",\"disclosed\":"+(CampfireTacticalWorld.CanDisplayActor(witness.After,actor)?"true":"false")+",\"turnLabel\":"+Q(turn)+",\"journal\":"+Q(journal)+",\"nativeSHA256\":"+Q(Hash(bytes))+",\"randomState\":"+random+",\"checkpoint\":"+Q(checkpoint)+"}");
            }
            status="PASS";
        }catch(Exception e){error=e.ToString();}
        finally {
            try {
                Install(view,original,selected);history.Clear();foreach(string line in originalHistory)history.Enqueue(line);((Label)Field("journal").GetValue(view)).text=string.Join("\n",originalHistory);((Label)Field("feedback").GetValue(view)).text=originalFeedback;
                Call(view,"SetMenuVisible",originalMenu);auto.SetValueWithoutNotify(originalAuto);
                restored=ReferenceEquals(Field("session").GetValue(view),original)&&originalBytes.SequenceEqual(codec.Encode(view.Snapshot))&&view.SelectedActor==selected&&auto.value==originalAuto;
                if(!restored){status="FAIL";error+=" | Original state restoration failed";}
            }catch(Exception e){status="FAIL";error+=" | Restore: "+e;}
            string source=Path.Combine(engine,"com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs");string script=Path.Combine(engine,"UnityLaboratory/AgentScripts/CampfireTurnKnowledgeProbe.cs");
            string report="{\"status\":"+Q(status)+",\"scope\":"+Q("A133-UI-KNOWLEDGE-01. Genuine source133 receipt-replayed turn checkpoints installed through the existing strict session constructor. Reflected View Refresh/RecordChanges plus actual Editor frames; no fabricated native state, owner save-file writes, new gameplay, standalone or broad knowledge audit claim.")+",\"checks\":"+checks.Count+",\"restored\":"+(restored?"true":"false")+",\"sourceSHA256\":"+Q(Hash(File.ReadAllBytes(source)))+",\"scriptSHA256\":"+Q(Hash(File.ReadAllBytes(script)))+",\"originalSHA256\":"+Q(Hash(originalBytes))+",\"inputs\":["+string.Join(",",inputFacts)+"],\"cases\":["+string.Join(",",rows)+"],\"passed\":["+string.Join(",",checks.Select(Q))+"],\"error\":"+Q(error)+"}";
            File.WriteAllText(Path.Combine(output,"report.json"),report);
        }
        if(status!="PASS")throw new InvalidOperationException(output+" | "+error);return output+" | PASS "+checks.Count+" focused checks";
    }
}
