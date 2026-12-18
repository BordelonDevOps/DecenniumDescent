#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// Graphics-enabled Editor. Use Check-CampfireCommander.ps1 to create fresh checkpoints only.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Roster = Decennium.Foundation.Laboratory.CampfireSourceRosterContent;

public static class CampfireSoldierHudProbe
{
    public static void Verify()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use a batch Editor.");
        var folder = Path.GetFullPath("../artifacts/campfire-commander");
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "HUD_SOLDIER.txt")) { AutoFlush = true };
        foreach (string test in new[] { "pending", "assessment", "suppression", "ready", "threat", "limit" })
            Run(test, folder, log);
    }

    private static void Run(string test, string folder, TextWriter log)
    {
        string file = test == "assessment" || test == "suppression" ? "ready" : test;
        var session = new CampfireSourceSession(saved: File.ReadAllBytes(Path.Combine(folder, "inputs", file + ".bin")));
        var go = new GameObject("Opening test") { hideFlags = HideFlags.HideAndDontSave };
        var doc = go.AddComponent<UIDocument>();
        var settings = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/DecenniumTestOnly/Campfire3DPanel.asset"));
        doc.panelSettings = settings;
        var view = go.AddComponent<CampfireAmbushView>();
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo Field(string id) => typeof(CampfireAmbushView).GetField(id, flags);
        T Get<T>(string id) => (T)Field(id).GetValue(view);
        object Call(string id) => typeof(CampfireAmbushView).GetMethod(id, flags).Invoke(view, null);
        var invoke = typeof(Clickable).GetMethod("Invoke", flags | BindingFlags.Public, null, new[] {typeof(EventBase)}, null);
        void Check(bool ok, string message)
        {
            log.WriteLine((ok ? "PASS " : "FAIL ") + test + " r" + view.Revision + " " + message);
            if (!ok) throw new InvalidOperationException(message);
        }
        void Press(string id)
        {
            var root = doc.rootVisualElement;
            var b = root.Q<Button>(id) ?? root.Query<Button>().ToList().FirstOrDefault(x => x.text == id);
            if (b == null || !b.enabledInHierarchy || b.style.display == DisplayStyle.None)
                throw new InvalidOperationException("Unavailable " + id + " at r" + view.Revision);
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = b;
            invoke.Invoke(b.clickable, new object[] { evt });
        }
        void Dispatch(Action submit)
        {
            long revision = view.Revision;
            submit();
            var task = Get<Task>("pendingCommand");
            if (task != null)
            {
                if (!task.Wait(TimeSpan.FromSeconds(45))) throw new TimeoutException();
                Call("Update");
            }
            if (view.InputBusy || view.Revision != revision + 1)
                throw new InvalidOperationException("Expected one commit at " + revision + " " + Get<Label>("feedback").text);
        }
        void Aim(string id)
        {
            var body = view.Snapshot.Actors.Single(x => x.Id == id);
            view.HoverTarget(id);
            view.PreviewAbilityTarget(id, body.X, body.Y);
        }
        void Capture(string tag)
        {
            foreach (var width in new[] { 1024, 1600 })
                CampfireOffscreen.Capture(doc, Path.Combine(folder, tag + width + ".png"), width, width == 1024 ? 640 : 900);
        }
        int Bolts() => view.Snapshot.RepeatingCrossbows.Single(b => b.OwnerId == Roster.Soldier).LoadedBoltLots.Count;
        long Hp(string id) => view.Snapshot.Lives.Single(x => x.ActorId == id).Hp;
        const string first = "camp.deep-dwarf.01", third = "camp.deep-dwarf.03";
        try
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss");
            if (!sheet) throw new InvalidOperationException("No Campfire stylesheet");
            view.Configure(sheet, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            Field("session").SetValue(view, session);
            Call("Initialize");
            var ui=doc.rootVisualElement;
            if(test=="limit"){
                var original=File.ReadAllBytes(Path.Combine(folder,"inputs","limit.bin"));
                var title=ui.Q<Label>(className:"result-title");
                Check(view.Revision==640 && session.HistoryLimitReached && view.TurnLimitPaused && !view.BattleFinished
                    && title?.text=="Turn limit reached — Encounter unresolved." && !Get<Toggle>("automaticEnemies").value
                    && ui.Q<Button>("limit-save")?.enabledInHierarchy==true,"unresolved history limit with Save");
                Call("Update");
                Check(!view.InputBusy && original.SequenceEqual(session.Save()),"no dispatch or state change");
                Capture("historyLimit");
                Press("result-restart");
                Check(view.Revision==0 && !view.TurnLimitPaused && !view.AutoPartyEnabled && Get<Toggle>("automaticEnemies").value
                    && CampfireCommanderProfile.IsSelected(view.Snapshot),"fresh c1 restart without a player save");
                return;
            }
            view.SelectActor(Roster.Soldier);
            Check(CampfireCommanderProfile.IsSelected(view.Snapshot) && !view.AutoPartyEnabled, "manual Soldier");
            if (test == "assessment" || test == "suppression"){
                CampfireCommanderProbe.Check(view,ui,test=="assessment");
                Check(true,"Commander buttons, targeting, cancellation, commit and result");
                Press("open-combat-log");
                Check(Get<Label>("journal").text.Contains(test=="assessment"?"Tactical Assessment":"DEX DC 13"),"full log");
                Capture(test+"Log");
                return;
            }
            bool threat = test=="threat";
            var target=threat?third:first;
            long hpBefore=Hp(target);
            int startingBolts=Bolts();
            var bytes=session.Save();
            var forecast=threat?"56.25%":"75%";
            if(test=="pending"){
                Check(ui.Query<Label>(className:"opening-odds").ToList().Any(l=>l.text.Contains(forecast)), "before confirm opening");
                Dispatch(()=>Press("Confirm opening"));
            }else{
                var method=typeof(CampfireAmbushView).GetMethod("PreviewPrimaryWeapon",flags);
                object[] args={target,false,""};
                Check((bool)method.Invoke(view,args)&&((string)args[2]).Contains(forecast),"primary mouseover");
                Press("ability-SniperShot");
                Aim(target);
                Check(view.AimIsValid && view.TargetingPointerHint.Contains(forecast)
                    && Get<Label>("targetingHint").text.Contains(threat?"Disadvantage":"Normal")
                    && bytes.SequenceEqual(session.Save()),"hover without payment");
                if(threat)Check(view.TargetingPointerHint.Contains("5 ft"),"visible threat explained");
                Capture(test+"Aim");
                Dispatch(()=>view.ConfirmAbilityTarget());
            }
            var shot=view.Snapshot.RangedAttacks.Last();
            var roll=shot.Attack;
            Press("open-combat-log");
            var text=Get<Label>("journal").text;
            Check(text.Contains("Sniper Shot")&&text.Contains("d20")&&text.Contains(roll.First.ToString())&&
                text.Contains("+5 = "+(roll.Selected+roll.Modifier))&&Bolts()==startingBolts-1,"actual dice, selected roll, modifier and one bolt");
            if(threat)Check(text.Contains("2, 3")&&text.Contains("MISS")&&Hp(third)==hpBefore,"both rolls and miss");
            else Check(text.Contains("1d12 [11]")&&text.Contains("+3 DEX")&&text.Contains("+2 bolt")&&
                    text.Contains("+2 stance")&&text.Contains("18 piercing")&&Hp(first)==hpBefore-18,"damage and target HP");
            Capture(test+"Log");
            Press("close-combat-log");
            Check(ui.Q("campfire-journal").style.display==DisplayStyle.None,"close log");
        }
        finally
        {
            var clone = Get<PanelSettings>("runtimePanelSettings");
            Field("runtimePanelSettings").SetValue(view, null);
            UnityEngine.Object.DestroyImmediate(go);
            if (clone) UnityEngine.Object.DestroyImmediate(clone);
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
#endif
