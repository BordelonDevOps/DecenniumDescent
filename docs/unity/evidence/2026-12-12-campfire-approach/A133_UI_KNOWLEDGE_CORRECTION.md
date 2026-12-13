# A133-UI-KNOWLEDGE-01 correction

The review of `cc747ec02` identified two presentation disclosures: the active-turn header and new-turn journal named the current enemy without checking party visibility. The correction adds one pure `DisplayTurnActor(snapshot, actor)` helper in `CampfireAmbushView.cs` and uses it at those two sites. Enemies failing the existing `CampfireTacticalWorld.CanDisplayActor` predicate are labeled **Unseen enemy**. Visible enemies and party members retain their existing names. The journal checks the event's after-state rather than a potentially stale presentation snapshot. No native rule, initiative, perception, actor position, command or save schema changed.

Corrected View SHA-256: `ccae6a98500f35fe33c15627a0575486a7a7865f1d36dc11bd2e53a2cda7b458`. The prior View SHA-256 was `d9a2bdf2181f0a96d06de8510baff46e805e86e2e7a266e3b5dd7b8e40cce324`; its raw backup remains under `Temp/restore/A133-UI-KNOWLEDGE-01/`.

## Executed evidence

The coordinator executed `CampfireTurnKnowledgeProbe.Run()` in actual Unity Editor Play Mode. The retained report is **PASS, 15 focused checks**, with successful original-session restoration. The run is `turn-knowledge-20261213T004340853Z`; the coordinator reported tool exit 0. This retention task did not rerun the probe.

All three checkpoints were earned by replaying the same retained source133 input's 39 real receipts from genesis. That complete replay matched the original 131,593-byte save exactly (SHA-256 `5c184cc90507e03b89d935f4cbc6dc23977453b380d1bb3a3b120fb8cf2beeb3`). Each selected checkpoint was installed through the existing strict session constructor, with no fabricated native state.

| Genuine checkpoint | Revision | Header result | Journal result |
| --- | ---: | --- | --- |
| Concealed Deep Dwarf 1 | 4 | `ROUND 1 / Unseen enemy's turn` | `Unseen enemy begins their turn.` |
| Disclosed Deep Dwarf 2 | 23 | `ROUND 1 / Deep Dwarf 2's turn` | `Deep Dwarf 2 begins their turn.` |
| Party Thief | 2 | `ROUND 1 / Thief's turn` | `Thief begins their turn.` |

The report preserves exact rendered whitespace and labels. Concealed output contains neither the creature's display name nor its native ID. Repeated header rendering, event-time journal rendering and three actual Editor frames per case preserved all native bytes and RNG. The original session, selection and automatic-enemy setting were restored; the harness also restores menu, journal and feedback presentation. No owner save path was written.

## Retained files

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| [A133_UI_KNOWLEDGE_EDITOR_15_CHECKS.json](A133_UI_KNOWLEDGE_EDITOR_15_CHECKS.json) | 4386 | `35efef11eb319f69b773d78275dbd58f24abb62e672f63b60d8753587dbda8b5` |
| [validation-scripts/CampfireTurnKnowledgeProbe.cs](validation-scripts/CampfireTurnKnowledgeProbe.cs) | 10997 | `e2649a38798ab86f888f4c6debb3f0c11a5893deb2fc619a7faf9f8e0f4a08ad` |
| [turn-knowledge-correction/concealed-enemy.ddsave](turn-knowledge-correction/concealed-enemy.ddsave) | 123496 | `73b616096e6fce9f32346095ee58bdfb4ecadafcd2f752edb0a0da1cc19fb820` |
| [turn-knowledge-correction/disclosed-enemy.ddsave](turn-knowledge-correction/disclosed-enemy.ddsave) | 129132 | `f61ec29b5e35d348eb0075dafe763b2a685ca3df2c58d45bb01dff0869d8f9a3` |
| [turn-knowledge-correction/party.ddsave](turn-knowledge-correction/party.ddsave) | 123193 | `e562b1ce283fc0448ce1f38014014d95a81e3b07e9ec4e73baa0f2964d306246` |

The copies above were verified byte-for-byte against the executed run and helper; checkpoint hashes also match the report. Existing input evidence remains in `headless-opening/approach-opening-full-round.ddsave`.

## Boundary

This is a focused Editor presentation correction, not a broad knowledge audit or new gameplay qualification. The probe invokes the real View render methods through reflection using genuine native before/after states; it does not submit a new player command or test standalone mouse/keyboard delivery. The correction does not assert new review acceptance, source133 publication or complete encounter/class coverage. Earlier evidence and review findings remain retained.
