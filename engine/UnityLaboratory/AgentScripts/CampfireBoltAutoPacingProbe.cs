// External arranged presentation-event probe. Uses genuine saved/replayed states, not physical input.
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Rendering;
public static class CampfireBoltAutoPacingProbe
{
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static FieldInfo VF(string n)=>typeof(CampfireAmbushView).GetField(n,F);
    static FieldInfo WF(string n)=>typeof(CampfireTacticalWorld).GetField(n,F);
    static readonly SnapshotCodec Codec=new SnapshotCodec();
    static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    static void Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,F).Invoke(target,args);
    static async Task Frames(int count=2){int start=Time.frameCount;var end=DateTime.UtcNow.AddSeconds(12);while(Time.frameCount-start<count){if(DateTime.UtcNow>end)throw new TimeoutException("Render frames did not advance");await Task.Delay(10);}}
    static void Install(CampfireAmbushView view,CampfireSourceSession session,string actor)
    {view.CancelNavigation();VF("session").SetValue(view,session);VF("selected").SetValue(view,actor);Call(view,"Refresh",false);(VF("StateReplaced").GetValue(view) as Action<Snapshot>)?.Invoke(view.Snapshot);}
    static void Notify(CampfireAmbushView view,Snapshot before,Snapshot after)
    {Call(view,"RecordChanges",before,after);(VF("CommandCommitted").GetValue(view) as Action<Command>)?.Invoke(CommandHistory.Read(after.Receipts.Single(x=>x.Revision==after.Revision)));}
    static Snapshot Load(string path)=>new FileSaveStore().Load(path);
    sealed class Pair {public string label;public Snapshot before,after;}
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        string artifacts=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-fresh-fight"));
        string output=Path.Combine(artifacts,"bolt-auto-pacing-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));Directory.CreateDirectory(output);
        var checks=new List<string>();var rows=new List<object>();var inputs=new Dictionary<string,string>();string status="FAIL",error=null;bool restored=false;int commands=0;
        Action<bool,string> Check=(ok,label)=>{if(!ok)throw new InvalidOperationException(label);checks.Add(label);};
        Func<string,Snapshot> Read=relative=>{string path=Path.Combine(artifacts,relative);inputs[path]=Hash(File.ReadAllBytes(path));return Load(path);};
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        if(view==null||world==null||!world.enabled||world.Navigation.Active||view.IsTargeting||view.PreparationPlaybackActive)throw new InvalidOperationException("Idle initialized presentation required; owner state unchanged");
        var original=(CampfireSourceSession)VF("session").GetValue(view);string selected=view.SelectedActor;byte[] owner=Codec.Encode(view.Snapshot);
        var auto=(Toggle)VF("automaticEnemies").GetValue(view);bool automatic=auto.value,navEnabled=world.Navigation.enabled;
        var oldPrevious=VF("previousTurn").GetValue(view);var oldNext=VF("nextEnemy").GetValue(view);
        string oldFeedback=((Label)VF("feedback").GetValue(view)).text;var log=(Queue<string>)VF("history").GetValue(view);string[] oldLog=log.ToArray();
        string[] cameraFields={"focus","displayedFocus","focusVelocity","yaw","zoom","displayedYaw","displayedZoom","yawVelocity","zoomVelocity","manualPan","wasManualPan"};
        var cameraValues=cameraFields.ToDictionary(n=>n,n=>WF(n).GetValue(world));
        var feedback=(CampfireCombatFeedback)WF("combatFeedback").GetValue(world);var popupHistory=(IList)typeof(CampfireCombatFeedback).GetField("history",F).GetValue(feedback);object[] oldPopups=popupHistory.Cast<object>().ToArray();
        object oldPopupCount=typeof(CampfireCombatFeedback).GetField("<Count>k__BackingField",F).GetValue(feedback);
        long oldBoltCount=world.BoltPresentationCount;string oldBoltOutcome=world.LastBoltOutcome;
        var camera=(Camera)WF("tacticalCamera").GetValue(world);var frames=new List<object>();var commits=new List<object>();
        var activeHeads=new List<Vector3>();double lastRendered=0,playerFinished=0;long firstEnemyRevision=0;int renderedFrame=-1;
        Action<Snapshot,Snapshot> observed=null;Action<ScriptableRenderContext,Camera> rendered=null;
        Snapshot nonRangedBefore=null,nonRangedAfter=null;int automaticCommits=0;
        try {
            auto.SetValueWithoutNotify(false);world.Navigation.enabled=false;
            var shotBefore=Read("bolt-probe-20261213T150941329Z/sniper-before.ddsave");
            Check(shotBefore.Revision==158,"Auto-enabled witness starts from genuine reconstructed revision158");
            Install(view,new CampfireSourceSession(saved:Codec.Encode(shotBefore)),CampfireSourceRosterContent.Soldier);await Frames();
            var shotCommand=view.AvailableOptions.Single(c=>c.Kind==CommandKind.SniperShot&&c.Target=="camp.deep-dwarf.06");
            Vector3 source=CampfireTacticalWorld.Position(view.Snapshot,shotCommand.Actor)+Vector3.up*1.2f,target=CampfireTacticalWorld.Position(view.Snapshot,shotCommand.Target)+Vector3.up*1.2f;
            WF("focus").SetValue(world,(source+target)*.5f-Vector3.up*.25f);WF("zoom").SetValue(world,Mathf.Max(6.6f,Vector3.Distance(source,target)*.85f));Call(world,"CameraPose",true);
            int screenshotCount=0;long initialCount=world.BoltPresentationCount;
            rendered=(context,cam)=>{
                if(cam!=camera||Time.frameCount==renderedFrame)return;renderedFrame=Time.frameCount;lastRendered=Time.realtimeSinceStartupAsDouble;
                var line=world.GetComponentsInChildren<LineRenderer>().FirstOrDefault(x=>x.gameObject.name=="Committed Soldier bolt"&&x.enabled&&x.gameObject.activeInHierarchy);
                Vector3 head=line!=null?line.GetPosition(2):Vector3.zero;
                if(line!=null&&view.Revision==160)activeHeads.Add(head);
                if(frames.Count<180)frames.Add(new {frame=Time.frameCount,at=lastRendered,revision=view.Revision,automatic=auto.value,visibleBolt=line!=null,head=new[]{head.x,head.y,head.z},popupCount=feedback.ActiveCount,nextEnemyIn=(float)VF("nextEnemy").GetValue(view)-Time.realtimeSinceStartup});
                if(line!=null&&view.Revision==160&&screenshotCount<2&&Vector3.Distance(head,source)>(screenshotCount==0?1.0f:3.0f)){
                    screenshotCount++;ScreenCapture.CaptureScreenshot(Path.Combine(output,"screenshot-auto-flight-"+screenshotCount+".png"));
                }
            };
            observed=(before,after)=>{
                var receipt=after.Receipts.LastOrDefault();if(receipt?.Principal!="camp.enemies")return;
                automaticCommits++;if(firstEnemyRevision==0)firstEnemyRevision=after.Revision;
                var command=CommandHistory.Read(receipt);
                commits.Add(new {after.Revision,kind=command.Kind.ToString(),command.Actor,command.Target,automatic=auto.value,secondsSincePlayerWorkFinished=Time.realtimeSinceStartupAsDouble-playerFinished,blockingFrameMilliseconds=(Time.realtimeSinceStartupAsDouble-lastRendered)*1000,timingScope="Wall interval since preceding actual tactical-camera render; includes automatic View.Update native work, not an isolated StepEnemy benchmark."});
                if(after.MeleeAttacks.Any(x=>x.ResolvedRevision==after.Revision&&!x.Pending)){
                    nonRangedBefore=before;nonRangedAfter=after;auto.SetValueWithoutNotify(false);
                }
                if(automaticCommits>=3)auto.SetValueWithoutNotify(false);
            };
            RenderPipelineManager.endCameraRendering+=rendered;view.StateCommitted+=observed;
            auto.SetValueWithoutNotify(true);long revision=view.Revision;
            view.Execute(shotCommand);commands++;Check(view.Revision==revision+1,"Actual admitted Sniper commits with automatic enemies enabled");
            var shot=view.Snapshot.RangedAttacks.Single(x=>x.Revision==159);Check(!shot.Attack.Hit,"Native retained Sniper result is genuinely MISS");
            var end=view.AvailableOptions.Single(c=>c.Kind==CommandKind.EndRegularTurn);view.Execute(end);commands++;
            playerFinished=Time.realtimeSinceStartupAsDouble;
            Check(view.Revision==160&&CampfireSourceScenario.Enemies.Contains(view.Snapshot.Encounter.CurrentActor),"Actual admitted EndTurn advances to a genuine enemy turn");
            Check((float)VF("nextEnemy").GetValue(view)-Time.realtimeSinceStartup>.8f,"Presentation deadline is assigned after completed player work");
            var waitUntil=DateTime.UtcNow.AddSeconds(50);
            while(nonRangedAfter==null&&automaticCommits<3){if(DateTime.UtcNow>waitUntil)throw new TimeoutException("Bounded automatic enemy witness did not reach its non-ranged attack");await Task.Delay(10);}
            await Frames();
            Check(automaticCommits==2&&firstEnemyRevision==161&&nonRangedAfter?.Revision==162,"Exactly two natural automatic enemy commits reach the actual non-ranged attack");
            Check(activeHeads.Count>=3&&activeHeads.Any(x=>Vector3.Distance(x,activeHeads[0])>.6f),"Bolt advances visibly across at least three actual camera-render frames before enemy work");
            Check(screenshotCount==2&&File.Exists(Path.Combine(output,"screenshot-auto-flight-1.png"))&&File.Exists(Path.Combine(output,"screenshot-auto-flight-2.png")),"Two distinct visible flight screenshots retained");
            Check(world.BoltPresentationCount==initialCount+1,"Auto-enabled player shot generates exactly one bolt");
            Check((float)VF("nextEnemy").GetValue(view)-Time.realtimeSinceStartup>.65f,"Automatic deadline is assigned after the slow enemy work finishes");
            var attack=nonRangedAfter.MeleeAttacks.Single(x=>x.ResolvedRevision==162&&!x.Pending);
            Check(attack.AttackerId=="camp.deep-dwarf.03"&&attack.TargetId==CampfireSourceRosterContent.Soldier,"Non-ranged sanity witness is the genuine automatic creature attack");
            var actualPopup=feedback.History.LastOrDefault(x=>x.Revision==162&&x.TargetId==attack.TargetId);
            Check(actualPopup!=null&&(!attack.Attack.Hit?actualPopup.Label=="MISS":actualPopup.Amount<0),"Non-ranged popup agrees with actual attack outcome and life delta");
            int renderedAfter=Time.frameCount;await Task.Delay(200);await Frames();
            Check(feedback.ActiveCount>0,"Non-ranged feedback remains visible across subsequent rendered frames");
            byte[] settled=Codec.Encode(view.Snapshot);ScreenCapture.CaptureScreenshot(Path.Combine(output,"screenshot-non-ranged.png"));await Frames();
            Check(settled.SequenceEqual(Codec.Encode(view.Snapshot)),"Rendered non-ranged feedback does not mutate native state");
            rows.Add(new {label="automatic-miss-and-non-ranged",shotRevision=159,hit=shot.Attack.Hit,automaticCommits,nonRangedRevision=162,nonRangedHit=attack.Attack.Hit,nonRangedMetric=actualPopup.Metric,nonRangedAmount=actualPopup.Amount,nonRangedLabel=actualPopup.Label,frames=frames.ToArray(),commits=commits.ToArray(),distinctProgressSamples=activeHeads.Count,scope="Actual admitted View Sniper and EndTurn, then natural automatic View.Update enemy stance and creature attack. Camera render callbacks witness progression; no synthetic native state or physical-input claim."});
            RenderPipelineManager.endCameraRendering-=rendered;rendered=null;view.StateCommitted-=observed;observed=null;

            // Targeted actual-hit reconstruction, explicitly approved: eleven unchanged receipts, not a full trace replay.
            var prior=Read("continuation-20261213T142609016Z/before.ddsave");var retained=Read("continuation-20261213T142609016Z/after.ddsave");
            Check(prior.Revision==202,"Actual-hit reconstruction begins at genuine retained revision202");
            var policy=CampfireSourceScenario.CreateApproachPolicy(seed:1);var simulation=new Simulation(policy,prior,ExecutionProfile.Laboratory);Snapshot hitBefore=null,hitAfter=null;
            int historical=0;
            foreach(var receipt in retained.Receipts.Where(x=>x.Revision>202&&x.Revision<=213).OrderBy(x=>x.Revision)){
                var command=CommandHistory.Read(receipt);Authority authority=receipt.Principal=="camp.player"?CampfireSourceScenario.PlayerAuthority():receipt.Principal=="camp.enemies"?CampfireSourceScenario.EnemyAuthority():throw new InvalidOperationException("Unexpected authority");
                if(receipt.Revision==213)hitBefore=simulation.Capture();
                var result=simulation.Execute(authority,command);commands++;historical++;var after=simulation.Capture();
                Check(result.Outcome==Outcome.Committed&&after.Revision==receipt.Revision&&after.Receipts.Last().Fingerprint==receipt.Fingerprint,"Unchanged actual-hit receipt "+receipt.Revision+" retains authority and FullReplay verification");
                if(receipt.Revision==213)hitAfter=after;
            }
            Check(historical==11&&hitBefore?.Revision==212&&hitAfter?.Revision==213,"Exactly eleven receipts produce adjacent actual HIT snapshots");
            File.WriteAllBytes(Path.Combine(output,"hit-before.ddsave"),Codec.Encode(hitBefore));File.WriteAllBytes(Path.Combine(output,"hit-after.ddsave"),Codec.Encode(hitAfter));
            Install(view,new CampfireSourceSession(saved:Codec.Encode(hitAfter)),CampfireSourceRosterContent.Soldier);await Frames();
            var hit=hitAfter.RangedAttacks.Single(x=>x.Revision==213);Check(hit.Attack.Hit&&!hit.Attack.Critical&&hit.Damage.AfterDefense==9,"Retained Sniper HIT is genuinely noncritical nine damage");
            source=CampfireTacticalWorld.Position(hitAfter,hit.AttackerId)+Vector3.up*1.2f;target=CampfireTacticalWorld.Position(hitAfter,hit.TargetId)+Vector3.up*1.2f;
            WF("focus").SetValue(world,(source+target)*.5f-Vector3.up*.25f);WF("zoom").SetValue(world,Mathf.Max(6.6f,Vector3.Distance(source,target)*.85f));Call(world,"CameraPose",true);
            byte[] hitBytes=Codec.Encode(view.Snapshot);Notify(view,hitBefore,hitAfter);await Frames();await Task.Delay(100);await Frames();
            Check(world.VisibleBoltCount==1&&world.LastBoltOutcome=="HIT","Actual Sniper HIT displays its bolt");
            var hitPopup=feedback.History.LastOrDefault(x=>x.Revision==213&&x.TargetId==hit.TargetId);
            Check(hitPopup!=null&&hitPopup.Metric=="HP"&&hitPopup.Amount==-9&&hitPopup.Label=="PIERCING"&&!hitPopup.Critical,"Actual HIT displays truthful nine piercing HP loss without a MISS or critical claim");
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"screenshot-sniper-hit.png"));await Frames();
            Check(hitBytes.SequenceEqual(Codec.Encode(view.Snapshot)),"Arranged actual-HIT rendering preserves exact native bytes");
            rows.Add(new {label="actual-sniper-hit",revision=213,hit=hit.Attack.Hit,critical=hit.Attack.Critical,damage=hit.Damage.AfterDefense,popupAmount=hitPopup.Amount,scope="Eleven unchanged native historical commands create genuine adjacent snapshots; rendering then uses established committed presentation events."});
            status="PASS";
        }catch(Exception e){error=e.ToString();}
        finally {
            try {
                if(rendered!=null)RenderPipelineManager.endCameraRendering-=rendered;if(observed!=null)view.StateCommitted-=observed;auto.SetValueWithoutNotify(false);
                Install(view,original,selected);VF("previousTurn").SetValue(view,oldPrevious);VF("nextEnemy").SetValue(view,oldNext);
                foreach(var entry in cameraValues)WF(entry.Key).SetValue(world,entry.Value);Call(world,"CameraPose",true);
                log.Clear();foreach(string item in oldLog)log.Enqueue(item);((Label)VF("journal").GetValue(view)).text=string.Join("\n",oldLog);view.SetPresentationHint(oldFeedback);
                popupHistory.Clear();foreach(object popup in oldPopups)popupHistory.Add(popup);typeof(CampfireCombatFeedback).GetField("<Count>k__BackingField",F).SetValue(feedback,oldPopupCount);
                WF("<BoltPresentationCount>k__BackingField").SetValue(world,oldBoltCount);WF("<LastBoltOutcome>k__BackingField").SetValue(world,oldBoltOutcome);
                world.Navigation.enabled=navEnabled;await Frames();
                restored=owner.SequenceEqual(Codec.Encode(view.Snapshot))&&ReferenceEquals(VF("session").GetValue(view),original)&&view.SelectedActor==selected;
                if(!restored)status="FAIL";
            }catch(Exception restoreError){status="FAIL";error=(error??"")+"\nRESTORE: "+restoreError;}
            bool filesUnchanged=inputs.All(x=>Hash(File.ReadAllBytes(x.Key))==x.Value);if(!filesUnchanged)status="FAIL";
            var sourceDir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../com.decennium.foundation/Laboratory/Unity"));
            File.WriteAllText(Path.Combine(output,"report.json"),JsonConvert.SerializeObject(new {status,error,scope="BOLT-TIMING-01: actual admitted Sniper and EndTurn with natural automatic enemy stance and creature attack, camera-render progression, post-work presentation deadlines and non-ranged feedback. Eleven unchanged historical receipts202..213 reconstruct genuine nine-damage Sniper HIT for arranged event rendering. No native-field fabrication, owner-slot write or physical-input claim. Earlier42-check bolt report retained separately.",commands,restored,filesUnchanged,ownerBeforeSHA256=Hash(owner),ownerAfterSHA256=Hash(Codec.Encode(view.Snapshot)),checkCount=checks.Count,checks,rows,inputs,sources=new[]{"CampfireTacticalWorld.cs","CampfireCombatFeedback.cs","CampfireAmbushView.cs"}.Select(n=>new {name=n,sha256=Hash(File.ReadAllBytes(Path.Combine(sourceDir,n)))}).ToArray()},Formatting.Indented));
            auto.SetValueWithoutNotify(automatic);
        }
        if(status!="PASS")throw new InvalidOperationException(output+" | "+error);return output+" | PASS "+checks.Count+" checks";
    }
}
