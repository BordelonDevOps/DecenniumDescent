from pathlib import Path
import json,hashlib,zipfile,difflib,subprocess,re
R=Path('engine/artifacts/admitted-command-surface/interaction-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/interaction-facts')
read=lambda p:json.loads(Path(p).read_text(encoding='utf-8-sig'))
sha=lambda b:hashlib.sha256(b).hexdigest()
def raw(p):return Path('\\\\?\\'+str(Path(p).absolute())).read_bytes()
def one(pattern):
 v=list(R.glob(pattern));assert len(v)==1,(pattern,v);return v[0]
def put(name,data):
 p=E/name;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(data)
def dump(name,data):put(name,(json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode())
def copy(name,path):put(name,raw(path))
bp=one('final/run-*/results.json');pp=one('final/static-*/results.json')
build=read(bp);focus=read(R/'final/focused/results.json');package=read(pp)
assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and len(focus['cases'])==4 and all(x['Passed'] for x in focus['cases'])
assert package['status']=='PASS'
exits=read(R/'final-exits.json');assert set(exits)=={'build','focused','package'} and all(v['exitCode']==0 for v in exits.values())
current={str(p.relative_to('engine')).replace('\\','/'):p.read_bytes() for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
assert len(current)==543
for report in [build,focus]:
 assert len(report['sourceHashes'])==539
 for pin in report['sourceHashes']:assert sha(current[pin['path'].replace('\\','/')])==pin['sha256'],pin
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for pin in focus['assemblyHashes']:
 name=Path(pin.get('name',pin.get('path'))).name;assert sha((bp.parent/name).read_bytes())==pin['sha256'],pin
review=read(R/'reviews/interaction-facts-review-01.json');assert not review['unresolvedFindings']
for group in ['sourcePins','dependencyPins','contractPins']:
 for pin in review[group]:assert sha(raw(pin['path']))==pin['sha256'],pin
for name,p in [('build.json',bp),('focused.json',R/'final/focused/results.json'),('package.json',pp),
 ('review.json',R/'reviews/interaction-facts-review-01.json'),('named-cases.json',R/'final-named-cases.json'),
 ('final-exits.json',R/'final-exits.json'),('candidate01-exits.json',R/'observed-exits.json'),
 ('byte-change-check.json',R/'byte-change-check.json')]:copy(name,p)
gpt_raw=raw(R/'GPT_HISTORY_LINK_REVIEW.txt')
gpt_text=gpt_raw.decode().split('Latest response')[0]
put('GPT_HISTORY_LINK_REVIEW.txt',('Visible GPT response; trailing spaces and UI footer omitted. Raw local capture SHA256: '+sha(gpt_raw)+'\n\n'+'\n'.join(line.rstrip() for line in gpt_text.splitlines()).rstrip()+'\n').encode())
inventory=lambda src:[{'path':p,'sha256':sha(b),'bytes':len(b)} for p,b in sorted(src.items())]
dump('source-inventory.json',inventory(current))
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 for path,data in sorted(current.items()):z.writestr(path,data)
with zipfile.ZipFile(R/'candidate01-sources.zip') as z:old={n:z.read(n) for n in z.namelist()}
prior=read(one('run-*/results.json'));priorfocus=read(R/'focused/results.json')
assert prior['status']=='PASS' and prior['passed']==1 and priorfocus['status']=='FAIL'
assert sum(x['Passed'] for x in priorfocus['cases'])==3 and len(priorfocus['cases'])==4
for report in [prior,priorfocus]:
 for pin in report['sourceHashes']:assert sha(old[pin['path'].replace('\\','/')])==pin['sha256'],pin
dump('candidate01-source-inventory.json',inventory(old))
copy('candidate01-build.json',one('run-*/results.json'));copy('candidate01-focused.json',R/'focused/results.json');copy('candidate01-package.json',one('static-*/results.json'))
patch=''
for path in sorted(current):
 if current[path]!=old[path]:patch+=''.join(difflib.unified_diff(current[path].decode().splitlines(keepends=True),old[path].decode().splitlines(keepends=True),fromfile='a/engine/'+path,tofile='b/engine/'+path,n=0))
put('candidate01-from-final.patch',patch.encode());subprocess.run(['git','apply','--check','--unidiff-zero',str(E/'candidate01-from-final.patch')],check=True,capture_output=True)
selected={'int03-cache-interrupted.ddsave','interaction-cache-empty.ddsave','interaction-two-attempts.ddsave','public-trap-retrieval-paused.ddsave','mgt06-default.ddsave','mgt06-opt-in.ddsave','mgt06-remote.ddsave'}
saves=[]
for p in sorted(p for p in (R/'final').rglob('*.ddsave') if p.name in selected):
 data=raw(p);assert data.startswith(b'DDF1');name='saves/'+p.name;assert name not in [x['path'] for x in saves]
 put(name,data);saves.append({'path':name,'sha256':sha(data),'bytes':len(data),'source':str(p.relative_to(R)).replace('\\','/')})
assert len(saves)==len(selected)==7;dump('save-inventory.json',saves)
registry=read('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/PHYSICAL_FACT_REGISTRY_PROPOSAL.json')
metadata=Path('engine/com.decennium.foundation/Laboratory/Model/ConnectedPhysicalFactMetadataV1.cs').read_text()
for g in registry['factGroups'][:2]:
 for f in g['fields']:
  line=next(l for l in metadata.splitlines() if '{ "'+f['key']+'",new ExpeditionFactDefinitionV1' in l)
  assert 'ExpeditionTemporalMeaningV1.'+f['temporalMeaning']['explanation'] in line,f['key']
  assert 'ExpeditionValueKindV1.'+f['type'].split(':')[0].rstrip('?') in line,f['key']
dump('MANIFEST.json',{
 'status':'IMPLEMENTED_FOCUSED_VALIDATED_NOT_FINAL_INT05_ACCEPTANCE','baseline':'b1e835c9e9f4fdc343d15de597caf10af9db9720',
 'nativeAuthority':'67f3d201b202ab2f815ab69940682f04e78c511c','routes':['Interact'],'variants':{'cache':11,'fishing-trap':17},
 'addedDefinitions':28,'addedOrderedReferences':28,'cumulativeFactRoutes':45,'cumulativeDefinitions':466,'cumulativeOrderedReferences':1714,
 'behavior':['Current fields follow actual selected public cache/trap projections independently of historical receipts. Public target determines fixed cache11 or trap17 field shape; hidden state does not select shape.',
 'Closed/unowned cache stock is Withheld before nullable-zero handling; genuinely empty authorized open stock is NotApplicable. Native ration-pound units retained.',
 'Exact Pick/Set/Retrieve canonical receipt/native-record joins preserve requested older history separately from current active/latest work.',
 'Remote trap work exposes only established setup/retrieval fields and restricted setup status. Physical/check/captured identity and check history independently require current local observation.',
 'Retained Resume/ResumeRetrieval intervals identify exact historical jobs only through full interval ID, job, worker, operation/target and authorized origin receipts. Legitimately erased intervals and unrecorded Pause/Cancel/Interrupt job links report NotRetained after disclosure checks. Required missing/inconsistent canonical records remain technical failures; foreign origins remain Withheld.',
 'Only registered current cache attemptStatus allows NotRetained for its missing historical subject; other current fact DTO invariants remain unchanged. No terminal resolver receipt is invented. No Core/persistence/gameplay rule change.'],
 'validation':{'currentBuildCasesPassed':5,'package':'PASS','observedExits':exits,'compiledSources':539,'packageCSharpSources':543,'assemblies':len(focus['assemblyHashes']),'genuineSaves':7,'finalLocalSourceArchiveSha256':sha((R/'final-sources.zip').read_bytes())},
 'retainedCandidate':{'buildCasesPassed':1,'focusedPassed':3,'focusedFailed':1,'package':'PASS','archiveSha256':sha((R/'candidate01-sources.zip').read_bytes()),
 'finding':'Cache Interrupt attemptStatus projected a fault because DTO rejected NotRetained for all CurrentObservation facts, including a historically selected subject. Narrow key-scoped metadata exception added, plus positive and unrelated-current negative assertions; original line endings restored.',
 'reconstruction':'Apply candidate01-from-final.patch with git apply --unidiff-zero against final sources. Earlier source/report/exits retained separately; no pass transfer.'},
 'review':{'kind':'Independent static source review; no reviewer test execution','comparisons':len(review['comparisons']),'sourcePins':len(review['sourcePins']),'dependencyPins':len(review['dependencyPins']),'contractPins':len(review['contractPins'])},
 'gptInterpretation':{'sourceInspected':'b1e835c9 native boundaries/registry/HC acceptance','record':'GPT_HISTORY_LINK_REVIEW.txt','scope':'Retained assessment/explanation history only; immediate result capture remains a distinct required later API. Candidate runtime not independently tested by GPT.'},
 'limits':['Other fact families and complete1097 definitions2850 references remain open. All13 physical operation routes have assessment fact projections, not complete detailed results/descriptions or final qualification.',
 'Descriptions/discovery/choices, detailed results/console, remaining native feasibility and full privacy/branch/performance/24-profile/five-path qualification and final acceptance remain open.',
 'mgt06 existing test includes isolated Wisdom mutation and corrupt-file recovery controls; the7 selected DDF1 saves are actual public-session artifacts. No whole-module or Unity acceptance.']})
copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Forty-four fact routes implemented,438 unique definitions1686 ordered references.')
fact['current']='Forty-five fact routes implemented,466 unique definitions1714 ordered references. All13 physical operation routes now have assessment fact projections, including cache/trap current observation and exact requested history. Remote trap work remains separate from local body/check visibility; unretained control-to-job links are explicit, retained resume intervals supply only exact authorized origins. Five corrected-build cases/package pass. One earlier cache status projection failure was corrected with a key-scoped retained-subject exception; prior source/failure/exits retained. Actual GPT source inspection concurred on historical linkage, while immediate submission context remains required later. Full1097 definitions2850refs, other fact families, broader hidden-state/branch qualification and final module qualification remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/interaction-facts/MANIFEST.json','currentBuildCasesPassed':5,'package':'PASS','fullFinalQualification':'NOT_RUN','retainedDefect':'Generic current fact invariant rejected NotRetained for the exact historical cache attempt subject; narrow metadata exception and positive/negative regressions preserve other current facts.'})
original=p.read_bytes();newline=b'\r\n' if b'\r\n' in original else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',newline)==original
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',newline))
runtime=read(R/'runtime-files.json');files=runtime+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')]
(R/'exact-files.json').write_text(json.dumps(sorted(files),indent=2)+'\n');print(json.dumps({'files':len(files),'saves':len(saves),'cases':5,'compiled':539}))
