# OW-CURE-01 correction source and control review

Candidate: `4f006f8a7e17ec1d6d822347a8f5f1bf8c01048e`  
Prior reviewed candidate: `eadfabe2db11f4158a3b19ea2fa76e4bed817d72`  
Scope: only the two-file correction and its new cure-boundary controls. The completed original source/evidence review is carried forward rather than repeated.

**Component disposition: OW-CURE-01 is corrected; no remaining code or control-design blocker found in this delta.** The coordinating reviewer owns overall packet/Git/build verification and the bounded acceptance verdict.

## Exact runtime correction

`SourceOverwatchEffects.cs:14–21` now describes the positive pre-cap/pre-prohibition source rule and gates the new endpoint on `rawPotential > 0` instead of `adjustedPotential > 0`. That directly closes the prior counterexample: one legal point of magical healing may be reduced by Corrupted to zero adjusted healing/actual HP gain without preventing eligible Overwatch Bleed removal.

The diff changes only those three comment lines and the predicate line. The source126 profile gate, living recipient requirement, exact profile/source/family match, present-record cure scope, finite event capacity, duplicate protection, real recipient/producer identities and RNG-free event creation remain unchanged. The actual HP calculation and costs remain in the existing callers. Historical profiles still fail the source126 gate, so this change does not silently alter their endpoint behavior. The retained unused adjusted-potential argument preserves caller shape and does not reintroduce the erroneous eligibility test.

The event still records the actual raw amount and actual HP gain independently. Mercy still obtains the real Paladin healer from the retained typed Mercy record rather than using the initiating Cleric command actor. The exact source rule and earlier source anchors are already preserved in the completed original review; this correction requires no new rule completion.

## Added registered-test assertions

The 44-line addition to `CampfireOverwatchEffectsCases.cs` has two separate branches before the unchanged genuine positive-healing route.

1. **Detached Corrupted one-point Lay on Hands.** The established mechanical helper copies the genuine two-rider/free-hand touch checkpoint and adds unearned Corrupted only on the copy. The test quotes the real one-point Action/pool cost and invokes the actual native resolver. It checks pool20→19, Action spent, requested raw1, adjusted0, gain0, unchanged HP/RNG, both distinct Overwatch/Bloodleech healing events, actual Paladin/recipient/command attribution, Corrupted still present and no invented Mercy. It also checks the original genuine session bytes remain unchanged. This is meaningful component execution evidence; it is not a successful public submission or supported campaign restore of an earned Corrupted history. The test and retained artifact explicitly say so.
2. **Genuine paid cure-only negative.** A fresh Simulation restores the genuine checkpoint, executes the lawful five-point CurePoisoned election under the existing explicit recipient authority, and checks pool20→15, Action spent, requested healing/potential/gain0, no magical-healing event, both Bleeds still present, unchanged HP/RNG and no Mercy. Its recipient currently has no Poisoned application; this does not claim to cure an earned Poisoned condition. It proves that a paid cleansing election with no healing component does not invoke either Bleed endpoint. The actual resulting history undergoes strict restore, exact retry and current-authority rejection. The unchanged genuine positive heal follows on its independent original branch.

The existing `CampLayCommit` helper checks pure quote/assessment, exact Action/pool costs and actual committed execution. `CampHealingMechanicalCondition` explicitly uses `input.Copy()` and labels its output unearned. No production injection hook or new registry case is introduced.

## Separate Mercy/raw-zero controls

I read `Check-OwCureComponentBoundaries.ps1` and its retained report/input/output, but did not run the script or assemblies. The script binds the corrected build, exact changed source hashes and four binary hashes. The retained report says PASS for three component controls; these are not a ninth registered focused group.

- **Staged native Mercy raw1/Corrupted-adjusted0.** It starts from a genuine two-Bleed save, then deliberately redirects only the existing OW rider's recipient to the actually selected allied Cleric and adds unearned Corrupted on a detached copy. It supplies a synthetic Rite command and declared positive base gain to `HealFromProducer`; no paid parent action/history is claimed. The native component itself qualifies current Mercy, appends the typed allowance record, computes raw1/adjusted0/gain0 and invokes the corrected cure hook. Assertions require actual Paladin owner (different from the initiating Cleric), command/recipient/revision binding, a distinct `source.mercy` cure event with amount1/gain0, unchanged HP/RNG, and the unrelated enemy Bloodleech record remaining present. This exercises the requested Mercy producer boundary without falsely presenting a genuine Mercy-only cure route. A normal legal positive primary healing event would already clear that OW Bleed before Mercy.
- **Raw-zero direct helper no-op.** A separate copy invokes the endpoint with raw0/adjusted0/gain0 and compares its component view unchanged. This directly tests the early no-cure boundary, distinct from the genuine paid cleansing negative.
- **Zero-base-gain Rite wrapper.** A declared immutable zero-gain Rite result enters `HealAfterRite`; no Mercy row or cure event is produced. The construction uses a pure die result solely as synthetic record input; it is not a paid cast or mutation of the original genuine RNG/history. The wrapper/control limits are explicit.

The harness re-encodes the original unmodified genuine snapshot and rehashes its file at the end. It does not attempt to validate or restore the redirected/unearned component copies as campaigns. These limits satisfy the requested control allocation and avoid a false cross-class positive-history claim.

## Retained review and status wording

The independent correction addendum acknowledges the earlier adjusted-potential mistake and retains the original review. Its initial `MERCY_PRODUCER_QUALIFICATION_NOT_YET_ESTABLISHED` status predates the separately retained component report and accurately describes that earlier static review's inspection boundary. The later explicitly mechanical report supplies that boundary test; neither document should be rewritten to imply the earlier reviewer executed it.

The current operational paragraph now states positive raw pre-cap/pre-prohibition potential and explicitly identifies OW-CURE-01. No unsupported adjusted-zero exception remains in the new operational claim.

## Limits

I inspected source, exact patch, relevant unchanged helper bodies, control script and retained report content. I did not compile, execute native tests/assemblies, run the supplied script, decode/replay saves or operate Unity. Reported PASS results are retained evidence, not newly observed execution. Whole-packet hashes, committed Git bindings, final eight-group/five-mode results and compatibility reuse are handled by the coordinating reviewer.

The correction does not qualify a genuine Corrupted producer, genuine Mercy-only OW cure, ally-attack/reveal triggers, Staggered displacement, full Commander, complete fight or Unity. No broad qualification restart follows from this four-line runtime correction.
