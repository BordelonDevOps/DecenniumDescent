#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// -batchmode -quit -executeMethod CampfireStanceProbe.Verify (graphics required).
// Edit Mode only. No scene, save slot, forced rolls, or player preferences.
using System;
using System.Collections.Generic;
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

public static class CampfireStanceProbe
{
    public static void Verify() => Run(false);
    public static void VerifyTen() => Run(true);
    // First generate capacity-test/capacity.ddsave using Check-CampfireScouted -CheckHistoryLimit.
    public static void VerifyLimit() => Run(true,true);
    private static void Run(bool ten,bool limit=false)
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use an isolated batch Editor.");
        var folder = Path.GetFullPath(limit ? "../artifacts/campfire-scouted" : ten ? "../artifacts/campfire-ten" : "../artifacts/campfire-stance");
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, limit ? "HUD_LIMIT.txt" : ten ? "HUD_TEN.txt" : "HUD_STANCE.txt")) { AutoFlush = true };
        var go = new GameObject("Transient stance HUD") { hideFlags = HideFlags.HideAndDontSave };
        var doc = go.AddComponent<UIDocument>();
        var settings = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/DecenniumTestOnly/Campfire3DPanel.asset"));
        doc.panelSettings = settings;
        var view = go.AddComponent<CampfireAmbushView>();
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo Field(string id) => typeof(CampfireAmbushView).GetField(id, flags);
        T Get<T>(string id) => (T)Field(id).GetValue(view);
        object Call(string id, params object[] args) => typeof(CampfireAmbushView).GetMethod(id, flags).Invoke(view, args);
        CombatStance? Preference(string actor) => (CombatStance?)Call("PreferredStance", actor);
        bool Tick() => (bool)Call("TickRememberedStance");
        void Check(bool ok, string message)
        {
            log.WriteLine((ok ? "PASS " : "FAIL ") + "r" + view.Revision + " " + message);
            if (!ok) throw new InvalidOperationException(message);
        }
        void Shot(string name)
        {
            foreach (var w in new[] { 1280, 1024 })
                CampfireOffscreen.Capture(doc, Path.Combine(folder, name + w + ".png"), w, w == 1280 ? 720 : 640);
        }
        var invoke = typeof(Clickable).GetMethod("Invoke", flags | BindingFlags.Public, null, new[] { typeof(EventBase) }, null);
        void Press(string id)
        {
            var b = doc.rootVisualElement.Q<Button>(id);
            if (b == null || !b.enabledInHierarchy || b.style.display == DisplayStyle.None)
                throw new InvalidOperationException("Unavailable " + id + " at r" + view.Revision);
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = b;
            invoke.Invoke(b.clickable, new object[] { evt });
        }
        void Commit(Action submit, bool checkDuplicate = false)
        {
            long r = view.Revision;
            submit();
            var task = Get<Task>("pendingCommand");
            if (task == null || !view.InputBusy) throw new InvalidOperationException("No dispatch at r" + r);
            if (checkDuplicate)
            {
                Tick();
                if (task != Get<Task>("pendingCommand")) throw new InvalidOperationException("Duplicate stance dispatch");
            }
            if (!task.Wait(TimeSpan.FromSeconds(45))) throw new TimeoutException();
            Call("Update");
            if (view.Revision != r + 1 || view.InputBusy)
                throw new InvalidOperationException("Expected one commit at r" + r + ": " + Get<Label>("feedback").text);
        }
        void Order(CommandKind kind, bool east = false)
        {
            var c = view.AvailableOptions.First(x => x.Kind == kind && (!east || x.X == 1 && x.Y == 0));
            Commit(() => Call("ExecuteFromHud", c, null));
        }
        void Choose(string actor, CombatStance stance, bool remember)
        {
            var option = view.AvailableOptions.Single(c => c.Kind == CommandKind.SelectCombatStance &&
                c.Actor == actor && c.Combat.Stance == (int)stance);
            if (view.CanIssueWorldIntent) throw new InvalidOperationException("Action enabled before stance");
            var timer = System.Diagnostics.Stopwatch.StartNew();
            Commit(() => {
                if (!remember) Press("stance-" + option.Combat.Stance);
                else if (!Tick()) throw new InvalidOperationException("Remembered stance not dispatched for " + actor);
            }, true);
            bool canAct = view.CanIssueWorldIntent;
            timer.Stop();
            var receipt = CommandHistory.Read(view.Snapshot.Receipts.Single(x => x.Revision == view.Revision));
            Check(canAct && receipt.Actor == actor && receipt.Id == option.Id &&
                receipt.Kind == CommandKind.SelectCombatStance && receipt.Combat.Stance == (int)stance &&
                Preference(actor) == stance && !Tick() && !view.InputBusy,
                FormattableString.Invariant($"{actor} {stance} remembered={remember} stanceClicks={(remember ? 0 : 1)} readyMs={timer.Elapsed.TotalMilliseconds:F2} unique receipt, world input enabled"));
        }
        void Prefer(string actor, CombatStance? next, bool capture = false)
        {
            var session = Get<CampfireSourceSession>("session");
            var bytes = session.Save();
            Press("stance-default");
            if (capture) Shot("Preference");
            Press("prefer-" + (next?.ToString() ?? "Ask"));
            Check(!view.InputBusy && Preference(actor) == next && view.CanIssueWorldIntent &&
                session.Save().SequenceEqual(bytes), actor + " next stance " + (next?.ToString() ?? "Ask") + " leaves current simulation byte-identical");
        }
        void Blocked(CommandKind kind, string shot)
        {
            var session = Get<CampfireSourceSession>("session");
            var revision = view.Revision;
            var bytes = session.Save();
            int weapons = view.AvailableOptions.Count(c => c.Kind == CommandKind.HandleMeleeWeapon);
            Check(weapons > 0 && session.ActionCards(view.SelectedActor).Any(c => c.Kind == kind && !c.Available),
                kind + " is blocked with " + weapons + " unrelated weapon orders available");
            Call("RememberAbilityAnchor", kind);
            Call("ShowUnavailableAbility", kind);
            var actions = Get<ScrollView>("actions");
            Shot(shot);
            Check(Get<VisualElement>("contextPanel").style.display == DisplayStyle.Flex &&
                actions.Q<Label>() != null && actions.Q<Button>() == null && !view.InputBusy &&
                view.Revision == revision && bytes.SequenceEqual(session.Save()),
                kind + " explanation has no equipment buttons and leaves simulation byte-identical");
            Call("HideContext");
        }
        void CheckEquipment()
        {
            string LabelFor(Command c) => (string)typeof(CampfireAmbushView)
                .GetMethod("CommandLabel", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { c, view.Snapshot });
            Command Mace(HandlingKind use) => view.AvailableOptions.First(c => c.Kind == CommandKind.HandleMeleeWeapon
                && c.Target == Roster.Cleric + ".mace.1" && c.Inventory.Handling == use);
            var retrieve = Mace(HandlingKind.Retrieve);
            string firstLabel = LabelFor(retrieve);
            Check(firstLabel.StartsWith("Retrieve mace", StringComparison.OrdinalIgnoreCase)
                && firstLabel.EndsWith(" · Interaction", StringComparison.Ordinal), "first handling label: " + firstLabel);
            Commit(() => Call("ExecuteFromHud", retrieve, null));
            string secondLabel = LabelFor(Mace(HandlingKind.Stow));
            Check(secondLabel.EndsWith(" · Costs Action", StringComparison.Ordinal), "second handling label: " + secondLabel);
        }
        void CheckTen()
        {
            var session = Get<CampfireSourceSession>("session");
            var bytes = session.Save();
            var s = view.Snapshot;
            var weapon = s.RepeatingCrossbows.Single(x => x.OwnerId == Roster.Soldier);
            Check(CampfireTenShotProfile.IsSelected(s) && weapon.GripHands == 2 && weapon.LoadedBoltLots.Count == 10 &&
                !s.PortableEquipment.Any(p => p.Id == Roster.Soldier + ".shield.1") &&
                Get<Button>("soldierReloadButton").text == "Loaded · 10/10" &&
                Get<Label>("soldierReadinessHint").text == "20 reserve" &&
                !view.AvailableOptions.Any(c => c.Kind == CommandKind.ReloadRepeatingCrossbow),
                "two-handed, no shield, ten ready, twenty in reserve, no reload order");
            Press("soldier-reload-button");
            Check(Get<ScrollView>("actions").Q<Button>("soldier-setup-ReloadRepeatingCrossbow") == null &&
                !view.InputBusy && bytes.SequenceEqual(session.Save()), "full magazine inspection spends nothing");
            Call("HideContext");
        }
        void FreeLoadingHand()
        {
            Press("soldier-reload-button");
            Check(Get<Button>("soldierReloadButton").text == "Reload · 0/5" &&
                Get<ScrollView>("actions").Q<Button>("soldier-setup-DoffPortableShield") != null,
                "empty Soldier magazine offers shield removal");
            Shot("Empty");
            Commit(() => Press("soldier-setup-DoffPortableShield"));
            Press("soldier-reload-button");
            Commit(() => Press("soldier-setup-HandlePortableEquipment"));
            Check(view.Snapshot.PortableEquipment.Any(p => p.Id == Roster.Soldier + ".shield.1" &&
                p.Placement == PortablePlacement.Ground), "shield removed and dropped on first turn");
        }
        void LoadMagazine()
        {
            var reload = view.AvailableOptions.First(c => c.Kind == CommandKind.ReloadRepeatingCrossbow && c.Ranged.Amount == 5);
            Commit(() => Call("ExecuteFromHud", reload, null));
            var session = Get<CampfireSourceSession>("session");
            var bytes = session.Save();
            long revision = view.Revision;
            Check(Get<Button>("soldierReloadButton").text == "Loaded · 5/5" &&
                view.Snapshot.RepeatingCrossbows.Single(x => x.OwnerId == Roster.Soldier).LoadedBoltLots.Count == 5 &&
                session.ActionCards(Roster.Soldier).Any(c => c.Kind == CommandKind.SniperShot && !c.Available),
                "five bolts loaded on second turn and Sniper Shot unavailable");
            Call("RememberAbilityAnchor", CommandKind.SniperShot);
            Call("ShowUnavailableAbility", CommandKind.SniperShot);
            Shot("Loaded");
            var actions = Get<ScrollView>("actions");
            Check(actions.Q<Button>() == null && actions.Q<Label>()?.text ==
                "Crossbow loaded. Your Action is spent. Shoot on a later turn." &&
                !view.InputBusy && view.Revision == revision && bytes.SequenceEqual(session.Save()),
                "spent Action explained with no Reload button or simulation changes");
            Call("HideContext");
        }
        try
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss");
            if (!sheet) throw new InvalidOperationException("Campfire USS missing");
            view.Configure(sheet, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            if (limit)
            {
                var raw = File.ReadAllBytes(Path.Combine(folder,"capacity-test","capacity.ddsave"));
                var stopped = new CampfireSourceSession(saved:raw);
                Field("session").SetValue(view,stopped);
                Field("partyAuto").SetValue(view,true);
                Call("Initialize");
                var ui = doc.rootVisualElement;
                Check(view.Revision == 697 && view.TurnLimitPaused && !view.BattleFinished &&
                    !view.AutoPartyEnabled && !Get<Toggle>("automaticEnemies").value &&
                    ui.Q<Label>(className:"result-title").text == "Turn limit reached — Encounter unresolved." &&
                    ui.Q<Button>("limit-save").enabledInHierarchy, "turn ceiling pauses both sides with explicit save and fresh start");
                Call("Update");
                Check(!view.InputBusy && raw.SequenceEqual(stopped.Save()), "no dispatch or fabricated result after strict restore");
                Shot("Limit");
                Press("result-restart");
                Check(view.Revision == 0 && CampfireScoutedProfile.IsSelected(view.Snapshot) &&
                    !view.TurnLimitPaused && !view.AutoPartyEnabled && Get<Toggle>("automaticEnemies").value &&
                    ui.Q("campfire-result") == null, "fresh manual scouted ambush leaves the turn limit behind");
                return;
            }
            // This retained regression explicitly exercises the five-shot shield loadout.
            Field("session").SetValue(view, new CampfireSourceSession(approach:true,finish:true,tenShot:ten));
            Call("Initialize");
            Check(view.Revision == 0 && !view.AutoPartyEnabled && Roster.Party.All(a => Preference(a) == null),
                "fresh manual encounter, all four Ask");
            // Same live poison and approach controls as CampfireFieldCapture.
            foreach (var id in new[] { "poison-begin", "poison-finish", "poison-wait", "coat-poison.bloodleech-" + Roster.Thief + ".shortsword.1" })
                Commit(() => Press(id));
            Order(CommandKind.AdvanceClock);
            Order(CommandKind.BeginCampfireApproach);
            Order(CommandKind.Hide);
            Order(CommandKind.AdvanceClock);
            var walk = new[] { Roster.Thief, Roster.Cleric, Roster.Soldier, Roster.Paladin };
            for (int i = 0; i < 24 && view.Snapshot.Encounter == null; ++i)
            {
                view.SelectActor(walk[i % walk.Length]);
                Order(CommandKind.BeginWorldStep, true);
                while (view.Snapshot.Encounter == null && view.Snapshot.WorldTraversals.Length > 0)
                    Order(CommandKind.AdvanceClock);
            }
            Check(view.Snapshot.Encounter != null && !view.AutoPartyEnabled, "manual Hide and approach reached detection");
            var first = new Dictionary<string, CombatStance> {
                [Roster.Cleric] = CombatStance.Focused, [Roster.Thief] = CombatStance.Guarded,
                [Roster.Soldier] = CombatStance.Aggressive, [Roster.Paladin] = CombatStance.Guarded
            };
            var chosen = new HashSet<string>();
            var remembered = new HashSet<string>();
            int responses = 0;
            byte[] pending = null;
            Command oldFocus = null;
            long checkpoint = 0;
            while (!view.BattleFinished && view.Revision < 300)
            {
                var state = view.Snapshot;
                var actor = state.Encounter.CurrentActor;
                if (CampfireSourceSession.HasAutomaticDecision(state))
                {
                    if (Tick() || view.InputBusy) throw new InvalidOperationException("Stance dispatched on enemy decision");
                    Field("nextEnemy").SetValue(view, 0f);
                    Commit(() => Call("Update"));
                    continue;
                }
                if (CampfireSourceSession.HasPendingResponse(state))
                {
                    var responder = Get<string>("responseActor");
                    if (responder != view.SelectedActor) view.SelectActor(responder);
                    if (Tick() || view.InputBusy) throw new InvalidOperationException("Stance preceded response");
                    Order(view.AvailableOptions.First(CampfirePartyGuide.Response).Kind);
                    ++responses;
                    continue;
                }
                if (view.SelectedActor != actor) view.SelectActor(actor);
                if (view.AvailableOptions.Any(c => c.Kind == CommandKind.SelectCombatStance))
                {
                    if (chosen.Add(actor))
                    {
                        Check(Preference(actor) == null && !Tick() && !view.InputBusy, actor + " no inherited stance");
                        if (actor == Roster.Thief)
                        {
                            oldFocus = view.AvailableOptions.Single(c => c.Kind == CommandKind.SelectCombatStance &&
                                c.Combat.Stance == (int)CombatStance.Focused);
                            Shot("Choice");
                        }
                        if (actor == Roster.Soldier)
                        {
                            // A preference that this rules profile cannot offer must never synthesize a command.
                            Call("SetPreferredStance", actor, CombatStance.Mobile);
                            Check(Preference(actor) == CombatStance.Mobile && !Tick() && !Tick() && !view.InputBusy,
                                "unavailable Mobile falls back to manual choice");
                        }
                        Choose(actor, first[actor], false);
                        if (actor == Roster.Thief)
                        {
                            Blocked(CommandKind.Hide, "BlockedHide");
                            Prefer(actor, CombatStance.Focused, true);
                        }
                        if (actor == Roster.Cleric) Blocked(CommandKind.UseDivineSmite, "BlockedSmite");
                        if (actor == Roster.Soldier)
                        {
                            if (ten) { Shot("Ready"); CheckTen(); }
                            else FreeLoadingHand();
                        }
                    }
                    else if (remembered.Add(actor))
                    {
                        if (actor == Roster.Thief)
                        {
                            pending = Get<CampfireSourceSession>("session").Save();
                            checkpoint = view.Revision;
                            view.SelectActor(Roster.Cleric);
                            Check(view.SelectedActor == Roster.Cleric && !Tick() && !view.InputBusy, "inspecting Cleric cannot apply either preference");
                            view.SelectActor(actor);
                            Press("party-switch");
                            Check(view.AutoPartyEnabled && !Tick() && !view.InputBusy, "manual helper yields to Auto Party");
                            Press("party-switch");
                        }
                        Check(!view.AutoPartyEnabled && chosen.Count == 4, actor + " later manual turn");
                        Choose(actor, actor == Roster.Thief ? CombatStance.Focused : first[actor], true);
                        if (actor == Roster.Thief) Prefer(actor, null);
                        if (actor == Roster.Cleric) CheckEquipment();
                        if (actor == Roster.Soldier && !ten) LoadMagazine();
                    }
                    else if (actor == Roster.Thief)
                    {
                        Check(Preference(actor) == null && !Tick() && !Tick() && !view.InputBusy,
                            "Ask waits for explicit input on next eligible turn");
                        // Simulate an out-of-date HUD entry only. Never modify an option or the live session.
                        var current = view.AvailableOptions;
                        var original = Get<CampfireSourceSession>("session").Save();
                        try
                        {
                            Call("SetPreferredStance", actor, CombatStance.Focused);
                            Field("options").SetValue(view, current.Select(c => c.Kind == CommandKind.SelectCombatStance
                                && c.Combat.Stance == oldFocus.Combat.Stance ? oldFocus : c).ToArray());
                            Call("RefreshStanceControls", view.Snapshot);
                            Check(view.AvailableOptions.Contains(oldFocus) && oldFocus.ExpectedRevision < view.Revision &&
                                !Tick() && !Tick() && !view.InputBusy && Get<VisualElement>("stanceTray").style.display == DisplayStyle.Flex &&
                                original.SequenceEqual(Get<CampfireSourceSession>("session").Save()),
                                "stale Thief Focused option falls back to manual input without a dispatch");
                        }
                        finally
                        {
                            Field("options").SetValue(view, current);
                            Call("SetPreferredStance", actor, null);
                            Call("RefreshStanceControls", view.Snapshot);
                        }
                        Choose(actor, CombatStance.Aggressive, false);
                        break;
                    }
                    else Choose(actor, first[actor], true);
                    continue;
                }
                Order(CommandKind.EndRegularTurn);
            }
            Check(chosen.Count == 4 && remembered.Count == 4 && responses > 0 && pending != null && Preference(Roster.Thief) == CombatStance.Aggressive,
                "four manual choices, four later choices without stance clicks, Ask reset, guarded player responses=" + responses);

            // The same revision and actor as the earlier decision, now owned by a new validated session.
            var prior = Get<CampfireSourceSession>("session");
            var restored = new CampfireSourceSession(saved: pending);
            Call("Restore", (Func<CampfireSourceSession>)(() => restored));
            Check(Get<CampfireSourceSession>("session") == restored && restored != prior && view.Revision == checkpoint &&
                view.SelectedActor == Roster.Thief && Preference(Roster.Thief) == CombatStance.Aggressive &&
                !Tick() && !Tick() && !view.InputBusy && pending.SequenceEqual(restored.Save()),
                "in-memory restore retains external preference and waits for a new explicit selection");
            Choose(Roster.Thief, CombatStance.Guarded, false);
            if (ten)
            {
                var legacy = new CampfireSourceSession(approach:true,finish:true).Save();
                Call("Restore", (Func<CampfireSourceSession>)(() => new CampfireSourceSession(saved:legacy)));
                Check(!CampfireTenShotProfile.IsSelected(view.Snapshot) &&
                    legacy.SequenceEqual(Get<CampfireSourceSession>("session").Save()),
                    "synthetic five-shot save keeps its own profile and exact bytes");
                view.RestartEncounter();
                Check(view.Revision == 0 && CampfireTenShotProfile.IsSelected(view.Snapshot) &&
                    view.Snapshot.SourceApproach.Activities.Count() == 0, "new encounter starts clean with ten-shot profile");
                Press("poison-skip");
                view.SelectActor(Roster.Soldier);
                CheckTen();
                Shot("Fresh");
            }
            Debug.Log("Campfire stance regression passed: " + folder);
        }
        catch (Exception e)
        {
            log.WriteLine("FAIL r" + view.Revision + " " + e);
            throw;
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
