from pathlib import Path
import json,copy,subprocess
root=Path(__file__).resolve().parents[3];accepted='2dae9a2c42d47363c4643bed1d7818f28ad6bf8a'
assert subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()==accepted
prefix=('Campfire selected techniques in progress (2026-12-10): Actual GPT acknowledgement `52127285-5a75-53cb-8c33-b9ee42b8ec18` confirms source126 publication at `'+accepted+'` and continuation with the already-approved Covering Fire/Warning Shot scope. [Definition and acceptance criteria](evidence/2026-12-10-campfire-techniques/MODULE_DEFINITION.md). Source127 connects the real selected grants, crossbow/finite ammunition, paid Action, separate Recharge2 and actual enemy attack consumers; implementation is not yet compiled, qualified or accepted. One-Soldier replacement/combined-effect arrangements remain labeled component controls. Remaining native mechanics and full-fight qualification still precede Unity. Earlier entries below retain their historical status.\r\n\r\n').encode()
for n in ('IMPLEMENTATION_MAP.md','DEVELOPMENT_BRIEF.md','DEVELOPMENT_HANDOFF.md'):
 p=root/'docs/unity'/n;b=p.read_bytes();assert b.startswith(b'Campfire Overwatch accepted');p.write_bytes(prefix+b)
p=root/'docs/unity/IMPLEMENTATION_STATUS.json';raw=p.read_bytes().decode();d=json.loads(raw);prior=copy.deepcopy(d)
assert d['nextModule']['id']=='CAMPFIRE-SOURCE-COVERING-FIRE-WARNING-SHOT' and not d['nextModule']['runtimeStarted']
d['status']='CAMPFIRE_TECHNIQUES127_IMPLEMENTATION_IN_PROGRESS_OVERWATCH126_PUBLISHED_INT05_ACCEPTED'
for k in ('activeImplementation','lastAcceptedImplementation'):
 assert d[k]['sourceCommit']=='4f006f8a7e17ec1d6d822347a8f5f1bf8c01048e'
 d[k]['publication']={'status':'ENGINE_PUBLISHED_AND_INDEPENDENTLY_VERIFIED','remoteVerifiedSha':accepted,'gptAcknowledgement':'52127285-5a75-53cb-8c33-b9ee42b8ec18'}
n=d['nextModule'];n['status']='IMPLEMENTATION_IN_PROGRESS';n['startGateOpen']=True;n['runtimeStarted']=True;n['definition']='docs/unity/evidence/2026-12-10-campfire-techniques/MODULE_DEFINITION.md';n['wireSchema']=127;n['profilePrefix']='TEST_ONLY.campfire-tactics-v1-';n['prerequisite']['publicationSatisfied']=True;n['prerequisite']['remoteVerifiedSha']=accepted;n['prerequisite']['gptAcknowledgement']='52127285-5a75-53cb-8c33-b9ee42b8ec18'
d['hold']['implementation']='SOURCE_COVERING_FIRE_WARNING_SHOT127_IMPLEMENTATION_IN_PROGRESS';d['hold']['allowed']='Implement and qualify the already-approved paired selected source techniques, then retain exact evidence and obtain actual GPT review/concurrence before normal publication. Prior Overwatch publication/report prerequisite is satisfied.';d['hold']['nextRecordedGate']='Actual source127 implementation, compilation, focused and connected qualification, exact commit/evidence, GPT acceptance and Codex concurrence, then normal Engine publication/remote verification/report.';d['hold']['prohibited']='No successor beyond this paired increment before its actual acceptance/publication; no premature full-fight/Unity or production claim, unrelated work, accepted qualification restart, storage/Support action or main merge.'
for k in ('implementationBaseline','frozenRuntime','qualifiedConsoleHost','workItems','completionContract','completedModulePlan'):assert d[k]==prior[k]
decoder=json.JSONDecoder();pos=raw.index('{')+1;spans={}
while True:
 while raw[pos].isspace() or raw[pos]==',':pos+=1
 if raw[pos]=='}':break
 key,end=decoder.raw_decode(raw,pos);pos=end
 while raw[pos].isspace() or raw[pos]==':':pos+=1
 start=pos;_,pos=decoder.raw_decode(raw,pos);spans[key]=(start,pos)
for k in sorted((k for k in d if d[k]!=prior[k]),key=lambda k:spans[k][0],reverse=True):
 start,end=spans[k];value=json.dumps(d[k],ensure_ascii=False,indent=2).replace('\n','\n  ');raw=raw[:start]+value+raw[end:]
assert json.loads(raw)==d;p.write_bytes(raw.encode())
print('Recorded published prerequisite and approved source127 implementation start; formal engine baseline unchanged.')
