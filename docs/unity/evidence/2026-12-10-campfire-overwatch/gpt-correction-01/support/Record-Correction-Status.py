from pathlib import Path
root=Path(__file__).resolve().parents[3]
prefix=("Campfire Overwatch correction (2026-12-10): GPT review `2cf9cbfe-3839-5b61-8a3c-f7e99516dab8` found one source126 blocker, OW-CURE-01, in `eadfabe2db11f4158a3b19ea2fa76e4bed817d72`. The narrow correction uses positive healing potential before Corrupted's reduction; it changes neither actual HP mathematics nor historical profiles. Fresh compilation, all eight focused groups and five matching 91-command paths pass. The requested separate Mercy component control and corrected GPT acceptance remain pending. Original results and the blocked review retain their exact identities. Covering Fire/Warning Shot is the conditional successor only after corrected acceptance and publication. [Correction evidence](evidence/2026-12-10-campfire-overwatch/gpt-correction-01/README.md). Earlier entries below are historical.\r\n\r\n").encode()
for name in ('IMPLEMENTATION_MAP.md','DEVELOPMENT_BRIEF.md','DEVELOPMENT_HANDOFF.md'):
    p=root/'docs/unity'/name
    data=p.read_bytes()
    assert not data.startswith(prefix),name
    assert data.startswith(b'Campfire Overwatch locally qualified'),name
    p.write_bytes(prefix+data)
p=root/'docs/unity/IMPLEMENTATION_STATUS.json'
b=p.read_bytes()
edits=[
 (b'"status": "CAMPFIRE_OVERWATCH126_QUALIFIED_GPT_REVIEW_PENDING_POISON125_PUBLISHED_INT05_ACCEPTED"',b'"status": "CAMPFIRE_OVERWATCH126_OW_CURE_01_CORRECTION_REVIEW_PENDING_POISON125_PUBLISHED_INT05_ACCEPTED"'),
 (b'"status": "LOCAL_QUALIFICATION_PASSED_GPT_REVIEW_PENDING"',b'"status": "OW_CURE_01_CORRECTION_FOCUSED_PASSED_MERCY_CONTROL_AND_GPT_REVIEW_PENDING"'),
 (b'"sourceApiResponseId": "1fe271db-c95f-505f-9a1f-857278851029",',b'"sourceApiResponseId": "1fe271db-c95f-505f-9a1f-857278851029",\n    "blockedReviewResponseId": "2cf9cbfe-3839-5b61-8a3c-f7e99516dab8",\n    "correctionFinding": "OW-CURE-01",\n    "correctionEvidence": "docs/unity/evidence/2026-12-10-campfire-overwatch/gpt-correction-01/README.md",')]
for old,new in edits:
    assert b.count(old)==1,old
    b=b.replace(old,new)
import json
json.loads(b)
p.write_bytes(b)
print('Recorded actual blocker and correction status; no acceptance or successor start.')
