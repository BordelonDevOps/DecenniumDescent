// Presentation validation over fresh and retained genuine native histories; no pointer-input claim.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;
public static class CampfireRedesignProbe
{
    static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly SnapshotCodec Codec=new SnapshotCodec();
    [Serializable] public class Report {public string status="FAIL",error,output,scope="Rendered UI and view API over genuine saves; no physical pointer-input claim.";public bool restored;public List<string> checks=new List<string>();}
    static FieldInfo Field(string name)=>typeof(CampfireAmbushView).GetField(name,F);
    static async Task Frames(){int start=Time.frameCount;DateTime end=DateTime.UtcNow.AddSeconds(8);while(Time.frameCount-start<5){if(DateTime.UtcNow>end)throw new TimeoutException("Frame pump stalled");await Task.Delay(25);}}
    static void Check(Report r,bool ok,string label){if(!ok)throw new InvalidOperationException(label);r.checks.Add(label);}
    static void Install(CampfireAmbushView v,CampfireSourceSession s,string actor){v.CancelNavigation();Field("session").SetValue(v,s);Field("selected").SetValue(v,actor);typeof(CampfireAmbushView).GetMethod("Refresh",F).Invoke(v,new object[]{false});(Field("StateReplaced").GetValue(v) as Action<Snapshot>)?.Invoke(v.Snapshot);}
    static async Task Capture(string path){ScreenCapture.CaptureScreenshot(path);await Frames();if(!File.Exists(path))throw new IOException("Missing capture");}
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var v=UnityEngine.Object.FindFirstObjectByType<CampfireAmbushView>();var world=UnityEngine.Object.FindFirstObjectByType<CampfireTacticalWorld>();
        bool oldInput=world.enabled;
        var root=v.GetComponent<UIDocument>().rootVisualElement;var automatic=root.Q<Toggle>(className:"enemy-toggle");bool oldAuto=automatic.value;
        var original=(CampfireSourceSession)Field("session").GetValue(v);string selected=v.SelectedActor;var before=Codec.Encode(v.Snapshot);
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-approach/redesign-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));Directory.CreateDirectory(dir);var r=new Report{output=dir};
        try {
            automatic.SetValueWithoutNotify(false);Install(v,new CampfireSourceSession(approach:true),CampfireSourceRosterContent.Paladin);await Frames();
            await Capture(Path.Combine(dir,"00-warmup.png"));await Capture(Path.Combine(dir,"01-campfire-preparation.png"));
            Check(r,root.Query<Button>(className:"party-card").ToList().Count==4,"Four portrait selection cards");
            Check(r,CampfireSourceScenario.Enemies.All(id=>!CampfireTacticalWorld.CanDisplayActor(v.Snapshot,id)),"Concealed approach does not expose enemies");
            var untouched=Codec.Encode(v.Snapshot);Check(r,!v.BeginPrimaryAttackTarget(CampfireSourceScenario.Enemies[0]),"Direct attack rejects unseen enemy");
            Check(r,untouched.SequenceEqual(Codec.Encode(v.Snapshot)),"Rejected hidden target spends no state or RNG");
            foreach(string actor in CampfireSourceScenario.Party){
                v.SelectActor(actor);await Frames();var buttons=root.Query<Button>(className:"ability-button").ToList();
                Check(r,buttons.All(b=>b.worldBound.width>=38&&b.worldBound.height>=38),actor+" ability hit areas remain usable");
                Check(r,buttons.All(b=>b.worldBound.yMax<=root.worldBound.yMax+1),actor+" abilities fit screen height");
            }
            v.SelectActor(CampfireSourceRosterContent.Soldier);v.ShowAbilityActions(CommandKind.ReloadRepeatingCrossbow);await Frames();
            Check(r,root.Q<Button>("soldier-reload-button").resolvedStyle.display==DisplayStyle.Flex,"Soldier reload remains visible");
            await Capture(Path.Combine(dir,"02-reload-context.png"));
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-approach/focused/run-20261212T231935290Z-768382fe/campfire_approach_target_pending_opening/approach-opening-before-smite.ddsave"));
            if(!File.Exists(path))path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../docs/unity/evidence/2026-12-12-campfire-approach/headless-opening/approach-opening-before-smite.ddsave"));
            Install(v,new CampfireSourceSession(saved:File.ReadAllBytes(path)),CampfireSourceRosterContent.Cleric);await Frames();
            var smite=v.AvailableOptions.First(c=>c.Kind==CommandKind.UseDivineSmite);var foe=v.Snapshot.Actors.Single(a=>a.Id==smite.Target);
            var routeStart=Codec.Encode(v.Snapshot);long oldSteps=world.Navigation.SubmittedSteps;
            var continuation=new CampfireSourceSession(saved:File.ReadAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath,"../../artifacts/campfire-approach/focused/run-20261212T231935290Z-768382fe/saves/approach-opening-full-round.ddsave"))));
            var stance=continuation.Options(CampfireSourceRosterContent.Cleric).FirstOrDefault(c=>c.Kind==CommandKind.SelectCombatStance&&c.Combat.Stance==(int)CombatStance.Aggressive);
            if(stance!=null)Check(r,continuation.SubmitPlayer(stance).Outcome==Outcome.Committed,"Continuation chooses actual stance");
            var draw=continuation.Options(CampfireSourceRosterContent.Cleric).First(c=>c.Kind==CommandKind.HandleMeleeWeapon&&c.Inventory.Handling==HandlingKind.Retrieve);
            Check(r,continuation.SubmitPlayer(draw).Outcome==Outcome.Committed,"Continuation draws actual carried weapon");
            Install(v,continuation,CampfireSourceRosterContent.Cleric);await Frames();
            Check(r,v.AvailableOptions.Any(c=>c.Kind==CommandKind.UseDivineSmite),"Comparison state actually offers Smite");
            Check(r,v.BeginPrimaryAttackTarget(foe.Id)&&v.TargetingKind==CommandKind.AttackMeleeWeapon,"Cleric basic click selects held melee weapon");
            Check(r,!v.AimIsValid&&v.AimCanAttemptApproach,"Distant melee remains an approach while Smite is available");
            v.PrepareTargetedApproach(foe.Id);world.Navigation.ApproachTarget(foe.Id);
            for(int wait=0;wait<60&&world.Navigation.SubmittedSteps==oldSteps&&world.Navigation.Active;wait++)await Frames();
            Check(r,world.Navigation.SubmittedSteps>oldSteps,"Available Smite does not prematurely finish queued melee movement");
            Install(v,new CampfireSourceSession(saved:routeStart),CampfireSourceRosterContent.Cleric);await Frames();
            world.enabled=false;
            var preAim=Codec.Encode(v.Snapshot);v.ShowAbilityActions(CommandKind.UseDivineSmite);v.PreviewAbilityTarget(foe.Id,foe.X,foe.Y);await Frames();
            Check(r,v.AimIsValid,"Genuine Smite target is directly aimable");Check(r,preAim.SequenceEqual(Codec.Encode(v.Snapshot)),"Target preview remains read-only");
            await Capture(Path.Combine(dir,"03-combat-targeting.png"));
            world.enabled=true;
            long revision=v.Revision;Check(r,v.ConfirmAbilityTarget(),"Target confirmation submits admitted command");await Frames();
            Check(r,v.Revision==revision+1,"Smite commits once through redesigned HUD");await Capture(Path.Combine(dir,"04-combat-feedback.png"));
            r.status="PASS";Debug.Log("Campfire redesign presentation checks PASS: "+r.checks.Count);
        }catch(Exception e){r.error=e.ToString();}
        finally {world.enabled=oldInput;Install(v,original,selected);automatic.SetValueWithoutNotify(oldAuto);r.restored=before.SequenceEqual(Codec.Encode(v.Snapshot));if(!r.restored)r.status="FAIL";File.WriteAllText(Path.Combine(dir,"report.json"),JsonUtility.ToJson(r,true));}
        if(r.status!="PASS")throw new InvalidOperationException(dir+" | "+r.error);return dir+" | PASS "+r.checks.Count+" checks";
    }
}
