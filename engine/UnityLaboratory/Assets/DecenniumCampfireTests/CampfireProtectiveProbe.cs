#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// -batchmode -quit -executeMethod CampfireProtectiveProbe.Verify (graphics required).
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

public static class CampfireProtectiveProbe
{
    public static void Verify()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Use an isolated batch Editor.");
        var folder = Path.GetFullPath("../artifacts/campfire-protective");
        Directory.CreateDirectory(folder);
        using var log = new StreamWriter(Path.Combine(folder, "HUD_PROTECTIVE.txt")) { AutoFlush = true };
        var go = new GameObject("Transient Protective HUD") { hideFlags = HideFlags.HideAndDontSave };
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
                CampfireOffscreen.Capture(doc, Path.Combine(folder, "Protective" + name + width + ".png"),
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
        const string card = "ability-UseProtectiveStance", accept = "interpose-accept", decline = "interpose-decline";
        const string paladin = Roster.Paladin;
        VisualElement Prompt() => doc.rootVisualElement.Q("interpose-card");
        bool Offered() => Prompt() != null && Find(accept)?.enabledInHierarchy == true && Find(decline)?.enabledInHierarchy == true
            && doc.rootVisualElement.Query<Button>(className: "interpose-choice").ToList().Count == 2;
        bool Reaction(Snapshot state) => state.WorldIntervals.Single(x => x.ActorId == paladin).ReactionAvailable;
        ActorLifeRecord Life(Snapshot state, string actor) => state.Lives.Single(x => x.ActorId == actor);
        CampfireSourceSession Restore(byte[] raw)
        {
            long count = popups.Count;
            var session = new CampfireSourceSession(1, raw);
            Call("Restore", (Func<CampfireSourceSession>)(() => session));
            Check(Get<CampfireSourceSession>("session") == session && raw.SequenceEqual(session.Save())
                  && !view.InputBusy && !view.IsTargeting && !view.AutoPartyEnabled && popups.ActiveCount == 0
                  && popups.Count == count && CampfireProtectiveProfile.IsSelected(view.Snapshot),
                "strict manual restore, no transient input or replayed popup");
            return session;
        }
        void Settle(Command offered)
        {
            var job = Get<Task>("pendingCommand");
            Check(view.InputBusy && job != null, offered.Kind + " dispatch");
            view.Execute(offered);
            Check(Get<Task>("pendingCommand") == job, "repeat dispatch blocked");
            if (!job.Wait(TimeSpan.FromSeconds(45))) throw new TimeoutException(offered.Kind + " did not complete");
            Call("Update");
            var state = view.Snapshot;
            Check(!view.InputBusy && view.Revision == offered.ExpectedRevision + 1
                  && offered.MatchesReceipt(state.Receipts.Single(x => x.Revision == state.Revision)),
                "settled " + offered.Kind + " with exact receipt");
        }
        void Activation(byte[] raw)
        {
            var session = Restore(raw);
            var before = view.Snapshot;
            var command = view.AvailableOptions.Single(c => c.Kind == CommandKind.UseProtectiveStance);
            Check(view.SelectedActor == paladin && view.CanIssueWorldIntent && Find(card).parent.name == "ability-row-class"
                  && Find(card).ClassListContains("ability-ready") && Find(card).Q<CampfireAbilityIcon>() != null,
                "Paladin Class card has an active glyph");
            Press(Find(card));
            Check(!view.IsTargeting && Find("protective-enter") != null && raw.SequenceEqual(session.Save()),
                "self stance asks for confirmation with no spend or world target");
            Shot("Enter");
            view.CancelPlayerIntent();
            Check(Get<VisualElement>("contextPanel").style.display == DisplayStyle.None && raw.SequenceEqual(session.Save()),
                "cancel activation without payment");
            Press(Find(card));
            Press(Find("protective-enter"));
            Settle(command);
            var s = view.Snapshot;
            Check(s.SourceProtective.Revision == view.Revision && SourceProtectiveRules.Active(s)
                  && !s.BonusActions.Single(x => x.ActorId == paladin).Available && Reaction(s) == Reaction(before),
                "activation spent Bonus Action only");
            view.HoverTarget(paladin);
            string ac = "AC " + SourceProtectiveRules.ArmorClass(s);
            Check(Find(card).ClassListContains("protection-active")
                  && Find(card).Q<Label>(className: "ability-state").text == ac
                  && Get<Label>("targetState").text.Contains(ac) && Get<Label>("feedback").text.Contains(ac)
                  && Get<Label>("journal").text.Contains(ac), "active card, target, feedback and journal show " + ac);
            Shot("Active");
            var saved = session.Save();
            Press(Find(card));
            Check(Get<ScrollView>("actions").Q<Button>() == null && !view.InputBusy && saved.SequenceEqual(session.Save()),
                "stance cannot be spent again");
            Call("HideContext");
            Restore(saved);
            Check(Find(card).ClassListContains("protection-active") && !Offered(), "restored active stance is not itself a reaction prompt");
        }
        void Decision(byte[] raw, bool pay)
        {
            var session = Restore(raw);
            var before = view.Snapshot;
            var offer = before.SourceProtective.Pending;
            var chosen = view.AvailableOptions.Single(c => c.Kind == CommandKind.RespondInterpose && c.X == (pay ? 1 : 0));
            long count = popups.Count;
            bool Waiting() => !view.InputBusy && !view.CanIssueWorldIntent && view.SelectedActor == paladin
                && view.Revision == before.Revision && raw.SequenceEqual(session.Save()) && Offered() && popups.Count == count;
            Check(Waiting() && Reaction(before) && chosen.Target == offer.AttackId
                  && view.AvailableOptions.Count == 2 && view.AvailableOptions.All(c => c.Kind == CommandKind.RespondInterpose)
                  && Find("ability-RespondInterpose") == null && Get<VisualElement>("contextPanel").style.display == DisplayStyle.None,
                "one pending reaction prompt with both answers, no duplicate action or movement");
            string title = Prompt().Q<Label>(className: "interpose-title").text;
            string info = Prompt().Q<Label>(className: "interpose-detail").text;
            Check(title.Contains(CampfireAmbushView.Name(offer.TargetId)) && title.Contains(offer.Damage.ToString())
                  && info.Contains((offer.Damage - offer.Amount) + " before temp HP") && info.Contains(offer.Amount + " directly to HP")
                  && (Prompt().Q<Label>(className: "interpose-risk") != null) == (Life(before, paladin).Hp <= offer.Amount),
                title + " · " + info.Replace("\n", " "));
            view.CancelPlayerIntent();
            view.SelectActor(offer.TargetId);
            view.ShowAbilityActions(CommandKind.AttackMeleeWeapon);
            Field("nextEnemy").SetValue(view, -1f);
            Call("Update");
            Check(Waiting(), "Esc, portrait change, unrelated ability and auto enemies cannot dismiss or spend");
            if (pay)
            {
                Shot("Pending");
                Press(Find("party-switch"));
                Check(view.AutoPartyEnabled && Waiting() && Prompt().Q<Label>("interpose-control").text.Contains("ESC"),
                    "Auto Party requires explicit request and offers takeover");
                view.CancelPlayerIntent();
                Check(!view.AutoPartyEnabled && Waiting(), "Esc takes manual control without answering");
            }
            Press(Find(pay ? accept : decline));
            Settle(chosen);
            var s = view.Snapshot;
            var result = s.SourceProtective.Last;
            Check(Prompt() == null && s.SourceProtective.Pending == null && result.Revision == s.Revision
                  && result.Offer.AttackId == offer.AttackId && result.Accepted == pay
                  && result.Transferred == (pay ? offer.Amount : 0) && Reaction(s) != pay,
                pay ? "one Reaction paid and one transfer" : "declined with Reaction kept");
            var owner = Life(before, paladin);
            var now = Life(s, paladin);
            Check(owner.Hp - now.Hp == Math.Min(owner.Hp, result.Transferred) && owner.TemporaryHp == now.TemporaryHp
                  && Get<Label>("journal").text.Contains(pay ? "redirected" : "declined"),
                "direct Paladin HP only, journal reflects decision");
            foreach (string id in new[] { paladin, offer.TargetId })
            {
                var hits = popups.History.Skip((int)count).Where(x => x.TargetId == id).ToArray();
                var old = Life(before, id);
                var current = Life(s, id);
                Check(hits.Where(x => x.Metric == "HP").Sum(x => x.Amount) == current.Hp - old.Hp
                      && hits.Where(x => x.Metric == "TEMP").Sum(x => x.Amount) == current.TemporaryHp - old.TemporaryHp
                      && (id != paladin || (pay ? hits.Length == 1 && hits[0].Label == "INTERPOSED" && !hits[0].Critical : hits.Length == 0)),
                    id + " HP " + old.Hp + " to " + current.Hp + " · temp " + old.TemporaryHp + " to " + current.TemporaryHp
                    + " · exact separate feedback");
            }
            Shot(pay ? "Accepted" : "Declined");
            Restore(session.Save());
            Check(Prompt() == null && view.Snapshot.SourceProtective.Last.Accepted == pay
                  && Reaction(view.Snapshot) != pay, "answered save cannot reopen this hit");
        }
        try
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss");
            if (!sheet) throw new InvalidOperationException("Campfire USS missing");
            view.Configure(sheet, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            Call("Initialize");
            view.SelectActor(paladin);
            Check(view.IsPreparing && view.Revision == 0 && CampfireProtectiveProfile.IsSelected(view.Snapshot)
                && Find(card) == null && Prompt() == null, "fresh preparation has no stance activation or prompt");
            Activation(File.ReadAllBytes(Path.Combine(folder, "fixtures", "ready.bin")));
            var pending = File.ReadAllBytes(Path.Combine(folder, "fixtures", "pending.bin"));
            Decision(pending, true);
            Decision(pending, false);
            view.RestartEncounter();
            Check(view.Revision == 0 && CampfireProtectiveProfile.IsSelected(view.Snapshot)
                && view.Snapshot.SourceProtective == null && Prompt() == null, "restart clears protective state");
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
