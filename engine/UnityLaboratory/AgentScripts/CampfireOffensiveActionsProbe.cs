// Outside Assets. Root explicitly invokes Run in actual Editor Play Mode.
// Four genuine source128 offensive commands; controlled enemy turns deliberately end normally.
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

public static class CampfireOffensiveActionsProbe
{
    private sealed class Report
    {
        public string Status="FAIL",Error="",Started,Finished,ScriptPath,ScriptHash,StartingHash,StartingPath;
        public bool SaveRestored,BackupRestored,SceneRestored,AutomaticRestored;
        public readonly List<string> Checks=new List<string>(),Commands=new List<string>(),Cards=new List<string>(),Offenses=new List<string>(),GroundActions=new List<string>(),Sources=new List<string>();
    }
    private static readonly SnapshotCodec Codec=new SnapshotCodec();
    private static string Q(string v)
    {
        if(v==null)return "null";var b=new StringBuilder("\"");
        foreach(char c in v){if(c=='"')b.Append("\\\"");else if(c=='\\')b.Append("\\\\");else if(c<32||char.IsSurrogate(c))b.Append("\\u").Append(((int)c).ToString("x4"));else b.Append(c);}
        return b.Append('"').ToString();
    }
    private static string S(string k,string v)=>Q(k)+":"+Q(v);
    private static string N(string k,long v)=>Q(k)+":"+v.ToString(CultureInfo.InvariantCulture);
    private static string B(string k,bool v)=>Q(k)+":"+(v?"true":"false");
    private static string O(params string[] fields)=>"{"+string.Join(",",fields)+"}";
    private static string A(IEnumerable<string> rows)=>"["+string.Join(",",rows)+"]";
    private static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    private static void Check(Report r,bool value,string name)
    {r.Checks.Add(O(S("name",name),B("passed",value)));if(!value)throw new InvalidOperationException(name);}
    private static async Task Frames(int count)
    {int start=Time.frameCount;var timer=Stopwatch.StartNew();while(Time.frameCount-start<count){if(timer.ElapsedMilliseconds>5000)throw new TimeoutException("Play Mode frames did not advance.");await Task.Delay(20);}}
    private static Authority Grant(string actor)=>CampfireSourceScenario.Party.Contains(actor)?CampfireSourceScenario.PlayerAuthority():CampfireSourceScenario.EnemyAuthority();
    private static Command Submit(Report r,Simulation sim,string stage,CommandKind kind,string actor,string target="",int x=0,int y=0,
        CombatRequest combat=null,RangedRequest ranged=null,InventoryRequest inventory=null,MercySelectionRequest mercy=null)
    {
        var before=sim.Capture();var c=new Command("ui.offense.setup."+(before.Revision+1),actor,before.Revision,kind,target,x,y,
            combat:combat,ranged:ranged,inventory:inventory,mercySelection:mercy);
        var result=sim.Execute(Grant(actor),c);Check(r,result.Outcome==Outcome.Committed&&sim.Capture().Revision==before.Revision+1,
            stage+": genuine "+kind+" commits once ("+result.Code+")");
        r.Commands.Add(O(S("stage",stage),S("id",c.Id),S("actor",actor),S("kind",kind.ToString()),S("target",target),N("revision",before.Revision+1),N("x",x),N("y",y)));
        return c;
    }
    private static void Stance(Report r,Simulation sim,string stage)
    {
        var s=sim.Capture();if(s.MercyPending!=null) {
            Submit(r,sim,stage,CommandKind.SelectMercyBeneficiaries,s.MercyPending.SourceActorId,s.MercyPending.OfferId,mercy:new MercySelectionRequest(Array.Empty<string>()));s=sim.Capture();
        }
        if(!s.Stances.Any(x=>x.ActorId==s.Encounter.CurrentActor&&x.TurnOrdinal==s.Encounter.TurnOrdinal))
            Submit(r,sim,stage,CommandKind.SelectCombatStance,s.Encounter.CurrentActor,combat:new CombatRequest(s.Encounter.CurrentTurnId,stance:(int)CombatStance.Aggressive));
    }
    private static void Advance(Report r,Simulation sim,string actor,bool next=false)
    {
        int n=0;while(next||sim.Capture().Encounter.CurrentActor!=actor){
            Stance(r,sim,"controlled turn continuation");var s=sim.Capture();
            Submit(r,sim,"controlled turn continuation",CommandKind.EndRegularTurn,s.Encounter.CurrentActor,s.Encounter.CurrentTurnId);
            next=false;Check(r,++n<=10,"Advance stays within one actual roster cycle");
        }
        Stance(r,sim,"current actor stance");
    }
    private static void Move(Report r,Simulation sim,int x,int y)
    {var s=sim.Capture();Submit(r,sim,"lawful positioning",CommandKind.TacticalStep,s.Encounter.CurrentActor,s.Encounter.CurrentTurnId,x,y);}
    private static Simulation Fresh(Report r)
    {
        // Match the actual View loader's source fingerprint. Hits and misses remain native outcomes.
        var policy=CampfireSourceScenario.CreateRepositionPolicy(1);var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory);
        Submit(r,sim,"fresh source128 entry",CommandKind.BeginFixedEncounter,CampfireSourceRosterContent.Paladin);Stance(r,sim,"initial stance");return sim;
    }
    private static byte[] Prepare(Report r,string actor)
    {
        var sim=Fresh(r);string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric,soldier=CampfireSourceRosterContent.Soldier;
        if(actor==paladin){Move(r,sim,1,1);Move(r,sim,1,2);}
        else if(actor==cleric){
            Advance(r,sim,cleric);Submit(r,sim,"draw actual mace",CommandKind.HandleMeleeWeapon,cleric,cleric+".mace.1",inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Retrieve));
            Check(r,!sim.Capture().WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent,"Mace first handling leaves attack Action available");Move(r,sim,1,1);
        }
        else if(actor==soldier){
            Advance(r,sim,soldier);Submit(r,sim,"paid shield doff",CommandKind.DoffPortableShield,soldier,soldier+".shield.1");
            Check(r,sim.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,"Soldier shield doff really spent Action");
            Submit(r,sim,"drop actual shield",CommandKind.HandlePortableEquipment,soldier,soldier+".shield.1",inventory:new InventoryRequest(new RuleQuantity(1),handling:HandlingKind.Drop));
            Advance(r,sim,soldier,true);var s=sim.Capture();var bow=s.RepeatingCrossbows.Single();var ammo=s.AmmunitionLots.Single();
            Submit(r,sim,"paid actual reload",CommandKind.ReloadRepeatingCrossbow,soldier,ranged:new RangedRequest(s.Encounter.CurrentTurnId,bow.Id,ammo.Id,5));
            Check(r,sim.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent&&sim.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==5,
                "Reload spent Action and loaded five actual bolts");Advance(r,sim,soldier,true);
        }
        else {
            // Actual Paladin threatens E06; it is not a fabricated ally/Sneak condition.
            Move(r,sim,1,1);Move(r,sim,1,2);Advance(r,sim,actor);Move(r,sim,3,1);
        }
        byte[] bytes=Codec.Encode(sim.Capture());var restored=new CampfireSourceSession(saved:bytes);
        Check(r,restored.Save().SequenceEqual(bytes),actor+": prepared history strictly restores byte-for-byte");return bytes;
    }
    private static void Cards(Report r)
    {
        var session=new CampfireSourceSession();byte[] before=session.Save();
        foreach(string actor in CampfireSourceScenario.Party){
            var cards=session.ActionCards(actor);var options=session.Options(actor);
            Check(r,cards.Any(x=>x.Kind==CommandKind.AttackMeleeWeapon),actor+": supported weapon card persists before admission");
            foreach(var c in cards){
                Check(r,c.AvailableCommands.Select(x=>x.Id).SequenceEqual(options.Where(x=>x.Kind==c.Kind).Select(x=>x.Id)),actor+": card variants equal native options for "+c.Kind);
                Check(r,c.Available||!string.IsNullOrEmpty(c.BlockedReason),actor+": disabled card has an actual explanation for "+c.Kind);
                r.Cards.Add(O(S("actor",actor),S("kind",c.Kind.ToString()),B("available",c.Available),N("choices",c.AvailableCommands.Count),S("reason",c.BlockedReason),S("nativeReason",c.NativeReason),S("equipment",c.EquipmentGuidance)));
            }
        }
        var soldier=session.ActionCards(CampfireSourceRosterContent.Soldier);
        foreach(var kind in new[]{CommandKind.ReloadRepeatingCrossbow,CommandKind.AttackRepeatingCrossbow,CommandKind.SniperShot,CommandKind.WarningShot,CommandKind.CoveringFire,CommandKind.DesignateOverwatch})
            Check(r,soldier.Any(x=>x.Kind==kind&&!x.Available),"Fresh off-turn unloaded Soldier retains disabled "+kind);
        Check(r,session.Save().SequenceEqual(before),"All supported-card and native-option reads preserve exact native bytes");
        var restored=new CampfireSourceSession(saved:before);
        foreach(string actor in CampfireSourceScenario.Party)
            Check(r,session.ActionCards(actor).Select(x=>x.Kind).SequenceEqual(restored.ActionCards(actor).Select(x=>x.Kind)),actor+": stable supported cards survive strict save/restore");
    }
    private static async Task Attack(Report r,CampfireAmbushView view,string actor,CommandKind kind,string stem)
    {
        byte[] checkpoint=Prepare(r,actor);string beforePath=stem+"."+actor+".before.ddsave";File.WriteAllBytes(beforePath,checkpoint);
        new FileSaveStore().Save(view.SavePath,Codec.Decode(checkpoint));view.LoadEncounter();await Frames(2);view.SelectActor(actor);
        Check(r,Codec.Encode(view.Snapshot).SequenceEqual(checkpoint),actor+": actual View loaded genuine prepared state");
        var expected=new CampfireSourceSession(saved:checkpoint);string target=CampfireSourceScenario.Enemies[5];
        var ui=view.GetComponent<UIDocument>().rootVisualElement;
        Check(r,ui.Q<Button>("ability-"+kind)!=null,actor+": rendered supported offensive card exists");
        Check(r,view.AvailableOptions.Any(x=>x.Kind==kind&&x.Target==target),actor+": actual native attack option exists");
        if(actor==CampfireSourceRosterContent.Soldier)
            foreach(var other in new[]{CommandKind.AttackRepeatingCrossbow,CommandKind.SniperShot,CommandKind.WarningShot,CommandKind.CoveringFire})
                Check(r,view.AvailableOptions.Any(x=>x.Kind==other),"Readied Soldier has admitted "+other);
        var body=view.Snapshot.Actors.Single(x=>x.Id==target);var committed=new List<Command>();Action<Command> listener=c=>committed.Add(c);view.CommandCommitted+=listener;
        try {
            view.ShowAbilityActions(kind);view.PreviewAbilityTarget(target,body.X,body.Y);
            Check(r,view.IsTargeting&&view.TargetingKind==kind&&view.AimIsValid,actor+": actual targeting mode recognizes valid target");
            Check(r,Codec.Encode(view.Snapshot).SequenceEqual(checkpoint),actor+": ability selection and target preview spend nothing and draw no RNG");
            long revision=view.Snapshot.Revision,hp=view.Snapshot.Lives.Single(x=>x.ActorId==target).Hp;
            Check(r,view.ConfirmAbilityTarget(),actor+": public View targeting confirmation accepted current option");await Frames(1);
            Check(r,committed.Count==1&&view.Snapshot.Revision==revision+1,actor+": targeting confirmation produces exactly one native command");
            var attack=committed[0];Check(r,attack.Kind==kind&&attack.Actor==actor&&attack.Target==target,actor+": submitted command has exact intended kind/actor/target");
            var expectedResult=expected.SubmitPlayer(attack);Check(r,expectedResult.Outcome==Outcome.Committed,actor+": same command commits in separately restored native host");
            Check(r,expected.Save().SequenceEqual(Codec.Encode(view.Snapshot)),actor+": actual targeting bytes equal same-command native execution");
            if(actor==CampfireSourceRosterContent.Paladin&&view.Snapshot.SourceSmite?.PendingHit!=null){
                var decline=view.AvailableOptions.First(c=>c.Kind==CommandKind.ResolveMercifulSmite&&c.MercifulSmite.Declined);
                view.Execute(decline);await Frames(1);Check(r,expected.SubmitPlayer(decline).Outcome==Outcome.Committed,"Paladin actual Smite decline resolves weapon damage once");
            }
            var after=view.Snapshot;Check(r,after.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent,actor+": real attack spends Action");
            var roll=kind==CommandKind.SniperShot?after.RangedAttacks.Last().Attack:after.MeleeAttacks.Last().Attack;
            var planned=PlaytestDice.RollD20(Codec.Decode(checkpoint).RandomState);
            Check(r,roll.First==planned.First&&roll.RandomBefore==Codec.Decode(checkpoint).RandomState,actor+": actual retained attack uses the checkpoint's native RNG");
            long afterHp=after.Lives.Single(x=>x.ActorId==target).Hp;
            Check(r,roll.Hit?afterHp<hp:afterHp==hp,actor+": actual native hit or miss has matching HP outcome");
            if(!roll.Hit){
                var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
                Check(r,world!=null&&world.CombatPopupHistory.Any(x=>x.Revision==after.Revision&&x.TargetId==target&&x.Metric=="MISS"),actor+": actual miss produces MISS feedback on the target");
            }
            if(actor==CampfireSourceRosterContent.Thief){
                Check(r,attack.Combat.WeaponAbility==CharacterAbility.Dexterity,"Thief targeting uses displayed DEX finesse variant");
                if(roll.Hit)Check(r,after.MeleeAttacks.Last().Damage.Provenance.Groups.Any(x=>x.SourceId=="thief.engine.sneak-attack"),"Thief actual allied threat produces native Sneak Attack dice");
            }
            if(actor==CampfireSourceRosterContent.Soldier)
                Check(r,after.RepeatingCrossbows.Single().LoadedBoltLots.Count==4&&!after.BonusActions.Single(x=>x.ActorId==actor).Available,
                    "Soldier actual Sniper spends one loaded bolt and Bonus Action");
            byte[] result=Codec.Encode(after);Check(r,result.SequenceEqual(expected.Save()),actor+": complete resolved attack equals native expected bytes");
            Check(r,new CampfireSourceSession(saved:result).Save().SequenceEqual(result),actor+": resolved offense strictly restores");
            string afterPath=stem+"."+actor+".after.ddsave";File.WriteAllBytes(afterPath,result);
            r.Offenses.Add(O(S("actor",actor),S("kind",kind.ToString()),S("target",target),S("actualCommandId",attack.Id),S("interaction","Public View ability/preview/confirm API, not mouse input"),N("confirmCommits",1),N("totalViewCommits",committed.Count),N("beforeRevision",revision),N("afterRevision",after.Revision),B("hit",roll.Hit),N("natural",roll.Selected),N("modifier",roll.Modifier),N("armorClass",roll.ArmorClass),N("hpBefore",hp),N("hpAfter",afterHp),S("beforePath",beforePath),S("beforeSha256",Hash(checkpoint)),S("afterPath",afterPath),S("afterSha256",Hash(result))));
        } finally {view.CommandCommitted-=listener;view.CancelNavigation();}
    }
    private static async Task Consecrate(Report r,CampfireAmbushView view,string stem)
    {
        string actor=CampfireSourceRosterContent.Cleric;byte[] checkpoint=Prepare(r,actor);
        new FileSaveStore().Save(view.SavePath,Codec.Decode(checkpoint));view.LoadEncounter();await Frames(2);view.SelectActor(actor);
        var expected=new CampfireSourceSession(saved:checkpoint);var option=view.AvailableOptions.First(c=>c.Kind==CommandKind.UseConsecrate);
        var request=option.GetConsecrateRequest();int rp=view.Snapshot.ResonancePools.Single(x=>x.ActorId==actor).Current;
        var committed=new List<Command>();Action<Command> listener=c=>committed.Add(c);view.CommandCommitted+=listener;
        try {
            view.ShowAbilityActions(CommandKind.UseConsecrate);view.PreviewAbilityTarget(null,request.X,request.Y);
            Check(r,view.IsGroundTargeting&&view.AimIsValid,"Consecrate uses admitted native ground target");
            Check(r,Codec.Encode(view.Snapshot).SequenceEqual(checkpoint),"Consecrate ground preview spends nothing");
            Check(r,view.ConfirmAbilityTarget(),"Consecrate ground confirmation is accepted");await Frames(1);
            Check(r,committed.Count==1&&committed[0].Id==option.Id,"Consecrate submits exactly the selected native ground command");
            Check(r,expected.SubmitPlayer(committed[0]).Outcome==Outcome.Committed,"Consecrate same-command native execution commits");
            var after=view.Snapshot;byte[] bytes=Codec.Encode(after);
            Check(r,after.WorldIntervals.Single(x=>x.ActorId==actor).ActionSpent&&after.ResonancePools.Single(x=>x.ActorId==actor).Current==rp-2,"Consecrate spends its native Action and 2 RP");
            Check(r,after.SourceConsecration.Zones.Any(x=>x.CommandId==option.Id&&x.X==request.X&&x.Y==request.Y),"Consecrate retains the actual selected zone center");
            Check(r,bytes.SequenceEqual(expected.Save())&&new CampfireSourceSession(saved:bytes).Save().SequenceEqual(bytes),"Consecrate exact outcome equals native execution and strictly restores");
            string beforePath=stem+".consecrate.before.ddsave",afterPath=stem+".consecrate.after.ddsave";
            File.WriteAllBytes(beforePath,checkpoint);File.WriteAllBytes(afterPath,bytes);
            r.GroundActions.Add(O(S("kind",option.Kind.ToString()),S("commandId",option.Id),N("x",request.X),N("y",request.Y),N("rpBefore",rp),N("rpAfter",rp-2),S("beforePath",beforePath),S("beforeSha256",Hash(checkpoint)),S("afterPath",afterPath),S("afterSha256",Hash(bytes))));
        } finally {view.CommandCommitted-=listener;view.CancelNavigation();}
    }
    private static void RestoreFile(string path,byte[] bytes)
    {if(bytes==null){if(File.Exists(path))File.Delete(path);}else File.WriteAllBytes(path,bytes);}
    public static async Task<string> Run()
    {
        var r=new Report{Started=DateTime.UtcNow.ToString("O")};string project=Directory.GetParent(Application.dataPath).FullName;
        string directory=Path.Combine(Directory.GetParent(project).FullName,"artifacts","campfire-playable");Directory.CreateDirectory(directory);
        string stem=Path.Combine(directory,"offensive-actions-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")),output=stem+".json";
        CampfireAmbushView view=null;Toggle automatic=null;bool oldAutomatic=false,captured=false;byte[] starting=null,save=null,backup=null;string selected=null;
        try {
            Check(r,Application.isPlaying,"Actual Editor Play Mode is running");view=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();Check(r,view!=null,"Actual scene View exists");await Frames(2);
            automatic=view.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>(className:"enemy-toggle");Check(r,automatic!=null,"Actual enemy automation toggle exists");
            oldAutomatic=automatic.value;automatic.value=false;view.CancelNavigation();starting=Codec.Encode(view.Snapshot);selected=view.SelectedActor;
            save=File.Exists(view.SavePath)?File.ReadAllBytes(view.SavePath):null;backup=File.Exists(view.SavePath+".bak")?File.ReadAllBytes(view.SavePath+".bak"):null;captured=true;
            r.StartingHash=Hash(starting);r.StartingPath=stem+".starting.ddsave";File.WriteAllBytes(r.StartingPath,starting);
            r.ScriptPath=Path.Combine(project,"AgentScripts","CampfireOffensiveActionsProbe.cs");r.ScriptHash=Hash(File.ReadAllBytes(r.ScriptPath));
            foreach(string f in new[]{"CampfireSourceSession.cs","CampfireActionPresentationCatalog.cs"}) {
                string path=Path.Combine(Directory.GetParent(project).FullName,"com.decennium.foundation","Laboratory","Model",f);r.Sources.Add(O(S("path",path),S("sha256",Hash(File.ReadAllBytes(path)))));
            }
            foreach(string f in new[]{"CampfireAmbushView.cs","CampfireAbilityTargeting.cs"}) {
                string path=Path.Combine(Directory.GetParent(project).FullName,"com.decennium.foundation","Laboratory","Unity",f);r.Sources.Add(O(S("path",path),S("sha256",Hash(File.ReadAllBytes(path)))));
            }
            Cards(r);
            foreach(string actor in CampfireSourceScenario.Party)
                await Attack(r,view,actor,actor==CampfireSourceRosterContent.Soldier?CommandKind.SniperShot:CommandKind.AttackMeleeWeapon,stem);
            await Consecrate(r,view,stem);
            r.Status="PASS";
        } catch(Exception error){r.Error=error.ToString();r.Status="FAIL";}
        finally {
            try {
                if(captured){
                    try {
                        new FileSaveStore().Save(view.SavePath,Codec.Decode(starting));view.LoadEncounter();view.SelectActor(selected);await Frames(2);
                        r.SceneRestored=Codec.Encode(view.Snapshot).SequenceEqual(starting);Check(r,r.SceneRestored,"Starting actual scene native bytes restored");
                    } finally {
                        // File preservation must run even if scene replacement itself fails.
                        RestoreFile(view.SavePath,save);RestoreFile(view.SavePath+".bak",backup);
                        r.SaveRestored=save==null?!File.Exists(view.SavePath):File.ReadAllBytes(view.SavePath).SequenceEqual(save);
                        r.BackupRestored=backup==null?!File.Exists(view.SavePath+".bak"):File.ReadAllBytes(view.SavePath+".bak").SequenceEqual(backup);
                        Check(r,r.SaveRestored&&r.BackupRestored,"Owner save and backup bytes/absence preserved");
                    }
                }
            }catch(Exception error){r.Status="FAIL";r.Error+="\nRESTORE: "+error;}
            finally {if(automatic!=null){automatic.value=oldAutomatic;r.AutomaticRestored=automatic.value==oldAutomatic;}}
            r.Finished=DateTime.UtcNow.ToString("O");
            File.WriteAllText(output,O(S("status",r.Status),S("startedUtc",r.Started),S("finishedUtc",r.Finished),S("error",r.Error),S("scriptPath",r.ScriptPath),S("scriptSha256",r.ScriptHash),S("startingNativePath",r.StartingPath),S("startingNativeSha256",r.StartingHash),S("scope","Actual Editor controls through public View APIs; lawful native setup with controlled enemy stance/end turns. No synthetic snapshot edits, mouse-input claim, new mechanic or whole-fight acceptance."),B("ownerSaveRestored",r.SaveRestored),B("ownerBackupRestored",r.BackupRestored),B("startingSceneRestored",r.SceneRestored),B("automaticRestored",r.AutomaticRestored),"\"checks\":"+A(r.Checks),"\"setupCommands\":"+A(r.Commands),"\"cards\":"+A(r.Cards),"\"offenses\":"+A(r.Offenses),"\"groundActions\":"+A(r.GroundActions),"\"sourceFiles\":"+A(r.Sources)),new UTF8Encoding(false));
        }
        return r.Status+" | "+output+" | "+r.Checks.Count+" checks | "+r.Offenses.Count+" genuine offensive actions | "+r.GroundActions.Count+" Consecrate";
    }
}
