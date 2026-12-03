#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static Authority CampSourceAuthority(string actor)
            => CampfireSourceScenario.Party.Contains(actor)
                ? CampfireSourceScenario.PlayerAuthority() : CampfireSourceScenario.EnemyAuthority();

        private static void CampSourceCommit(Simulation simulation, Command command)
        {
            var result = simulation.Execute(CampSourceAuthority(command.Actor), command);
            Require(result.Outcome == Outcome.Committed,
                "Campfire native " + command.Kind + " rejected: " + result.Code);
        }

        private static Command CampSourceRanged(Simulation simulation, CommandKind kind, string target = "", int amount = 0)
        {
            var state = simulation.Capture();
            var weapon = state.RepeatingCrossbows.Single();
            var lot = state.AmmunitionLots.Single();
            return new Command("camp.source." + (state.Revision + 1), weapon.OwnerId, state.Revision, kind, target,
                ranged: new RangedRequest(state.Encounter.CurrentTurnId, weapon.Id,
                    kind == CommandKind.ReloadRepeatingCrossbow ? lot.Id : "", amount));
        }

        private static void CampSourceBegin(Simulation simulation)
        {
            var state = simulation.Capture();
            CampSourceCommit(simulation, new Command("camp.begin", CampfireSourceScenario.Party[0], state.Revision,
                CommandKind.BeginFixedEncounter));
        }

        private static void CampSourceStance(Simulation simulation)
            => CampSourceCommit(simulation, Tac(simulation, CommandKind.SelectCombatStance,
                stance: (int)CombatStance.Aggressive));

        private static void CampSourceAdvance(Simulation simulation, string actor, bool forceNext = false)
        {
            int count = 0;
            do {
                if (!forceNext && simulation.Capture().Encounter.CurrentActor == actor) break;
                CampSourceStance(simulation);
                CampSourceCommit(simulation, Tac(simulation, CommandKind.EndRegularTurn));
                forceNext = false;
                Require(++count <= 10, "Campfire turn calendar did not reach its actual actor.");
            } while (simulation.Capture().Encounter.CurrentActor != actor);
        }

        private static void AddCampfireSourceRosterCases(Dictionary<string, Action> cases, string directory)
        {
            var codec = new SnapshotCodec();
            cases.Add("campfire_source_genesis_contains_exact_four_builds_and_six_creatures", () => {
                var policy = CampfireSourceScenario.CreatePolicy();
                var simulation = World(policy); var state = simulation.Capture();
                string[] classes = { "Paladin", "Cleric", "Soldier", "Thief" };
                int[][] abilities = { new[] {18,10,16,8,12,14}, new[] {13,14,16,9,18,12},
                    new[] {15,16,16,10,13,8}, new[] {8,18,16,13,12,11} };
                long[] hp = {40,35,40,35};
                Require(state.Actors.Length == 10 && state.Characters.Length == 4 && state.Creatures.Length == 6
                    && state.Lives.Length == 10 && state.Clubs.Length == 0 && state.Revision == 0
                    && state.Receipts.Length == 0 && state.CharacterAdvancements.Length == 0
                    && state.CampfireGenesis != null && state.FerryWraith == null,
                    "Genesis used cloned character origins, fake histories, Clubs, or a Ferry declaration.");
                for (int i = 0; i < classes.Length; i++) {
                    var character = state.Characters.Single(x => x.ActorId == CampfireSourceScenario.Party[i]);
                    var life = state.Lives.Single(x => x.ActorId == character.ActorId);
                    Require(character.Abilities.SequenceEqual(abilities[i]) && character.Levels.Count == 4
                        && character.Levels.All(x => x.ClassName == classes[i]) && life.MaximumHp == hp[i]
                        && life.Hp == hp[i] && life.LinkedInjuries.Count == 0 && !life.Dead && !life.Prone,
                        "Source-derived " + classes[i] + " build or explicit initial life allocation differs.");
                }
                foreach (string id in CampfireSourceScenario.Enemies) {
                    var creature = state.Creatures.Single(x => x.ActorId == id);
                    Require(creature.ArmorClass == 13 && creature.MaximumHp == 68 && creature.WalkingSpeed == 40
                        && !state.Characters.Any(x => x.ActorId == id) && !state.Lives.Single(x => x.ActorId == id).Prone,
                        "A CR2 Deep Dwarf became a classed character or gained a seated/Prone substitution.");
                }
                Require(state.ResonancePools.Single(x => x.ActorId == CampfireSourceScenario.Party[0]).Current == 4
                    && state.ResonancePools.Single(x => x.ActorId == CampfireSourceScenario.Party[1]).Current == 9
                    && state.ResonancePools.Single(x => x.ActorId == CampfireSourceScenario.Party[3]).Current == 3
                    && state.ResonancePools.All(x => x.Current == x.Maximum && x.InitialFunding.Revision == 0)
                    && !state.ResonancePools.Any(x => x.ActorId == CampfireSourceScenario.Party[2]),
                    "Current RP was inferred from a capacity or allocated to Soldier.");
                Require(state.RepeatingCrossbows.Single().LoadedBoltLots.Count == 0
                    && state.AmmunitionLots.Single().OriginalQuantity == 30
                    && state.AmmunitionLots.Single().AvailableQuantity == 30,
                    "Genesis fabricated loading or lost the amended thirty-bolt stock.");
                Require(state.CampfireGenesis.Characters.Single(x => x.ActorId == CampfireSourceScenario.Party[1])
                    .TrainingIds.Contains("tool.religious-implements"),
                    "Cleric genesis omitted source-granted Religious implements training.");
                var soldierBuild = state.CampfireGenesis.Characters.Single(x => x.ActorId == CampfireSourceScenario.Party[2]);
                var sniperOrigin = state.CampfireGenesis.Allocations.Single(x => x.ActorId == soldierBuild.ActorId
                    && x.ProfileId == "class.soldier.automatic-sniper-shot-soldier-base-sniper-shot");
                var sniperSource = state.CampfireGenesis.Sources.Single(x => x.Id == sniperOrigin.SourceBindingId);
                Require(sniperOrigin.SourceBindingId == "input-3" && soldierBuild.SourceBindingIds.Contains("input-3")
                    && soldierBuild.SourceBindingIds.Contains("input-9")
                    && sniperSource.Revision == "1cf42894bb48cf39acaf8a6553c6ca612b65387e"
                    && sniperSource.Path == "docs/unity/SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md"
                    && sniperSource.Sha256 == "347fd25579c40b792cb18e32314f13c1225158f2fa0d7f22c349bbeebf2b000d",
                    "Automatic Sniper provenance does not bind the actual accepted amendment.");
                var bytes = Bytes(simulation);
                Require(bytes.SequenceEqual(Bytes(new Simulation(policy, codec.Decode(bytes), ExecutionProfile.Laboratory))),
                    "Exact source genesis did not survive strict restore.");
                Throws<InvalidOperationException>(() => new Simulation(policy, state, ExecutionProfile.Release));
                new FileSaveStore().Save(Path.Combine(directory, "campfire-source-genesis.ddsave"), state);
            });

            cases.Add("campfire_source_ten_actual_subjects_share_turns_and_movement", () => {
                var policy = CampfireSourceScenario.CreatePolicy(); var simulation = World(policy);
                CampSourceBegin(simulation); var seen = new HashSet<string>();
                for (int i = 0; i < 10; i++) {
                    var before = simulation.Capture(); string actor = before.Encounter.CurrentActor;
                    Require(seen.Add(actor), "Calendar repeated an actor before all ten had turns.");
                    CampSourceStance(simulation);
                    var body = before.Actors.Single(x => x.Id == actor);
                    var candidates = new[] {new[] {body.X-1,body.Y}, new[] {body.X,body.Y-1},
                        new[] {body.X+1,body.Y}, new[] {body.X,body.Y+1}};
                    bool moved = false;
                    foreach (var cell in candidates) {
                        var command = Tac(simulation, CommandKind.TacticalStep, x:cell[0], y:cell[1]);
                        var frozen = Bytes(simulation);
                        var result = simulation.Execute(CampSourceAuthority(actor), command);
                        if (result.Outcome == Outcome.Committed) { moved = true; break; }
                        Require(frozen.SequenceEqual(Bytes(simulation)), "Rejected actual-actor movement mutated state.");
                    }
                    Require(moved, "No lawful adjacent native movement for actual actor " + actor);
                    CampSourceCommit(simulation, Tac(simulation, CommandKind.EndRegularTurn));
                }
                Require(seen.SetEquals(CampfireSourceScenario.Party.Concat(CampfireSourceScenario.Enemies)),
                    "Shared calendar omitted a source actor.");
                var endpoint = Bytes(simulation);
                Require(endpoint.SequenceEqual(Bytes(new Simulation(policy, codec.Decode(endpoint), ExecutionProfile.Laboratory))),
                    "Ten-subject native continuation did not strictly restore.");
            });

            cases.Add("campfire_source_real_reload_sniper_and_five_execution_paths_agree", () => {
                var policy = CampfireSourceScenario.CreatePolicy(SeedForNatural(18));
                var simulation = World(policy); var commands = new List<Command>();
                var initial = Bytes(simulation);
                Action<Command> record = command => { CampSourceCommit(simulation, command); commands.Add(command); };
                record(new Command("camp.begin", CampfireSourceScenario.Party[0], 0, CommandKind.BeginFixedEncounter));
                string soldier = CampfireSourceScenario.Party[2];
                Action stance = () => {
                    var current = simulation.Capture();
                    if (!current.Stances.Any(x => x.ActorId == current.Encounter.CurrentActor
                        && x.TurnOrdinal == current.Encounter.TurnOrdinal))
                        record(Tac(simulation, CommandKind.SelectCombatStance, stance:(int)CombatStance.Aggressive));
                };
                Action advance = () => {
                    stance();
                    record(Tac(simulation, CommandKind.EndRegularTurn));
                };
                while (simulation.Capture().Encounter.CurrentActor != soldier) advance();
                string shield = simulation.Capture().PortableEquipment.Single(x => x.OwnerId == soldier
                    && x.ProfileId == "armor-and-shields.shield").Id;
                var beforeIllegalReload = Bytes(simulation);
                Require(simulation.Execute(CampfireSourceScenario.PlayerAuthority(),
                    CampSourceRanged(simulation,CommandKind.ReloadRepeatingCrossbow,amount:5)).Outcome == Outcome.Rejected
                    && beforeIllegalReload.SequenceEqual(Bytes(simulation)),
                    "Worn shield granted an invented free loading hand.");
                record(Portable(simulation,CommandKind.DoffPortableShield,shield,actor:soldier));
                Require(simulation.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent
                    && simulation.Capture().PortableEquipment.Single(x=>x.Id==shield).Placement==PortablePlacement.Carried,
                    "Shield doff did not cost the Soldier's actual Action and change physical placement.");
                stance();
                record(Portable(simulation,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Drop,actor:soldier));
                do { advance(); } while (simulation.Capture().Encounter.CurrentActor != soldier);
                record(CampSourceRanged(simulation, CommandKind.ReloadRepeatingCrossbow, amount:5));
                int loadedCommandCount = commands.Count; var loaded = Bytes(simulation);
                Require(simulation.Capture().AmmunitionLots.Single().AvailableQuantity == 25
                    && simulation.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count == 5,
                    "Native preparation did not produce5loaded/25reserve from empty/30.");
                do { advance(); } while (simulation.Capture().Encounter.CurrentActor != soldier);
                stance();
                record(Portable(simulation,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Pickup,actor:soldier));
                record(Portable(simulation,CommandKind.EquipPortableItem,shield,actor:soldier));
                Require(simulation.Capture().PortableEquipment.Single(x => x.Id == shield).Placement == PortablePlacement.Worn,
                    "Native preparation did not actually don the same physical shield.");
                Require(simulation.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,
                    "Donning the actual shield did not consume an Action.");
                do { advance(); } while (simulation.Capture().Encounter.CurrentActor != soldier);
                stance();
                var publicSurface = new SoldierSniperCommandsV1(simulation);
                var beforeRead = Bytes(simulation); long observed = simulation.Capture().Revision;
                var discovery = publicSurface.Discover(CampfireSourceScenario.PlayerAuthority(),soldier,observed);
                Require(discovery.Status == SoldierSniperReadStatusV1.Available
                    && CampfireSourceScenario.Enemies.All(id => discovery.Options.Any(option => option.Request.Target == id
                        && option.Request.Actor == soldier && option.Assessment.Admissible))
                    && beforeRead.SequenceEqual(Bytes(simulation)),
                    "Public discovery failed actual six-enemy target identities or mutated authoritative state.");
                record(CampSourceRanged(simulation, CommandKind.SniperShot, CampfireSourceScenario.Enemies[0]));
                var final = simulation.Capture(); var shot = final.RangedAttacks.Single();
                Require(shot.AttackerId == soldier && shot.TargetId == CampfireSourceScenario.Enemies[0]
                    && shot.Damage.Amendment != null && shot.Damage.Amendment.DexterityModifier == 3
                    && shot.Damage.Amendment.AmmunitionModifier == 2
                    && final.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent
                    && !final.BonusActions.Single(x=>x.ActorId==soldier).Available
                    && final.RepeatingCrossbows.Single().LoadedBoltLots.Count == 4
                    && final.AmmunitionLots.Single().AvailableQuantity == 25,
                    "Actual Soldier/dwarf transaction used fixture identities, wrong DEX or free ammunition.");
                var expected = Bytes(simulation);
                var noInventory = new Authority("camp.player",CampfireSourceScenario.Party,false,true,
                    Array.Empty<string>(),CampfireSourceScenario.Party);
                Require(simulation.Execute(noInventory,commands.Last()).Outcome == Outcome.Rejected
                    && expected.SequenceEqual(Bytes(simulation)),
                    "A matching receipt bypassed current authority over the actual Soldier inventory.");
                for (int mode = 0; mode < 5; mode++) {
                    var currentPolicy = CampfireSourceScenario.CreatePolicy(SeedForNatural(18));
                    var path = mode == 2 ? new Simulation(currentPolicy,codec.Decode(loaded),ExecutionProfile.Laboratory)
                        : mode == 1 ? new Simulation(currentPolicy,codec.Decode(initial),ExecutionProfile.Laboratory)
                        : World(currentPolicy);
                    foreach (var command in commands.Skip(mode == 2 ? loadedCommandCount : 0)) {
                        CampSourceCommit(path, command);
                        if (mode == 3) {
                            var frozen = Bytes(path);
                            Require(path.Execute(CampSourceAuthority(command.Actor),command).Outcome == Outcome.Duplicate
                                && frozen.SequenceEqual(Bytes(path)), "Exact retry spent state in the retry execution path.");
                        }
                        if (mode == 4) path = new Simulation(currentPolicy,codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                    }
                    Require(expected.SequenceEqual(Bytes(path)), "Complete execution path " + mode + " differs.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-source-path-"+mode+".ddsave"),path.Capture());
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-source-five-paths.txt"),new[]{
                    "Five complete paths: fresh; restored genesis; restored actual reload; exact retry after every command; restore after every command.",
                    "All final saved bytes equal. Commands="+commands.Count+"; actualSoldier="+soldier+"; actualTarget="+shot.TargetId,
                    "This is roster composition and one real native attack, not a complete Campfire fight or Unity qualification."});
            });

            cases.Add("campfire_source_authority_and_unsupported_attacks_reject_without_mutation", () => {
                var simulation = World(CampfireSourceScenario.CreatePolicy()); CampSourceBegin(simulation);
                var enemy = CampfireSourceScenario.Enemies[0];
                var unauthorized = new Command("camp.wrong-side",enemy,simulation.Capture().Revision,CommandKind.EndRegularTurn,
                    simulation.Capture().Encounter.CurrentTurnId);
                RejectUnchanged(simulation,CampfireSourceScenario.PlayerAuthority(),unauthorized,"NotAuthorized");
                CampSourceStance(simulation);
                var frozen = Bytes(simulation);
                var club = Tac(simulation,CommandKind.AttackClub,enemy,weapon:"camp.fake-club");
                var result = simulation.Execute(CampfireSourceScenario.PlayerAuthority(),club);
                Require(result.Outcome == Outcome.Rejected && frozen.SequenceEqual(Bytes(simulation)),
                    "Unsupported real-character weapon attack silently became a Club attack.");
            });

            cases.Add("campfire_source_unavailable_exit_refuses_without_legacy_lookup_and_restores", () => {
                var policy = CampfireSourceScenario.CreatePolicy(); var simulation = World(policy);
                CampSourceBegin(simulation);
                for (int i = 0; i < 10; i++) {
                    CampSourceStance(simulation);
                    var current = simulation.Capture(); var authority = CampSourceAuthority(current.Encounter.CurrentActor);
                    var close = Tac(simulation, CommandKind.EndFixedEncounter);
                    var frozen = Bytes(simulation);
                    var query = simulation.QueryCommand(authority, close);
                    Require(!query.Supported && !query.Admissible && query.Code == "UnsupportedOperation"
                        && frozen.SequenceEqual(Bytes(simulation)),
                        "Unavailable source-roster exit query reached the legacy conflict lookup.");
                    var assessment = simulation.AssessCommandFactsV1(authority, close, current.Revision);
                    Require(!assessment.Admissible && assessment.Constraint?.NativeCode == "SourceCampfireCapabilityUnavailable"
                        && frozen.SequenceEqual(Bytes(simulation)),
                        "Unavailable source-roster exit assessment did not refuse intentionally and purely.");
                    RejectUnchanged(simulation, authority, close, "SourceCampfireCapabilityUnavailable");
                    simulation = new Simulation(policy, codec.Decode(frozen), ExecutionProfile.Laboratory);
                    Require(simulation.QueryCommand(authority, close).Code == "UnsupportedOperation"
                        && simulation.AssessCommandFactsV1(authority, close, current.Revision).Constraint?.NativeCode
                            == "SourceCampfireCapabilityUnavailable" && frozen.SequenceEqual(Bytes(simulation)),
                        "Restoration changed the intentional unavailable-exit read boundary.");
                    RejectUnchanged(simulation, authority, close, "SourceCampfireCapabilityUnavailable");
                    CampSourceCommit(simulation, Tac(simulation, CommandKind.EndRegularTurn));
                }
                Require(simulation.Capture().InventoryCombat && simulation.Capture().Lives.All(x => !x.Dead),
                    "Premature close or restored rejection ended the living ten-actor encounter.");
            });

            cases.Add("campfire_source_restore_rejects_altered_character_creature_and_resource_origins", () => {
                var policy = CampfireSourceScenario.CreatePolicy(); var initial = Bytes(World(policy));
                var changedCharacter = codec.Decode(initial);
                var first = changedCharacter.Characters[0]; var scores = first.Abilities.ToArray(); scores[0]++;
                changedCharacter.Characters[0] = new ActorCharacterRecord(first.ActorId, first.ProfileId, scores, first.Levels);
                Throws<ArgumentException>(() => new Simulation(policy, codec.Decode(codec.Encode(changedCharacter)), ExecutionProfile.Laboratory));
                var changedCreature = codec.Decode(initial); var creature = changedCreature.Creatures[0];
                changedCreature.Creatures[0] = new CreatureActorRecord(creature.ActorId, creature.SourceId,
                    creature.SourceRevision, creature.SourcePath, new string('0',64), creature.Abilities,
                    creature.ArmorClass, creature.MaximumHp, creature.WalkingSpeed, creature.ClassificationKnown,
                    creature.Types, creature.LivingRecipient, creature.DamageResistances,
                    creature.DamageImmunities, creature.ConditionImmunities);
                Throws<ArgumentException>(() => new Simulation(policy, codec.Decode(codec.Encode(changedCreature)), ExecutionProfile.Laboratory));
                var changedResource = codec.Decode(initial); var pool = changedResource.ResonancePools[0];
                changedResource.ResonancePools[0] = new ResonancePoolRecord(pool.ActorId,pool.Maximum,pool.Current-1,pool.InitialFunding);
                Throws<ArgumentException>(() => new Simulation(policy, codec.Decode(codec.Encode(changedResource)), ExecutionProfile.Laboratory));
                var changedStock = codec.Decode(initial); var lot = changedStock.AmmunitionLots.Single();
                changedStock.AmmunitionLots[0] = new AmmunitionLotRecord(lot.Id,lot.ProfileId,lot.OwnerId,lot.CustodianId,
                    lot.OriginalQuantity+1,lot.AvailableQuantity+1,lot.Accessible);
                Throws<ArgumentException>(() => new Simulation(policy, codec.Decode(codec.Encode(changedStock)), ExecutionProfile.Laboratory));
                Require(initial.SequenceEqual(Bytes(World(CampfireSourceScenario.CreatePolicy()))),
                    "Tamper checks altered the selected content factory or immutable declaration.");
            });
        }
    }
}
#endif
