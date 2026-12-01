import json,hashlib,zipfile,subprocess,difflib,datetime
from pathlib import Path
R=Path('engine/artifacts/admitted-command-surface/charter-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/charter-facts')
E.mkdir(parents=True,exist_ok=True)
def raw(p): return Path('\\\\?\\'+str(Path(p).resolve())).read_bytes()
def sha(b): return hashlib.sha256(b).hexdigest()
def read(p): return json.loads(raw(p).decode('utf-8-sig'))
def dump(p,v): Path(p).write_bytes((json.dumps(v,indent=2,ensure_ascii=False)+'\n').encode())
def put(n,b):
 p=E/n;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(b)
def copy(n,p): put(n,raw(p))
def one(pattern):
 ps=list(R.glob(pattern));assert len(ps)==1,(pattern,ps);return ps[0]
bp=one('candidate02/run-*/results.json');fp=R/'candidate02/focused/results.json';pp=one('candidate02/static-*/results.json')
build,focus,package=read(bp),read(fp),read(pp)
assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and len(focus['cases'])==4 and all(c['Passed'] for c in focus['cases'])
assert package['status']=='PASS'
current={str(p.relative_to('engine')).replace('\\','/'):raw(p) for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
assert len(current)==551
for report in [build,focus]:
 assert len(report['sourceHashes'])==547
 for pin in report['sourceHashes']: assert sha(current[pin['path'].replace('\\','/')])==pin['sha256'],pin
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for pin in package['sourceHashes']: assert sha(raw(Path('engine')/pin['path']))==pin['sha256'],pin
for pin in focus['assemblyHashes']: assert sha(raw(bp.parent/pin['name']))==pin['sha256'],pin
review=read(R/'reviews/charter-facts-review-01.json');assert not review['unresolvedFindings']
for group in ['sourcePins','dependencyPins','contractPins']:
 for pin in review[group]: assert sha(raw(pin['path']))==pin['sha256'],pin
for n,p in [('build.json',bp),('focused.json',fp),('package.json',pp),('review.json',R/'reviews/charter-facts-review-01.json'),('named-cases.json',R/'named-cases.json'),('exits.json',R/'final-exits.json'),('candidate01-exits.json',R/'candidate01-exits.json')]:copy(n,p)
inventory=lambda files:[{'path':p,'sha256':sha(b),'bytes':len(b)} for p,b in sorted(files.items())]
dump(E/'source-inventory.json',inventory(current))
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 for n,b in sorted(current.items()):z.writestr(n,b)
with zipfile.ZipFile(R/'candidate01-sources.zip') as z:old={n:z.read(n) for n in z.namelist()}
assert len(old)==len(current)
prior=read(one('candidate01/run-*/results.json'))
assert prior['status']=='FAIL' and prior['testsDiscovered']==0 and not prior.get('sourceHashes')
assert 'PublicOrdinal' not in prior['error'] and "'Ordinal'" in prior['error']
copy('candidate01-build.json',one('candidate01/run-*/results.json'))
changed=[p for p in current if current[p]!=old[p]]
assert changed==['com.decennium.foundation/Tests/EditMode/AdmittedCharterFactCases.cs'],changed
patch=''.join(''.join(difflib.unified_diff(current[p].decode().splitlines(keepends=True),old[p].decode().splitlines(keepends=True),fromfile='a/engine/'+p,tofile='b/engine/'+p,n=0)) for p in changed)
put('candidate01-from-final.patch',patch.encode());subprocess.run(['git','apply','--check','--unidiff-zero',str(E/'candidate01-from-final.patch')],check=True,capture_output=True)
dump(E/'candidate01-source-inventory.json',inventory(old))
saves=[]
selected=[bp.parent/'saves'/('charter-'+str(rev)+'.ddsave') for rev in [66,67,78,83,85,86,88]]
selected+=list((R/'candidate02/focused').rglob('charter-continued-observation.ddsave'))
assert len(selected)==8
for p in selected:
 b=raw(p);assert b.startswith(b'DDF1')
 name='saves/'+p.name;put(name,b);saves.append({'path':name,'sha256':sha(b),'bytes':len(b)})
dump(E/'save-inventory.json',saves)
# Existing test registration is byte-preserving insertion only; native handlers unchanged.
p='engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'
base=subprocess.check_output(['git','show','HEAD:'+p]);now=raw(p)
assert now.replace(b'            AddAdmittedCharterFactCases(cases,directory);\r\n',b'',1)==base
runtime=[x['path'] for x in review['sourcePins']]
assert len(runtime)==11 and len(set(runtime))==11
changed_tracked=subprocess.check_output(['git','diff','--name-only']).decode().splitlines()
assert all(p in runtime or p=='docs/unity/INT05_CURRENT_BACKLOG.json' for p in changed_tracked),changed_tracked
manifest={'module':'INT-05','scope':'TEST_ONLY connected C# plan/agreement/charter assessment facts; no source promotion or module acceptance.',
 'baseCommit':subprocess.check_output(['git','rev-parse','HEAD']).decode().strip(),'registryDefinitions':59,'uniquePublicKeys':55,'operationRoutes':4,'orderedReferences':63,
 'cumulative':{'routes':53,'definitions':573,'references':1825},'finalCases':5,'compiledSources':547,'packageCSharpSources':551,'dllHashes':focus['assemblyHashes'],
 'realPublicPath':'90 commands through explore/encounter/acquire/appraise/sell/buy/consume/bill/close/plan/prepare/accept/depart/observe/return/continue, paired deterministic execution and seven restores. Separate real drop/recover/continued-observation/return/expiry path, plus same-build economy and manufacturing continuation.',
 'saves':saves,'review':{'path':'review.json','sha256':sha(raw(E/'review.json')),'executedTests':False},
 'priorCandidate':'Test-assembly compilation failed: Ordinal instead of PublicOrdinal; zero executed cases, no sourceHashes emitted by failed runner. Frozen source archive/inventory, raw failure, exit and reverse patch retained. Runtime source unchanged by correction; no pass transfer.',
 'controls':'Profile report revocation, no-inventory/foreign observers, missing records and changed lot custody on isolated copies, disabled seat. Copies are not saved or gameplay producers.',
 'limitations':['Eight saves are checkpoints, not the five final complete execution paths.','Immediate attempt intervals, descriptions/discovery/choices/results/console, remaining facts and final qualification stay open.','No Unity compilation or module acceptance.'],
 'sourceArchives':{'finalLocalSha256':sha(raw(R/'final-sources.zip')),'candidate01LocalSha256':sha(raw(R/'candidate01-sources.zip'))}}
dump(E/'MANIFEST.json',manifest)
copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Forty-nine fact routes implemented,514 unique definitions1762 ordered references.')
fact['current']='Fifty-three fact routes implemented,573 unique registry definitions1825 ordered references. Added planning, charter acceptance, admission and approach-observation facts:59 scoped definitions/55 public keys/63refs. Per-operation event temporal meaning is preserved; report supply roles filter whole independently authorized buckets with gap-free public ordinals. Retained reports/acceptance/events remain distinct from current work/expiry and do not rerun planning replay or departure eligibility. Five current-build cases/package pass, including90-command paired replay/seven restores, actual Continued+Observed under one receipt, expiry, permissions and integrity controls. Prior compiler failure/zero tests retained. Full1097 definitions2850refs, remaining work/magic/advancement facts, immediate carriers and descriptions/discovery/choices/results/console plus final whole-module qualification remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/charter-facts/MANIFEST.json','currentBuildCasesPassed':5,'package':'PASS','fullFinalQualification':'NOT_RUN','review':'Independent source review; permission-before-applicability and missing-mandatory-record faults corrected. Failed test compilation retained; no reviewer execution claimed.'})
original=raw(p);nl=b'\r\n' if b'\r\n' in original else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl)==original
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl))
files=sorted(runtime+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')])
dump(R/'exact-files.json',files);print(json.dumps({'exactFiles':len(files),'compiled':547,'cases':5,'saves':8,'cumulative':manifest['cumulative']}))
