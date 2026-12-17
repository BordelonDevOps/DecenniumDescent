#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// -batchmode -quit -executeMethod CampfireGuardianProbe.Verify (graphics required).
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

public static class CampfireGuardianProbe
{
    public static void Verify()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use an isolated batch Editor.");
        var folder = Path.GetFullPath("../artifacts/campfire-guardian");
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "HUD_GUARDIAN.txt")) { AutoFlush = true };
        var go = new GameObject("Transient Guardian HUD") { hideFlags = HideFlags.HideAndDontSave };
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
                CampfireOffscreen.Capture(doc, Path.Combine(folder, "Guardian" + name + width + ".png"),
                    width, width == 1280 ? 720 : 640);
        }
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
        const string challenge = "ability-UseRighteousChallenge", bolster = "ability-UseBolsteringPresence";
        Button Portrait(string id) => Get<VisualElement>("party").Children().OfType<Button>().Single(b => (string)b.userData == id);
        void Cancel() => Press(doc.rootVisualElement.Q<Button>(className: "targeting-cancel"));
        CampfireSourceSession Restore(byte[] data)
        {
            var loaded = new CampfireSourceSession(1, data);
            Call("Restore", (Func<CampfireSourceSession>)(() => loaded));
            Check(Get<CampfireSourceSession>("session") == loaded && data.SequenceEqual(loaded.Save())
                  && view.SelectedActor == Roster.Paladin && view.CanIssueWorldIntent
                  && !view.AutoPartyEnabled && !view.IsTargeting && popups.ActiveCount == 0,
                "strict manual restore, no transient aim, commands or floating text");
            return loaded;
        }
        void Settle(Command command)
        {
            var job = Get<Task>("pendingCommand");
            Check(view.InputBusy && job != null && !view.ConfirmAbilityTarget() && Get<Task>("pendingCommand") == job,
                command.Kind + " single dispatch, repeat blocked");
            if (!job.Wait(TimeSpan.FromSeconds(45))) throw new TimeoutException(command.Kind + " did not complete");
            Call("Update");
            var s = view.Snapshot;
            Check(!view.InputBusy && !view.IsTargeting && view.Revision == command.ExpectedRevision + 1
                  && command.MatchesReceipt(s.Receipts.Single(x => x.Revision == s.Revision))
                  && !s.BonusActions.Single(x => x.ActorId == Roster.Paladin).Available,
                command.Kind + " exact receipt, one Bonus Action spent");
        }
        void Spent(string card, CampfireSourceSession session)
        {
            var saved = session.Save();
            Press(Find(card));
            Check(!view.IsTargeting && !view.InputBusy && Find(card).ClassListContains("ability-spent")
                  && Find(card).Q<Label>(className: "ability-state").text == "USED"
                  && Get<ScrollView>("actions").Q<Button>() == null
                  && Get<ScrollView>("actions").Q<Label>().text.Contains("already used")
                  && saved.SequenceEqual(session.Save()), card + " explains spent use and cannot repeat");
            Call("HideContext");
            long count = popups.Count;
            Restore(saved);
            Check(Find(card).ClassListContains("ability-spent") && popups.Count == count,
                card + " spent state persists without replaying feedback");
        }
        void Trial(byte[] data, bool presence)
        {
            var session = Restore(data);
            var s = view.Snapshot;
            long revision = view.Revision, count = popups.Count;
            bool Unchanged() => !view.InputBusy && view.Revision == revision && popups.Count == count && data.SequenceEqual(session.Save());
            Check(CampfireGuardianProfile.IsSelected(s) && s.Encounter.CurrentActor == Roster.Paladin
                  && s.SourceChallenge == null && s.SourceBolstering == null && Unchanged(),
                "fresh-run Paladin combat fixture before either use");
            foreach (var id in new[] { challenge, bolster })
                Check(Find(id).parent.name == "ability-row-class" && Find(id).ClassListContains("ability-ready")
                      && Find(id).Q<CampfireAbilityIcon>() != null, id + " ready in Class with glyph");
            var enemy = view.AvailableOptions.First(c => c.Kind == CommandKind.UseRighteousChallenge);
            if (!presence)
            {
                Press(Find(challenge));
                Aim(Roster.Paladin);
                Check(!view.AimIsValid && !view.ConfirmAbilityTarget() && !view.AimCanAttemptApproach && Unchanged(),
                    "friendly Challenge refused, no movement, payment or roll");
                Aim(enemy.Target);
                Check(view.AimIsValid && view.AimedActor == enemy.Target && !view.TargetingPointerHint.Contains("DC")
                      && ObservationRules.CanSee(s, Roster.Paladin, enemy.Target)
                      && string.IsNullOrEmpty(Get<Label>("feedback").text) && Unchanged(),
                    "Challenge on visible target only, no prediction");
                Shot("ChallengeAim");
                Cancel();
                Check(!view.IsTargeting && !view.HasAim && Unchanged(), "cancel discards Challenge aim");
                Press(Find(challenge));
                Aim(enemy.Target);
                if (!view.ConfirmAbilityTarget()) throw new InvalidOperationException("Challenge refused");
                Settle(enemy);
                var result = view.Snapshot.SourceChallenge;
                string label = result.Success ? "RESISTED" : "WIS SAVE FAILED";
                Check(result.TargetId == enemy.Target && result.Revision == view.Revision
                      && Get<Label>("feedback").text.Contains(result.Success ? "resists" : "fails")
                      && Get<Label>("journal").text.Contains(result.Success ? "resists" : "challenged")
                      && popups.Count == count + 1 && popups.Last.TargetId == enemy.Target && popups.Last.Amount == 0
                      && popups.Last.Metric == "CHALLENGE" && popups.Last.Label == label,
                    label + " visible in feedback, journal and nondamage popup");
                view.HoverTarget(enemy.Target);
                Shot("ChallengeResult");
                Spent(challenge, session);
                view.HoverTarget(enemy.Target);
                Check(Get<Label>("targetState").text.Contains("Challenged") == !result.Success,
                    "target card matches saved outcome");
                return;
            }

            var best = view.AvailableOptions.Where(c => c.Kind == CommandKind.UseBolsteringPresence
                && CampfireGuardianProfile.Recipients(c.X).Contains(Roster.Paladin))
                .OrderByDescending(c => CampfireGuardianProfile.Recipients(c.X).Length).First();
            string[] recipients = CampfireGuardianProfile.Recipients(best.X);
            Press(Find(bolster));
            Button confirm = Find("bolster-confirm");
            Check(view.TargetingKind == CommandKind.UseBolsteringPresence && !confirm.enabledInHierarchy
                  && Portrait(Roster.Paladin).ClassListContains("bolster-offered") && Unchanged(),
                "empty selection cannot dispatch, self offered");
            Aim(enemy.Target);
            Check(!view.AimIsValid && !view.ConfirmAbilityTarget() && Unchanged(), "enemy excluded from Bolster");
            Aim(Roster.Paladin);
            Check(view.AimIsValid && view.ConfirmAbilityTarget() && confirm.enabledInHierarchy
                  && Portrait(Roster.Paladin).ClassListContains("bolster-picked") && Unchanged(),
                "world click adds self to preview only");
            Press(Portrait(Roster.Paladin));
            Check(!confirm.enabledInHierarchy && view.SelectedActor == Roster.Paladin && Unchanged(),
                "portrait toggles self off to empty without dispatch");
            Press(Portrait(Roster.Paladin));
            Cancel();
            Check(!view.IsTargeting && !view.HasAim && !Portrait(Roster.Paladin).ClassListContains("bolster-picked")
                  && Unchanged(), "cancel discards all Bolster choices");
            Press(Find(bolster));
            Check(!confirm.enabledInHierarchy && Unchanged(), "fresh selection required each time");
            foreach (string id in recipients.Reverse())
            {
                Press(Portrait(id));
                Check(view.SelectedActor == Roster.Paladin && Portrait(id).ClassListContains("bolster-picked")
                      && Unchanged(), "add " + id + " from portrait without actor switch or spend");
            }
            foreach (string id in CampfireSourceScenario.Party.Except(recipients))
            {
                Aim(id);
                Check(!view.AimIsValid && !view.ConfirmAbilityTarget() && Unchanged(),
                    "ineligible additional recipient refused " + id);
                Press(Portrait(id));
                Check(!Portrait(id).ClassListContains("bolster-picked") && Unchanged(), "blocked portrait cannot change set");
            }
            Aim(Roster.Paladin);
            Check(confirm.text.Contains(recipients.Length + " / 3") && confirm.enabledInHierarchy
                  && string.IsNullOrEmpty(Get<Label>("feedback").text) && Unchanged(),
                "explicit confirmation offered for " + string.Join(", ", recipients));
            Shot("BolsterChoice");
            Press(confirm);
            Settle(best);
            var grant = view.Snapshot.SourceBolstering;
            Check(grant.Mask == best.X && grant.Revision == view.Revision && Get<Label>("feedback").text.Contains("Bolstering")
                  && Get<Label>("journal").text.Contains("Bolstered"), "committed exact selected set with feedback and journal");
            foreach (string id in recipients)
            {
                var hitPoints = view.Snapshot.Lives.Single(x => x.ActorId == id);
                long delta = hitPoints.TemporaryHp - s.Lives.Single(x => x.ActorId == id).TemporaryHp;
                Check(delta == 2 && hitPoints.Hp == s.Lives.Single(x => x.ActorId == id).Hp
                      && Portrait(id).Q<Label>(className: "party-temp").text == "+2"
                      && popups.History.Any(x => x.TargetId == id && x.Revision == view.Revision
                          && x.Metric == "TEMP" && x.Amount == delta && x.Label == "BOLSTERED"),
                    id + " actual temporary HP gain only, visible on portrait and popup");
            }
            view.HoverTarget(Roster.Paladin);
            Shot("BolsterResult");
            Spent(bolster, session);
            foreach (string id in recipients)
            {
                view.HoverTarget(id);
                Check(Get<Label>("targetState").text.Contains("Bolstered") && Portrait(id).Q<Label>(className: "party-temp").text == "+2",
                    "restored bonus and temporary HP visible for " + id);
            }
        }
        try
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss");
            if (!sheet) throw new InvalidOperationException("Campfire USS missing");
            view.Configure(sheet, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            Call("Initialize");
            view.SelectActor(Roster.Paladin);
            Check(view.IsPreparing && CampfireGuardianProfile.IsSelected(view.Snapshot) && view.Revision == 0
                && Find(challenge) == null && Find(bolster) == null, "no precombat Challenge or Bolster");
            var raw = File.ReadAllBytes(Path.Combine(folder, "fixtures", "ready.bin"));
            Trial(raw, false);
            Trial(raw, true);
            view.RestartEncounter();
            Check(view.Revision == 0 && CampfireGuardianProfile.IsSelected(view.Snapshot) && !view.IsTargeting
                && view.Snapshot.SourceChallenge == null && view.Snapshot.SourceBolstering == null,
                "restart clears both uses and targeting");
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
