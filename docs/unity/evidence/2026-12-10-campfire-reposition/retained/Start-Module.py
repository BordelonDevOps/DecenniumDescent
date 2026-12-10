import copy,json,pathlib,subprocess
R=pathlib.Path(__file__).resolve().parents[3];published='cee0996b269d785b341a587c3779119c5e914e09';ack='452523cc-041b-5c2b-a550-05e7ea4c3359'
assert subprocess.check_output(['git','rev-parse','HEAD'],cwd=R,text=True).strip()==published
paragraph=f'Campfire Tactical Reposition in progress (2026-12-10): Source127 is accepted and published at `{published}`; actual GPT acknowledgement `{ack}` confirms the next dependency. [Definition and acceptance criteria](evidence/2026-12-10-campfire-reposition/MODULE_DEFINITION.md). Source128 connects the actual selected Soldier ability to its paid shared Bonus Action, independent Recharge2 and rounded-half current-Speed budget, preserving OA suppression with route/Press/post-step behavior. Implementation is not yet compiled, qualified or accepted. Remaining native mechanics and full fight still precede Unity. Earlier entries below retain their historical status.'
for name in ('IMPLEMENTATION_MAP.md','DEVELOPMENT_BRIEF.md','DEVELOPMENT_HANDOFF.md'):
 p=R/'docs/unity'/name;b=p.read_bytes();assert b.startswith(b'Campfire selected techniques accepted');p.write_bytes(paragraph.encode()+b'\r\n\r\n'+b)
p=R/'docs/unity/IMPLEMENTATION_STATUS.json';raw=p.read_bytes().decode();d=json.loads(raw);prior=copy.deepcopy(d)
d['status']='CAMPFIRE_REPOSITION128_IMPLEMENTATION_IN_PROGRESS_TECHNIQUES127_PUBLISHED_INT05_ACCEPTED'
for k in ('activeImplementation','lastAcceptedImplementation'):d[k]['publication']={'status':'ENGINE_PUBLISHED_AND_INDEPENDENTLY_VERIFIED','remoteVerifiedSha':published,'gptAcknowledgement':ack}
n=d['nextModule'];assert n['id']=='CAMPFIRE-SOURCE-TACTICAL-REPOSITION';n['status']='IMPLEMENTATION_IN_PROGRESS';n['startGateOpen']=True;n['runtimeStarted']=True;n['definition']='docs/unity/evidence/2026-12-10-campfire-reposition/MODULE_DEFINITION.md';n['wireSchema']=128;n['profilePrefix']='TEST_ONLY.campfire-repos-v1-';n['prerequisite'].update({'publicationSatisfied':True,'remoteVerifiedSha':published,'gptAcknowledgement':ack})
d['hold']['implementation']='SOURCE_TACTICAL_REPOSITION128_IMPLEMENTATION_IN_PROGRESS';d['hold']['allowed']='Implement and qualify only the actual selected Tactical Reposition scope; retain exact evidence and obtain actual GPT review/concurrence before publication and successor implementation. Source127 publication/report prerequisite is satisfied.';d['hold']['prohibited']='No following card or wider scope before this increment actual acceptance/publication; no premature full-fight/Unity/production claim, unrelated work, qualification restart, storage/Support action or main merge.';d['hold']['nextRecordedGate']='Exact source128 implementation, scoped qualification, commit/evidence, actual GPT acceptance/concurrence, normal Engine publication/remote verification/report.'
for k in ('implementationBaseline','frozenRuntime','qualifiedConsoleHost','workItems','completionContract','completedModulePlan'):assert d[k]==prior[k]
decoder=json.JSONDecoder();pos=raw.index('{')+1;spans={}
while True:
 while raw[pos].isspace() or raw[pos]==',':pos+=1
 if raw[pos]=='}':break
 key,pos=decoder.raw_decode(raw,pos)
 while raw[pos].isspace() or raw[pos]==':':pos+=1
 start=pos;_,pos=decoder.raw_decode(raw,pos);spans[key]=(start,pos)
for k in sorted((k for k in d if d[k]!=prior[k]),key=lambda k:spans[k][0],reverse=True):
 start,end=spans[k];raw=raw[:start]+json.dumps(d[k],ensure_ascii=False,indent=2).replace('\n','\n  ')+raw[end:]
assert json.loads(raw)==d;p.write_bytes(raw.encode());print('Recorded actual published source127 prerequisite and approved source128 implementation start.')
