import copy, hashlib, json, pathlib, re
R=pathlib.Path(__file__).resolve().parents[3]
E=R/'docs/unity/evidence/2026-12-10-campfire-reposition'
q=json.loads((E/'QUALIFICATION_SUMMARY.json').read_text(encoding='utf-8-sig'))
assert q['status']=='PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING'
A=R/'engine/artifacts/campfire-reposition'
five=(A/q['fivePaths']['report']['path']).read_text(encoding='utf-8-sig')
m=re.search(r'Commands=(\d+); bytes=(\d+)',five);assert m
commands,size=map(int,m.groups());saves=q['fivePaths']['saves'];sha=saves[0]['sha256']
assert len(saves)==5 and all(x['bytes']==size and x['sha256']==sha for x in saves)
text=f'''Campfire Tactical Reposition locally qualified (2026-12-10): Source128 connects the actual selected Soldier ability to paid Bonus Action, separate Recharge2 and floor-half current-Speed movement. Final frozen751-source qualification passes six focused groups and20 affected compatibility cases;66 original older save paths remain byte-identical. Five complete{commands}-command modes produce identical{size}-byte final saves, including actual pending Press restore. Earlier failed test candidates and their contract corrections are retained. [Evidence and limits](evidence/2026-12-10-campfire-reposition/README.md). Actual GPT acceptance/concurrence and publication are pending. This is bounded TEST_ONLY selected-mechanics work; remaining native mechanics and full-fight qualification still precede Unity. Earlier entries below retain their historical status.'''
for name in ('IMPLEMENTATION_MAP.md','DEVELOPMENT_BRIEF.md','DEVELOPMENT_HANDOFF.md'):
    p=R/'docs/unity'/name;raw=p.read_bytes();prefix,sep,rest=raw.partition(b'\r\n\r\n')
    if not sep:prefix,sep,rest=raw.partition(b'\n\n')
    assert prefix.startswith(b'Campfire Tactical Reposition in progress'),name
    p.write_bytes(text.encode()+sep+rest)
p=R/'docs/unity/IMPLEMENTATION_STATUS.json';raw=p.read_bytes().decode();d=json.loads(raw);prior=copy.deepcopy(d)
d['status']='CAMPFIRE_REPOSITION128_LOCALLY_QUALIFIED_GPT_REVIEW_PENDING_INT05_ACCEPTED'
n=d['nextModule'];assert n['id']=='CAMPFIRE-SOURCE-TACTICAL-REPOSITION'
n['status']='LOCALLY_QUALIFIED_GPT_REVIEW_PENDING';n['qualification']='docs/unity/evidence/2026-12-10-campfire-reposition/QUALIFICATION_SUMMARY.json'
n['localQualification']={'compilerInputs':751,'focused':6,'affectedCompatibility':20,'olderSavePaths':66,'fivePathCommands':commands,'fivePathBytes':size,'fivePathSha256':sha,'authority':'TEST_ONLY','unity':'NOT_RUN'}
d['hold']['implementation']='SOURCE_TACTICAL_REPOSITION128_GPT_REVIEW_PENDING'
d['hold']['allowed']='Commit exact qualified source/evidence; obtain actual GPT review, resolve concrete blockers, retain acceptance and Codex concurrence, then publish normally and independently verify/report Engine before the agreed successor.'
for k in ('implementationBaseline','frozenRuntime','qualifiedConsoleHost','workItems','completionContract','completedModulePlan'):assert d[k]==prior[k]
decoder=json.JSONDecoder();pos=raw.index('{')+1;spans={}
while True:
    while raw[pos].isspace() or raw[pos]==',':pos+=1
    if raw[pos]=='}':break
    key,pos=decoder.raw_decode(raw,pos)
    while raw[pos].isspace() or raw[pos]==':':pos+=1
    start=pos;_,pos=decoder.raw_decode(raw,pos);spans[key]=(start,pos)
for k in sorted((k for k in d if d[k]!=prior[k]),key=lambda k:spans[k][0],reverse=True):
    a,b=spans[k];raw=raw[:a]+json.dumps(d[k],ensure_ascii=False,indent=2).replace('\n','\n  ')+raw[b:]
assert json.loads(raw)==d;p.write_bytes(raw.encode())
readme=f'''# Source128 Tactical Reposition

The actual level4 Soldier/Commander can use the selected level2 Tactical Reposition: pay one shared Bonus Action, begin independent Recharge2, and move using a separate floor-half-current-walking-Speed budget. Its completed steps suppress opportunity attacks while preserving physical movement, route/body restrictions, Press and post-step handling.

**Local qualification passed; actual GPT acceptance and publication are pending.** Predecessor source127 is accepted/published at `cee0996b269d785b341a587c3779119c5e914e09`. See [approved scope](MODULE_DEFINITION.md) and [exact qualification](QUALIFICATION_SUMMARY.json).

- Final frozen751-source build compiled all four assemblies. Six distinct focused groups and20 affected compatibility cases passed; static package validation passed. All earlier candidates, exact inputs, actual terminal exits and diagnostic checkpoints are retained.
- Five complete{commands}-command modes finish with identical{size}-byte saves, SHA256 `{sha}`: fresh execution, restored genesis, restored actual pending Press, exact retry after every command, and restore after every command.
- The genuine sequence includes original-load preparation, actual stance commands, paid activation/no-OA movement, an explicit controlled-party melee hit that earns Press, real pending follow, ordinary continuation, own-End expiry and owner-Start recharge2→1→0. The controlled-party hit uses the existing admitted melee command/source; it is not hostile discovery or an enemy Press grant.
- Aggressive preserves the burdened Soldier's15ft Speed: allowance7, one5ft step, remainder2 and second-step refusal. Genuine Guarded subtracts5 before the same burden penalty: Speed10, allowance5 and zero after one step. Ordinary movement stays in its owning WorldIntervals ledger; the legacy ActorMovement projection remains unchanged.
- Discovery retains annotated refused neighbors under its existing contract. Query/assessment agree for admitted and refused entries and remain byte-pure. Current actor control applies before new commands or historical retries; moving carried equipment does not invent an inventory permission.
- Shared Bonus Action competition with Overwatch/Sniper and independent Warning/Covering counters pass. Actual active-budget saves and meaningful forged budget/recharge/activation/movement histories are checked. Exact historical Speed/route cost uses the existing canonical policy replay.
-66 original accepted older save paths decode/re-encode byte for byte. These are codec checks, not66 newly replayed campaigns.

## Retained failures and corrections

Candidate1 failed test compilation at an incorrect corner-predicate signature and executed zero tests. Candidate2 compiled, then failed an initial setup assertion: the inherited helper chose Guarded, so actual Speed was10, not15. A source128-only helper now chooses Aggressive through the ordinary command, with a separate real Guarded check. Candidate3 passed the connected five modes but two small checks assumed the legacy movement ledger owned tactical spending and discovery excluded refused options. Same-DLL diagnostics established the existing owning ledger and annotated catalog; only those test expectations changed. No runtime source changed during these corrections. Independent static reviews/addenda candidly record their missed assumptions and do not claim execution.

The immutable archive named in the qualification summary retains exact compiler inputs, DLLs, original save bytes, scripts, all results and diagnostics. Readable reports/source and hashes are committed.34 compiled bindings,10 additional supplemental authorities and three existing operational decisions were verified; supplemental references are not additional compiled bindings.

## Limits

This is TEST_ONLY selected Reposition, not complete Commander, full native fight, Unity, production or whole-engine acceptance. Restrained and two-wall corner predicates are labeled component controls; no source128 restraint producer or fabricated arena is claimed. Genuine controlled-party Press is not an enemy Press entitlement. No enemy ranged/Overwatch grant, extra equipment, edited burden or free handling is introduced. Encounter exit remains unavailable in this increment.

Tactical Assessment, Suppression Fire, Steady Aim's earned cover witness, Overwatch ally-attack/reveal and Staggered, other selected PC abilities/spells/ancestry/scouting, approach/awareness/initiative/Prepared Ground, outcomes/withdrawal/history bounds and a coherent complete native fight remain. Models/camera/UI and observed standalone Unity follow those dependencies. No accepted qualification restart, storage/Support action or main merge.
'''
(E/'README.md').write_text(readme,encoding='utf-8')
print('Recorded actual local qualification; GPT acceptance and publication remain pending.')
