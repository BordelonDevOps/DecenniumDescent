// Run via -batchmode -quit -executeMethod CampfirePartyHudProbe.Verify.
// Uses a transient, fresh HUD. No scene loads, saved games, Play Mode or forced rolls.
using System;
using System.Linq;
using System.Security.Cryptography;
using Decennium.Foundation;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;

public static class CampfirePartyHudProbe
{
    public static void Verify()=>Debug.Log(Run());
    public static string Run()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Edit Mode only.");
        var output=Path.GetFullPath("../artifacts/campfire-poison-ui/HUD_CHECK.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var lines=new List<string>();
        void Require(bool ok,string check){
            lines.Add((ok?"PASS ":"FAIL ")+check);
            File.WriteAllLines(output,lines);
            if(!ok)throw new InvalidOperationException(check);
        }
        var go=new GameObject("Transient party check"){hideFlags=HideFlags.HideAndDontSave};
        var settings=ScriptableObject.CreateInstance<PanelSettings>();
        var doc=go.AddComponent<UIDocument>();
        doc.panelSettings=settings;
        var v=go.AddComponent<CampfireAmbushView>();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        FieldInfo Field(string id)=>typeof(CampfireAmbushView).GetField(id,flags);
        void Call(string id,params object[] args)=>typeof(CampfireAmbushView).GetMethod(id,flags).Invoke(v,args);
        T Value<T>(string id)=>(T)Field(id).GetValue(v);
        void Ready(){
            Field("partyReady").SetValue(v,0f);
            Field("nextEnemy").SetValue(v,0f);
        }
        try {
            // This retained regression explicitly exercises the five-shot shield loadout.
            Field("session").SetValue(v,new CampfireSourceSession(approach:true,finish:true));
            Call("Initialize");
            var enemy=Value<Toggle>("automaticEnemies");
            var setup=Value<VisualElement>("partySetup");
            Require(v.Revision==0&&!v.AutoPartyEnabled&&enemy.value,"fresh start, Auto Party off and Auto enemies on");
            Require(Value<VisualElement>("poisonTray").Q<Button>("poison-skip")!=null,"opening Watch choice available before gear");
            Call("ToggleParty");
            Require(!v.AutoPartyEnabled&&setup.style.display==DisplayStyle.None&&v.Revision==0,"Auto Party cannot bypass poison setup");
            Call("DismissPoisonChoice");
            Require(!v.InputBusy&&v.Revision==0,"explicit skip consumes no time");
            enemy.SetValueWithoutNotify(false);
            Call("ToggleParty");
            Require(!v.AutoPartyEnabled&&setup.style.display==DisplayStyle.Flex,"equipment consent prompt before dispatch");
            Call("BeginParty",false,true);
            Ready();Call("TickParty");
            Require(v.AutoPartyEnabled&&!v.InputBusy&&v.Revision==0&&!enemy.value,"keep gear leaves time and enemy toggle unchanged");
            Call("ToggleParty");
            Require(!v.AutoPartyEnabled&&!enemy.value,"independent manual toggle");
            Call("ToggleParty");Call("BeginParty",true,false);
            Ready();Call("TickParty");
            var job=Value<Task>("pendingCommand");
            Require(job!=null&&v.InputBusy,"opt-in dispatches an actual preparation job");
            Call("TickParty");
            Require(ReferenceEquals(job,Value<Task>("pendingCommand")),"second tick cannot dispatch twice");
            if(!job.Wait(TimeSpan.FromSeconds(30)))throw new TimeoutException();
            Call("Update");
            Require(v.Revision==1&&v.AutoPartyEnabled&&!v.InputBusy,"first offered wait committed exactly once");
            Ready();Call("TickParty");
            var second=Value<Task>("pendingCommand");
            Require(second!=null&&v.InputBusy,"paid preparation request in flight");
            v.CancelPlayerIntent();
            Require(!v.AutoPartyEnabled&&!enemy.value,"takeover while busy leaves the enemy toggle alone");
            if(!second.Wait(TimeSpan.FromSeconds(30)))throw new TimeoutException();
            Call("Update");v.CancelPlayerIntent();
            Require(v.Revision==2&&!v.InputBusy&&!v.PreparationPlaybackActive,"takeover preserves paid action and ignores duplicate Esc in same frame");
            Ready();Call("Update");
            Require(v.Revision==2&&!v.AutoPartyEnabled&&!v.InputBusy,"no further dispatch after takeover");
            // Continue the same fresh encounter. Drive the real HUD worker and callbacks in
            // Edit Mode, omitting only wall-clock waits, movement visuals and camera effects.
            void Settle(long prior){
                var task=Value<Task>("pendingCommand");
                if(task!=null){
                    if(!task.Wait(TimeSpan.FromSeconds(60)))throw new TimeoutException();
                    Call("Update");
                }
                if(v.Revision!=prior+1||v.InputBusy)
                    throw new InvalidOperationException("No unique commit at "+prior+" / "+Value<Label>("feedback").text);
            }
            void Choose(CommandKind kind,bool east=false){
                long r=v.Revision;
                var choice=v.AvailableOptions.FirstOrDefault(c=>c.Kind==kind&&(!east||c.X==1&&c.Y==0));
                if(choice==null)throw new InvalidOperationException(kind+" unavailable at "+r);
                Call("ExecuteFromHud",choice,null);Settle(r);
            }
            void Tick(){
                long r=v.Revision;
                Ready();Call("Update");Settle(r);
            }
            Choose(CommandKind.AdvanceClock);
            enemy.SetValueWithoutNotify(true);
            Call("ToggleParty");
            Require(setup.style.display==DisplayStyle.Flex,"resuming after removal still asks before dropping the shield");
            Call("BeginParty",true,false);
            while(v.Revision<10){
                if(v.Snapshot.SourceApproach.PendingActivity!=null)Choose(CommandKind.AdvanceClock);
                else Tick();
            }
            Require(v.AutoPartyEnabled&&v.Snapshot.RepeatingCrossbows.Any(b=>b.LoadedBoltLots.Count==5),"Soldier prepared five actual bolts");
            Ready();Call("Update");
            Require(v.Revision==10&&!v.InputBusy,"campsite entry remains manual");
            v.SelectActor(CampfireSourceRosterContent.Paladin);
            Choose(CommandKind.BeginCampfireApproach);
            Tick();
            Require(v.SelectedActor==CampfireSourceRosterContent.Thief&&v.AvailableOptions.Any(c=>c.Kind==CommandKind.Hide)
                &&Value<VisualElement>("approachButtons").Query<Button>().ToList().Any(b=>b.text=="Hide"),"Thief selected with offered Hide and visible approach control");
            Tick();
            Require(v.Snapshot.SourceApproach.PendingActivity?.Command.Kind==CommandKind.Hide&&v.PreparationPlaybackActive,"native Hide in progress");
            Choose(CommandKind.AdvanceClock);
            Ready();Call("Update");
            Require(v.Revision==14&&v.AutoPartyEnabled&&!v.InputBusy&&Value<Label>("approachHint").text.StartsWith("Hide attempted"),"manual movement after one Hide attempt");
            string[] order={CampfireSourceRosterContent.Thief,CampfireSourceRosterContent.Cleric,
                CampfireSourceRosterContent.Soldier,CampfireSourceRosterContent.Paladin};
            for(int i=0;i<24&&v.Snapshot.Encounter==null;i++){
                v.SelectActor(order[i%4]);
                Choose(CommandKind.BeginWorldStep,true);
                while(v.Snapshot.Encounter==null&&v.Snapshot.WorldTraversals.Length>0)Choose(CommandKind.AdvanceClock);
            }
            Require(v.Revision==43&&v.AutoPartyEnabled&&v.Snapshot.Encounter!=null,"manual east approach to detection");
            while(v.AutoPartyEnabled&&v.Revision<550){
                Tick();
                if(v.Revision%50==0)File.AppendAllText(output,"progress "+v.Revision+"\n");
            }
            var session=Value<CampfireSourceSession>("session");
            Require(!v.AutoPartyEnabled&&v.Revision==530&&session.BattleOutcome=="Victory","HUD worker reaches Victory and disables automation");
            var root=doc.rootVisualElement;
            Require(root.Q<Button>("review-combat-log")!=null,"finished fight offers a combat review");
            Call("ToggleCombatLog");
            Call("SelectLogPage",true);
            var result=Value<VisualElement>("resultPanel");
            Require(v.CombatLogOpen&&result.ClassListContains("log-open")&&result.Q("campfire-journal")!=null,
                "review stays accessible after the combat HUD is dismissed");
            Call("CloseCombatLog");
            Require(!v.CombatLogOpen&&!result.ClassListContains("log-open")&&result.Q<Button>("result-restart")!=null,
                "closing review returns to the victory controls");
            using(var sha=SHA256.Create()){
                var hash=BitConverter.ToString(sha.ComputeHash(session.Save())).Replace("-","");
                Require(hash=="CB0F55342EDD2D4A16C27C6E65F1DE5349B3835DACBAE2760273E335D46CB273","same canonical terminal bytes as independent headless replay "+hash);
            }
            return output;
        }finally{
            var clone=Value<PanelSettings>("runtimePanelSettings");
            Field("runtimePanelSettings").SetValue(v,null);
            UnityEngine.Object.DestroyImmediate(go);
            if(clone!=null)UnityEngine.Object.DestroyImmediate(clone);
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
