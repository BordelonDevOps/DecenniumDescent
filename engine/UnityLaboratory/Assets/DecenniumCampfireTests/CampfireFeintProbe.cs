#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// -batchmode -quit -executeMethod CampfireFeintProbe.Verify (graphics required).
// Only the focused fresh-run fixtures are read. No player slots or scene state.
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

public static class CampfireFeintProbe
{
    public static void Verify()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use an isolated batch Editor.");
        var folder = Path.GetFullPath("../artifacts/campfire-feint");
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "HUD_FEINT.txt")) { AutoFlush = true };
        var go = new GameObject("Transient Feint HUD") { hideFlags = HideFlags.HideAndDontSave };
        var doc = go.AddComponent<UIDocument>();
        var settings = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/DecenniumTestOnly/Campfire3DPanel.asset"));
        doc.panelSettings = settings;
        var view = go.AddComponent<CampfireAmbushView>();
        var popups = go.AddComponent<CampfireCombatFeedback>();
        view.StateCommitted += popups.Record;
        view.StateReplaced += _ => popups.ClearVisible();
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo Field(string id) => typeof(CampfireAmbushView).GetField(id, flags);
        T Get<T>(string id) => (T)Field(id).GetValue(view);
        object Call(string id, params object[] args) => typeof(CampfireAmbushView).GetMethod(id, flags).Invoke(view, args);
        void Check(bool ok, string message)
        {
            log.WriteLine((ok ? "PASS " : "FAIL ") + "r" + view.Revision + " " + message);
            if (!ok) throw new InvalidOperationException(message);
        }
        void Shot(string name)
        {
            foreach (int width in new[] { 1280, 1024 })
                CampfireOffscreen.Capture(doc, Path.Combine(folder, "Feint" + name + width + ".png"),
                    width, width == 1280 ? 720 : 640);
        }
        const string card = "ability-UseFeint";
        Button Find(string id) => doc.rootVisualElement.Q<Button>(id);
        var invoke = typeof(Clickable).GetMethod("Invoke", flags | BindingFlags.Public, null, new[] { typeof(EventBase) }, null);
        void Press(Button button)
        {
            if (button == null || !button.enabledInHierarchy || button.style.display == DisplayStyle.None)
                throw new InvalidOperationException("Unavailable button at r" + view.Revision);
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            invoke.Invoke(button.clickable, new object[] { evt });
        }
        void Aim(string target)
        {
            var body = view.Snapshot.Actors.Single(a => a.Id == target);
            view.HoverTarget(target);
            view.PreviewAbilityTarget(target, body.X, body.Y);
        }
        void Trial(uint seed, CharacterAbility ability, bool expectedSuccess)
        {
            string fixture = $"feint-ready-seed{seed}.ddsave";
            var raw = File.ReadAllBytes(Path.Combine(folder, "fixtures", fixture));
            var session = new CampfireSourceSession(seed, raw);
            Call("Restore", (Func<CampfireSourceSession>)(() => session));
            string mode = ability == CharacterAbility.Dexterity ? "DEX" : "CHA";
            string button = ability == CharacterAbility.Dexterity ? "feint-dex" : "feint-cha";
            long revision = view.Revision, popupCount = popups.Count;
            bool Unchanged() => !view.InputBusy && view.Revision == revision &&
                popups.Count == popupCount && raw.SequenceEqual(session.Save());
            Check(Get<CampfireSourceSession>("session") == session && CampfireFeintProfile.IsSelected(view.Snapshot)
                && view.Snapshot.Encounter.CurrentActor == Roster.Thief && view.SelectedActor == Roster.Thief
                && view.CanIssueWorldIntent && !view.AutoPartyEnabled && Unchanged(), mode + " restored " + fixture + " in manual combat");
            var command = view.AvailableOptions.First(c => c.Kind == CommandKind.UseFeint && c.X == (int)ability);
            var target = command.Target;
            Check(CampfireSourceScenario.Enemies.Contains(target) && ObservationRules.CanSee(view.Snapshot, Roster.Thief, target)
                && ObservationRules.CanSee(view.Snapshot, target, Roster.Thief)
                && Find(card).parent.name == "ability-row-class" && Find(card).ClassListContains("ability-ready")
                && Find(card).Q<CampfireAbilityIcon>() != null, mode + " ready CLASS card and mutual sight of " + target);

            Press(Find(card));
            Check(view.TargetingKind == CommandKind.UseFeint && !view.IsGroundTargeting
                && Get<VisualElement>("feintModes").style.display == DisplayStyle.Flex
                && Find("feint-dex").text.StartsWith("DEX ") && Find("feint-cha").text.StartsWith("CHA ")
                && !Find("feint-dex").ClassListContains("chosen") && !Find("feint-cha").ClassListContains("chosen")
                && Unchanged(), "no preselection · " + Find("feint-dex").text + " / " + Find("feint-cha").text);
            if (ability == CharacterAbility.Dexterity) Shot("Choice");
            Aim(target);
            Check(!view.AimIsValid && !view.ConfirmAbilityTarget() && Unchanged(), "target click before mode choice cannot dispatch");
            Press(Find(button));
            Aim(target);
            Check(view.AimIsValid && Find(button).ClassListContains("chosen") && Unchanged(), mode + " live preview spends nothing");
            Press(doc.rootVisualElement.Q<Button>(className: "targeting-cancel"));
            Check(!view.IsTargeting && !view.HasAim && Unchanged(), "cancel clears choice without paying or rolling");
            Press(Find(card));
            Aim(target);
            Check(!view.AimIsValid, "reopening requires an explicit new choice");
            Press(Find(button));
            Aim(Roster.Thief);
            Check(!view.AimIsValid && !view.AimCanAttemptApproach && !view.ConfirmAbilityTarget() && Unchanged(),
                "invalid friendly target has no automatic move, payment or roll");
            var excluded = CampfireSourceScenario.Enemies.FirstOrDefault(id => ObservationRules.CanSee(view.Snapshot, Roster.Thief, id)
                && !view.AvailableOptions.Any(c => c.Kind == CommandKind.UseFeint && c.Target == id));
            if (excluded != null)
            {
                Aim(excluded);
                Check(!view.AimIsValid && !view.ConfirmAbilityTarget() && Unchanged(), "visible ineligible enemy cannot be selected");
            }
            Press(Find(button));
            Aim(target);
            var preview = view.TargetingPointerHint + " " + Get<Label>("targetingHint").text + " " + Get<Label>("targetingCost").text;
            Check(view.AimIsValid && view.AimedActor == target && preview.Contains(mode) && !preview.Contains("DC")
                && !preview.Contains("11") && !preview.Contains("roll") && Unchanged(), "target and mode shown without hidden DC or predicted roll");
            Shot(mode + "Aim");
            if (!view.ConfirmAbilityTarget()) throw new InvalidOperationException("Missing valid confirmation");
            var job = Get<Task>("pendingCommand");
            Check(job != null && view.InputBusy && !view.ConfirmAbilityTarget() && Get<Task>("pendingCommand") == job,
                "exactly one pending dispatch on confirmation");
            if (!job.Wait(TimeSpan.FromSeconds(45))) throw new TimeoutException("Feint did not complete");
            Call("Update");
            var s = view.Snapshot;
            var use = s.SourceFeints.Single(x => x.Revision == s.Revision);
            var receipt = s.Receipts.Single(x => x.Revision == s.Revision);
            Check(!view.InputBusy && !view.IsTargeting && s.Revision == revision + 1 && use.Ability == ability
                && use.TargetId == target && command.MatchesReceipt(receipt)
                && !s.BonusActions.Single(x => x.ActorId == Roster.Thief).Available && SourceFeintRules.Recharge(s) == 2,
                mode + " one matching receipt, paid Bonus Action, Recharge 2");
            string result = use.Success ? "Feint succeeds" : "Feint fails";
            string text = Get<Label>("feedback").text;
            string roll = mode + " " + use.Natural + " " + use.Modifier.ToString("+0;-0;0");
            view.HoverTarget(target);
            Check(use.Success == expectedSuccess && text.Contains(result) && text.Contains(roll) && !text.Contains("DC")
                && Get<Label>("journal").text.Contains(result)
                && Get<Label>("targetState").text.Contains("Feint") == use.Success
                && SourceFeintRules.Advantage(s, Roster.Thief, target) == use.Success
                && popups.Count == popupCount + 1 && popups.Last.TargetId == target && popups.Last.Metric == "FEINT"
                && popups.Last.Label == (use.Success ? "SUCCESS" : "FAILED") && popups.Last.Amount == 0,
                result + " · " + roll + " · matching feedback, journal, target card and nondamage popup");
            Shot(mode + "Result");
            var after = session.Save();
            Press(Find(card));
            Check(!view.IsTargeting && !view.InputBusy && Find(card).ClassListContains("ability-cooling")
                && Find(card).Q<Label>(className: "ability-state").text == "WAIT 2"
                && Get<ScrollView>("actions").Q<Label>().text.Contains("Recharging")
                && Get<ScrollView>("actions").Q<Button>() == null && after.SequenceEqual(session.Save()),
                "recharging card explains the block without a second spend");
            if (ability == CharacterAbility.Dexterity) Shot("Recharge");
            Call("HideContext");
            var restored = new CampfireSourceSession(seed, after);
            Call("Restore", (Func<CampfireSourceSession>)(() => restored));
            view.HoverTarget(target);
            Check(Get<CampfireSourceSession>("session") == restored && !view.InputBusy && !view.IsTargeting
                && after.SequenceEqual(restored.Save()) && popups.Count == popupCount + 1 && popups.ActiveCount == 0
                && Find(card).ClassListContains("ability-cooling")
                && Get<Label>("targetState").text.Contains("Feint") == use.Success,
                "strict restore preserves cooldown and target status without replaying feedback");
            view.HoverTarget(null);
        }
        try
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss");
            if (!sheet) throw new InvalidOperationException("Campfire USS missing");
            view.Configure(sheet, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            Call("Initialize");
            view.SelectActor(Roster.Thief);
            Check(CampfireFeintProfile.IsSelected(view.Snapshot) && view.IsPreparing && view.Revision == 0
                && Find(card) == null && !view.AvailableOptions.Any(c => c.Kind == CommandKind.UseFeint),
                "fresh manual Thief has no precombat Feint");
            Trial(1, CharacterAbility.Dexterity, true);
            Trial(576, CharacterAbility.Charisma, false);
            view.RestartEncounter();
            Check(view.Revision == 0 && CampfireFeintProfile.IsSelected(view.Snapshot) &&
                view.Snapshot.SourceFeints.Length == 0 && !view.IsTargeting, "restart clears checks and intent");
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
