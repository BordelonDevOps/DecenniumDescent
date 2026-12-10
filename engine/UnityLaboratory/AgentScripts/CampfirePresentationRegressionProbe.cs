// Presentation regression probe v2. Root invokes Run in the actual playing Editor.
// Outside Assets: verification only; all prepared histories use admitted native commands.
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

public static class CampfirePresentationRegressionProbe
{
    private sealed class Check { public string Name; public bool Passed; }
    private sealed class CommandRow
    {
        public string Stage,Id,Actor,Kind,Target; public long Revision; public int X,Y;
    }
    private sealed class BodyRow
    {
        public string Actor,Label; public int X,Y; public long Hp,MaximumHp;
        public Vector3 Expected,Observed; public bool ModelPresent;
    }
    private sealed class LoadRow
    {
        public string Stage,Hash,Selected; public long Revision,PopupCount; public int ActivePopupsBefore,ActivePopupsAfter;
        public string[] Markers; public BodyRow[] Bodies;
    }
    private sealed class ResponseRow
    {
        public string Id,Actor,Target,Label; public bool Accept; public int X,Y;
    }
    private sealed class ReplacementRow
    {
        public string Hash,Selected; public long Revision; public int Frame;
    }
    private sealed class ResponseOutcomeRow
    {
        public string Stage,CommandId,Actor,Label,ExpectedHash,ActualHash,SnapshotPath;
        public bool Accept; public int OptionIndex,BeforeX,BeforeY,AfterX,AfterY,CommitEventsBefore,CommitEventsAfter;
        public long RevisionBefore,RevisionAfter;
    }
    private sealed class Report
    {
        public string Status="FAIL",Error="",StartedUtc,FinishedUtc,ScriptPath,ScriptHash;
        public string StartingSnapshotPath,StartingSnapshotHash,SavePath,OwnerSaveCopy,OwnerBackupCopy;
        public string ForkAPath,ForkBPath,PendingPath,ForkAHash,ForkBHash,PendingHash;
        public string PendingScreenshotPath,PendingScreenshotHash;
        public int PendingScreenshotRequestedFrame,PendingScreenshotCompletedFrame,PendingScreenshotWidth,PendingScreenshotHeight;
        public bool OwnerSaveExisted,OwnerBackupExisted,OwnerSaveRestored,OwnerBackupRestored,AutomaticRestored;
        public bool StartingBytesPreserved,FreshEncounterLeft;
        public int FirstFrame,LastFrame,ViewCommitEvents;
        public long ForkRevision,FinalRevision;
        public readonly List<Check> Checks=new List<Check>();
        public readonly List<CommandRow> Commands=new List<CommandRow>();
        public readonly List<LoadRow> Loads=new List<LoadRow>();
        public readonly List<ResponseRow> Responses=new List<ResponseRow>();
        public readonly List<ReplacementRow> Replacements=new List<ReplacementRow>();
        public readonly List<ResponseOutcomeRow> ResponseOutcomes=new List<ResponseOutcomeRow>();
    }
    private static readonly SnapshotCodec Codec=new SnapshotCodec();
    private static void Require(Report r,bool value,string name)
    {r.Checks.Add(new Check{Name=name,Passed=value});if(!value)throw new InvalidOperationException(name);}
    private static string Hash(byte[] bytes)
    {using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    private static async Task Frames(int count)
    {
        int first=Time.frameCount;var clock=Stopwatch.StartNew();
        while(Time.frameCount-first<count){if(clock.ElapsedMilliseconds>5000)throw new TimeoutException("Actual Play Mode frames did not advance.");await Task.Delay(20);}
    }
    private static Command Commit(Report r,CampfireSourceSession session,string stage,string actor,CommandKind kind,Func<Command,bool> predicate=null)
    {
        var command=session.Options(actor).FirstOrDefault(c=>c.Kind==kind&&(predicate==null||predicate(c)));
        Require(r,command!=null,"Admitted native setup option: "+stage+" / "+kind);
        long before=session.Capture().Revision;var result=session.SubmitPlayer(command);
        Require(r,result.Outcome==Outcome.Committed&&session.Capture().Revision==before+1,"Native setup commits exactly once: "+stage+" / "+kind);
        r.Commands.Add(new CommandRow{Stage=stage,Id=command.Id,Actor=command.Actor,Kind=command.Kind.ToString(),Target=command.Target,Revision=before+1,X=command.X,Y=command.Y});
        return command;
    }
    private static CampfireSourceSession PreparedPaladin(Report r,string stage)
    {
        var session=new CampfireSourceSession();string paladin=CampfireSourceRosterContent.Paladin;
        Commit(r,session,stage,paladin,CommandKind.SelectMercyBeneficiaries,c=>c.MercySelection.BeneficiaryIds.Count==0);
        Commit(r,session,stage,paladin,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Aggressive);
        return session;
    }
    private static string[] LegalMarkerNames(CampfireAmbushView view)
        =>view.AvailableOptions.Where(c=>c.Kind==CommandKind.TacticalStep)
            .Select(c=>"Available native move "+c.X+","+c.Y).Distinct().OrderBy(x=>x,StringComparer.Ordinal).ToArray();
    private static LoadRow ObserveWorld(Report r,CampfireAmbushView view,CampfireTacticalWorld world,string stage)
    {
        var snapshot=view.Snapshot;var rows=new List<BodyRow>();
        foreach(var actor in snapshot.Actors){
            var life=snapshot.Lives.Single(x=>x.ActorId==actor.Id);
            var root=world.transform.Find(CampfireAmbushView.Name(actor.Id));
            Require(r,root!=null,stage+": actual body root exists for "+actor.Id);
            var model=root.Find("Supplied rigged model");var labelRoot=root.Find("Name and native HP");
            var label=labelRoot==null?null:labelRoot.GetComponent<TextMesh>();
            var expected=CampfireTacticalWorld.Position(actor.X,actor.Y);
            Require(r,(root.position-expected).sqrMagnitude<.0001f,stage+": body is at exact replacement cell for "+actor.Id);
            Require(r,model!=null&&model.GetComponentsInChildren<Renderer>(true).Any(x=>x.enabled&&x.gameObject.activeInHierarchy),
                stage+": actual model remains rendered for "+actor.Id);
            string expectedLabel=CampfireAmbushView.Name(actor.Id)+"\n"+life.Hp+" / "+life.MaximumHp;
            Require(r,label!=null&&label.text==expectedLabel,stage+": name/HP label matches replacement for "+actor.Id);
            rows.Add(new BodyRow{Actor=actor.Id,Label=label.text,X=actor.X,Y=actor.Y,Hp=life.Hp,MaximumHp=life.MaximumHp,
                Expected=expected,Observed=root.position,ModelPresent=model!=null});
        }
        var markers=world.GetComponentsInChildren<Transform>(true)
            .Where(x=>x.parent==world.transform&&x.name.StartsWith("Available native move ",StringComparison.Ordinal)&&x.gameObject.activeInHierarchy)
            .Select(x=>x.name).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        Require(r,markers.SequenceEqual(LegalMarkerNames(view)),stage+": active legal markers exactly match current native options");
        return new LoadRow{Stage=stage,Hash=Hash(Codec.Encode(snapshot)),Selected=view.SelectedActor,Revision=snapshot.Revision,
            PopupCount=world.CombatPopupCount,ActivePopupsAfter=world.ActiveCombatPopupCount,Markers=markers,Bodies=rows.ToArray()};
    }
    private static async Task LoadActual(Report r,CampfireAmbushView view,CampfireTacticalWorld world,byte[] bytes,string stage,string selected)
    {
        int events=r.Replacements.Count,commitsBefore=r.ViewCommitEvents;long popups=world.CombatPopupCount;int activeBefore=world.ActiveCombatPopupCount;
        new FileSaveStore().Save(view.SavePath,Codec.Decode(bytes));
        view.LoadEncounter();await Frames(2);
        Require(r,r.Replacements.Count==events+1,stage+": successful actual Load emits one StateReplaced notification");
        Require(r,Codec.Encode(view.Snapshot).SequenceEqual(bytes),stage+": actual Load preserves every native snapshot byte");
        Require(r,view.SelectedActor==selected,stage+": expected selected actor is retained");
        Require(r,world.CombatPopupCount==popups&&world.ActiveCombatPopupCount==0,stage+": Load creates no popup and leaves none active");
        Require(r,r.ViewCommitEvents==commitsBefore,stage+": replacement does not emit an ordinary native commit event");
        Require(r,r.Replacements.Last().Hash==Hash(bytes),stage+": replacement event carries the actual loaded snapshot");
        var observed=ObserveWorld(r,view,world,stage);observed.ActivePopupsBefore=activeBefore;r.Loads.Add(observed);
    }
    private static async Task SubmitActualResponse(Report r,CampfireAmbushView view,byte[] pendingBytes,bool accept,string stage,string snapshotPath)
    {
        var options=view.AvailableOptions.ToArray();
        int index=Array.FindIndex(options,c=>c.Kind==CommandKind.RespondCommandStep&&c.Combat.Choice==accept);
        Require(r,index>=0,stage+": an explicit admitted response is selected");
        var command=options[index];var before=view.Snapshot;var beforeBody=before.Actors.Single(x=>x.Id==command.Actor);
        Require(r,Codec.Encode(before).SequenceEqual(pendingBytes),stage+": actual View starts at the exact genuine pending checkpoint");
        var expected=new CampfireSourceSession(saved:pendingBytes);
        Require(r,expected.Options(command.Actor).Any(c=>c.Id==command.Id&&c.Kind==command.Kind
            &&c.Target==command.Target&&c.Combat.Choice==command.Combat.Choice&&c.X==command.X&&c.Y==command.Y),
            stage+": identical command is admitted in the separately restored native session");
        var expectedResult=expected.SubmitPlayer(command);
        Require(r,expectedResult.Outcome==Outcome.Committed&&expected.Capture().Revision==before.Revision+1,
            stage+": the same command commits once in the expected native session");
        byte[] expectedBytes=expected.Save();int commitsBefore=r.ViewCommitEvents;
        view.SubmitOption(index);await Frames(2);
        var after=view.Snapshot;byte[] actualBytes=Codec.Encode(after);var afterBody=after.Actors.Single(x=>x.Id==command.Actor);
        Require(r,after.Revision==before.Revision+1&&r.ViewCommitEvents==commitsBefore+1,
            stage+": actual SubmitOption commits exactly once");
        Require(r,actualBytes.SequenceEqual(expectedBytes),stage+": actual response matches all expected native state, RNG, cost and history bytes");
        Require(r,accept?afterBody.X==command.X&&afterBody.Y==command.Y:afterBody.X==beforeBody.X&&afterBody.Y==beforeBody.Y,
            stage+": actual actor reaches the explicit destination or retains its cell on decline");
        File.WriteAllBytes(snapshotPath,actualBytes);
        r.ResponseOutcomes.Add(new ResponseOutcomeRow{Stage=stage,CommandId=command.Id,Actor=command.Actor,
            Label=r.Responses.Single(x=>x.Id==command.Id).Label,ExpectedHash=Hash(expectedBytes),ActualHash=Hash(actualBytes),SnapshotPath=snapshotPath,
            Accept=accept,OptionIndex=index,BeforeX=beforeBody.X,BeforeY=beforeBody.Y,AfterX=afterBody.X,AfterY=afterBody.Y,
            CommitEventsBefore=commitsBefore,CommitEventsAfter=r.ViewCommitEvents,RevisionBefore=before.Revision,RevisionAfter=after.Revision});
    }
    public static async Task<string> Run()
    {
        var r=new Report{StartedUtc=DateTime.UtcNow.ToString("o"),FirstFrame=Time.frameCount};
        CampfireAmbushView view=null;CampfireTacticalWorld world=null;Toggle automatic=null;
        bool previousAutomatic=true,filesCaptured=false,filesTouched=false;
        byte[] ownerSave=null,ownerBackup=null,startingBytes=null;
        Action<Snapshot> replaced=null;Action<Snapshot,Snapshot> committed=null;
        string project=Directory.GetParent(Application.dataPath).FullName;
        string directory=Path.Combine(Directory.GetParent(project).FullName,"artifacts","campfire-playable");
        Directory.CreateDirectory(directory);
        string stem=Path.Combine(directory,"presentation-regression-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));
        string output=stem+".json";
        try {
            Require(r,Application.isPlaying,"Editor is actually in Play Mode");
            view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
            world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
            Require(r,view!=null&&world!=null,"Actual scene View and World exist");
            await Frames(2);
            var ui=view.GetComponent<UIDocument>().rootVisualElement;
            automatic=ui.Q<Toggle>(className:"enemy-toggle");
            Require(r,automatic!=null,"Actual automatic-enemy toggle exists");
            previousAutomatic=automatic.value;automatic.value=false;view.CancelNavigation();
            startingBytes=Codec.Encode(view.Snapshot);r.StartingSnapshotHash=Hash(startingBytes);
            r.StartingSnapshotPath=stem+".starting.ddsave";File.WriteAllBytes(r.StartingSnapshotPath,startingBytes);
            Require(r,view.Snapshot.WireSchemaVersion==128,"Actual host selects source128");
            r.SavePath=view.SavePath;r.OwnerSaveExisted=File.Exists(view.SavePath);r.OwnerBackupExisted=File.Exists(view.SavePath+".bak");
            ownerSave=r.OwnerSaveExisted?File.ReadAllBytes(view.SavePath):null;
            ownerBackup=r.OwnerBackupExisted?File.ReadAllBytes(view.SavePath+".bak"):null;
            if(ownerSave!=null){r.OwnerSaveCopy=stem+".owner-save-before.ddsave";File.WriteAllBytes(r.OwnerSaveCopy,ownerSave);}
            if(ownerBackup!=null){r.OwnerBackupCopy=stem+".owner-backup-before.ddsave";File.WriteAllBytes(r.OwnerBackupCopy,ownerBackup);}
            filesCaptured=true;
            replaced=s=>r.Replacements.Add(new ReplacementRow{Hash=Hash(Codec.Encode(s)),Selected=view.SelectedActor,Revision=s.Revision,Frame=Time.frameCount});
            committed=(before,after)=>r.ViewCommitEvents++;
            view.StateReplaced+=replaced;view.StateCommitted+=committed;

            string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric,soldier=CampfireSourceRosterContent.Soldier;
            var prepared=PreparedPaladin(r,"fork-preparation");byte[] common=prepared.Save();
            var destinations=prepared.Options(paladin).Where(c=>c.Kind==CommandKind.TacticalStep)
                .GroupBy(c=>c.X+","+c.Y).Select(g=>g.First()).Take(2).ToArray();
            Require(r,destinations.Length==2,"Prepared genuine state has two distinct admitted initial TacticalStep destinations");
            var forkA=new CampfireSourceSession(saved:common);var forkB=new CampfireSourceSession(saved:common);
            Commit(r,forkA,"fork-A",paladin,CommandKind.TacticalStep,c=>c.X==destinations[0].X&&c.Y==destinations[0].Y);
            Commit(r,forkB,"fork-B",paladin,CommandKind.TacticalStep,c=>c.X==destinations[1].X&&c.Y==destinations[1].Y);
            byte[] bytesA=forkA.Save(),bytesB=forkB.Save();var a=forkA.Capture();var b=forkB.Capture();
            var bodyA=a.Actors.Single(x=>x.Id==paladin);var bodyB=b.Actors.Single(x=>x.Id==paladin);
            Require(r,a.Revision==b.Revision&&!bytesA.SequenceEqual(bytesB)&&(bodyA.X!=bodyB.X||bodyA.Y!=bodyB.Y),
                "Two actual restored forks have equal revisions and different genuine positions/bytes");
            Require(r,new CampfireSourceSession(saved:bytesA).Save().SequenceEqual(bytesA)
                &&new CampfireSourceSession(saved:bytesB).Save().SequenceEqual(bytesB),"Both genuine branch histories strictly restore unchanged");
            r.ForkRevision=a.Revision;r.ForkAHash=Hash(bytesA);r.ForkBHash=Hash(bytesB);
            r.ForkAPath=stem+".fork-A.ddsave";r.ForkBPath=stem+".fork-B.ddsave";
            File.WriteAllBytes(r.ForkAPath,bytesA);File.WriteAllBytes(r.ForkBPath,bytesB);
            Directory.CreateDirectory(Path.GetDirectoryName(view.SavePath));filesTouched=true;
            view.SelectActor(paladin);
            await LoadActual(r,view,world,bytesA,"same-revision-A",paladin);
            var firstWorldPosition=world.transform.Find(CampfireAmbushView.Name(paladin)).position;
            await LoadActual(r,view,world,bytesB,"same-revision-B",paladin);
            Require(r,view.Revision==r.ForkRevision&&(world.transform.Find(CampfireAmbushView.Name(paladin)).position-firstWorldPosition).sqrMagnitude>.1f,
                "Same revision and same selected actor still replace the visible position");

            var commandStep=PreparedPaladin(r,"command-step-preparation");
            Commit(r,commandStep,"advance-to-Soldier",paladin,CommandKind.EndRegularTurn);
            Commit(r,commandStep,"advance-to-Soldier",cleric,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Aggressive);
            Commit(r,commandStep,"advance-to-Soldier",cleric,CommandKind.EndRegularTurn);
            Commit(r,commandStep,"Soldier-stance",soldier,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Aggressive);
            var drop=Commit(r,commandStep,"crossbow-first-interaction",soldier,CommandKind.HandleMeleeWeapon,
                c=>c.Target==CampfireSourceRosterContent.SoldierWeaponId&&c.Inventory.Handling==HandlingKind.Drop);
            Require(r,!commandStep.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,"Actual first crossbow-drop interaction leaves Action unspent");
            var retrieve=Commit(r,commandStep,"dagger-paid-second-interaction",soldier,CommandKind.HandleMeleeWeapon,
                c=>c.Target==soldier+".dagger.1"&&c.Inventory.Handling==HandlingKind.Retrieve);
            Require(r,commandStep.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,"Actual second dagger-retrieval interaction pays the Action");
            Commit(r,commandStep,"offer-to-Cleric",soldier,CommandKind.OfferCommandStep,c=>c.Target==cleric&&c.Combat.WeaponId==retrieve.Id);
            var pending=commandStep.Capture().CommandStepOffers.Single(x=>x.Status==CommandStepOfferStatus.Pending);
            Require(r,pending.ActionId==retrieve.Id&&pending.ActionId!=drop.Id&&pending.AllyActorId==cleric,"Genuine pending offer binds the paid dagger receipt and actual Cleric");
            byte[] pendingBytes=commandStep.Save();r.PendingHash=Hash(pendingBytes);r.PendingPath=stem+".pending-command-step.ddsave";
            File.WriteAllBytes(r.PendingPath,pendingBytes);
            Require(r,new CampfireSourceSession(saved:pendingBytes).Save().SequenceEqual(pendingBytes),"Genuine pending Command Step strictly restores");
            await LoadActual(r,view,world,pendingBytes,"pending-command-step",cleric);
            byte[] beforePreview=Codec.Encode(view.Snapshot);string[] beforeOptions=view.AvailableOptions.Select(c=>c.Id).ToArray();
            var responses=view.AvailableOptions.Where(c=>c.Kind==CommandKind.RespondCommandStep).ToArray();
            Require(r,responses.Count(c=>!c.Combat.Choice)==1&&responses.Count(c=>c.Combat.Choice)>=2,"Actual pending offer admits decline and multiple distinct destinations");
            view.ShowAbilityActions(CommandKind.RespondCommandStep);await Frames(2);
            var tray=ui.Q<ScrollView>("available-actions");var context=ui.Q<VisualElement>("campfire-actions");
            Require(r,tray!=null&&context!=null&&context.resolvedStyle.display!=DisplayStyle.None
                &&tray.resolvedStyle.display!=DisplayStyle.None,"Actual required-response choice tray is visible");
            var buttons=tray.Query<Button>().ToList().Where(x=>x.ClassListContains("response-action")||x.ClassListContains("command-action")).ToArray();
            Require(r,buttons.Length==responses.Length,"Rendered action buttons cover every admitted Command Step response");
            Require(r,buttons.Select(x=>x.text).Distinct(StringComparer.Ordinal).Count()==buttons.Length,"All actual Command Step response labels are distinct");
            for(int i=0;i<responses.Length;i++){
                var command=responses[i];string label=buttons[i].text;
                Require(r,label.IndexOf(command.Combat.Choice?"Accept":"Decline",StringComparison.OrdinalIgnoreCase)>=0,
                    "Response label explicitly states acceptance or decline: "+command.Id);
                Require(r,label.Contains(CampfireAmbushView.Name(command.Actor)),"Response label names its actual responding companion: "+command.Id);
                if(command.Combat.Choice)Require(r,label.Contains(command.X+", "+command.Y),"Accepted response label names its exact destination: "+command.Id);
                else Require(r,label.IndexOf("holds position",StringComparison.OrdinalIgnoreCase)>=0,"Decline label explicitly retains position");
                r.Responses.Add(new ResponseRow{Id=command.Id,Actor=command.Actor,Target=command.Target,Accept=command.Combat.Choice,X=command.X,Y=command.Y,Label=label});
            }
            r.PendingScreenshotPath=stem+".command-step.png";r.PendingScreenshotRequestedFrame=Time.frameCount;
            Require(r,Screen.width==1101&&Screen.height==510,"Pending Command Step capture uses the requested native1101x510 viewport");
            ScreenCapture.CaptureScreenshot(r.PendingScreenshotPath);await Frames(3);
            r.PendingScreenshotCompletedFrame=Time.frameCount;
            var png=File.ReadAllBytes(r.PendingScreenshotPath);
            Require(r,png.Length>24&&png[0]==137&&png[1]==80&&png[2]==78&&png[3]==71,"Actual pending-response PNG was written");
            r.PendingScreenshotWidth=(png[16]<<24)|(png[17]<<16)|(png[18]<<8)|png[19];
            r.PendingScreenshotHeight=(png[20]<<24)|(png[21]<<16)|(png[22]<<8)|png[23];
            r.PendingScreenshotHash=Hash(png);
            Require(r,r.PendingScreenshotWidth==1101&&r.PendingScreenshotHeight==510,"Retained pending-response PNG is exactly1101x510 without supersampling");
            Require(r,Codec.Encode(view.Snapshot).SequenceEqual(beforePreview)&&view.AvailableOptions.Select(c=>c.Id).SequenceEqual(beforeOptions),
                "Response discovery, preview and rendering preserve every native byte and option identity");
            Require(r,r.ViewCommitEvents==0,"Before response submission, all tested loads/previews emit no ordinary gameplay commit");
            await SubmitActualResponse(r,view,pendingBytes,true,"actual-accept",stem+".command-step-accepted.ddsave");
            await LoadActual(r,view,world,pendingBytes,"pending-reloaded-for-decline",cleric);
            await SubmitActualResponse(r,view,pendingBytes,false,"actual-decline",stem+".command-step-declined.ddsave");
            Require(r,r.ViewCommitEvents==2,"Exactly the explicit acceptance and decline emit gameplay commits");
            r.Status="PASS";
        } catch(Exception error){r.Error=error.ToString();r.Status="FAIL";}
        finally {
            if(filesCaptured&&filesTouched&&view!=null){
                try {
                    if(ownerSave!=null)File.WriteAllBytes(view.SavePath,ownerSave);else if(File.Exists(view.SavePath))File.Delete(view.SavePath);
                    if(ownerBackup!=null)File.WriteAllBytes(view.SavePath+".bak",ownerBackup);else if(File.Exists(view.SavePath+".bak"))File.Delete(view.SavePath+".bak");
                    r.OwnerSaveRestored=ownerSave!=null?File.Exists(view.SavePath)&&File.ReadAllBytes(view.SavePath).SequenceEqual(ownerSave):!File.Exists(view.SavePath);
                    r.OwnerBackupRestored=ownerBackup!=null?File.Exists(view.SavePath+".bak")&&File.ReadAllBytes(view.SavePath+".bak").SequenceEqual(ownerBackup):!File.Exists(view.SavePath+".bak");
                    Require(r,r.OwnerSaveRestored&&r.OwnerBackupRestored,"Owner save and backup bytes or original absence restored exactly");
                }catch(Exception error){r.Status="FAIL";r.Error+="\nOwner file restoration: "+error;}
            }
            if(view!=null&&view.Snapshot!=null&&automatic!=null){
                try {
                    long popups=world==null?0:world.CombatPopupCount;int count=r.Replacements.Count;
                    view.RestartEncounter();await Frames(2);
                    r.FreshEncounterLeft=view.Revision==1&&view.Snapshot.MercyPending!=null&&view.ActorCount==10;
                    Require(r,r.FreshEncounterLeft,"Actual Restart leaves a fresh native encounter");
                    if(replaced!=null)Require(r,r.Replacements.Count==count+1,"Actual Restart emits exactly one StateReplaced notification");
                    if(world!=null)Require(r,world.CombatPopupCount==popups&&world.ActiveCombatPopupCount==0,"Restart emits no new popup and leaves none active");
                }catch(Exception error){r.Status="FAIL";r.Error+="\nFresh encounter restoration: "+error;}
            }
            if(view!=null){if(replaced!=null)view.StateReplaced-=replaced;if(committed!=null)view.StateCommitted-=committed;r.FinalRevision=view.Revision;}
            if(automatic!=null){automatic.value=previousAutomatic;r.AutomaticRestored=automatic.value==previousAutomatic;}
            r.StartingBytesPreserved=startingBytes!=null&&File.Exists(r.StartingSnapshotPath)&&File.ReadAllBytes(r.StartingSnapshotPath).SequenceEqual(startingBytes);
            r.Checks.Add(new Check{Name="Starting native bytes retained exactly as evidence",Passed=r.StartingBytesPreserved});
            r.Checks.Add(new Check{Name="Original automatic-enemy toggle restored",Passed=r.AutomaticRestored});
            if(!r.StartingBytesPreserved||!r.AutomaticRestored){r.Status="FAIL";r.Error+="\nStarting-state evidence or automatic-enemy toggle was not preserved.";}
            r.LastFrame=Time.frameCount;r.FinishedUtc=DateTime.UtcNow.ToString("o");
            r.ScriptPath=Path.Combine(project,"AgentScripts","CampfirePresentationRegressionProbe.cs");
            if(File.Exists(r.ScriptPath))r.ScriptHash=Hash(File.ReadAllBytes(r.ScriptPath));
            File.WriteAllText(output,Serialize(r),new UTF8Encoding(false));
        }
        return r.Status+" | "+output+" | "+r.Checks.Count+" checks | "+r.Commands.Count+" genuine setup commands";
    }
    // Explicit JSON rows avoid the Editor runner's dynamic nested-DTO omission.
    private static string Q(string value)
    {
        if(value==null)return "null";var text=new StringBuilder("\"");
        foreach(char c in value){if(c=='"')text.Append("\\\"");else if(c=='\\')text.Append("\\\\");
            else if(c<0x20||char.IsSurrogate(c))text.Append("\\u").Append(((int)c).ToString("x4",CultureInfo.InvariantCulture));else text.Append(c);}
        return text.Append('"').ToString();
    }
    private static string N(long value)=>value.ToString(CultureInfo.InvariantCulture);
    private static string F(float value)=>value.ToString("R",CultureInfo.InvariantCulture);
    private static string B(bool value)=>value?"true":"false";
    private static string S(string key,string value)=>Q(key)+":"+Q(value);
    private static string I(string key,long value)=>Q(key)+":"+N(value);
    private static string T(string key,bool value)=>Q(key)+":"+B(value);
    private static string O(params string[] fields)=>"{"+string.Join(",",fields)+"}";
    private static string A(IEnumerable<string> rows)=>"["+string.Join(",",rows)+"]";
    private static string V(Vector3 value)=>O("\"x\":"+F(value.x),"\"y\":"+F(value.y),"\"z\":"+F(value.z));
    private static string Serialize(Report r)=>O(
        S("status",r.Status),S("classification","ACTUAL_PLAY_MODE_PRESENTATION_REGRESSION_V2"),S("sourceFactory","CreateRepositionPolicy / source128"),
        S("startedUtc",r.StartedUtc),S("finishedUtc",r.FinishedUtc),S("error",r.Error),S("scriptPath",r.ScriptPath),S("scriptSha256",r.ScriptHash),
        S("startingSnapshotPath",r.StartingSnapshotPath),S("startingSnapshotSha256",r.StartingSnapshotHash),T("startingBytesPreservedAsEvidence",r.StartingBytesPreserved),
        S("savePath",r.SavePath),S("ownerSaveEvidence",r.OwnerSaveCopy),S("ownerBackupEvidence",r.OwnerBackupCopy),
        T("ownerSaveExisted",r.OwnerSaveExisted),T("ownerBackupExisted",r.OwnerBackupExisted),T("ownerSaveRestored",r.OwnerSaveRestored),T("ownerBackupRestored",r.OwnerBackupRestored),
        T("automaticEnemiesRestored",r.AutomaticRestored),T("freshEncounterLeft",r.FreshEncounterLeft),
        S("leaveState",r.FreshEncounterLeft?"Actual Restart left a fresh encounter; starting native bytes are retained as evidence.":"Fresh encounter restoration was not established; inspect the recorded failure."),
        S("forkAPath",r.ForkAPath),S("forkBPath",r.ForkBPath),S("pendingPath",r.PendingPath),
        S("pendingScreenshotPath",r.PendingScreenshotPath),S("pendingScreenshotSha256",r.PendingScreenshotHash),
        I("pendingScreenshotRequestedFrame",r.PendingScreenshotRequestedFrame),I("pendingScreenshotCompletedFrame",r.PendingScreenshotCompletedFrame),
        I("pendingScreenshotWidth",r.PendingScreenshotWidth),I("pendingScreenshotHeight",r.PendingScreenshotHeight),
        S("popupCoverageLimit","This probe creates no combat popup before replacing the prepared forks. It proves replacements add no popup; it does not deliberately exercise clearing an existing active popup. Per-load active counts are retained."),
        S("priorProbeSource","CampfirePresentationRegressionProbe.v1.cs / SHA256499aceb297f0693bf83055a72709512453e1657814900be70063db43a3c94176"),
        S("forkASha256",r.ForkAHash),S("forkBSha256",r.ForkBHash),S("pendingSha256",r.PendingHash),
        I("forkRevision",r.ForkRevision),I("finalRevision",r.FinalRevision),I("firstFrame",r.FirstFrame),I("lastFrame",r.LastFrame),
        I("checkCount",r.Checks.Count),I("genuineSetupCommandCount",r.Commands.Count),I("viewCommitEvents",r.ViewCommitEvents),
        "\"checks\":"+A(r.Checks.Select(x=>O(S("name",x.Name),T("passed",x.Passed)))),
        "\"commands\":"+A(r.Commands.Select(x=>O(S("stage",x.Stage),S("id",x.Id),S("actor",x.Actor),S("kind",x.Kind),S("target",x.Target),I("revision",x.Revision),I("x",x.X),I("y",x.Y)))),
        "\"loads\":"+A(r.Loads.Select(x=>O(S("stage",x.Stage),S("sha256",x.Hash),S("selectedActor",x.Selected),I("revision",x.Revision),I("popupCount",x.PopupCount),I("activePopupsBefore",x.ActivePopupsBefore),I("activePopupsAfter",x.ActivePopupsAfter),
            "\"legalMarkers\":"+A(x.Markers.Select(Q)),"\"bodies\":"+A(x.Bodies.Select(y=>O(S("actor",y.Actor),I("x",y.X),I("y",y.Y),I("hp",y.Hp),I("maximumHp",y.MaximumHp),
                S("label",y.Label),T("modelPresent",y.ModelPresent),"\"expectedWorld\":"+V(y.Expected),"\"observedWorld\":"+V(y.Observed))))))),
        "\"responses\":"+A(r.Responses.Select(x=>O(S("id",x.Id),S("actor",x.Actor),S("target",x.Target),T("accept",x.Accept),I("x",x.X),I("y",x.Y),S("label",x.Label)))),
        "\"responseOutcomes\":"+A(r.ResponseOutcomes.Select(x=>O(S("stage",x.Stage),S("commandId",x.CommandId),S("actor",x.Actor),S("label",x.Label),
            S("submissionApi","CampfireAmbushView.SubmitOption(index); direct public-control invocation, not a mouse click"),
            T("accept",x.Accept),I("optionIndex",x.OptionIndex),I("beforeX",x.BeforeX),I("beforeY",x.BeforeY),I("afterX",x.AfterX),I("afterY",x.AfterY),
            I("revisionBefore",x.RevisionBefore),I("revisionAfter",x.RevisionAfter),I("commitEventsBefore",x.CommitEventsBefore),I("commitEventsAfter",x.CommitEventsAfter),
            S("expectedNativeSha256",x.ExpectedHash),S("actualNativeSha256",x.ActualHash),S("snapshotPath",x.SnapshotPath)))),
        "\"stateReplacements\":"+A(r.Replacements.Select(x=>O(S("sha256",x.Hash),S("selectedActor",x.Selected),I("revision",x.Revision),I("frame",x.Frame))))
    )+"\n";
}
