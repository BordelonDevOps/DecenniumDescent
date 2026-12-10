# Source127 Core API

Frozen source identity: `CampfireTechniquesProfile`, prefix `TEST_ONLY.campfire-tactics-v1-` (94 characters with a 64-character content digest), wire127, marker `0xD1`, in-memory schema61. This inherits the source126 state without new state collections, command kinds, or DTO layouts.

Public APIs:
- `IsSelected(Snapshot)` and `SelectedFingerprint(string)` identify only this new profile.
- `IsCommand(CommandKind)` admits exactly WarningShot and CoveringFire.
- `Owns(Snapshot,string actor,CommandKind)` binds the actual Soldier's level1 SourceBuildSelection through `CampfireGenesisProfile.ValidGrant`.
- `InventoryOwners(Snapshot,Command)` returns the current actual weapon, finite ammunition stock/current first loaded lot, and physical linked carrier owners. SharedToolRepair uses these claims before fresh or matching receipt processing.
- `PayloadConstraintV1(Snapshot,Command)` enforces the actual weapon and attack request shape before matching retries.

`CampfireOverwatchProfile.SelectedFingerprint` recognizes this descendant. SnapshotCodec writes all inherited envelopes and markers, then D1; reading127 explicitly uses those same layouts. Older selector/write/read branches remain unchanged. The existing ConditionMaxBytes limit applies.

The new profile validator joins the two paid command kinds to their actual ranged shot, owner turn, target, weapon, ammunition, tactical audit, and damage amendment; validates independent Recharge2 against actual owner Starts; and checks Warning/Covering capture completeness for every native melee/ranged attack. Shared existing validators retain the detailed effect producer, consumer, resolution, and expiry checks.

Raw source hashes and static-only limitations are retained in CORE_SELF_REVIEW.json. This is authored implementation documentation, not independent review or runtime qualification. Root alone compiles/tests after writer freeze.
