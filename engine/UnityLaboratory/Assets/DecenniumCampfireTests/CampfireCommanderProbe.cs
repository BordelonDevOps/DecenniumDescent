#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using UnityEngine;
using UnityEngine.UIElements;

// Used by the batch HUD fixture after opening a disposable c1 Soldier turn.
// Dispatch through the actual buttons; the battlefield ray is supplied explicitly.
public static class CampfireCommanderProbe
{
    public static void Check(CampfireAmbushView view, VisualElement ui, bool assessment)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        const string soldier = CampfireSourceRosterContent.Soldier;
        var before = view.Snapshot;
        T Get<T>(string field) => (T)typeof(CampfireAmbushView).GetField(field, flags).GetValue(view);
        var session = Get<CampfireSourceSession>("session");
        var saved = session.Save();
        var kind = assessment ? CommandKind.TacticalAssessment : CommandKind.SuppressionFire;
        int passed = 0;
        void Require(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(kind + " r" + view.Revision + " " + label);
            passed++;
        }
        bool Unchanged() => !view.InputBusy && view.Revision == before.Revision
            && view.SelectedActor == soldier && saved.SequenceEqual(session.Save());
        var invoke = typeof(Clickable).GetMethod("Invoke", flags | BindingFlags.Public, null, new[] { typeof(EventBase) }, null);
        void Press(Button b)
        {
            if (b == null || !b.enabledInHierarchy || b.style.display == DisplayStyle.None)
                throw new InvalidOperationException("Missing control " + b?.name + " at " + view.Revision);
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = b;
            invoke.Invoke(b.clickable, new object[] { evt });
        }
        Button Portrait(string id) => Get<VisualElement>("party").Children().OfType<Button>().Single(b => (string)b.userData == id);
        void Aim(string id)
        {
            var body = view.Snapshot.Actors.Single(a => a.Id == id);
            view.PreviewAbilityTarget(id, body.X, body.Y);
        }
        void Cancel() => Press(ui.Q<Button>(className: "targeting-cancel"));
        Button Card() => ui.Q<Button>("ability-" + kind);
        int Loaded(Snapshot s) => s.RepeatingCrossbows.Single(x => x.OwnerId == soldier).LoadedBoltLots.Count;
        Require(CampfireCommanderProfile.IsSelected(before) && view.SelectedActor == soldier &&
            view.CanIssueWorldIntent && Card().ClassListContains("ability-ready"), "ready Soldier");
        Press(Card());
        Require(view.IsTargeting && !view.HasAim && Unchanged(), "pure targeting entry");
        Command expected;
        if (assessment)
        {
            expected = view.AvailableOptions.First(c => c.Kind == kind);
            string ally = expected.Combat.WeaponId;
            Aim(expected.Target);
            Require(!view.AimIsValid && !view.ConfirmAbilityTarget() && Unchanged(), "no implicit ally");
            Press(Portrait(soldier));
            Require(!Portrait(soldier).ClassListContains("bolster-picked") && Unchanged(), "no self");
            Aim(ally);
            Require(view.AimIsValid && view.ConfirmAbilityTarget() && Portrait(ally).ClassListContains("bolster-picked")
                && Unchanged(), "world ally preview");
            Cancel();
            Require(!view.IsTargeting && !Portrait(ally).ClassListContains("bolster-picked") && Unchanged(), "cancel clears ally");
            Press(Card());
            Press(Portrait(ally));
            Aim(expected.Target);
            Require(view.AimIsValid && Portrait(ally).ClassListContains("bolster-picked")
                && !view.TargetingPointerHint.Contains("armor") && !view.TargetingPointerHint.Contains("cover")
                && Unchanged(), "portrait selection and no unpaid observation");
            Require(view.ConfirmAbilityTarget(), "submit Assessment");
        }
        else
        {
            var volley = view.AvailableOptions.First(c => c.Kind == kind && c.SuppressionFire.TargetIds.Length == 3);
            void Place()
            {
                view.PreviewAbilityTarget(null, volley.X, volley.Y);
                Require(view.IsGroundTargeting && view.AimIsValid && view.ConfirmAbilityTarget()
                    && !view.IsGroundTargeting && Unchanged(), "place without payment");
            }
            view.PreviewAbilityTarget(null, -1, -1);
            Require(!view.AimIsValid && !view.ConfirmAbilityTarget() && Unchanged(), "invalid square");
            Place();
            var fire = ui.Q<Button>("suppression-fire");
            Require(fire.enabledInHierarchy && fire.text.Contains("3 / 3"), "three marked enemies");
            Press(ui.Q<Button>("suppression-reaim"));
            Require(view.IsGroundTargeting && fire.style.display == DisplayStyle.None && Unchanged(), "re-aim without payment");
            Place();
            Cancel();
            Require(!view.IsTargeting && fire.style.display == DisplayStyle.None && Unchanged(), "cancel clears zone");
            Press(Card());
            Place();
            var targets = view.AvailableOptions.Where(c => c.Kind == kind && c.X == volley.X && c.Y == volley.Y &&
                c.SuppressionFire.TargetIds.Length == 3).First().SuppressionFire.TargetIds;
            foreach (var id in targets)
            {
                Aim(id);
                Require(view.AimIsValid && view.ConfirmAbilityTarget() && Unchanged(), "remove " + id);
            }
            Require(!fire.enabledInHierarchy && fire.text.Contains("0 / 3"), "no empty volley");
            foreach (var id in targets.Reverse())
            {
                Aim(id);
                Require(view.AimIsValid && view.ConfirmAbilityTarget() && Unchanged(), "add " + id);
            }
            Require(fire.enabledInHierarchy && fire.text.Contains("3 / 3"), "explicit volley confirmation");
            expected = volley;
            Press(fire);
        }
        var task = Get<Task>("pendingCommand");
        if (task != null)
        {
            if (!task.Wait(TimeSpan.FromSeconds(45))) throw new TimeoutException();
            typeof(CampfireAmbushView).GetMethod("Update", flags).Invoke(view, null);
        }
        var after = view.Snapshot;
        Require(!view.InputBusy && !view.IsTargeting && after.Revision == before.Revision + 1
            && after.Receipts.Last().Id == expected.Id && CommandHistory.Read(after.Receipts.Last()).Kind == expected.Kind, "committed exactly selected command");
        Require(Loaded(before) - Loaded(after) == (assessment ? 0 : 3), "loaded bolts");
        Require(CampfireActionPresentationCatalog.CommanderRecharge(after, soldier, kind) == 3
            && Card().ClassListContains("ability-cooling"), "paid recharge");
        var detail = Get<Queue<string>>("combatEntries");
        if (assessment)
        {
            var result = session.ReadAssessment(expected, after.Revision);
            view.HoverTarget(expected.Target);
            Require(Get<Label>("targetState").text.Contains(CampfireAmbushView.Name(expected.Combat.WeaponId) + " +1 to hit"), "active aim bonus on hover");
            Require(result.Status == TacticalAssessmentReadStatusV1.Available &&
                detail.Any(x => x.Contains("Tactical Assessment") && x.Contains(result.ArmorCategory) && x.Contains("+1")),
                "paid observation");
        }
        else
        {
            var volley = after.SuppressionFireVolleys.Last();
            foreach (var result in volley.Targets)
            {
                view.HoverTarget(result.TargetActorId);
                Require(Get<Label>("targetState").text.Contains("Speed −10 ft") == result.SlowApplied, "slow visibility follows save");
            }
            Require(volley.Targets.Length == 3 && detail.Any(x => x.Contains("Suppression Fire")
                && x.Contains("DEX DC " + volley.SaveDc) && x.Contains("3 bolts spent")), "volley resolution");
        }
        Debug.Log("Commander HUD " + kind + " r" + view.Revision + " PASS " + passed + " checks");
    }
}
#endif
