#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// Batch Editor, graphics enabled. Generate the four disposable combat inputs with
// Check-CampfireCrossbow.ps1 -OutputDirectory artifacts/campfire-livecheck/crossbow-hud.
// No player slots are read. The Thief starts from revision zero.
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

public static class CampfireOpeningProbe
{
    public static void Verify()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use a batch Editor.");
        var folder = Path.GetFullPath("../artifacts/campfire-livecheck");
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "HUD_OPENING.txt")) { AutoFlush = true };
        foreach (string test in new[] { "round1Pending", "round3Pending", "round4Sniper", "round4Cleric", "thief" })
            Run(test, folder, log);
    }

    private static void Run(string test, string folder, TextWriter log)
    {
        bool stealth = test == "thief";
        var session = stealth ? new CampfireSourceSession(seed: 19, protective: true)
            : new CampfireSourceSession(saved: File.ReadAllBytes(Path.Combine(folder, "crossbow-hud", test + ".bin")));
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
            bool healing = test == "round4Cleric";
            view.SelectActor(stealth ? Roster.Thief : healing ? Roster.Cleric : Roster.Soldier);
            Check(CampfireProtectiveProfile.IsSelected(view.Snapshot) && !view.AutoPartyEnabled, "p1 manual control");
            if (healing)
            {
                Button Portrait() => Get<VisualElement>("party").Children().OfType<Button>().Single(b => (string)b.userData == Roster.Paladin);
                void ClickPaladin()
                {
                    var b = Portrait();
                    using var evt = NavigationSubmitEvent.GetPooled();
                    evt.target = b;
                    invoke.Invoke(b.clickable, new object[] { evt });
                }
                int Pool() => view.Snapshot.ResonancePools.Single(x => x.ActorId == Roster.Cleric).Current;
                int pool = Pool();
                var saved = session.Save();
                Press("ability-UseHealingRite");
                Check(Portrait().ClassListContains("bolster-blocked") && Hp(Roster.Paladin) == 20, "wounded Paladin outside legal Rite targets");
                ClickPaladin();
                Check(view.SelectedActor == Roster.Cleric && view.TargetingKind == CommandKind.UseHealingRite &&
                    saved.SequenceEqual(session.Save()) && Get<Label>("feedback").text.Contains("30 ft"), "blocked portrait preserves caster, aim and resources");
                view.CancelNavigation();
                Check(!view.IsTargeting && !Portrait().ClassListContains("bolster-blocked"), "cancel restores portrait");
                foreach (int x in new[] { 6, 7, 8, 9 })
                    Dispatch(() => view.Execute(view.AvailableOptions.First(c => c.Kind == CommandKind.TacticalStep && c.X == x && c.Y == 2)));
                Press("ability-UseHealingRite");
                Check(Portrait().ClassListContains("bolster-offered") && Pool() == pool, "legal marked portrait after moving into sight");
                Capture("RiteReady");
                Dispatch(ClickPaladin);
                var rite = CommandHistory.Read(view.Snapshot.Receipts.Last());
                Check(rite.Kind == CommandKind.UseHealingRite && rite.Target == Roster.Paladin && Hp(Roster.Paladin) == 31
                    && Pool() == pool - 2 && view.Snapshot.WorldIntervals.Single(i => i.ActorId == Roster.Cleric).ActionSpent,
                    "portrait Healing Rite on Paladin 20 -> 31 HP for 2 RP and action");
                return;
            }
            if (stealth)
            {
                Check(view.Revision == 0 && view.Snapshot.Encounter == null, "fresh camp");
                Press("poison-skip");
                Dispatch(() => Press("Enter\ncampsite"));
                Check(Get<Label>("approachHint").text.Contains("Wait for next action"), "opening Hide hint explains waiting in cover");
                Dispatch(() => Press("Wait for next action"));
                Check(view.AvailableOptions.Any(c => c.Kind == CommandKind.Hide), "Hide ready after entering");
                Capture("HideReady");
                Dispatch(() => Press("Hide"));
                Check(view.PreparationPlaybackActive && view.Snapshot.SourceApproach.PendingActivity.Command.Kind == CommandKind.Hide,
                    "Hide button starts paid preparation");
                void Step(CommandKind k, int x = 0, int y = 0) => Dispatch(() => view.Execute(view.AvailableOptions.First(c =>
                    c.Kind == k && (k == CommandKind.AdvanceClock || c.Target == "walk" && c.X == x && c.Y == y))));
                Step(CommandKind.AdvanceClock);
                Check(ObservationRules.HiddenTo(view.Snapshot, third, Roster.Thief), "Hide established vs #3");
                foreach (char step in "NWWWNNNNNNEEEES")
                {
                    Step(CommandKind.BeginWorldStep, step == 'W' ? -1 : step == 'E' ? 1 : 0, step == 'S' ? -1 : step == 'N' ? 1 : 0);
                    for (int i = 0; view.Snapshot.WorldTraversals.Length != 0; i++)
                    {
                        if (i > 7) throw new TimeoutException();
                        Step(CommandKind.AdvanceClock);
                    }
                    if (!ObservationRules.HiddenTo(view.Snapshot, third, Roster.Thief) || view.Snapshot.Encounter != null)
                        throw new InvalidOperationException("Stealth lost at " + view.Revision);
                }
                Check(view.CanIssueWorldIntent, "15 hidden steps complete");
                Press("ability-AttackMeleeWeapon");
                Aim(third);
                var mode = Get<DropdownField>("targetingVariant");
                log.WriteLine("Selected mode " + mode.value + " / " + Get<string>("targetVariant") + " / " + string.Join(", ",mode.choices));
                Check(view.AimIsValid && mode.value.Contains("DEX") && Get<string>("targetVariant") == mode.value, "Thief defaults to DEX on #3");
                var preferred = mode.value;
                mode.value = mode.choices.First(x => x.Contains("STR"));
                Check(Get<string>("targetVariant") == mode.value && view.AimIsValid && view.Revision == 34, "explicit STR remains available without payment");
                mode.value = preferred;
                Check(Get<string>("targetVariant") == preferred && view.AimIsValid, "reselect DEX");
                view.CancelNavigation();
                Press("ability-AttackMeleeWeapon");
                Aim(third);
                Check(view.AimIsValid && mode.value == preferred, "fresh aim defaults to DEX");
                Dispatch(() => view.ConfirmAbilityTarget());
                Check(view.Snapshot.Encounter.CurrentActor == Roster.Thief && view.Snapshot.MeleeAttacks.Length == 0
                    && view.Snapshot.SourceApproach.Opening.Intent.Combat.WeaponAbility == CharacterAbility.Dexterity,
                    "initiative before attack with DEX retained in the opening");
                Check(Get<Label>("approachStatus").text.Contains("stance"), "queued opener prompts stance before confirmation");
                Dispatch(() => Press("stance-" + (int)CombatStance.Aggressive));
                var before = view.Snapshot;
                Dispatch(() => Press("Confirm opening"));
                var attack = view.Snapshot.MeleeAttacks.Last();
                log.WriteLine($"Opening {before.SourceApproach.Opening.Intent.Id} r{before.Revision}, {before.SourceApproach.Opening.Intent.Combat.WeaponId}, {before.SourceApproach.Opening.Intent.Combat.WeaponAbility}, roll {attack.Attack.First}/{attack.Attack.Second}, HP {Hp(third)}, backstab {SourceMeleeClassRules.ResolvedBackstab(before, view.Snapshot)}");
                Check(SourceMeleeClassRules.ResolvedBackstab(before, view.Snapshot) && Hp(third) == 53,
                    "backstab landed on #3 for 15 HP including Sneak Attack");
                return;
            }

            bool queued = test != "round4Sniper";
            bool replace = test == "round3Pending";
            var expected = replace ? CommandKind.AttackRepeatingCrossbow : CommandKind.SniperShot;
            string target = test == "round1Pending" ? first : third;
            long hp = Hp(target);
            int loaded = Bolts();
            var state = session.Save();
            if (queued)
            {
                Check(!view.AvailableOptions.Any(c => c.Kind == CommandKind.AttackRepeatingCrossbow) &&
                    view.Snapshot.SourceApproach.Opening.Status == SourceOpeningIntentStatus.Pending, "ordinary shot reserved");
                Press("ability-SniperShot");
                Aim(third);
                Check(!view.AimIsValid && !view.ConfirmAbilityTarget() && !view.IsTargeting &&
                    state.SequenceEqual(session.Save()), "wrong target brings up a choice without payment");
                Press("ability-AttackRepeatingCrossbow");
                var ui = doc.rootVisualElement;
                Check(ui.Q<Button>("opening-fire").text.Contains("Deep Dwarf 1") && ui.Q<Button>("opening-replace") != null
                    && state.SequenceEqual(session.Save()), "regular attack exposes queued target and free switch");
                Capture(test);
                if (replace)
                {
                    Dispatch(() => Press("opening-replace"));
                    Check(view.Snapshot.SourceApproach.Opening.Status == SourceOpeningIntentStatus.Invalidated &&
                        view.TargetingKind == expected && Bolts() == loaded && Hp(target) == hp, "cleared and re-aiming without firing");
                }
                else Dispatch(() => Press("opening-fire"));
            }
            else Press("ability-SniperShot");
            if (target == third)
            {
                Aim(target);
                Check(view.AimIsValid && view.TargetingKind == expected, "new target legal");
                Dispatch(() => view.ConfirmAbilityTarget());
            }
            var order = CommandHistory.Read(view.Snapshot.Receipts.Last());
            Check(order.Kind == expected && order.Target == target && Bolts() == loaded - 1 &&
                view.Snapshot.WorldIntervals.Single(x => x.ActorId == Roster.Soldier).ActionSpent &&
                (test == "round4Sniper" || hp > Hp(target)), expected + " at " + target + " for " +
                (hp - Hp(target)) + " HP, " + loaded + " -> " + Bolts() + " bolts");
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
