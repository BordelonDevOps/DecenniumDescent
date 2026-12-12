// Outside Assets; root invokes in actual Editor Play Mode. No snapshot edits or legacy-save writes.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfireDivineSmiteFireProbe
{
    private static readonly SnapshotCodec Codec=new SnapshotCodec();
    private static string Q(string s)=>s==null?"null":"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r","\\r").Replace("\n","\\n").Replace("\t","\\t")+"\"";
    private static string Hash(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
    private static void Check(List<string> checks,bool ok,string text){checks.Add("{\"name\":"+Q(text)+",\"passed\":"+(ok?"true":"false")+"}");if(!ok)throw new InvalidOperationException(text);}
    private static async Task Frames(int count){int start=Time.frameCount;var timer=Stopwatch.StartNew();while(Time.frameCount-start<count){if(timer.ElapsedMilliseconds>5000)throw new TimeoutException("Play Mode frames stalled.");await Task.Delay(20);}}
    private static byte[] Read(string path)=>File.Exists(path)?File.ReadAllBytes(path):null;
    private static void Restore(string path,byte[] bytes){if(bytes==null){if(File.Exists(path))File.Delete(path);}else File.WriteAllBytes(path,bytes);}
    private static bool EqualFile(string path,byte[] bytes)=>bytes==null?!File.Exists(path):File.Exists(path)&&File.ReadAllBytes(path).SequenceEqual(bytes);
    private static Command Commit(Simulation sim,List<string> checks,List<string> commands,string actor,Func<Command,bool> choose)
    {
        var c=new CampfireSourceSession(saved:Codec.Encode(sim.Capture())).Options(actor).FirstOrDefault(choose);
        Check(checks,c!=null,"Actual admitted setup option exists for "+actor);
        var grant=CampfireSourceScenario.Party.Contains(actor)?CampfireSourceScenario.PlayerAuthority():CampfireSourceScenario.EnemyAuthority();
        var result=sim.Execute(grant,c);Check(checks,result.Outcome==Outcome.Committed,"Native setup commits "+c.Kind);
        commands.Add("{\"id\":"+Q(c.Id)+",\"actor\":"+Q(actor)+",\"kind\":"+Q(c.Kind.ToString())+",\"x\":"+c.X+",\"y\":"+c.Y+"}");return c;
    }
    private static void Ready(Simulation sim,List<string> checks,List<string> commands)
    {
        string actor=sim.Capture().Encounter.CurrentActor;
        if(sim.Capture().MercyPending!=null)Commit(sim,checks,commands,actor,c=>c.Kind==CommandKind.SelectMercyBeneficiaries&&c.MercySelection.BeneficiaryIds.Count==0);
        Commit(sim,checks,commands,actor,c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Guarded);
    }
    private static void Move(Simulation sim,List<string> checks,List<string> commands,int x,int y)
    {
        Commit(sim,checks,commands,sim.Capture().Encounter.CurrentActor,c=>c.Kind==CommandKind.TacticalStep&&c.X==x&&c.Y==y);
        // A paid step may pause before arrival. Resolve real setup reactions before continuing the calendar.
        for(int i=0;TestOnlyClubAttackPolicy.PendingMove(sim.Capture())!=null;i++){
            Check(checks,i<10,"Finite actual setup opportunity responses");var pending=TestOnlyClubAttackPolicy.PendingMove(sim.Capture());
            string reactor=pending.Reactors[pending.ResponseIndex];
            Commit(sim,checks,commands,reactor,c=>c.Kind==CommandKind.RespondOpportunityAttack&&c.Target==pending.Id&&!c.Combat.Choice);
        }
    }
    private static byte[] Prepare(List<string> checks,List<string> commands)
    {
        var session=new CampfireSourceSession(seed:1,divineSmite:true);var policy=CampfireSourceScenario.CreateDivineSmitePolicy(1);
        var sim=new Simulation(policy,Codec.Decode(session.Save()),ExecutionProfile.Laboratory);string paladin=CampfireSourceRosterContent.Paladin;
        Ready(sim,checks,commands);Move(sim,checks,commands,0,1);Move(sim,checks,commands,1,1);
        Commit(sim,checks,commands,paladin,c=>c.Kind==CommandKind.EndRegularTurn);
        for(int i=0;sim.Capture().Encounter.CurrentActor!=paladin;i++){
            Check(checks,i<9,"Finite actual ten-actor calendar continuation");Ready(sim,checks,commands);string actor=sim.Capture().Encounter.CurrentActor;
            if(actor==CampfireSourceRosterContent.Soldier){Move(sim,checks,commands,3,1);Move(sim,checks,commands,4,0);}
            if(actor==CampfireSourceScenario.Enemies[1])Move(sim,checks,commands,4,1);
            Commit(sim,checks,commands,actor,c=>c.Kind==CommandKind.EndRegularTurn);
        }
        Ready(sim,checks,commands);Commit(sim,checks,commands,paladin,c=>c.Kind==CommandKind.Disengage);
        Move(sim,checks,commands,2,0);Move(sim,checks,commands,3,1);Move(sim,checks,commands,3,2);
        var s=sim.Capture();Check(checks,s.SourceHazard.Occurrences.Count==0,"Genuine approach has no premature fire occurrence");
        byte[] bytes=Codec.Encode(s);Check(checks,new CampfireSourceSession(saved:bytes).Save().SequenceEqual(bytes),"Prepared source132 strictly restores");return bytes;
    }
    public static async Task<string> Run()
    {
        var checks=new List<string>();var commands=new List<string>();string status="FAIL",error="",fireRow="null",outlineRow="null";
        string project=Directory.GetParent(Application.dataPath).FullName,dir=Path.Combine(Directory.GetParent(project).FullName,"artifacts","campfire-playable");Directory.CreateDirectory(dir);
        string stem=Path.Combine(dir,"divine-smite-fire-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")),report=stem+".json",png=stem+".png";
        var view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        Toggle automatic=null;bool oldAutomatic=false,captured=false,sceneRestored=false,filesRestored=false;byte[] starting=null,save=null,backup=null;string savePath=null,selected=null;
        int requestedFrame=0,completedFrame=0,width=0,height=0;string pngHash="";var committed=new List<Command>();Action<Command> listener=c=>committed.Add(c);
        try {
            Check(checks,Application.isPlaying&&view!=null&&world!=null,"Actual fire scene is running");
            Check(checks,CampfireDivineSmiteProfile.IsSelected(view.Snapshot)&&Path.GetFileName(view.SavePath)=="campfire-divine-smite-v1.ddsave","Current fire profile and separate fire save are selected");
            automatic=view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");Check(checks,automatic!=null,"Enemy toggle exists");
            oldAutomatic=automatic.value;automatic.value=false;view.CancelNavigation();starting=Codec.Encode(view.Snapshot);selected=view.SelectedActor;savePath=view.SavePath;save=Read(savePath);backup=Read(savePath+".bak");captured=true;
            File.WriteAllBytes(stem+".starting.ddsave",starting);byte[] before=Prepare(checks,commands);File.WriteAllBytes(stem+".before.ddsave",before);
            new FileSaveStore().Save(savePath,Codec.Decode(before));view.LoadEncounter();view.SelectActor(CampfireSourceRosterContent.Paladin);await Frames(2);
            Check(checks,Codec.Encode(view.Snapshot).SequenceEqual(before),"Actual View loaded exact genuine before-fire checkpoint");
            var line=world.GetComponentsInChildren<LineRenderer>(true).Single(x=>x.name=="Native campfire danger");
            Check(checks,line.enabled&&line.positionCount==4,"Actual native fire outline is enabled");Vector3 center=Vector3.zero;
            for(int i=0;i<4;i++)center+=line.useWorldSpace?line.GetPosition(i):line.transform.TransformPoint(line.GetPosition(i));center/=4;
            var expectedCenter=CampfireTacticalWorld.Position(3,3);Check(checks,Mathf.Abs(center.x-expectedCenter.x)<.001f&&Mathf.Abs(center.z-expectedCenter.z)<.001f,"Outline center matches actual hazard cell 3,3");
            outlineRow="{\"cellX\":3,\"cellY\":3,\"worldX\":"+center.x.ToString("R",CultureInfo.InvariantCulture)+",\"worldZ\":"+center.z.ToString("R",CultureInfo.InvariantCulture)+"}";
            var step=view.AvailableOptions.Single(c=>c.Kind==CommandKind.TacticalStep&&c.X==3&&c.Y==3);var expected=new CampfireSourceSession(saved:before);
            long popupBefore=world.CombatPopupCount,hp=view.Snapshot.Lives.Single(x=>x.ActorId==step.Actor).Hp;int count=view.Snapshot.SourceHazard.Occurrences.Count;view.CommandCommitted+=listener;
            view.Execute(step);await Frames(1);var after=view.Snapshot;byte[] bytes=Codec.Encode(after);
            Check(checks,committed.Count==1&&committed[0].Id==step.Id,"Final visible fire entry commits exactly one admitted movement command");
            Check(checks,after.SourceHazard.Occurrences.Count==count+1,"Fire entry creates exactly one actual occurrence");var occurrence=after.SourceHazard.Occurrences.Last();
            long lost=hp-after.Lives.Single(x=>x.ActorId==step.Actor).Hp;
            Check(checks,occurrence.ActorId==step.Actor&&occurrence.Trigger==SourceCampfireHazardTrigger.Movement&&lost==occurrence.Before.Hp-occurrence.After.Hp&&lost>0,"Actual HP loss matches retained movement-fire settlement");
            Check(checks,expected.SubmitPlayer(step).Outcome==Outcome.Committed&&expected.Save().SequenceEqual(bytes),"Actual View fire result equals same-command native execution");
            var popup=world.CombatPopupHistory.LastOrDefault(x=>x.Revision==after.Revision&&x.TargetId==step.Actor&&x.Label=="FIRE");
            Check(checks,popup!=null&&popup.Amount==-lost&&popup.Color.r==1&&popup.Color.g==0&&popup.Color.b==0&&world.CombatPopupCount==popupBefore+1,"One actual FIRE popup uses exact loss and pure red");
            requestedFrame=Time.frameCount;width=Screen.width;height=Screen.height;ScreenCapture.CaptureScreenshot(png);await Frames(3);completedFrame=Time.frameCount;
            Check(checks,File.Exists(png)&&new FileInfo(png).Length>24,"Actual fire presentation screenshot was written");pngHash=Hash(File.ReadAllBytes(png));
            long popupAfter=world.CombatPopupCount;uint random=after.RandomState;view.Execute(step);await Frames(1);
            Check(checks,Codec.Encode(view.Snapshot).SequenceEqual(bytes)&&world.CombatPopupCount==popupAfter,"Old visible option cannot repeat fire or popup");
            Check(checks,expected.SubmitPlayer(step).Outcome==Outcome.Duplicate&&expected.Save().SequenceEqual(bytes)&&expected.Capture().RandomState==random,"Exact native retry is Duplicate without RNG or another occurrence");
            Check(checks,new CampfireSourceSession(saved:bytes).Save().SequenceEqual(bytes),"Actual after-fire save strictly restores byte-for-byte");File.WriteAllBytes(stem+".after.ddsave",bytes);
            fireRow="{\"id\":"+Q(occurrence.Id)+",\"causeId\":"+Q(occurrence.CauseId)+",\"actor\":"+Q(step.Actor)+",\"revision\":"+after.Revision+",\"hpLost\":"+lost+",\"beforeSha256\":"+Q(Hash(before))+",\"afterSha256\":"+Q(Hash(bytes))+"}";status="PASS";
        } catch(Exception ex){error=ex.ToString();}
        finally {
            if(view!=null)view.CommandCommitted-=listener;
            try {if(captured){try {new FileSaveStore().Save(savePath,Codec.Decode(starting));view.LoadEncounter();view.SelectActor(selected);await Frames(2);sceneRestored=Codec.Encode(view.Snapshot).SequenceEqual(starting);Check(checks,sceneRestored,"Invocation-time native scene restored");}
                finally {Restore(savePath,save);Restore(savePath+".bak",backup);filesRestored=EqualFile(savePath,save)&&EqualFile(savePath+".bak",backup);Check(checks,filesRestored,"Fire save and backup bytes or absence restored");}}}
            catch(Exception ex){status="FAIL";error+="\nRESTORE: "+ex;}finally{if(automatic!=null)automatic.value=oldAutomatic;}
            string source=Path.Combine(project,"AgentScripts","CampfireDivineSmiteFireProbe.cs");
            File.WriteAllText(report,"{\"status\":"+Q(status)+",\"error\":"+Q(error)+",\"scriptSha256\":"+Q(Hash(File.ReadAllBytes(source)))+",\"scope\":\"Actual public View final movement, native setup with explicit enemy authority relocation; not a mouse-input test. No legacy save writes or snapshot edits.\",\"sceneRestored\":"+(sceneRestored?"true":"false")+",\"fireFilesRestored\":"+(filesRestored?"true":"false")+",\"checks\":["+string.Join(",",checks)+"],\"setupCommands\":["+string.Join(",",commands)+"],\"occurrence\":"+fireRow+",\"outline\":"+outlineRow+",\"screenshot\":{\"path\":"+Q(png)+",\"sha256\":"+Q(pngHash)+",\"requestedFrame\":"+requestedFrame+",\"completedFrame\":"+completedFrame+",\"width\":"+width+",\"height\":"+height+"}}",new UTF8Encoding(false));
        }
        return status+" | "+report+" | "+checks.Count+" checks";
    }
}
