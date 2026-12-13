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
public static class CampfireBoltPresentationProbe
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
        string output=Path.Combine(artifacts,"bolt-probe-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));Directory.CreateDirectory(output);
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
        try {
            auto.SetValueWithoutNotify(false);world.Navigation.enabled=false;
            var ordinary=new Pair{label="ordinary",before=Read("run-20261213/state-20261213T141718519Z-r128/snapshot.ddsave"),after=Read("run-20261213/state-20261213T141755240Z-r129/snapshot.ddsave")};
            var prior=Read("continuation-20261213T142119567Z/before.ddsave");var retained=Read("continuation-20261213T142119567Z/after.ddsave");
            Check(prior.Revision==157,"Sniper reconstruction begins at genuine retained revision157");
            var policy=CampfireSourceScenario.CreateApproachPolicy(seed:1);var simulation=new Simulation(policy,prior,ExecutionProfile.Laboratory);
            var sniper=new Pair{label="sniper"};
            foreach(var receipt in retained.Receipts.Where(x=>x.Revision>157&&x.Revision<=159).OrderBy(x=>x.Revision)){
                var command=CommandHistory.Read(receipt);Check(receipt.Principal=="camp.player","Historical Sniper setup retains actual player authority");
                if(receipt.Revision==159)sniper.before=simulation.Capture();
                var result=simulation.Execute(CampfireSourceScenario.PlayerAuthority(),command);commands++;
                var after=simulation.Capture();Check(result.Outcome==Outcome.Committed&&after.Receipts.Last().Fingerprint==receipt.Fingerprint&&after.Revision==receipt.Revision,"Unchanged historical receipt "+receipt.Revision+" commits with default native FullReplay verification");
                if(receipt.Revision==159)sniper.after=after;
            }
            Check(commands==2&&sniper.before!=null&&sniper.after!=null,"Exactly two historical commands reconstruct the adjacent Sniper pair");
            File.WriteAllBytes(Path.Combine(output,"sniper-before.ddsave"),Codec.Encode(sniper.before));File.WriteAllBytes(Path.Combine(output,"sniper-after.ddsave"),Codec.Encode(sniper.after));
            foreach(var pair in new[]{ordinary,sniper}){
                var shot=pair.after.RangedAttacks.Single(x=>x.Revision==pair.after.Revision);byte[] beforeBytes=Codec.Encode(pair.before),afterBytes=Codec.Encode(pair.after);
                Check(pair.after.Revision==pair.before.Revision+1&&shot.Damage.Amendment.AttackKind==pair.label,pair.label+": genuine adjacent settled shot and native kind");
                Check(CampfireTacticalWorld.CanDisplayActor(pair.after,shot.AttackerId)&&CampfireTacticalWorld.CanDisplayActor(pair.after,shot.TargetId),pair.label+": both endpoints are actually disclosed");
                long count=world.BoltPresentationCount;Install(view,new CampfireSourceSession(saved:afterBytes),CampfireSourceRosterContent.Soldier);await Frames();
                Check(world.VisibleBoltCount==0&&world.BoltPresentationCount==count,pair.label+": loading an attack-bearing snapshot does not synthesize a projectile");
                Vector3 from=CampfireTacticalWorld.Position(pair.after,shot.AttackerId),to=CampfireTacticalWorld.Position(pair.after,shot.TargetId);
                WF("focus").SetValue(world,(from+to)*.5f+Vector3.up*.3f);WF("zoom").SetValue(world,Mathf.Max(4.5f,Vector3.Distance(from,to)*.55f));Call(world,"CameraPose",true);
                Notify(view,pair.before,pair.after);
                // Simulate the reported long synchronous host frame without executing extra native commands.
                Thread.Sleep(2000);Check(world.BoltPresentationCount==count+1,pair.label+": one effect queued after an actual committed record");
                await Frames();
                Check(world.VisibleBoltCount==1,pair.label+": bolt remains visible after a two-second synchronous delay and first rendered updates");
                Check(world.LastBoltOutcome==(shot.Attack.Hit?"HIT":"MISS"),pair.label+": visible outcome is native Attack.Hit, not inferred from HP");
                if(!shot.Attack.Hit)Check(feedback.ActiveCount>0&&feedback.Last.Label=="MISS",pair.label+": actual miss popup survives the long frame");
                var body=((IDictionary)WF("bodies").GetValue(world))[shot.AttackerId];float until=(float)body.GetType().GetField("ActionUntil").GetValue(body);
                Check(until-Time.realtimeSinceStartup>.45f,pair.label+": action-animation display deadline begins after the synchronous delay");
                string journal=((Label)VF("journal").GetValue(view)).text;
                Check(journal.Contains(CampfireAmbushView.Name(shot.AttackerId)+" shoots "+CampfireAmbushView.Name(shot.TargetId)+(shot.Attack.Hit?": hit.":": miss.")),pair.label+": journal identifies shooter, target and actual outcome");
                ScreenCapture.CaptureScreenshot(Path.Combine(output,"screenshot-"+pair.label+".png"));await Frames();
                Check(File.Exists(Path.Combine(output,"screenshot-"+pair.label+".png")),pair.label+": rendered screenshot retained");
                Call(world,"RecordBolts",pair.before,pair.after);Check(world.BoltPresentationCount==count+1,pair.label+": duplicate attack identity cannot duplicate the projectile");
                Check(afterBytes.SequenceEqual(Codec.Encode(view.Snapshot))&&beforeBytes.SequenceEqual(Codec.Encode(pair.before)),pair.label+": event/render path leaves complete native bytes unchanged");
                // Exercise the actual per-frame knowledge guard with a genuine hidden/nonlocal genesis, without fabricating visibility fields.
                var hidden=policy.Initial();Check(!CampfireTacticalWorld.CanDisplayActor(hidden,shot.TargetId),pair.label+": secured genesis genuinely conceals the endpoint");
                Call(world,"UpdateBolts",hidden);Check(world.VisibleBoltCount==0,pair.label+": hidden endpoint suppresses the active tracer");
                (VF("StateReplaced").GetValue(view) as Action<Snapshot>)?.Invoke(view.Snapshot);await Frames();
                Check(world.VisibleBoltCount==0&&feedback.ActiveCount==0,pair.label+": replacement clears projectile and popup with no phantom replay");
                Call(world,"RecordBolts",pair.before,pair.after);await Frames();Check(world.VisibleBoltCount==1&&world.BoltPresentationCount==count+2,pair.label+": replacement resets identity tracking for a subsequently notified commit");
                await Task.Delay(850);await Frames();Check(world.VisibleBoltCount==0,pair.label+": normal rendered lifetime expires");
                Check(afterBytes.SequenceEqual(Codec.Encode(view.Snapshot)),pair.label+": clock advancement and cleanup never mutate native state");
                rows.Add(new {pair.label,beforeRevision=pair.before.Revision,afterRevision=pair.after.Revision,shot.Id,shot.AttackerId,shot.TargetId,hit=shot.Attack.Hit,critical=shot.Attack.Critical,shot.Damage.Total,shot.Damage.AfterDefense,beforeSHA256=Hash(beforeBytes),afterSHA256=Hash(afterBytes),scope="Arranged genuine committed presentation events, not physical input. Hidden-endpoint check directly invokes the real per-frame presentation guard with genuine secured genesis."});
            }
            status="PASS";
        }catch(Exception e){error=e.ToString();}
        finally {
            try {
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
            File.WriteAllText(Path.Combine(output,"report.json"),JsonConvert.SerializeObject(new {status,error,scope="Bounded arranged Play Mode presentation-event check using actual ordinary128/129 capture plus unchanged historical158/159 Sniper reconstruction under default FullReplay. No fabricated native state, owner save write, native gameplay/source edit or physical-mouse claim. Birth knowledge guard additionally source-reviewed; hidden endpoint frame guard directly exercised with genuine genesis.",commands,restored,filesUnchanged,ownerBeforeSHA256=Hash(owner),ownerAfterSHA256=Hash(Codec.Encode(view.Snapshot)),checkCount=checks.Count,checks,rows,inputs,sources=new[]{"CampfireTacticalWorld.cs","CampfireCombatFeedback.cs","CampfireAmbushView.cs"}.Select(n=>new {name=n,sha256=Hash(File.ReadAllBytes(Path.Combine(sourceDir,n)))}).ToArray()},Formatting.Indented));
            auto.SetValueWithoutNotify(automatic);
        }
        if(status!="PASS")throw new InvalidOperationException(output+" | "+error);return output+" | PASS "+checks.Count+" checks";
    }
}
