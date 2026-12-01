import json,hashlib,zipfile,subprocess,difflib
from pathlib import Path
R=Path('engine/artifacts/admitted-command-surface/research-manufacturing-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/research-manufacturing-facts')
def raw(p):return Path('\\\\?\\'+str(Path(p).resolve())).read_bytes()
def sha(b):return hashlib.sha256(b).hexdigest()
def read(p):return json.loads(raw(p).decode('utf-8-sig'))
def dump(p,v):Path(p).write_bytes((json.dumps(v,indent=2,ensure_ascii=False)+'\n').encode())
def copy(n,p):q=E/n;q.parent.mkdir(parents=True,exist_ok=True);q.write_bytes(raw(p))
config=read(R/'collection.json');candidate=R/config['finalCandidate'];bp=next(candidate.glob('run-*/results.json'))
fp=candidate/'focused/results.json';pp=next(candidate.glob('static-*/results.json'))
build,focus,package=map(read,[bp,fp,pp]);assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and all(x['Passed'] for x in focus['cases']) and len(focus['cases'])==len(read(R/'named-cases.json'))
assert package['status']=='PASS'
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for report in [build,package]:
 for pin in report['sourceHashes']:assert sha(raw(Path('engine')/pin['path']))==pin['sha256'],pin
for pin in focus['assemblyHashes']:assert sha(raw(bp.parent/pin['name']))==pin['sha256'],pin
review=read(R/'reviews/research-manufacturing-facts-review-01.json');assert not review['unresolvedFindings']
for group in ['sourcePins','dependencyPins','contractPins']:
 for pin in review[group]:assert sha(raw(pin['path']))==pin['sha256'],pin
runtime=[x['path'] for x in review['sourcePins']];assert len(runtime)==12 and len(set(runtime))==12
assert set(subprocess.check_output(['git','diff','--name-only'],text=True).splitlines())<=set(runtime)
p='engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'
assert raw(p).replace(b'            AddAdmittedKnowledgeWorkFactCases(cases,directory);\r\n',b'',1)==subprocess.check_output(['git','show','HEAD:'+p])
for n,p in [('build.json',bp),('focused.json',fp),('package.json',pp),('review.json',R/'reviews/research-manufacturing-facts-review-01.json'),('exits.json',R/'exits.json'),('named-cases.json',R/'named-cases.json')]:copy(n,p)
current={str(p.relative_to('engine')).replace('\\','/'):raw(p) for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 for name,b in sorted(current.items()):z.writestr(name,b)
dump(E/'source-inventory.json',[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(current.items())])
saves=[]
for parent in [bp.parent/'saves',candidate/'focused']:
 for p in sorted(parent.rglob('knowledge-facts-*.ddsave')):
  b=raw(p);assert b.startswith(b'DDF1');name='saves/'+p.name;assert name not in [s['path'] for s in saves]
  copy(name,p);saves.append({'path':name,'sha256':sha(b),'bytes':len(b)})
dump(E/'save-inventory.json',saves)
assert len(saves)==9
failures=[]
for name in config.get('failedCandidates',[]):
 with zipfile.ZipFile(R/(name+'-sources.zip')) as z:old={n:z.read(n) for n in z.namelist()}
 prior=read(next((R/name).glob('run-*/results.json')));priorFocus=read(R/name/'focused/results.json');assert prior['status']=='FAIL' or priorFocus['status']=='FAIL'
 copy(name+'-focused.json',R/name/'focused/results.json')
 for label,path in [('build',next((R/name).glob('run-*/results.json'))),('package',next((R/name).glob('static-*/results.json')))]:copy(name+'-'+label+'.json',path)
 changed=[p for p in current if current[p]!=old[p]]
 patch=''.join(''.join(difflib.unified_diff(current[p].decode().splitlines(keepends=True),old[p].decode().splitlines(keepends=True),fromfile='a/engine/'+p,tofile='b/engine/'+p,n=0)) for p in changed)
 (E/(name+'-from-final.patch')).write_bytes(patch.encode())
 subprocess.run(['git','apply','--check','--unidiff-zero',str(E/(name+'-from-final.patch'))],capture_output=True,check=True)
 dump(E/(name+'-source-inventory.json'),[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(old.items())])
 failures.append({'candidate':name,'sourceArchiveLocalSha256':sha(raw(R/(name+'-sources.zip'))),'changedSourcesFromFinal':changed})
manifest={'module':'INT-05','scope':'TEST_ONLY research and manufacturing public assessment facts; no new gameplay rules or final module acceptance.',
 'baseCommit':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'registryDefinitions':141,'operationRoutes':9,'orderedReferences':399,
 'cumulative':{'routes':69,'definitions':812,'references':2472},'finalCases':1+len(focus['cases']),'compiledSources':len(build['sourceHashes']),
 'packageCSharpSources':len(current),'dllHashes':focus['assemblyHashes'],'saves':saves,'review':{'path':'review.json','sha256':sha(raw(E/'review.json')),'executedTests':False},
 'sourceArchiveLocalSha256':sha(raw(R/'final-sources.zip')),'failedCandidates':failures,
 'realPublicPath':'Genuine 106-command exploration/encounter/acquisition/management/research/manufacturing route, actual Exceptional Durability settlement and continued travel; paired replay, seven main-path restores. Separate fractional research and manufacturing pause/resume/cancel with two restores; genuine predecessor history.',
 'limitations':['Nine saves are checkpoints, not five complete final qualification paths.','work.phases recorded requirements remain a separate description API obligation; empty assessment ConditionalObligations does not complete that API.','Genuine host AwaitingCheck producer gaps remain open.','Native Masterwork tests and detached branch controls do not establish a new genuine host Masterwork producer.','All quality results, catalyst/mishap branches, non-Normal second die and cross-principal terminal settlement causes are not newly qualified by these public-fact cases.','All remaining magic/advancement facts, descriptions/discovery/choices, actual execution carriers/results/console, feasibility and full final qualification/acceptance remain open.','No Unity integration or release authority.']}
dump(E/'MANIFEST.json',manifest);copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Sixty fact routes implemented,671 unique registry definitions2073 ordered references.')
fact['current']='Sixty-nine fact routes implemented,812 unique registry definitions2472 ordered references. Added nine research/manufacturing routes:141 scoped definitions399refs. Exact own research/manufacturing origin joins preserve predecessor history and scoped control permissions. Current research evidence, manufacturing knowledge, claim owners and output membership authorize separate fields; pending clock cause remains principal-scoped; actual terminal batch revision binds settlement. '+str(manifest['finalCases'])+' current-build cases/package pass with genuine connected research/manufacturing/quality/continue, fractional controls/cancellation, paired replay and nine restores, predecessor privacy/integrity and affected native quality/read controls. Full1097 definitions2850refs, remaining magic/advancement facts, work.phases descriptors, discovery/choices, actual execution carriers/results/console, feasibility and final whole-module qualification remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/research-manufacturing-facts/MANIFEST.json','currentBuildCasesPassed':manifest['finalCases'],'package':'PASS','fullFinalQualification':'NOT_RUN','review':'Independent bounded static review; concrete findings corrected; no reviewer execution.'})
original=raw(p);nl=b'\r\n' if b'\r\n' in original else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl)==original
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl))
files=sorted(runtime+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')]);dump(R/'exact-files.json',files)
print(json.dumps({'exactFiles':len(files),'compiled':manifest['compiledSources'],'cases':manifest['finalCases'],'saves':len(saves),'cumulative':manifest['cumulative']}))
