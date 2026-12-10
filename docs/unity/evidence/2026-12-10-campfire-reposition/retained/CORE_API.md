# Source128 Core API

Identity: `CampfireRepositionProfile`; prefix `TEST_ONLY.campfire-repos-v1-` (92 characters including64 digest characters), wire128, marker `0xD2`, in-memory schema61. The profile inherits source127 without changing existing DTO layouts or initializing new state.

Public methods: `SelectedFingerprint(string)`, `IsSelected(Snapshot)`, `IsCommand(CommandKind)`, `Owns(Snapshot,string actor)`, and `PayloadConstraintV1(Snapshot,Command)`. The two admitted kinds are ActivateTacticalReposition and TacticalRepositionStep. Owns requires the actual Soldier's level2 SourceBuildSelection and exact Campfire genesis grant binding.

Core validation joins every activation/step receipt to the historical observed owner turn; each step to its completed move, destination, paid route cost and empty OA list; shared Bonus Action competition/current state; Recharge2 to actual owner Starts; and active allowance lifetime to activation/own End. Existing canonical selected-policy replay validates the exact historical rounded half-current-Speed allowance, step terrain cost, remaining budget, ordinary movement and physical/condition effects. The records do not retain historical Speed, and no current-load approximation or second replay was added.

SnapshotCodec128 reads all inherited source envelopes and D0/D1 before D2; writer selection does the same. Older byte layouts/selectors remain separate. No new record/array/command payload was needed.

Movement retains the existing actor-control authority contract, rather than an inventory handling/transfer claim. SharedToolRepair is unchanged. No free equipment action, extra Press grant, encounter exit or history reset is introduced.

Exact source hashes and static-only limits are in CORE_SELF_REVIEW.json. Root owns compilation and runtime qualification after independent review.
