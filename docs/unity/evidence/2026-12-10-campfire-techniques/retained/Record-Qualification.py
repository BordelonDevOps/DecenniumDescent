import copy,json,pathlib
R=pathlib.Path(__file__).resolve().parents[3];E=R/'docs/unity/evidence/2026-12-10-campfire-techniques'
text='''Campfire selected techniques locally qualified (2026-12-10): Source127 connects actual selected Covering Fire/Warning Shot, paid Action/finite physical ammunition, separate Recharge2 and actual enemy attack consumers. One frozen746-source build passes seven focused groups and20 affected compatibility cases;61 original older save paths remain byte-identical. Five complete134-command modes produce identical140925-byte final saves. [Evidence and limits](evidence/2026-12-10-campfire-techniques/README.md). Actual GPT review, acceptance/concurrence and publication are pending. This is bounded TEST_ONLY selected-mechanics work; remaining native mechanics and full-fight qualification still precede Unity. Earlier entries below retain their historical status.'''
for name in ('IMPLEMENTATION_MAP.md','DEVELOPMENT_BRIEF.md','DEVELOPMENT_HANDOFF.md'):
    p=R/'docs/unity'/name;raw=p.read_bytes();prefix,sep,rest=raw.partition(b'\r\n\r\n')
    if not sep:prefix,sep,rest=raw.partition(b'\n\n')
    assert prefix.startswith(b'Campfire selected techniques in progress'),name
    p.write_bytes(text.encode()+sep+rest)
p=R/'docs/unity/IMPLEMENTATION_STATUS.json';raw=p.read_bytes().decode();d=json.loads(raw);prior=copy.deepcopy(d)
d['status']='CAMPFIRE_TECHNIQUES127_LOCALLY_QUALIFIED_GPT_REVIEW_PENDING_INT05_ACCEPTED'
n=d['nextModule'];assert n['id']=='CAMPFIRE-SOURCE-COVERING-FIRE-WARNING-SHOT'
n['status']='LOCALLY_QUALIFIED_GPT_REVIEW_PENDING';n['qualification']='docs/unity/evidence/2026-12-10-campfire-techniques/QUALIFICATION_SUMMARY.json'
n['localQualification']={'compilerInputs':746,'focused':7,'affectedCompatibility':20,'olderSavePaths':61,'fivePathCommands':134,'fivePathBytes':140925,'fivePathSha256':'181a045ee629671bb0b51fb144c0ae5598bffbf237bb31720cc8529dd398a72f','authority':'TEST_ONLY','unity':'NOT_RUN'}
d['hold']['implementation']='SOURCE_COVERING_FIRE_WARNING_SHOT127_GPT_REVIEW_PENDING'
d['hold']['allowed']='Commit exact qualified source/evidence; obtain actual GPT review, resolve concrete blockers, retain acceptance and Codex concurrence, then publish normally and independently verify/report Engine.'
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
assert json.loads(raw)==d;p.write_bytes(raw.encode());print('Recorded local qualification; actual GPT acceptance/publication still pending.')
