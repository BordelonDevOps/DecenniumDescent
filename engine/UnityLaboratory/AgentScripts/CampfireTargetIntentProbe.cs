// Outside Assets. Root invokes Run only in actual Editor Play Mode.
// Valid source128 sessions are replaced through the host boundary; no native facts or owner save files are edited.
using System;
using System.Collections.Generic;
using System.Diagnostics;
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

public static class CampfireTargetIntentProbe
{
    private static readonly SnapshotCodec Codec=new SnapshotCodec();
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static string Q(string s)=>s==null?"null":"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r","\\r").Replace("\n","\\n").Replace("\t","\\t")+"\"";
    private static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    private static string Source(string path)=>"{\"path\":"+Q(path)+",\"sha256\":"+Q(Hash(File.ReadAllBytes(path)))+"}";
    private static void Check(List<string> checks,bool ok,string text)
    {checks.Add("{\"name\":"+Q(text)+",\"passed\":"+(ok?"true":"false")+"}");if(!ok)throw new InvalidOperationException(text);}
    private static async Task Frames(int count)
    {int start=Time.frameCount;var timer=Stopwatch.StartNew();while(Time.frameCount-start<count){if(timer.ElapsedMilliseconds>5000)throw new TimeoutException("Actual Play Mode frame pump stalled.");await Task.Delay(20);}}
    private static FieldInfo Field(string name)=>typeof(CampfireAmbushView).GetField(name,Private)??throw new MissingFieldException(name);
    private static void Install(CampfireAmbushView view,CampfireSourceSession session,string actor)
    {
        view.CancelNavigation();Field("session").SetValue(view,session);Field("selected").SetValue(view,actor);
        typeof(CampfireAmbushView).GetMethod("Refresh",Private).Invoke(view,new object[]{false});
        var replaced=Field("StateReplaced").GetValue(view) as Action<Snapshot>;replaced?.Invoke(view.Snapshot);
    }
    private static void Commit(CampfireSourceSession session,List<string> checks,Func<Command,bool> predicate,string label)
    {
        var c=session.Options(CampfireSourceRosterContent.Paladin).FirstOrDefault(predicate);
        Check(checks,c!=null,label+": actual option exists");var result=session.SubmitPlayer(c);
        Check(checks,result.Outcome==Outcome.Committed,label+": actual native command commits");
    }
    public static async Task<string> Run()
    {
        var checks=new List<string>();var sources=new List<string>();var fileBytes=new Dictionary<string,byte[]>();
        string project=Directory.GetParent(Application.dataPath).FullName;
        string engine=Directory.GetParent(project).FullName,dir=Path.Combine(engine,"artifacts","campfire-playable");Directory.CreateDirectory(dir);
        string stem=Path.Combine(dir,"target-intent-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")),output=stem+".json";
        string status="FAIL",error="",startingHash="",checkpointHash="",firstBefore="",firstAfter="",secondBefore="",secondAfter="";
        int firstFrame=Time.frameCount,lastFrame=0;bool captured=false,restored=false,automaticRestored=false,filesUnchanged=false;
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        CampfireSourceSession original=null;Toggle automatic=null;bool oldAutomatic=false;string selected=null;object previousTurn=null,nextEnemy=null;byte[] starting=null;
        int committed=0;Action<Command> listener=c=>committed++;
        try {
            Check(checks,Application.isPlaying&&view!=null&&world!=null,"Actual Unity campfire View and World are running");
            automatic=view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");Check(checks,automatic!=null,"Actual enemy automation control exists");
            oldAutomatic=automatic.value;automatic.SetValueWithoutNotify(false);view.CancelNavigation();
            original=(CampfireSourceSession)Field("session").GetValue(view);selected=view.SelectedActor;
            previousTurn=Field("previousTurn").GetValue(view);nextEnemy=Field("nextEnemy").GetValue(view);
            starting=original.Save();startingHash=Hash(starting);captured=true;
            string saveDir=Path.GetDirectoryName(view.SavePath);
            foreach(string name in new[]{"campfire-source-v1.ddsave","campfire-source-v1.ddsave.bak","campfire-fire-v1.ddsave","campfire-fire-v1.ddsave.bak"}){
                string path=Path.Combine(saveDir,name);fileBytes[path]=File.Exists(path)?File.ReadAllBytes(path):null;
            }
            sources.Add(Source(Path.Combine(project,"AgentScripts","CampfireTargetIntentProbe.cs")));
            foreach(string name in new[]{"CampfireAmbushView.cs","CampfireAbilityTargeting.cs","CampfirePointAndClick.cs"})
                sources.Add(Source(Path.Combine(engine,"com.decennium.foundation","Laboratory","Unity",name)));
            sources.Add(Source(Path.Combine(engine,"com.decennium.foundation","Laboratory","Model","CampfireSourceSession.cs")));
            view.CommandCommitted+=listener;

            string checkpoint=Path.Combine(dir,"offensive-actions-20261210T211845349Z.consecrate.before.ddsave");
            byte[] prepared=File.ReadAllBytes(checkpoint);checkpointHash=Hash(prepared);
            var clericSession=new CampfireSourceSession(saved:prepared);
            Check(checks,clericSession.Save().SequenceEqual(prepared),"Retained genuine Cleric checkpoint strictly restores unchanged");
            Install(view,clericSession,CampfireSourceRosterContent.Cleric);await Frames(2);
            Check(checks,view.AvailableOptions.Any(c=>c.Kind==CommandKind.UseDivineInvocation),"Divine Invocation is actually available as the replacement menu intent");
            var consecrate=view.AvailableOptions.First(c=>c.Kind==CommandKind.UseConsecrate);var target=consecrate.GetConsecrateRequest();
            view.ShowAbilityActions(CommandKind.UseConsecrate);view.PreviewAbilityTarget(null,target.X,target.Y);
            Check(checks,view.IsTargeting&&view.IsGroundTargeting&&view.AimIsValid,"Actual Consecrate ground aim is live and valid before switching");
            byte[] before=Codec.Encode(view.Snapshot);firstBefore=Hash(before);long revision=view.Revision;uint random=view.Snapshot.RandomState;
            int rp=view.Snapshot.ResonancePools.Single(x=>x.ActorId==CampfireSourceRosterContent.Cleric).Current;
            view.ShowAbilityActions(CommandKind.UseDivineInvocation);
            Check(checks,!view.IsTargeting&&!world.Navigation.Active,"Available Invocation menu replaces the previous Consecrate aim and navigation");
            Check(checks,!view.ConfirmAbilityTarget(),"Stale ground confirmation returns false after menu switch");
            await Frames(10);firstAfter=Hash(Codec.Encode(view.Snapshot));
            Check(checks,before.SequenceEqual(Codec.Encode(view.Snapshot))&&view.Revision==revision&&view.Snapshot.RandomState==random
                &&view.Snapshot.ResonancePools.Single(x=>x.ActorId==CampfireSourceRosterContent.Cleric).Current==rp&&committed==0,
                "Switch and stale confirmation spend no RP/Action/RNG/revision or native command through ten actual frames");

            var paladinSession=new CampfireSourceSession();
            Commit(paladinSession,checks,c=>c.Kind==CommandKind.SelectMercyBeneficiaries&&c.MercySelection.BeneficiaryIds.Count==0,"Fresh actual empty Mercy choice");
            Commit(paladinSession,checks,c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Aggressive,"Fresh actual Aggressive stance");
            Install(view,paladinSession,CampfireSourceRosterContent.Paladin);await Frames(2);
            Check(checks,view.AvailableOptions.Any(c=>c.Kind==CommandKind.HandleMeleeWeapon),"Actual Paladin weapon handling menu is available");
            string enemy=CampfireSourceScenario.Enemies[5];var enemyBody=view.Snapshot.Actors.Single(x=>x.Id==enemy);
            view.ShowAbilityActions(CommandKind.AttackMeleeWeapon);view.PreviewAbilityTarget(enemy,enemyBody.X,enemyBody.Y);
            Check(checks,view.IsTargeting&&view.PrepareTargetedApproach(enemy),"Actual targeted melee approach intent is prepared");
            before=Codec.Encode(view.Snapshot);secondBefore=Hash(before);long steps=world.Navigation.SubmittedSteps;
            world.Navigation.ApproachTarget(enemy);
            Check(checks,world.Navigation.Active&&world.Navigation.TargetActor==enemy,"Actual Paladin approach is queued before a frame can submit movement");
            // Deliberately synchronous: replacement happens before any Update frame advances the queued route.
            view.ShowAbilityActions(CommandKind.HandleMeleeWeapon);
            Check(checks,!view.IsTargeting&&!world.Navigation.Active,"Available weapon menu immediately cancels aim and queued approach");
            await Frames(10);secondAfter=Hash(Codec.Encode(view.Snapshot));
            Check(checks,before.SequenceEqual(Codec.Encode(view.Snapshot))&&world.Navigation.SubmittedSteps==steps&&committed==0,
                "Ten actual frames submit no stale movement or attack and preserve complete native bytes");
            status="PASS";
        } catch(Exception e){error=e.ToString();status="FAIL";}
        finally {
            if(view!=null)view.CommandCommitted-=listener;
            try {
                if(captured){
                    Install(view,original,selected);Field("previousTurn").SetValue(view,previousTurn);Field("nextEnemy").SetValue(view,nextEnemy);
                    await Frames(2);restored=ReferenceEquals(Field("session").GetValue(view),original)&&original.Save().SequenceEqual(starting)
                        &&Codec.Encode(view.Snapshot).SequenceEqual(starting)&&view.SelectedActor==selected;
                    Check(checks,restored,"Original session object, native bytes and selected actor restored");
                }
                filesUnchanged=fileBytes.All(x=>x.Value==null?!File.Exists(x.Key):File.Exists(x.Key)&&File.ReadAllBytes(x.Key).SequenceEqual(x.Value));
                Check(checks,filesUnchanged,"Both owner save profiles and backups remain byte-identical or absent; probe never writes them");
            } catch(Exception e){status="FAIL";error+="\nRESTORE: "+e;}
            finally {if(automatic!=null){automatic.SetValueWithoutNotify(oldAutomatic);automaticRestored=automatic.value==oldAutomatic;}}
            lastFrame=Time.frameCount;
            string json="{\"status\":"+Q(status)+",\"error\":"+Q(error)+",\"firstFrame\":"+firstFrame+",\"lastFrame\":"+lastFrame
                +",\"checks\":["+string.Join(",",checks)+"],\"sourceFiles\":["+string.Join(",",sources)+"],\"committedViewCommands\":"+committed
                +",\"startingNativeSha256\":"+Q(startingHash)+",\"genuineClericCheckpointSha256\":"+Q(checkpointHash)
                +",\"consecrateBeforeSha256\":"+Q(firstBefore)+",\"consecrateAfterSha256\":"+Q(firstAfter)
                +",\"approachBeforeSha256\":"+Q(secondBefore)+",\"approachAfterSha256\":"+Q(secondAfter)
                +",\"originalSessionRestored\":"+(restored?"true":"false")+",\"automaticRestored\":"+(automaticRestored?"true":"false")
                +",\"ownerFilesUnchanged\":"+(filesUnchanged?"true":"false")
                +",\"scope\":\"Two actual Play Mode presentation-intent regressions using valid source128 histories; no native edits, save writes, mouse-input claim, or full-fight acceptance.\"}";
            File.WriteAllText(output,json,new UTF8Encoding(false));
        }
        return status+" | "+output+" | "+checks.Count+" checks | "+(lastFrame-firstFrame)+" actual frames";
    }
}
