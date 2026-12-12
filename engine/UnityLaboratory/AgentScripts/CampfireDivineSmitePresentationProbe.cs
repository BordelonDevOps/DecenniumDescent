// External Editor probe: genuine native setup, actual View targeting/commit. Not a mouse-input test.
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

public static class CampfireDivineSmitePresentationProbe
{
    private static readonly SnapshotCodec Codec=new SnapshotCodec();
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static string Q(string s)=>s==null?"null":"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r","\\r").Replace("\n","\\n").Replace("\t","\\t")+"\"";
    private static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    private static void Check(List<string> checks,bool ok,string text){checks.Add("{\"name\":"+Q(text)+",\"passed\":"+(ok?"true":"false")+"}");if(!ok)throw new InvalidOperationException(text);}
    private static FieldInfo Field(string name)=>typeof(CampfireAmbushView).GetField(name,Private)??throw new MissingFieldException(name);
    private static async Task Frames(int count){int start=Time.frameCount;var timer=Stopwatch.StartNew();while(Time.frameCount-start<count){if(timer.ElapsedMilliseconds>5000)throw new TimeoutException("Play Mode frame pump stalled.");await Task.Delay(20);}}
    private static void Install(CampfireAmbushView view,CampfireSourceSession session,string actor)
    {
        view.CancelNavigation();Field("session").SetValue(view,session);Field("selected").SetValue(view,actor);
        typeof(CampfireAmbushView).GetMethod("Refresh",Private).Invoke(view,new object[]{false});
        (Field("StateReplaced").GetValue(view) as Action<Snapshot>)?.Invoke(view.Snapshot);
    }
    private static void Commit(Simulation sim,Func<Command,bool> choose,uint seed=1)
    {
        var s=sim.Capture();string actor=s.Encounter.CurrentActor;
        var command=new CampfireSourceSession(seed:seed,saved:Codec.Encode(s)).Options(actor).FirstOrDefault(choose)??throw new InvalidOperationException("Missing genuine setup option for "+actor);
        var grant=CampfireSourceScenario.Party.Contains(actor)?CampfireSourceScenario.PlayerAuthority():CampfireSourceScenario.EnemyAuthority();
        var result=sim.Execute(grant,command);if(result.Outcome!=Outcome.Committed)throw new InvalidOperationException("Setup rejected "+command.Kind+": "+result.Code);
    }
    private static void Ready(Simulation sim,uint seed=1)
    {
        if(sim.Capture().MercyPending!=null)Commit(sim,c=>c.Kind==CommandKind.SelectMercyBeneficiaries&&c.MercySelection.BeneficiaryIds.Count==0,seed);
        var s=sim.Capture();string actor=s.Encounter.CurrentActor;
        if(!s.Stances.Any(x=>x.ActorId==actor&&x.TurnOrdinal==s.Encounter.TurnOrdinal))
            Commit(sim,c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Guarded,seed);
    }
    private static void AtCleric(Simulation sim,bool next=false,uint seed=1)
    {
        for(int count=0;next||sim.Capture().Encounter.CurrentActor!=CampfireSourceRosterContent.Cleric;count++){
            if(count>=10)throw new InvalidOperationException("Setup exceeded actual calendar cycle.");Ready(sim,seed);Commit(sim,c=>c.Kind==CommandKind.EndRegularTurn,seed);next=false;
        }
        Ready(sim,seed);
    }
    private static uint Seed(int natural){for(uint seed=1;seed<1000000;seed++)if(PlaytestDice.RollD20(seed).Natural==natural)return seed;throw new InvalidOperationException("No bounded seed.");}
    private static int Pool(Snapshot s)=>s.CampfireResources.Single(x=>x.ActorId==CampfireSourceRosterContent.Cleric&&x.ResourceId=="cleric.conviction").Current;
    public static byte[] Prepare(int natural=18)=>PrepareSeed(Seed(natural));
    private static byte[] PrepareSeed(uint seed)
    {
        var session=new CampfireSourceSession(seed:seed,divineSmite:true);
        var sim=new Simulation(CampfireSourceScenario.CreateDivineSmitePolicy(seed),Codec.Decode(session.Save()),ExecutionProfile.Laboratory);
        AtCleric(sim,seed:seed);return Codec.Encode(sim.Capture());
    }
    public static async Task<string> Run()
    {
        var checks=new List<string>();var uses=new List<string>();var files=new Dictionary<string,byte[]>();
        string project=Directory.GetParent(Application.dataPath).FullName,dir=Path.Combine(Directory.GetParent(project).FullName,"artifacts","campfire-playable");Directory.CreateDirectory(dir);
        string stem=Path.Combine(dir,"divine-smite-presentation-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));
        string status="FAIL",error="",cleric=CampfireSourceRosterContent.Cleric,target=CampfireSourceScenario.Enemies[0];
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        CampfireSourceSession original=null;Toggle automatic=null;string selected=null;object previous=null,nextEnemy=null;byte[] starting=null;bool oldAuto=false,captured=false,restored=false,filesRestored=false;
        int commits=0;Action<Command> listener=c=>commits++;
        try {
            Check(checks,Application.isPlaying&&view!=null&&world!=null,"Actual Unity campfire View and World running");
            automatic=view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");Check(checks,automatic!=null,"Actual enemy automation control exists");
            oldAuto=automatic.value;automatic.SetValueWithoutNotify(false);view.CancelNavigation();
            original=(CampfireSourceSession)Field("session").GetValue(view);selected=view.SelectedActor;previous=Field("previousTurn").GetValue(view);nextEnemy=Field("nextEnemy").GetValue(view);starting=original.Save();captured=true;
            foreach(string name in new[]{"campfire-source-v1.ddsave","campfire-fire-v1.ddsave","campfire-divine-smite-v1.ddsave"})foreach(string suffix in new[]{"",".bak"}){
                string path=Path.Combine(Path.GetDirectoryName(view.SavePath),name+suffix);files[path]=File.Exists(path)?File.ReadAllBytes(path):null;
            }
            view.CommandCommitted+=listener;
            Install(view,new CampfireSourceSession(divineSmite:true),cleric);await Frames(2);
            var pristine=Codec.Encode(view.Snapshot);long count=world.CombatPopupCount;
            view.ShowAbilityActions(CommandKind.UseDivineSmite);
            Check(checks,!view.IsTargeting&&pristine.SequenceEqual(Codec.Encode(view.Snapshot))&&world.CombatPopupCount==count,"Off-turn Smite cannot aim, spend or create feedback");
            foreach(int natural in new[]{18,1,20}) {
                uint seed=Seed(natural);byte[] before=Prepare(natural);var expected=new CampfireSourceSession(seed:seed,saved:before);Install(view,new CampfireSourceSession(seed:seed,saved:before),cleric);await Frames(2);
                Check(checks,CampfireDivineSmiteProfile.IsSelected(view.Snapshot)&&Path.GetFileName(view.SavePath)=="campfire-divine-smite-v1.ddsave","Source132 and distinct save selected");
                var card=expected.ActionCards(cleric).Single(c=>c.Kind==CommandKind.UseDivineSmite);
                Check(checks,card.Available&&card.Description.Contains("1 Conviction")&&card.Description.Contains("radiant"),"Owned available card states real cost and radiant attack");
                var command=view.AvailableOptions.First(c=>c.Kind==CommandKind.UseDivineSmite&&c.Target==target);var body=view.Snapshot.Actors.Single(x=>x.Id==target);
                count=world.CombatPopupCount;int prior=commits;
                view.ShowAbilityActions(CommandKind.UseDivineSmite);view.PreviewAbilityTarget(cleric,0,0);
                Check(checks,view.IsTargeting&&!view.IsGroundTargeting&&!view.AimIsValid&&!view.ConfirmAbilityTarget(),"Self is invalid for actual single-enemy targeting");
                view.PreviewAbilityTarget(null,body.X,body.Y);Check(checks,!view.AimIsValid&&!view.ConfirmAbilityTarget(),"Ground cannot substitute for enemy target");
                view.PreviewAbilityTarget(target,body.X,body.Y);Check(checks,view.AimIsValid,"Actual enemy aim resolves current admitted Smite");
                view.ShowAbilityActions(CommandKind.UseDivineInvocation);
                Check(checks,!view.IsTargeting&&!view.ConfirmAbilityTarget()&&before.SequenceEqual(Codec.Encode(view.Snapshot)),"Invocation menu clears stale Smite aim without spending");
                view.ShowAbilityActions(CommandKind.UseDivineSmite);view.PreviewAbilityTarget(target,body.X,body.Y);view.CancelNavigation();
                Check(checks,!view.ConfirmAbilityTarget()&&before.SequenceEqual(Codec.Encode(view.Snapshot))&&world.CombatPopupCount==count&&commits==prior,"Cancel and invalid target attempts leave bytes and feedback unchanged");
                view.ShowAbilityActions(CommandKind.UseDivineSmite);view.PreviewAbilityTarget(target,body.X,body.Y);
                Check(checks,view.ConfirmAbilityTarget(),"Actual public View confirms aimed enemy");await Frames(1);
                var after=view.Snapshot;var use=after.SourceDivineSmite.Uses.Single();byte[] bytes=Codec.Encode(after);
                Check(checks,commits==prior+1&&expected.SubmitPlayer(command).Outcome==Outcome.Committed&&expected.Save().SequenceEqual(bytes),"One actual View commit equals independent same-command native execution");
                Check(checks,Pool(after)==4&&use.ConvictionBefore==5&&use.ConvictionAfter==4&&use.Attack.Selected==natural,"Actual hit/miss/critical pays one shared Conviction");
                var popup=world.CombatPopupHistory.Last();
                Check(checks,world.CombatPopupCount==count+1&&popup.TargetId==target&&popup.Revision==after.Revision,"Exactly one attributable feedback item follows actual attack");
                if(natural==1)Check(checks,!use.Attack.Hit&&popup.Metric=="MISS"&&popup.Amount==0&&!popup.Critical,"Actual paid miss displays MISS without damage");
                else Check(checks,use.Attack.Hit&&popup.Amount==use.After.Hp-use.Before.Hp&&popup.Label=="RADIANT"&&popup.Color==new Color(1,.93f,.40f)&&popup.Critical==(natural==20),"Actual radiant HP loss and native critical flag drive colored feedback");
                string png=stem+"."+natural+".png";ScreenCapture.CaptureScreenshot(png);await Frames(3);Check(checks,File.Exists(png),"Actual combat screenshot captured");
                File.WriteAllBytes(stem+"."+natural+".before.ddsave",before);File.WriteAllBytes(stem+"."+natural+".after.ddsave",bytes);
                count=world.CombatPopupCount;view.Execute(command);await Frames(1);
                Check(checks,bytes.SequenceEqual(Codec.Encode(view.Snapshot))&&world.CombatPopupCount==count,"Stale option creates no repeat spend, damage or popup");
                Check(checks,expected.SubmitPlayer(command).Outcome==Outcome.Duplicate&&expected.Save().SequenceEqual(bytes),"Exact native retry remains inert Duplicate");
                Install(view,new CampfireSourceSession(seed:seed,saved:bytes),cleric);await Frames(2);
                Check(checks,bytes.SequenceEqual(Codec.Encode(view.Snapshot))&&world.CombatPopupCount==count&&world.ActiveCombatPopupCount==0,"Explicit-seed restored session preserves native bytes and clears cosmetics without replay");
                uses.Add("{\"natural\":"+natural+",\"revision\":"+use.Revision+",\"beforeSha256\":"+Q(Hash(before))+",\"afterSha256\":"+Q(Hash(bytes))+",\"screenshotSha256\":"+Q(Hash(File.ReadAllBytes(png)))+"}");
            }
            // The actual scene and its Save/Load host use the fixed accepted seed1.
            // Other seeds above are explicit native replay controls, not a new seed picker.
            Install(view,new CampfireSourceSession(saved:PrepareSeed(1)),cleric);await Frames(2);
            view.Execute(view.AvailableOptions.First(c=>c.Kind==CommandKind.UseDivineSmite&&c.Target==target));await Frames(1);
            pristine=Codec.Encode(view.Snapshot);count=world.CombatPopupCount;view.SaveEncounter();view.LoadEncounter();await Frames(2);
            Check(checks,Pool(view.Snapshot)==4&&pristine.SequenceEqual(Codec.Encode(view.Snapshot))&&world.CombatPopupCount==count&&world.ActiveCombatPopupCount==0,"Actual fixed-seed View save/load preserves shared pool and clears cosmetics without replay");
            var exhausted=new Simulation(CampfireSourceScenario.CreateDivineSmitePolicy(),Codec.Decode(PrepareSeed(1)),ExecutionProfile.Laboratory);
            for(int i=0;i<5;i++){if(i>0)AtCleric(exhausted,true);Commit(exhausted,c=>c.Kind==CommandKind.UseDivineSmite&&c.Target==CampfireSourceScenario.Enemies[i]);}
            AtCleric(exhausted,true);Install(view,new CampfireSourceSession(saved:Codec.Encode(exhausted.Capture())),cleric);await Frames(2);
            pristine=Codec.Encode(view.Snapshot);count=world.CombatPopupCount;view.ShowAbilityActions(CommandKind.UseDivineSmite);
            Check(checks,Pool(view.Snapshot)==0&&!view.IsTargeting&&!view.AvailableOptions.Any(c=>c.Kind==CommandKind.UseDivineSmite)&&pristine.SequenceEqual(Codec.Encode(view.Snapshot))&&world.CombatPopupCount==count,"Genuine five-use exhaustion blocks UI without resetting pool or adding feedback");
            status="PASS";
        } catch(Exception ex){error=ex.ToString();}
        finally {
            if(view!=null)view.CommandCommitted-=listener;
            try {
                if(captured){Install(view,original,selected);Field("previousTurn").SetValue(view,previous);Field("nextEnemy").SetValue(view,nextEnemy);await Frames(2);restored=original.Save().SequenceEqual(starting)&&Codec.Encode(view.Snapshot).SequenceEqual(starting);Check(checks,restored,"Original native session and selected actor restored");}
            } catch(Exception ex){status="FAIL";error+="\nSCENE RESTORE: "+ex;}
            finally {
                try {foreach(var pair in files){if(pair.Value==null){if(File.Exists(pair.Key))File.Delete(pair.Key);}else File.WriteAllBytes(pair.Key,pair.Value);}filesRestored=files.All(x=>x.Value==null?!File.Exists(x.Key):File.Exists(x.Key)&&File.ReadAllBytes(x.Key).SequenceEqual(x.Value));if(!filesRestored)throw new InvalidOperationException("Save restore differs.");}
                catch(Exception ex){status="FAIL";error+="\nFILE RESTORE: "+ex;}
                if(automatic!=null)automatic.SetValueWithoutNotify(oldAuto);
            }
            File.WriteAllText(stem+".json","{\"status\":"+Q(status)+",\"error\":"+Q(error)+",\"scriptSha256\":"+Q(Hash(File.ReadAllBytes(Path.Combine(project,"AgentScripts","CampfireDivineSmitePresentationProbe.cs"))))+",\"scope\":\"Actual public View aim/confirm and save/load, genuine native setup; not mouse-input proof.\",\"sceneRestored\":"+(restored?"true":"false")+",\"ownerFilesRestored\":"+(filesRestored?"true":"false")+",\"checks\":["+string.Join(",",checks)+"],\"uses\":["+string.Join(",",uses)+"]}",new UTF8Encoding(false));
        }
        return status+" | "+stem+".json | "+checks.Count+" checks";
    }
}
