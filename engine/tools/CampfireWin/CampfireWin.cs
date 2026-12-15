using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Decennium.Foundation;
using Decennium.Foundation.Laboratory;
using K = Decennium.Foundation.CommandKind;
using Camp = Decennium.Foundation.Laboratory.CampfireSourceScenario;

// An input script, never a policy. Every party input is taken from the current
// session menu. Every dwarf command comes exclusively from the built-in host.
public sealed class CampfireWin
{
    static readonly string Paladin = Camp.Party[0], Cleric = Camp.Party[1],
        Soldier = Camp.Party[2], Thief = Camp.Party[3];
    static readonly int[] Checkpoints = { 0, 16, 44, 79, 190, 240, 249, 289, 329, 415, 470, 490, 509, 545, 564, 565, 566, 567, 568 };
    readonly CampfireSourceSession host = new CampfireSourceSession(seed: 1, approach: true, finish: true);
    readonly string output;
    readonly List<object> saves = new List<object>();
    readonly Stopwatch timer = Stopwatch.StartNew();
    Snapshot state;
    string actor;
    int partyCommands, enemyCommands;

    CampfireWin(string dir)
    {
        output = dir;
        File.WriteAllText(Path.Combine(output, "player.tsv"), "Revision\tRound\tActor\tAction\tChoice\tCell after\tHP change\n");
        state = host.Capture();
        Check(state.Revision == 0 && state.WireSchemaVersion == 134 && !state.InventoryCombat, "Expected fresh source134 preparation.");
        Checkpoint();
    }

    public static void Run(string dir)
    {
        var game = new CampfireWin(dir);
        game.Prepare();
        for (int round = 1; round <= 21; round++) game.Fight(round);
        game.Verify();
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    // Pick the actual offered boundary, including partial seconds. Do not
    // synthesize clock jumps or skip the encounter on the final approach step.
    void Prepare()
    {
        actor = Thief;
        Play(K.BeginPoisonPreparation);
        Continue(2);
        Play(K.ApplyPreparedPoison, c => c.Target == Thief + ".shortsword.1");
        Continue();
        actor = Soldier;
        Continue();
        Play(K.DoffPortableShield);
        Continue();
        Play(K.HandlePortableEquipment, c => c.Inventory.Handling == HandlingKind.Drop && c.Target == Soldier + ".shield.1");
        Continue(2);
        Play(K.ReloadRepeatingCrossbow);
        Continue();
        actor = Cleric;
        Play(K.HandleMeleeWeapon, c => c.Inventory.Handling == HandlingKind.Retrieve && c.Target == Cleric + ".mace.1");
        Continue();
        actor = Thief;
        Play(K.BeginCampfireApproach);
        for (int column = 1; column <= 3; column++) {
            foreach (string member in new[] { Thief, Cleric, Soldier, Paladin }) {
                actor = member;
                East();
                Continue(column == 2 && (actor == Thief || actor == Paladin) ? 2 : 1);
            }
        }
        actor = Thief;
        East();
        Continue();
        Check(state.InventoryCombat && state.Encounter?.Round == 1, "Expected detection on the fourth east step.");
    }

    void Continue(int ticks = 1)
    {
        for (int i = 0; i < ticks; i++) Play(K.AdvanceClock);
    }

    void East() => Play(K.BeginWorldStep, c => c.X == 1 && c.Y == 0 && c.Target == "walk");
    void Step(int x, int y) => Play(K.TacticalStep, c => c.X == x && c.Y == y);

    void Attack(int dwarf, K kind = K.AttackMeleeWeapon)
    {
        string target = Camp.Enemies[dwarf - 1];
        Check(ObservationRules.CanSee(state, actor, target), "Target is not visible to " + actor);
        Play(kind, c => c.Target == target && (kind != K.AttackMeleeWeapon ||
            c.Combat.Knockout == AttackKnockoutMode.OrdinaryOutcome &&
            c.Combat.PressInstruction == PressHitInstruction.KeepExisting &&
            c.Combat.WeaponGripHands == 1 &&
            c.Combat.WeaponAbility == (actor == Thief ? CharacterAbility.Dexterity : CharacterAbility.Strength)));
    }

    void Turn(string member, int round)
    {
        actor = member;
        CommandResult enemy;
        while ((enemy = host.StepEnemy()) != null) Record(enemy, null);
        Check(state.Encounter.CurrentActor == actor && state.Encounter.Round == round,
            "Unexpected initiative before " + actor + " round " + round);
        if (actor == Paladin) {
            // Select the largest offered group, using menu order for ties.
            int count = host.Options(actor).Where(c => c.Kind == K.SelectMercyBeneficiaries)
                .Max(c => c.MercySelection.BeneficiaryIds.Count);
            Play(K.SelectMercyBeneficiaries, c => c.MercySelection.BeneficiaryIds.Count == count);
        }
        var stance = actor == Soldier ? CombatStance.Focused : CombatStance.Guarded;
        if (host.Options(actor).Any(c => c.Kind == K.SelectCombatStance))
            Play(K.SelectCombatStance, c => c.Combat.Stance == (int)stance);
    }

    void Fight(int round)
    {
        Turn(Thief, round);
        if (round == 1) { Step(8, 2); Step(9, 3); Step(10, 3); }
        if (round == 9) { Step(11, 2); Step(12, 2); Step(13, 3); Step(12, 4); Step(11, 5); }
        if (round >= 2 && round <= 10) Attack(round <= 3 ? 2 : round <= 6 ? 1 : round <= 8 ? 4 : 5);
        Play(K.EndRegularTurn);

        Turn(Cleric, round);
        if (round == 1) {
            Step(8, 2); Attack(2, K.UseDivineSmite);
            Step(9, 3); Step(10, 2); Step(11, 3);
        } else if (round <= 5) Play(K.UseHealingRite, c => c.Target == Cleric);
        else if (round <= 9) {
            Attack(round <= 8 ? 4 : 5, K.UseDivineSmite);
            if (round == 9) { Step(12, 4); Step(12, 5); }
        } else if (round <= 20) {
            if (round == 15) Step(13, 6);
            Attack(round <= 14 ? 6 : 3);
        }
        Play(K.EndRegularTurn);

        Turn(Paladin, round);
        if (round == 1) { Step(7, 2); Step(8, 3); Step(9, 3); }
        if (round == 6) { Step(10, 2); Step(11, 2); Step(12, 3); }
        if (round == 9) { Step(12, 4); Step(13, 5); Step(12, 6); }
        if (round >= 2) Attack(round == 2 ? 2 : round <= 5 ? 1 : round <= 8 ? 4 : round <= 14 ? 6 : 3);
        if (round == 2 || round == 3) {
            Play(K.ResolveMercifulSmite, c => c.MercifulSmite.RpPaid == 2);
            Play(K.AllocateMercifulSmiteHealing, c => c.SmiteHealing.Allocations.Any(a => a.TargetId == Cleric && a.Points == 3));
        }
        if (round == 21) {
            Play(K.EndFixedEncounter);
            return;
        }
        Play(K.EndRegularTurn);

        Turn(Soldier, round);
        if (round == 1) { Step(7, 2); Step(8, 2); }
        if (round % 6 == 0) Play(K.ReloadRepeatingCrossbow);
        else Attack(round <= 2 ? 2 : round <= 5 ? 1 : round <= 8 ? 4 : round <= 14 ? 5 : 3, K.SniperShot);
        if (round == 2) Step(9, 2);
        Play(K.EndRegularTurn);
    }

    void Play(K kind, Func<Command, bool> filter = null)
    {
        var input = host.Options(actor).FirstOrDefault(c => c.Kind == kind && (filter == null || filter(c)));
        Check(input != null, "Choice unavailable at r" + state.Revision + " " + actor + " " + kind);
        Record(host.SubmitPlayer(input), input);
    }

    void Record(CommandResult result, Command input)
    {
        Check(result.Outcome == Outcome.Committed && result.Revision == state.Revision + 1, "Commit failed " + result.Code);
        var before = state;
        state = host.Capture();
        var receipt = state.Receipts.Last();
        var cmd = CommandHistory.Read(receipt);
        Check(state.Revision == result.Revision && receipt.Revision == result.Revision, "Missing receipt");
        if (input == null) {
            Check(receipt.Principal == "camp.enemies" && Camp.Enemies.Contains(cmd.Actor), "Unexpected NPC principal");
            enemyCommands++;
        } else {
            string principal = cmd.Kind == K.AdvanceClock ? "camp.approach-clock" : "camp.player";
            Check(receipt.Principal == principal && input.Id == receipt.Id && Camp.Party.Contains(cmd.Actor), "Unexpected player receipt");
            partyCommands++;
        }

        // Detached observations for evidence only. No decisions consume this trace.
        long round = before.Encounter?.Round ?? 0;
        string hp = string.Join(", ", state.Lives.Select(l => {
            var prior = before.Lives.Single(x => x.ActorId == l.ActorId);
            return prior.Hp == l.Hp && prior.Dead == l.Dead ? null :
                Name(l.ActorId) + " " + prior.Hp + " to " + (l.Dead ? "dead" : l.Hp.ToString());
        }).Where(x => x != null));
        var body = state.Actors.Single(a => a.Id == cmd.Actor);
        File.AppendAllText(Path.Combine(output, "trace.jsonl"), JsonSerializer.Serialize(new {
            receipt.Revision, round, receipt.Principal, receipt.Id, cmd.Actor, action = cmd.Kind.ToString(),
            cmd.Target, cmd.X, cmd.Y, receipt.Fingerprint, bodyX = body.X, bodyY = body.Y, hp, elapsedMs = timer.ElapsedMilliseconds
        }) + "\n");
        if (input != null) {
            File.AppendAllText(Path.Combine(output, "player.tsv"), string.Join("\t", receipt.Revision, round, Name(cmd.Actor),
                cmd.Kind, Choice(cmd), body.X + "," + body.Y, hp) + "\n");
        }
        if (Checkpoints.Contains((int)state.Revision)) Checkpoint();
    }

    static string Name(string actorId) => actorId?.Replace("camp.party.", "").Replace("camp.deep-dwarf.", "Dwarf ") ?? "";

    static string Choice(Command cmd)
    {
        switch (cmd.Kind) {
            case K.SelectCombatStance: return ((CombatStance)cmd.Combat.Stance).ToString();
            case K.SelectMercyBeneficiaries: return string.Join(", ", cmd.MercySelection.BeneficiaryIds.Select(Name));
            case K.ResolveMercifulSmite: return cmd.MercifulSmite.RpPaid + " RP";
            case K.AllocateMercifulSmiteHealing:
                return string.Join(", ", cmd.SmiteHealing.Allocations.Select(a => Name(a.TargetId) + " +" + a.Points));
            case K.AttackMeleeWeapon: return Name(cmd.Target) + " 1h " + cmd.Combat.WeaponAbility + " " + cmd.Combat.PressInstruction;
            case K.AdvanceClock: return cmd.X + "/" + cmd.Y + " s";
            case K.TacticalStep: return cmd.X + "," + cmd.Y;
            case K.BeginWorldStep: return "east";
            case K.EndRegularTurn:
            case K.EndFixedEncounter: return "";
            case K.HandlePortableEquipment:
            case K.HandleMeleeWeapon: return cmd.Inventory.Handling + " " + Name(cmd.Target);
            default: return Name(cmd.Target);
        }
    }

    static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    void Checkpoint()
    {
        byte[] bytes = host.Save();
        string file = "r" + state.Revision + ".ddsave";
        File.WriteAllBytes(Path.Combine(output, file), bytes);
        saves.Add(new { state.Revision, file, sha256 = Hash(bytes), round = state.Encounter?.Round, actor = state.Encounter?.CurrentActor });
    }

    void Verify()
    {
        Check(state.Revision == 568 && state.Encounter.Round == 21 && !state.InventoryCombat &&
            host.BattleFinished && host.BattleOutcome == "Victory" &&
            Camp.Enemies.All(id => state.Lives.Single(l => l.ActorId == id).Dead), "Expected six dead and closed victory");
        long playMs = timer.ElapsedMilliseconds;
        byte[] terminal = host.Save();

        // Reconstruct the entire external terminal save with full verification.
        var restored = new CampfireSourceSession(seed: 1, saved: terminal, fullReplay: true);
        Check(restored.BattleFinished && restored.BattleOutcome == "Victory" && restored.Save().SequenceEqual(terminal),
            "Terminal restoration mismatch");

        // Restore a late turn, then repeat a mixed party/NPC suffix through
        // ordinary admission and compare its receipts and complete save bytes.
        var anchor = File.ReadAllBytes(Path.Combine(output, "r545.ddsave"));
        var replay = new CampfireSourceSession(seed: 1, saved: anchor);
        Check(replay.Save().SequenceEqual(anchor), "Late checkpoint restoration mismatch");
        int replayed = 0;
        foreach (var expected in state.Receipts.Skip(545)) {
            var cmd = CommandHistory.Read(expected);
            CommandResult result = expected.Principal == "camp.enemies" ? replay.StepEnemy() :
                replay.SubmitPlayer(replay.Options(cmd.Actor).Single(c => c.Id == expected.Id));
            Check(result?.Outcome == Outcome.Committed && result.Revision == expected.Revision, "Replay commit mismatch");
            var actual = replay.Capture().Receipts.Last();
            Check(actual.Principal == expected.Principal && actual.Id == expected.Id && actual.Fingerprint == expected.Fingerprint,
                "Replay receipt mismatch r" + expected.Revision);
            replayed++;
        }
        Check(replayed == 23 && replay.BattleOutcome == "Victory" && replay.Save().SequenceEqual(terminal),
            "Continuation did not reproduce the terminal save");
        var party = Camp.Party.Select(id => state.Lives.Single(l => l.ActorId == id)).Select(l => new { l.ActorId, l.Hp, l.Dead });
        var report = new {
            status = "PASS", seed = 1, freshPreparation = true, state.WireSchemaVersion, state.ContentFingerprint,
            state.Revision, state.Encounter.Round, host.BattleOutcome, host.BattleFinished, partyCommands, enemyCommands,
            enemiesDead = Camp.Enemies.Count(), party, sniperShots = state.Receipts.Count(r => CommandHistory.Read(r).Kind == K.SniperShot),
            reloadsIncludingPreparation = state.Receipts.Count(r => CommandHistory.Read(r).Kind == K.ReloadRepeatingCrossbow),
            fullRestore = true, replayFrom = 545, replayed, identicalBytes = true, sha256 = Hash(terminal),
            playMs, totalMs = timer.ElapsedMilliseconds, saves
        };
        File.WriteAllText(Path.Combine(output, "victory.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
    }
}
