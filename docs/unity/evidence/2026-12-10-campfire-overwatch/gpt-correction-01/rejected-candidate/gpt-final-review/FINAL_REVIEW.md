# Campfire source126 movement Overwatch — bounded final review

**Verdict: BLOCKED_PENDING_CORRECTION — one confirmed source126 cure defect, OW-CURE-01.**

Reviewed candidate: `eadfabe2db11f4158a3b19ea2fa76e4bed817d72`. Published prerequisite: `31609f830063bcea1bb65451e97edeb481f8a8da`. Governing movement-only agreement: `1fe271db-c95f-505f-9a1f-857278851029`. Review date: 2026-12-10.

This candidate is not accepted for publication as the completed bounded increment. Correct the one finding below and return the exact correction with its focused evidence. Earlier accepted source125, TAC-10, INT-05 and other modules remain accepted. This review neither requests a broad qualification restart nor authorizes successor implementation before corrected acceptance and publication.

## OW-CURE-01: positive magical healing before Corrupted must still cure Overwatch Bleed

The new `Laboratory/Model/SourceOverwatchEffects.cs:14–21` explicitly distinguishes Overwatch from Bloodleech and exits when `adjustedPotential <= 0`. That distinction conflicts with the pinned registry governing the new consumer.

The supplied `CUSTOM_CONDITION_BINDINGS.md:47` requires positive **pre-cap/pre-prohibition** magical-healing potential for each eligible automatic cure. Its unified Bleeding wording at line 2000 explicitly includes Corrupted or Decay preventing actual HP gain. Overwatch's own metadata at lines 1238–1247 sets its magical-healing endpoint to `end`, covers every eligible present record, and does not require actual HP gain. The accepted `OVERWATCH_RULE_DECISIONS.md` additional completion 4 preserves the registry's healing removal; no adjusted-zero exception was found.

I also retrieved the precise JSON invoked by the submitted effects review, independently of the packet, and verified its raw Git blob against the pinned revision:

- Revision: `46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4`.
- Path: `DescentReviewChanges/ReviewBible/data/playtest/custom_condition_bindings.json`.
- Git blob: `47605df81404d19f96e943dc06f61b9ac43ce34d`.
- SHA256: `453a805fabc86a1f1961f285960acc0457b57bd45c2fa570793d7ff8387d5ce5`; 265,048 bytes.
- `/definitions/38` is `soldier.overwatch.bleed`. It requires positive potential, does not require actual HP gain, and contains no adjusted-potential exception; `integrationDecisions` is empty.

Consequently, the assertion in `INDEPENDENT_EFFECTS_REVIEW.json` that this exact definition requires positive **adjusted** potential is unsupported. Candidate-authored operational wording and inherited fixture code do not establish a new source126 exception. This is one underlying runtime finding, not a second administrative blocker.

### Source-derived counterexample

This is a precise static counterexample, **not a newly executed failing native test**:

1. Use an otherwise legal source126 Lay on Hands healing request for one point on a living, authorized, reachable recipient with an eligible present Overwatch Bleed and an explicitly arranged Corrupted condition.
2. `SourceCampfireLayOnHands.cs:98–107` pays the actual Action and elected point, computes healing potential, and passes both original amount and adjusted potential to the cure hook.
3. `ConditionLedger.cs:51–52` calls `PlaytestConditions.HpRestorationAmount`; `PlaytestConditions.cs:116–119` halves the amount using integer division. Raw 1 therefore becomes adjusted 0 and actual gain 0.
4. The new Overwatch hook returns before ending the rider or recording its cure. The registry requires that cure despite zero HP gain. A raw-one magical Mercy rider reaches the same erroneous threshold through `SourceMercyRules.cs:136–143`.

The absence of a genuine Corrupted producer in this Campfire slice limits campaign evidence; it does not authorize a contrary implemented endpoint. Do not fabricate such a producer to repair this test gap.

### Smallest required correction and evidence

- Change only the new source126 endpoint to use the actual legal producer's positive pre-cap/pre-prohibition potential. Preserve adjusted/capped HP mathematics, real costs, current authority, exact recipient/profile/family/source filtering, all-present cure scope, finite history capacity and actual producer identity. Preserve historical factories and wire behavior.
- Correct the new comment and operational/review statement. Retain the submitted report and its original claim with a correction addendum rather than rewriting review history.
- Add a clearly labeled mechanical raw1/Corrupted-adjusted0 case proving the eligible Overwatch record ends, actual HP gain remains zero, and the real producer/cure amounts stay distinct. Include raw-zero/no-event controls and the Mercy producer boundary. Do not claim these arranged states are earned campaign histories or supported saves.
- Freshly compile the corrected source; rerun the eight source126 focused groups, the added cure controls, and the five-mode route, preserving genuine paid cure, authority, retry, pending-response/rider and restore checks. The current candidate's passes stay bound to its actual bytes.
- A new full1813/TAC-10/INT-05 restart is unnecessary for this narrow correction. The existing candidate4 compatibility/old-codec reuse can remain explicitly attributed if a new exact delta proof confirms that the correction stays source126-only and leaves those older routes and codec inputs unaffected. Any broader actual change requires its own affected checks.

## What was verified and otherwise supported

Fresh reviewer checks passed for the submitted 43,169,697-byte ZIP, SHA256 `56f2e0eac965b47d496df7233376160d57716aa1e5cbd77bbab512b79ac0be64`: all 1,003 outer payloads and 349 retained-archive payloads, including CRC, size and SHA256. All five compiler archives were reconciled against their own inventories; candidate2's separately disclosed compiled-input race receives no final credit.

The Git bundle and exact candidate lineage were inspected. All 740 final compiler inputs, 40 changed engine paths and 108 evidence files match their exact committed raw Git blobs. The supplied engine diff is byte-identical to the reconstructed parent-to-candidate binary diff. The 34 compiled authority labels plus 13 supplemental labels resolve to 44 distinct revision/path sources: three labels overlap and ten supplemental sources are additional. These raw bindings all match.

Source inspection otherwise supports the automatic Soldier grant, actual weapon/custody/hands/ammunition, current authority before matching retries, pure assessment without shot RNG, completed-movement occurrence identity, predeparture OA and post-step ordering, before-payment unsupported ally-attack guards with the actual OA victim, real shared Reaction/payment, ranged Wound attack identity, pending-choice persistence, and bounded sign-vector Push with actual hostility/size corner checks. No second confirmed code blocker was found in those reviewed paths. Detailed component reports retain exact anchors and inspection limits.

| Retained evidence | Correct attribution |
| --- | --- |
| Final compilation and focused execution | Candidate5 `run-20261210T144157652Z-f971d60e`: eight distinct groups, one direct plus seven, with recorded exit-zero terminals |
| Five complete modes | 91-command history; five final saves each 134,265 bytes, freshly verified SHA256 `6ef54ba61fe849b97785af5b68fbc690a2e763b897efc62b9f3746299b5b909c` |
| Affected compatibility | Twenty cases on candidate4 `run-20261210T143138587Z-fa0199d2`; not rerun on final DLLs |
| Older saved bytes | Fifty-six codec roundtrip paths on candidate4; not fifty-six new gameplay continuations |
| Static/source checks | Final passing retained checks; not Unity compilation |

The nine-file candidate4-to-final delta provides a finite basis for the stated compatibility reuse: Core/Persistence inputs and the older test bodies are unchanged; five healing admission changes and the Push helper are source126-specific. Raw DLL hashes remain distinct. These are valid retained results, but they do not cover or cure OW-CURE-01.

The earned Bloodleech/Overwatch arbitration, selected-record Medicine, explicitly authorized nonally paid Lay on Hands, and genuine ranged Wound/pending melee KO routes are meaningful new evidence. Their results do not prove every Corrupted/capped/immunity combination. I did not locate a dedicated genuine hostile-OA refusal case for the new unavailable ally-attack arm; that arm has inspected actual-victim/prepayment source coverage, while the regular hostile-attack guard and OA/KO paths have separate retained execution. This remains a stated coverage limit, not an additional blocker.

## Review limits and continuation

I performed fresh archive/hash/Git/source/report inspection, including raw source retrieval for the disputed JSON. **I did not compile the candidate, execute its assemblies/tests, decode or replay saves, run supplied scripts, or run Unity.** Prior process results are retained evidence, not fresh reviewer execution. No candidate source, tests, game rules, branch publication or previous acceptance was changed.

The initial healing component subreview missed the registry's explicit Corrupted wording. Its superseded report is retained with the corrected report; the parent verdict above incorporates the correction and independently verified JSON. The other component no-blocker conclusions are not standalone module acceptances.

After this correction is accepted and published, the next bounded native dependency is the actual source-built Soldier's selected **Covering Fire and Warning Shot**, with exact real-grant/payment/weapon/recharge/effect consumers and versioned persistence. `NEXT_NATIVE_SCOPE.md` states that conditional boundary. Ally-attack/reveal Overwatch channels remain required before complete Overwatch/full-fight qualification; their unset checkpoints are not invented here. Staggered displacement, optional upgrades, remaining selected mechanics, earned approach/awareness/initiative, Prepared Ground, outcomes/withdrawal/history bounds and full fight remain open. Models/camera/UI and Unity qualification do not start from this review.
