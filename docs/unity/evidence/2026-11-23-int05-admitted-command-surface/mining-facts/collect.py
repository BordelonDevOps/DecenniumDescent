import json,hashlib,zipfile,subprocess,difflib
from pathlib import Path
R=Path('engine/artifacts/admitted-command-surface/mining-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/mining-facts')
def raw(p): return Path('\\\\?\\'+str(Path(p).resolve())).read_bytes()
def sha(b): return hashlib.sha256(b).hexdigest()
def read(p): return json.loads(raw(p).decode('utf-8-sig'))
def dump(p,v): Path(p).write_bytes((json.dumps(v,indent=2,ensure_ascii=False)+'\n').encode())
def copy(n,p): q=E/n;q.parent.mkdir(parents=True,exist_ok=True);q.write_bytes(raw(p))
bp=next((R/'candidate02').glob('run-*/results.json'));fp=R/'candidate02/focused/results.json';pp=next((R/'candidate02').glob('static-*/results.json'))
build,focus,package=map(read,[bp,fp,pp])
assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and len(focus['cases'])==4 and all(x['Passed'] for x in focus['cases'])
assert package['status']=='PASS'
assert len(build['sourceHashes'])==553 and len(focus['sourceHashes'])==553
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for report in [build,package]:
 for pin in report['sourceHashes']:assert sha(raw(Path('engine')/pin['path']))==pin['sha256'],pin
for pin in focus['assemblyHashes']:assert sha(raw(bp.parent/pin['name']))==pin['sha256'],pin
review=read(R/'reviews/mining-facts-review-01.json');assert not review['unresolvedFindings']
for group in ['sourcePins','dependencyPins','contractPins']:
 for pin in review[group]:assert sha(raw(pin['path']))==pin['sha256'],pin
runtime=[x['path'] for x in review['sourcePins']];assert len(runtime)==10 and len(set(runtime))==10
assert set(subprocess.check_output(['git','diff','--name-only'],text=True).splitlines())<=set(runtime)
p='engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'
assert raw(p).replace(b'            AddAdmittedMiningFactCases(cases,directory);\r\n',b'',1)==subprocess.check_output(['git','show','HEAD:'+p])
E.mkdir(parents=True,exist_ok=True)
for n,p in [('build.json',bp),('focused.json',fp),('package.json',pp),('review.json',R/'reviews/mining-facts-review-01.json'),('exits.json',R/'exits.json'),('named-cases.json',R/'named-cases.json')]:copy(n,p)
current={str(p.relative_to('engine')).replace('\\','/'):raw(p) for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
assert len(current)==557
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 for name,b in sorted(current.items()):z.writestr(name,b)
dump(E/'source-inventory.json',[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(current.items())])
saves=[]
for p in sorted((bp.parent/'saves').glob('mining-facts-*.ddsave')):
 b=raw(p);assert b.startswith(b'DDF1');name='saves/'+p.name;copy(name,p);saves.append({'path':name,'sha256':sha(b),'bytes':len(b)})
assert len(saves)==5
dump(E/'save-inventory.json',saves)
with zipfile.ZipFile(R/'candidate01-sources.zip') as z:old={n:z.read(n) for n in z.namelist()}
assert len(old)==len(current)
prior=read(next((R/'candidate01').glob('run-*/results.json')))
assert prior['status']=='FAIL' and prior['testsDiscovered']==0 and not prior.get('sourceHashes') and "'Subtract'" in prior['error']
for name,path in [('candidate01-build.json',next((R/'candidate01').glob('run-*/results.json'))),('candidate01-package.json',next((R/'candidate01').glob('static-*/results.json'))),('candidate01-exits.json',R/'candidate01-exits.json')]:copy(name,path)
changed=[p for p in current if current[p]!=old[p]];assert changed==['com.decennium.foundation/Tests/EditMode/AdmittedMiningFactCases.cs']
patch=''.join(''.join(difflib.unified_diff(current[p].decode().splitlines(keepends=True),old[p].decode().splitlines(keepends=True),fromfile='a/engine/'+p,tofile='b/engine/'+p,n=0)) for p in changed)
(E/'candidate01-from-final.patch').write_bytes(patch.encode());subprocess.run(['git','apply','--check','--unidiff-zero',str(E/'candidate01-from-final.patch')],capture_output=True,check=True)
dump(E/'candidate01-source-inventory.json',[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(old.items())])
manifest={'module':'INT-05','scope':'TEST_ONLY connected C# mining assessment facts; no module acceptance or gameplay rule change.',
 'baseCommit':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'registryDefinitions':66,'uniquePublicKeys':40,'operationRoutes':3,'orderedReferences':120,
 'cumulative':{'routes':60,'definitions':671,'references':2073},'finalCases':5,'compiledSources':553,'packageCSharpSources':557,'dllHashes':focus['assemblyHashes'],
 'realPublicPath':'Existing fifteen-command exploration/encounter prefix, native mining start/fractional work/pause/resume, exact setup and positive-removal boundaries, completion/retrieval and continued walking out of range; paired replay and five save/restores. Separate genuine predecessor-profile Start history.',
 'saves':saves,'review':{'path':'review.json','sha256':sha(raw(E/'review.json')),'executedTests':False},
 'sourceArchives':{'finalLocalSha256':sha(raw(R/'final-sources.zip')),'candidate01LocalSha256':sha(raw(R/'candidate01-sources.zip'))},
 'priorFailure':'Candidate01 test compilation failed because CampGreens.Subtract is unavailable to test assembly; zero cases. Exact test-only rational arithmetic replacement, raw failure/package/exits/source inventory and reverse patch retained. No runtime change or pass transfer.',
 'resolvedPreBuildFindings':['Selected source owner permission precedes fresh scalar-claim applicability.','Missing authorized selected-unit reservations fault, while hidden claim subsets remain empty without revealing existence.'],
 'limitations':['Five saves are checkpoints, not five final complete execution paths.','Critical-failure accident packet, non-Normal second die and TerminalNoCheck are statically reviewed but not newly demonstrated by focused public fact cases.','Existing native-model AwaitingCheck tests do not close the genuine host producer gap.','Other work/magic/advancement facts, immediate carriers, descriptions/discovery/choices/results/console, feasibility and full final qualification remain open.','No Unity build or final INT-05 acceptance.']}
dump(E/'MANIFEST.json',manifest);copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Fifty-seven fact routes implemented,605 unique registry definitions1953 ordered references.')
fact['current']='Sixty fact routes implemented,671 unique registry definitions2073 ordered references. Added three mining routes:66 scoped definitions40publickeys120refs. Exact own category-based origin joins preserve predecessor Start history and work-control-only controls. Current native mine observation independently gates unit/check details; source owner-only claim filtering and authorized required-claim integrity remain separate. Five current-build cases/package pass: genuine exploration/encounter/mining/control/retrieve/continue path with paired replay/five restores, predecessor history, privacy/integrity and existing native pending-check controls/read guard. Initial zero-test compilation failure retained. Full1097 definitions2850refs, remaining research/manufacturing/magic/advancement facts, immediate carriers and descriptions/discovery/choices/results/console plus final whole-module qualification remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/mining-facts/MANIFEST.json','currentBuildCasesPassed':5,'package':'PASS','fullFinalQualification':'NOT_RUN','review':'Independent bounded static review; two claim findings corrected; no reviewer tests. Zero-test compiler failure retained separately.'})
original=raw(p);nl=b'\r\n' if b'\r\n' in original else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl)==original
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl))
files=sorted(runtime+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')]);dump(R/'exact-files.json',files)
print(json.dumps({'exactFiles':len(files),'compiled':553,'cases':5,'saves':5,'cumulative':manifest['cumulative']}))
