# Fresh combat testing

This protocol applies to Campfire class effectiveness, party tactics and combat balance playtests. It follows the [December 28 review](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6b208bf0-9720-83e9-8539-f15169e5a97b). The rules and grants remain under their existing authorities.

## Start clean

For every seed and every comparison variant, launch a new process. Give it its own gameplay files, preferences, temporary data and output. Start a fresh session and decision controller. Keep the owner's player, preferences and saves out of the test. Disable automatic restore. A process that loaded a save, checkpoint or previous gameplay state cannot supply a fresh combat observation.

Before the first input, compare the entire canonical initial state against a newly constructed initial state from that seed and profile. Record the process, seed, profile, code hashes and starting digest. Fail immediately on a mismatch. Check revision zero, empty history, clock, initiative, RNG, pending decisions, targeting and automation. Check the party and enemies, health, injuries, temporary HP, equipment, ammunition, resource pools, actions, movement, reactions, charges, cooldowns, conditions, concentration, stealth, awareness and observation.

## Compare like starts

Declare the panel and variants in advance. Use the same legal preparation inputs, equipment, positioning and opening decisions for a matched pair. Ask each session for the admitted choices at each step. Verify the complete opening command key, positions, HP and RNG. Let the approved decision policy respond to each developing battle. Keep losses, interrupted attempts, failed abilities and unfavorable results.

For the December Cleric comparison the seeds are 1, 2, 3, 4, 9, 14, 19 and 816. Compare free-hand k2 against d1 in native C#, Unity Play Mode with the Campfire HUD and the rebuilt Windows managed assemblies. Repeat the native comparison in reverse seed order. Those 64 executions represent eight paired scenarios. A replay or another execution of a scenario supplies no additional sample for balance claims.

Report each class's actions, movement, resources, successes, misses and survival, with party outcomes, target coordination and stalls. Separate measured effects from unobserved alternatives. A failed Sanctuary save excludes the target. It supplies no damage roll to count as prevented. A change in the number of wins alone cannot identify the cause.

## Keep evidence separate

- **FreshCombat** holds process-level genesis checks, preparation, actions, terminal results, digests and observations. Seal each run before comparing results. Compare numbered command rows and actual state bytes across environments and orderings.
- **SaveCompatibility** verifies that supported historical files retain their profile and behavior.
- **DeterministicReplay** verifies command and continuation equivalence in a separate session. Its inputs can include sealed captures.
- **CorruptionAndAuthority** verifies rejection of unauthorized changes and malformed provenance.

Treat manual interaction drills and hand-authored boundary cases separately from the panel. Disclose any controller-driven or accelerated paths. Submit the code, captured results, discrepancies and limitations for review before publishing accepted changes.
