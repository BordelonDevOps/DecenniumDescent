// Campfire visible-scene probe v5. Root invokes Run in the playing Editor.
// Outside Assets: this is verification tooling, not a game component or native rule.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfirePlayProbe
{
    [Serializable] public sealed class Check { public string name; public bool passed; }
    [Serializable] public sealed class ActorFact { public string id; public long hp,max; public int x,y; public bool dead; }
    [Serializable] public sealed class CommandFact
    {
        public string id,actor,kind,target; public long revision; public int frame;
    }
    public sealed class ArcSample
    {
        public float requestedAge,actualAge,worldX,worldY,worldZ,screenX,screenY,screenZ;
        public int frame;public string screenshotPath;public bool active;
    }
    [Serializable] public sealed class Report
    {
        public string status="FAIL",classification="ACTUAL_VISIBLE_SCENE_NATIVE_COMMAND_PROBE",startedUtc,finishedUtc,error;
        public string sourceFactory="CreateRepositionPolicy / accepted128",scriptPath,scriptSha256;
        public string saveRestore="NOT RUN",savePath,existingSaveBackup,existingBackupCopy;
        public string savedSnapshotSha256,progressedSnapshotSha256,restoredSnapshotSha256,existingSaveSha256;
        public long savedRevision,progressedRevision,restoredRevision;
        public bool existingSavePresent,existingSaveRestored,testSaveRetained;
        public string leaveState="Played encounter retained. Use the visible Restart button for a fresh owner run.";
        public int firstFrame,lastFrame,instantiatedModels,renderedModels,enemyCommands;
        public int targetNativeAttackVariants,targetRenderedAttackButtons;public string[] targetAttackLabels;
        public int nativeAbilityVariants,renderedAbilityButtons;
        public long popupCountBeforeAttack,popupCountAfterAttack,popupCountBeforeLoad,popupCountAfterLoad,popupCountBeforeRestart,popupCountAfterRestart;
        public long actualPlayerAttackHpDelta,displayedPlayerAttackHpDelta;public string playerAttackPopupLabel,playerAttackPopupColor;
        public string hitScreenshotPath;
        public string arcAssessment;public float arcLateralPixels,arcEarlyRisePerSecond,arcLaterRisePerSecond;
        [NonSerialized] public ArcSample[] arcSamples;
        [NonSerialized] public ActorFact[] combatAfter;public long restartedRevision;
        public long firstRevision,lastRevision; public uint firstRandom,lastRandom;
        public bool automaticEnemiesRestored;
        public int checkCount,commandCount;
        public long routeStartRevision,routeEndRevision,routeSubmittedSteps;public string routeFinalStatus;
        [NonSerialized] public Check[] checks;
        [NonSerialized] public CommandFact[] commands;
        [NonSerialized] public ActorFact[] before,after;
        [NonSerialized] public List<Check> checkRows=new List<Check>();
        [NonSerialized] public List<CommandFact> commandRows=new List<CommandFact>();
        [NonSerialized] public List<ActorFact> beforeRows=new List<ActorFact>(),afterRows=new List<ActorFact>();
    }
    private static void Require(Report report,bool ok,string name)
    {report.checkRows.Add(new Check{name=name,passed=ok});if(!ok)throw new InvalidOperationException(name);}
    private static string Hash(byte[] bytes)
    {using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    // JsonUtility omits dynamically compiled nested DTO arrays in the Editor runner.
    // Preserve its scalar output; write the small evidence rows explicitly as JSON.
    private static string Quote(string value)
    {
        if(value==null)return "null";
        var text=new StringBuilder("\"");
        foreach(char c in value){
            if(c=='"')text.Append("\\\"");
            else if(c=='\\')text.Append("\\\\");
            else if(c<0x20||char.IsSurrogate(c))text.Append("\\u").Append(((int)c).ToString("x4",System.Globalization.CultureInfo.InvariantCulture));
            else text.Append(c);
        }
        return text.Append('"').ToString();
    }
    private static string Number(long value)=>value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static string Decimal(float value)=>value.ToString("R",System.Globalization.CultureInfo.InvariantCulture);
    private static string ArcJson(ArcSample row)=>"{\"requestedAge\":"+Decimal(row.requestedAge)+",\"actualAge\":"+Decimal(row.actualAge)
        +",\"worldX\":"+Decimal(row.worldX)+",\"worldY\":"+Decimal(row.worldY)+",\"worldZ\":"+Decimal(row.worldZ)
        +",\"screenX\":"+Decimal(row.screenX)+",\"screenY\":"+Decimal(row.screenY)+",\"screenZ\":"+Decimal(row.screenZ)
        +",\"frame\":"+Number(row.frame)+",\"screenshotPath\":"+Quote(row.screenshotPath)+",\"active\":"+(row.active?"true":"false")+"}";
    private static string ActorJson(ActorFact actor)=>"{\"id\":"+Quote(actor.id)+",\"hp\":"+Number(actor.hp)
        +",\"max\":"+Number(actor.max)+",\"x\":"+Number(actor.x)+",\"y\":"+Number(actor.y)+",\"dead\":"+(actor.dead?"true":"false")+"}";
    private static string ActorArray(ActorFact[] rows)=>"["+string.Join(",",(rows??Array.Empty<ActorFact>()).Select(ActorJson))+"]";
    private static string SerializeReport(Report report)
    {
        string scalars=JsonUtility.ToJson(report,true).TrimEnd();
        if(!scalars.EndsWith("}",StringComparison.Ordinal))throw new InvalidOperationException("Invalid scalar evidence JSON.");
        var checks=report.checks.Select(row=>"{\"name\":"+Quote(row.name)+",\"passed\":"+(row.passed?"true":"false")+"}");
        var commands=report.commands.Select(row=>"{\"id\":"+Quote(row.id)+",\"actor\":"+Quote(row.actor)
            +",\"kind\":"+Quote(row.kind)+",\"target\":"+Quote(row.target)+",\"revision\":"+Number(row.revision)+",\"frame\":"+Number(row.frame)+"}");
        return scalars.Substring(0,scalars.Length-1)+",\n  \"checks\": ["+string.Join(",",checks)+"],\n  \"commands\": ["
            +string.Join(",",commands)+"],\n  \"before\": "+ActorArray(report.before)+",\n  \"after\": "+ActorArray(report.after)
            +",\n  \"combatAfter\": "+ActorArray(report.combatAfter)+",\n  \"arcSamples\": ["
            +string.Join(",",(report.arcSamples??Array.Empty<ArcSample>()).Select(ArcJson))+"]\n}";
    }
    private static List<ActorFact> Actors(Snapshot s)=>s.Actors.Select(a=>{
        var life=s.Lives.Single(l=>l.ActorId==a.Id);
        return new ActorFact{id=a.Id,x=a.X,y=a.Y,hp=life.Hp,max=life.MaximumHp,dead=life.Dead};
    }).ToList();
    private static async Task Frames(int amount,int timeoutMs=5000)
    {
        int first=Time.frameCount;var elapsed=Stopwatch.StartNew();
        while(Time.frameCount-first<amount){
            if(elapsed.ElapsedMilliseconds>timeoutMs)throw new TimeoutException("Game frames did not advance during the visible scene probe.");
            await Task.Delay(20);
        }
    }
    private static async Task Act(Report report,CampfireAmbushView view,string actor,CommandKind kind,Func<Command,bool> choose=null)
    {
        view.SelectActor(actor);
        var option=view.AvailableOptions.FirstOrDefault(c=>c.Kind==kind&&(choose==null||choose(c)));
        Require(report,option!=null,"Visible native option: "+kind+" / "+actor);
        long revision=view.Revision;view.Execute(option);
        Require(report,view.Revision==revision+1,"Visible control committed exactly once: "+kind);
        await Frames(2);
    }
    public static async Task<string> Run()
    {
        var report=new Report{startedUtc=DateTime.UtcNow.ToString("o"),firstFrame=Time.frameCount};
        CampfireAmbushView view=null;Toggle automatic=null;bool previousAutomatic=true;
        byte[] previousSave=null,previousBackup=null;bool saveTouched=false;
        Action<Command> onCommit=null;
        Action<Snapshot,Snapshot> onState=null;float damageCommittedAt=-1;
        string project=Directory.GetParent(Application.dataPath).FullName;
        string directory=Path.Combine(Directory.GetParent(project).FullName,"artifacts","campfire-playable");
        Directory.CreateDirectory(directory);
        string destination=Path.Combine(directory,"play-probe-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")+".json");
        try {
            Require(report,Application.isPlaying,"Editor is actually playing");
            view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();
            var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
            Require(report,view!=null&&world!=null,"Actual scene view and tactical world exist");
            await Frames(3);
            Require(report,view.Snapshot!=null&&view.ActorCount==10,"Actual visible host contains ten actors");
            Require(report,view.Revision==1&&view.Snapshot.MercyPending!=null,"Fresh visible native encounter at initial Mercy selection");
            Require(report,view.Snapshot.WireSchemaVersion==128,"Visible scene uses accepted source128");
            report.firstRevision=view.Revision;report.firstRandom=view.Snapshot.RandomState;report.beforeRows=Actors(view.Snapshot);
            var models=world.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Supplied rigged model").ToArray();
            report.instantiatedModels=models.Length;
            report.renderedModels=models.Count(t=>t.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled&&r.gameObject.activeInHierarchy));
            Require(report,report.instantiatedModels==10&&report.renderedModels==10,"Ten actual supplied model instances have active renderers");
            var root=view.GetComponent<UIDocument>().rootVisualElement;
            automatic=root.Q<Toggle>(className:"enemy-toggle");
            Require(report,automatic!=null,"Visible automatic-enemy control exists");
            previousAutomatic=automatic.value;automatic.value=false;
            onCommit=command=>report.commandRows.Add(new CommandFact{id=command.Id,actor=command.Actor,kind=command.Kind.ToString(),
                target=command.Target,revision=view.Revision,frame=Time.frameCount});
            view.CommandCommitted+=onCommit;
            onState=(before,after)=>{
                string victim=CampfireSourceScenario.Enemies[5];
                if(damageCommittedAt<0&&after.Lives.Single(x=>x.ActorId==victim).Hp<before.Lives.Single(x=>x.ActorId==victim).Hp)
                    damageCommittedAt=Time.unscaledTime;
            };
            view.StateCommitted+=onState;
            var party=CampfireSourceScenario.Party;var enemies=CampfireSourceScenario.Enemies;
            for(int i=0;i<4;i++){
                view.SelectParty(i);await Frames(1);
                Require(report,view.SelectedActor==party[i],"Public party selection during pending Mercy "+(i+1));
                Require(report,view.Revision==1&&view.Snapshot.MercyPending!=null,"Selection preserves initial pending choice and native state "+(i+1));
            }
            await Act(report,view,party[0],CommandKind.SelectMercyBeneficiaries);
            for(int i=0;i<4;i++){
                view.SelectParty(i);Require(report,view.SelectedActor==party[i],"Public party selection "+(i+1));await Frames(1);
            }
            await Act(report,view,party[0],CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Aggressive);
            var navigation=world.Navigation;
            Require(report,navigation!=null,"Actual world exposes its point-and-click driver");
            report.routeStartRevision=view.Revision;long routeStepsBefore=navigation.SubmittedSteps;
            navigation.MoveToCell(1,2);
            Require(report,navigation.Active,"A distant ground click queues its native route");
            var routeTime=Stopwatch.StartNew();
            while(navigation.Active&&routeTime.ElapsedMilliseconds<12000)await Frames(1);
            report.routeEndRevision=view.Revision;report.routeSubmittedSteps=navigation.SubmittedSteps-routeStepsBefore;report.routeFinalStatus=navigation.Status;
            var moved=view.Snapshot.Actors.Single(a=>a.Id==party[0]);
            Require(report,!navigation.Active&&moved.X==1&&moved.Y==2,"Point-and-click routing reaches the selected distant cell");
            var routeMoves=view.Snapshot.TacticalMoves.Where(m=>m.ActorId==party[0]&&m.Revision>report.routeStartRevision).ToArray();
            Require(report,report.routeSubmittedSteps==2&&report.routeEndRevision==report.routeStartRevision+2
                &&routeMoves.Length==2&&routeMoves.All(m=>m.Kind==TacticalMoveKind.Ordinary&&m.Status==TacticalMoveStatus.Completed&&m.CostPaid>0),
                "Distant click commits two separately paid native neighboring steps");
            byte[] beforeBlockedRoute=new SnapshotCodec().Encode(view.Snapshot);long blockedSteps=navigation.SubmittedSteps;
            navigation.MoveToCell(2,1);await Frames(1);
            Require(report,!navigation.Active&&navigation.SubmittedSteps==blockedSteps
                &&new SnapshotCodec().Encode(view.Snapshot).SequenceEqual(beforeBlockedRoute),
                "Clicking the actual blocked cell refuses the route without a native command or state change");
            byte[] beforeAbility=new SnapshotCodec().Encode(view.Snapshot);long abilityRevision=view.Revision;
            string[] abilityOptions=view.AvailableOptions.Select(c=>c.Id).ToArray();
            report.nativeAbilityVariants=view.AvailableOptions.Count(c=>c.Kind==CommandKind.AttackMeleeWeapon);
            var abilityIcon=root.Q<Button>("ability-"+CommandKind.AttackMeleeWeapon);
            Require(report,abilityIcon!=null&&abilityIcon.ClassListContains("ability-button"),"Actual admitted melee ability has an icon-bar button");
            view.ShowAbilityActions(CommandKind.AttackMeleeWeapon);await Frames(1);
            Require(report,view.Revision==abilityRevision&&new SnapshotCodec().Encode(view.Snapshot).SequenceEqual(beforeAbility),
                "Ability icon selection preserves every native state and RNG byte");
            Require(report,view.AvailableOptions.Select(c=>c.Id).SequenceEqual(abilityOptions),"Ability icon selection preserves the complete native option list");
            var abilityPanel=root.Q<ScrollView>("available-actions");
            Require(report,abilityPanel!=null,"Actual ability choices panel exists");
            report.renderedAbilityButtons=abilityPanel.Query<Button>(className:"command-action").ToList().Count;
            Require(report,report.nativeAbilityVariants>=6&&report.renderedAbilityButtons==report.nativeAbilityVariants,
                "Ability icon exposes exactly its admitted native command variants");
            byte[] beforeTarget=new SnapshotCodec().Encode(view.Snapshot);long targetRevision=view.Revision;
            string[] beforeOptions=view.AvailableOptions.Select(c=>c.Id).ToArray();
            report.targetNativeAttackVariants=view.AvailableOptions.Count(c=>c.Target==enemies[5]&&c.Kind==CommandKind.AttackMeleeWeapon);
            navigation.ApproachTarget(enemies[5]);await Frames(1);
            Require(report,view.Revision==targetRevision&&new SnapshotCodec().Encode(view.Snapshot).SequenceEqual(beforeTarget),
                "Opening target attacks preserves every native state and RNG byte");
            Require(report,view.AvailableOptions.Select(c=>c.Id).SequenceEqual(beforeOptions),"Target presentation preserves the complete native option list");
            var targetPanel=root.Q<ScrollView>("available-actions");
            Require(report,targetPanel!=null,"Actual target action panel exists");
            var targetButtons=targetPanel.Query<Button>(className:"command-action").ToList();
            report.targetRenderedAttackButtons=targetButtons.Count;
            report.targetAttackLabels=targetButtons.Select(button=>button.text).ToArray();
            Require(report,report.targetNativeAttackVariants>=6&&targetButtons.Count==report.targetNativeAttackVariants,
                "Target panel renders all six or more actual Paladin attack variants");
            Require(report,report.targetAttackLabels.All(label=>!string.IsNullOrWhiteSpace(label))
                &&report.targetAttackLabels.Distinct(StringComparer.Ordinal).Count()==targetButtons.Count,
                "Every rendered native attack variant has a distinct explicit label");
            long targetHpBefore=view.Snapshot.Lives.Single(l=>l.ActorId==enemies[5]).Hp;
            report.popupCountBeforeAttack=world.CombatPopupCount;
            await Act(report,view,party[0],CommandKind.AttackMeleeWeapon,c=>c.Target==enemies[5]
                &&c.Combat.Knockout==AttackKnockoutMode.OrdinaryOutcome);
            if(view.Snapshot.SourceSmite.PendingHit!=null)
                await Act(report,view,party[0],CommandKind.ResolveMercifulSmite,c=>c.MercifulSmite.RpPaid==0);
            Require(report,view.Snapshot.MeleeAttacks.Any(a=>a.AttackerId==party[0]),"Visible actual Paladin weapon attack resolved");
            report.actualPlayerAttackHpDelta=view.Snapshot.Lives.Single(l=>l.ActorId==enemies[5]).Hp-targetHpBefore;
            report.popupCountAfterAttack=world.CombatPopupCount;
            report.displayedPlayerAttackHpDelta=world.LastCombatPopupAmount;
            report.playerAttackPopupLabel=world.LastCombatPopupLabel;report.playerAttackPopupColor=world.LastCombatPopupColor.ToString();
            Require(report,report.actualPlayerAttackHpDelta<0&&world.LastCombatPopupTarget==enemies[5]
                &&report.displayedPlayerAttackHpDelta==report.actualPlayerAttackHpDelta,
                "Actual target damage number equals its committed native HP loss");
            Require(report,report.popupCountAfterAttack-report.popupCountBeforeAttack==1,"One resolved native target HP change creates exactly one combat popup");
            var playerHit=view.Snapshot.MeleeAttacks.Last(a=>a.AttackerId==party[0]&&a.TargetId==enemies[5]&&!a.Pending);
            Require(report,playerHit.Damage.Provenance!=null
                &&report.playerAttackPopupLabel==playerHit.Damage.Provenance.Source.DamageType.ToUpperInvariant()
                &&world.LastCombatPopupColor.a>0,"Single-source damage popup retains its actual native type and visible color");
            byte[] beforeArc=new SnapshotCodec().Encode(view.Snapshot);long beforeArcPopups=world.CombatPopupCount;
            Require(report,damageCommittedAt>=0,"Arc timing is bound to the actual committed target HP loss");
            var activePopups=world.GetComponentsInChildren<Transform>(true)
                .Where(t=>t.name=="Native combat feedback"&&t.gameObject.activeInHierarchy).ToArray();
            Require(report,activePopups.Length==1,"The one actual first-hit popup is unambiguous");
            Transform popup=activePopups[0];var camera=Camera.main??Camera.allCameras.FirstOrDefault(c=>c.isActiveAndEnabled);
            Require(report,camera!=null,"An actual game camera supplies popup screen coordinates");
            var samples=new List<ArcSample>();var arcTimeout=Stopwatch.StartNew();
            foreach(float requestedAge in new[]{.1f,.6f,1.2f}){
                while(Time.unscaledTime-damageCommittedAt<requestedAge){
                    if(arcTimeout.ElapsedMilliseconds>5000)throw new TimeoutException("Actual popup animation did not advance.");
                    await Frames(1);
                }
                Require(report,popup!=null&&popup.gameObject.activeInHierarchy,"The same native popup remains visible at sample "+(samples.Count+1));
                var position=popup.position;var screen=camera.WorldToScreenPoint(position);
                string capture=Path.ChangeExtension(destination,samples.Count==0?"hit.png":"hit-arc-"+(int)(requestedAge*1000)+".png");
                samples.Add(new ArcSample{requestedAge=requestedAge,actualAge=Time.unscaledTime-damageCommittedAt,
                    worldX=position.x,worldY=position.y,worldZ=position.z,screenX=screen.x,screenY=screen.y,screenZ=screen.z,
                    frame=Time.frameCount,screenshotPath=capture,active=popup.gameObject.activeInHierarchy});
                report.arcSamples=samples.ToArray();
                ScreenCapture.CaptureScreenshot(capture);await Frames(3);
            }
            report.hitScreenshotPath=samples[0].screenshotPath;
            report.arcLateralPixels=Mathf.Abs(samples[2].screenX-samples[0].screenX);
            report.arcEarlyRisePerSecond=(samples[1].screenY-samples[0].screenY)/(samples[1].actualAge-samples[0].actualAge);
            report.arcLaterRisePerSecond=(samples[2].screenY-samples[1].screenY)/(samples[2].actualAge-samples[1].actualAge);
            Require(report,report.arcLateralPixels>1&&report.arcEarlyRisePerSecond>1
                &&report.arcLaterRisePerSecond<report.arcEarlyRisePerSecond,"Actual popup sweeps laterally and curves toward its apex");
            Require(report,new SnapshotCodec().Encode(view.Snapshot).SequenceEqual(beforeArc)&&world.CombatPopupCount==beforeArcPopups,
                "Animation and screenshots preserve every native byte without creating another popup");
            Require(report,samples.All(x=>File.Exists(x.screenshotPath)),"All three actual popup screenshots were written");
            report.arcAssessment="Three actual frames show lateral sweep, ascent and slowing rise near the apex; no assertion of full post-apex descent from these three samples.";
            await Act(report,view,party[0],CommandKind.EndRegularTurn);
            for(int i=1;i<4;i++){
                await Act(report,view,party[i],CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                await Act(report,view,party[i],CommandKind.EndRegularTurn);
            }
            automatic.value=true;
            var time=Stopwatch.StartNew();
            while(time.ElapsedMilliseconds<45000&&report.commandRows.Count<55){
                await Frames(1);
                var s=view.Snapshot;
                if(party.Contains(s.Encounter.CurrentActor)&&s.Encounter.Round>1)break;
                var response=view.AvailableOptions.FirstOrDefault(c=>(c.Kind==CommandKind.RespondOpportunityAttack
                    ||c.Kind==CommandKind.RespondPress)&&!c.Combat.Choice);
                if(response!=null){view.Execute(response);await Frames(2);}
                if(s.Lives.Where(x=>enemies.Contains(x.ActorId)).All(x=>x.Dead||x.Hp==0)
                    ||s.Lives.Where(x=>party.Contains(x.ActorId)).All(x=>x.Dead||x.Hp==0))break;
            }
            report.enemyCommands=report.commandRows.Count(c=>enemies.Contains(c.actor));
            Require(report,report.enemyCommands>0,"Automatic enemies commit actual native scene commands");
            Require(report,view.Snapshot.MeleeAttacks.Any(x=>enemies.Contains(x.AttackerId)),"Deep Dwarf attacks occur in the visible session");
            report.afterRows=Actors(view.Snapshot);
            report.combatAfter=report.afterRows.ToArray();
            Require(report,report.afterRows.Any(a=>report.beforeRows.Single(b=>b.id==a.id).hp!=a.hp),"Actual scene HP changes after combat");
            Require(report,Time.frameCount>report.firstFrame+10,"Game frames advance throughout native commands");
            automatic.value=false;
            var codec=new SnapshotCodec();byte[] saved=codec.Encode(view.Snapshot);
            report.savedRevision=view.Revision;report.savedSnapshotSha256=Hash(saved);report.savePath=view.SavePath;
            report.existingSavePresent=File.Exists(view.SavePath);
            if(report.existingSavePresent){
                previousSave=File.ReadAllBytes(view.SavePath);report.existingSaveSha256=Hash(previousSave);
                report.existingSaveBackup=Path.ChangeExtension(destination,"owner-save-before.ddsave");
                File.WriteAllBytes(report.existingSaveBackup,previousSave);
            }
            if(File.Exists(view.SavePath+".bak")){
                previousBackup=File.ReadAllBytes(view.SavePath+".bak");
                report.existingBackupCopy=Path.ChangeExtension(destination,"owner-backup-before.ddsave");
                File.WriteAllBytes(report.existingBackupCopy,previousBackup);
            }
            saveTouched=true;view.SaveEncounter();await Frames(1);
            Require(report,File.Exists(view.SavePath)&&File.ReadAllBytes(view.SavePath).SequenceEqual(saved),"Actual Save control writes exact current native bytes");
            File.WriteAllBytes(Path.ChangeExtension(destination,"saved.ddsave"),saved);
            string current=view.Snapshot.Encounter.CurrentActor;view.SelectActor(current);
            var extra=view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.SelectMercyBeneficiaries)
                ??view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.SelectCombatStance)
                ??view.AvailableOptions.FirstOrDefault(c=>c.Kind==CommandKind.EndRegularTurn);
            Require(report,extra!=null,"One actual legal post-save choice is available");
            view.Execute(extra);await Frames(1);report.progressedRevision=view.Revision;
            byte[] progressed=codec.Encode(view.Snapshot);report.progressedSnapshotSha256=Hash(progressed);
            Require(report,view.Revision==report.savedRevision+1&&!progressed.SequenceEqual(saved),"One real control advances the saved encounter");
            report.popupCountBeforeLoad=world.CombatPopupCount;
            view.LoadEncounter();await Frames(2);report.restoredRevision=view.Revision;
            report.popupCountAfterLoad=world.CombatPopupCount;
            Require(report,report.popupCountAfterLoad==report.popupCountBeforeLoad,"Loading saved state emits no combat popup");
            byte[] restored=codec.Encode(view.Snapshot);report.restoredSnapshotSha256=Hash(restored);
            Require(report,view.Revision==report.savedRevision&&restored.SequenceEqual(saved),"Actual Load control restores exact saved native bytes");
            File.WriteAllBytes(Path.ChangeExtension(destination,"restored.ddsave"),restored);
            report.saveRestore="PASS: public UI Save and Load callbacks, one intervening native choice, exact snapshot bytes restored.";
            report.popupCountBeforeRestart=world.CombatPopupCount;
            view.RestartEncounter();await Frames(2);report.restartedRevision=view.Revision;
            report.popupCountAfterRestart=world.CombatPopupCount;
            Require(report,report.restartedRevision==1&&view.ActorCount==10&&view.Snapshot.MercyPending!=null,"Actual Restart control returns to the fresh native encounter");
            Require(report,report.popupCountAfterRestart==report.popupCountBeforeRestart,"Restarting the encounter emits no combat popup");
            report.leaveState="Fresh playable encounter left by the actual Restart control after combat and save/restore verification.";
            report.status="PASS";
        } catch(Exception error){report.error=error.ToString();}
        finally {
            if(saveTouched&&view!=null){
                try {
                    if(previousSave!=null){File.WriteAllBytes(view.SavePath,previousSave);
                        report.existingSaveRestored=File.ReadAllBytes(view.SavePath).SequenceEqual(previousSave);
                        Require(report,report.existingSaveRestored,"Pre-existing owner save restored exactly");}
                    else report.testSaveRetained=File.Exists(view.SavePath);
                    if(previousBackup!=null){File.WriteAllBytes(view.SavePath+".bak",previousBackup);
                        Require(report,File.ReadAllBytes(view.SavePath+".bak").SequenceEqual(previousBackup),"Pre-existing owner backup restored exactly");}
                }catch(Exception error){report.status="FAIL";report.error=(report.error??"")+"\nOwner save preservation: "+error;}
            }
            if(view!=null){if(onCommit!=null)view.CommandCommitted-=onCommit;if(onState!=null)view.StateCommitted-=onState;report.lastRevision=view.Revision;
                if(view.Snapshot!=null){report.lastRandom=view.Snapshot.RandomState;report.afterRows=Actors(view.Snapshot);}}
            if(automatic!=null){automatic.value=previousAutomatic;report.automaticEnemiesRestored=automatic.value==previousAutomatic;}
            report.lastFrame=Time.frameCount;report.finishedUtc=DateTime.UtcNow.ToString("o");
            report.scriptPath=Path.Combine(project,"AgentScripts","CampfirePlayProbe.cs");
            if(File.Exists(report.scriptPath))using(var sha=SHA256.Create())report.scriptSha256=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(report.scriptPath))).Replace("-","").ToLowerInvariant();
            report.checks=report.checkRows.ToArray();report.commands=report.commandRows.ToArray();
            report.before=report.beforeRows.ToArray();report.after=report.afterRows.ToArray();
            report.checkCount=report.checks.Length;report.commandCount=report.commands.Length;
            File.WriteAllText(destination,SerializeReport(report));
        }
        return report.status+" | "+destination+" | revision "+report.firstRevision+" -> "+report.lastRevision
            +" | frames "+report.firstFrame+" -> "+report.lastFrame+" | "+report.commandRows.Count+" commands, "+report.enemyCommands+" enemy";
    }
}
