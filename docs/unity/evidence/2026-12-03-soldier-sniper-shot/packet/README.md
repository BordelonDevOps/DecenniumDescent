# Soldier Sniper Shot — Codex handoff

The owner authorizes class-wide implementation, updating the operational Soldier class, pushing Engine and reporting back in the existing Part 3 window.

Start with **CODEX_IMPLEMENTATION_INSTRUCTIONS.md**. The exact class text, combat procedures, physical ammunition effects and compatibility boundaries are in **Soldier_Sniper_Shot_Class_Amendment.md**. **RULE_MANIFEST.json** is an authoring summary, not an engine save/content import format.

Settled owner follow-up: the new ammunition bonuses apply to every compatible individual shot, including ordinary attacks and Overwatch; Bleed deals 1 at the next two target starts and refreshes without stacking. The core formula is `1d12 + DEX + ammunition + legally applicable damage bonuses`; concealed-shooter initial damage is increased by 15%, rounded down before defenses. Cost is one Action, one Bonus Action and one real projectile.

The new automatic Soldier-1 feature retains existing selections and later paths. Ordinary repeating-crossbow d10 and Overwatch d8 remain their own base dice. Campfire has 30 bolts total, five loaded plus 25 reserve; no free special-tip quantity is invented. The new version's Standard ammunition adds +2. Historical saves/receipts retain their prior rules.

## Contents and evidence limits

- `SOURCE_BINDINGS.json`: 14 exact Git source objects pinned to content main `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4` or inspected Engine `f94a9b584ff2b29f9ef5f04acda1abbe2abf0167`, with Git blob, size, SHA256 and source URL.
- `AUTHORING_CHECKS.json`: 9,261 three-type arithmetic vectors, input-order checks and four worked examples. This is arithmetic/design checking, **not** C# gameplay, Unity testing or balance proof.
- `REVIEW_NOTES.json`: bounded independent document review and the concrete periodic-rider dependency found through source inspection. Reviewer performed no runtime tests.
- `CONTENTS.json`: byte sizes and SHA256 hashes of the other packet members.

No code implementation, commit, push, external message to Codex or runtime acceptance is claimed by creating this packet. Those are Codex's next authorized actions. Do not reset newer work to this packet's inspection pins.

The original Campfire handoff ZIP remains byte-preserved at SHA256 `30de8c8656b30d21b0e655b121b5f78cbb89c6eb342e8515286c32240f00bde0`. This is an additive rule amendment, not a replacement of that historical packet or a claim that its original Overwatch error was correct. Keep the separate Overwatch erratum and 30-bolt owner amendment in the authority chain.
