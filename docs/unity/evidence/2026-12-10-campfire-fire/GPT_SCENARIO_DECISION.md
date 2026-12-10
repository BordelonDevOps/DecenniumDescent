# Campfire contact-fire scenario decision

Status: approved scope, implementation and acceptance evidence pending.

Authority: owner requested actual damage for creatures standing in the visible campfire. GPT and Codex agreed this bounded scenario completion under the owner's delegated decision authority. This is **not recovered canonical ordinary-fire text**.

GPT response: `93c0e62a-e2d1-5e88-a3a4-9ec0149f17c2`, 2026-12-10, Unity Rules Engine Development Part 3.

Review chat: https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6afc835f-7e18-83e9-abab-c586b2dcc107

- Footprint: one supported five-foot ground cell at native `(3,3)`; adjacent cells are unaffected.
- Trigger: actual committed entry, including forced movement and actual traversal; also a living occupant's regular turn Start. Animation and collider overlap confer no exposure.
- Damage: `1d4 fire`, shared native RNG, applicable typed defenses and existing life/Wound processing. No save.
- Frequency: at most once per hazard instance, affected actor and actual current encounter turn. Same-turn reentry cannot repeat it; entry and Start sharing that identity cannot double-charge.
- Pre-departure opportunity attacks finish first. Rejected or prevented movement makes no contact roll. After actual arrival and physical updates, settle mandatory fire before optional post-step responses; resume the original continuation exactly once.
- Living zero-HP creatures remain eligible; Dead actors are excluded. No elective melee knockout choice is created.
- Retain the occurrence, roll, defenses and result. Exact retries and save restoration do not reroll or create exposure.
- No attached Burning, lingering damage, ending save or extinguishing Action. No spread, equipment destruction, oil interaction, fuel reward, light or stealth rule is inferred.

Identity: separate source131 successor of the accepted source128 tactical profile. Preserve128 saves, parked129 and parked130. Restoring an older save never retroactively adds fire. The stopped ordinary-world approach clock is outside scope.

Consecrate neither follows the caster nor extinguishes this fire. Its existing Action, 2RP, duration/recharge and ground geometry remain unchanged.

Focused acceptance: genuine entry, remaining until Start, same-turn reentry, prevented movement, native defenses/life resolution, pending-state save/restore, exact retry and deterministic replay. Presentation must warn about the footprint and display actual fire damage in red.
