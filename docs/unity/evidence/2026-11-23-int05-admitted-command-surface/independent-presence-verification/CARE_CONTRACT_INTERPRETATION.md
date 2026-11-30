# Stabilization medical history and Guidance: bounded interpretation

Inspected at 56e94e5e73e32159b3db632ab37d2281cb5a259a, November 30, 2026. This is the actual current reviewer's interpretation of the retained contract, not a claim that an earlier response explicitly resolved this arithmetic question.

## Effective reading

Independent CARE-MEDICAL-HISTORY approval permits the registered native First, Second, Natural, Modifier and Total fields under the full fixed-healer/patient predicate. Do not replace Modifier with a Guidance-subtracted base modifier, recompute historical values, or make these fields fixed Withheld solely from correction 3's consumption restriction.

FIELD_POLICY_DECISIONS_05.md approves fixed healer/patient history; its retained original response GPT_ARCHITECTURE_REVIEW_05.json says "as written". Correction 3 says no D4/check roll/total is "thereby authorized": narrow P_GUIDANCE consumption permission does not itself authorize those values. It does not state a blanket prohibition overriding separately authorized medical check history. I found no later explicit exclusion in the inspected top-level contract documents.

CARE_REST_FACT_REGISTRY_PROPOSAL.json also explicitly places care.stabilization.guidanceD4 under CARE-MEDICAL-HISTORY, with an exact medicine CommandId+Revision, ActorId, CheckKind=MedicineStabilization and CheckId=command.Id+'.medicine' join. Accordingly, that specifically registered medical D4 has independent authorization when those predicates pass. It is not fixed Withheld merely because generic benefit consumption alone would be insufficient. This does not authorize Search D4s, private observer rolls, caster/effect/source identities, random state, or other actors' check histories.

Required common gates remain current enabled non-revoked Player endpoint/principal, exact principal-bound receipt/fingerprint and native causal binding, selected stabilization/casting profile, and actual fixed Hero healer and Companion patient both admitted by the current own-actor view. All additional field predicates apply. An unauthorized field remains Withheld; only after authorization may native applicability determine NotApplicable. Second==0 means no second draw, not a public zero die. guidanceD4 requires its actual exact Medicine use; no reconstruction from arithmetic.

## Arithmetic and consequence

SharedCompanionStabilization.cs adds consumed Guidance to facts.TotalWithInjury(Wisdom) when storing Modifier. CompanionStabilizationAttempt.Total is (long)Natural + Modifier. Thus the user's inference concern is correct: if the other modifier terms are known, authorized Modifier (or Total minus Natural) can disclose the consumed D4.

This contract reading permits that consequence within the explicitly authorized medical history. It does not claim that omitting the direct guidanceD4 field would conceal the roll. A requirement that the roll remain secret even from that exact authorized medical viewer would need an explicit correction to the medical envelope, including its dependent arithmetic fields; that restriction is not silently inferred or introduced here.

## Inspected source bindings

- docs/unity/evidence/2026-11-23-int05-admitted-command-surface/FIELD_POLICY_DECISIONS_05.md: controlling scope, family decision, correction 3.
- Same directory/GPT_ARCHITECTURE_REVIEW_05.json: original retained family approval and Guidance/Hide correction.
- Same directory/CARE_REST_FACT_REGISTRY_PROPOSAL.json: CARE-MEDICAL-HISTORY, stabilization fields and Guidance group.
- Same directory/PHYSICAL_CARE_VALUE_NORMALIZATION.json and PHYSICAL_CARE_VALUE_CROSS_REVIEW_01.json: native Int32 check fields and Int64 Total; these normalization records do not independently create disclosure authority.
- engine/com.decennium.foundation/Laboratory/Model/SharedCompanionStabilization.cs: native consumed Guidance addition.
- engine/com.decennium.foundation/Runtime/Core/CompanionStabilizationAttempt.cs: stored fields and Total calculation.

No care runtime was implemented or tested for this interpretation. Rest/mutation/long-rest work remains independently continuable; no new module gate or gameplay change.
