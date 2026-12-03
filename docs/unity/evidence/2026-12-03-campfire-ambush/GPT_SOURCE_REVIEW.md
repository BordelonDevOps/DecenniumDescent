# GPT source review

Thread: 6afc835f-7e18-83e9-abab-c586b2dcc107
Response: 9da1a122-d5cb-5c01-a541-b532312c150a

**This can be retained as an intermediate Campfire bootstrap.** The supplied source supports that designation, with one concrete adapter correction needed before complete-fight qualification.

I inspected the pasted implementation and diffs against the accepted local source for owning reads, assessments, and canonical-history validation. I did **not** execute this candidate, inspect the Unity scene, or verify either Windows build.

The source supports these findings:

- **Ten genuine actors:** added actors receive character, life, movement, tactical, condition, and unique club records. All ten enter the calendar. The 21 ally relationships correctly represent four party members and six enemies.
- **Profile isolation:** initialization and schedule changes are conditional on the opt-in flag; the schema selection and content fingerprint distinguish the profile. The shown false branches preserve previous behavior. This is a bounded source finding, not proof covering every old profile.
- **Authority and restoration:** player submission uses player authority, enemy execution uses enemy authority, and restored receipts must belong to the appropriate controller and permitted command family. That role check matters because the existing canonical replay reconstructs commands without independently reauthorizing receipt principals.
- **Owning reads:** candidate generation and assessment occur within the existing owning read and condition scope. Resolution stays in the shared simulation.

**Concrete correction: technical assessment failures currently disappear in `Options`.**

```csharp
.Where(c => assess(grant,c).Status == NativeAssessmentStatusV1.Available)
```

This drops `ProjectionUnavailable` and `VerificationUnavailable` as though they were ordinary denials. The outer `TryReadCurrentV1` can still succeed when an assessment returns one of those statuses without a prohibited-read violation. Consequently, the strategy could report no options—or choose End Turn—after a technical failure.

Assess candidates once, propagate those technical statuses as an explicit host read failure, and return available commands only after that check. Add a focused regression showing that technical failure neither produces a misleading option list nor permits strategy execution. Ordinary native denials can remain filtered in this explicitly exposed bootstrap.

The existing tests demonstrate an actual pending-OA restore/continuation pair and separate 75-command participation. They **do not yet demonstrate restoration at the 75-command endpoint**. Add a positive restore there, compare canonical bytes and options, then execute the same next command on both instances. Keep the principal-relabel rejection alongside it.

The corrected UI build remains pending evidence; Play Mode layout does not establish that the corrected standalone executable works.

**Next work remains the complete solo fight and history-capacity limit**, including a source-justified bound, reaction/continuation coverage, and preserved atomic refusal when capacity is genuinely insufficient. Then demonstrate the playable Windows fight and terminal outcome. Co-op and polish follow that milestone.

INT-05 remains accepted. Retaining this bootstrap creates no new acceptance gate and does not claim the first playable milestone is complete.
