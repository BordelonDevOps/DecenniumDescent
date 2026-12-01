import json,hashlib,zipfile,subprocess
from pathlib import Path
R=Path('engine/artifacts/admitted-command-surface/water-fill-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/water-fill-facts')
def raw(p): return Path('\\\\?\\'+str(Path(p).resolve())).read_bytes()
def sha(b): return hashlib.sha256(b).hexdigest()
def read(p): return json.loads(raw(p).decode('utf-8-sig'))
def dump(p,v): Path(p).write_bytes((json.dumps(v,indent=2,ensure_ascii=False)+'\n').encode())
def copy(n,p): q=E/n;q.parent.mkdir(parents=True,exist_ok=True);q.write_bytes(raw(p))
bp=next((R/'candidate01').glob('run-*/results.json'));fp=R/'candidate01/focused/results.json';pp=next((R/'candidate01').glob('static-*/results.json'))
build,focus,package=map(read,[bp,fp,pp])
assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and len(focus['cases'])==4 and all(x['Passed'] for x in focus['cases'])
assert package['status']=='PASS'
assert len(build['sourceHashes'])==550 and len(focus['sourceHashes'])==550
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for report in [build,package]:
 for pin in report['sourceHashes']:assert sha(raw(Path('engine')/pin['path']))==pin['sha256'],pin
for pin in focus['assemblyHashes']:assert sha(raw(bp.parent/pin['name']))==pin['sha256'],pin
review=read(R/'reviews/water-fill-facts-review-01.json');assert not review['unresolvedFindings']
for group in ['sourcePins','dependencyPins','contractPins']:
 for pin in review[group]:assert sha(raw(pin['path']))==pin['sha256'],pin
runtime=[x['path'] for x in review['sourcePins']];assert len(runtime)==10 and len(set(runtime))==10
assert set(subprocess.check_output(['git','diff','--name-only'],text=True).splitlines())<=set(runtime)
p='engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'
assert raw(p).replace(b'            AddAdmittedWaterFillFactCases(cases,directory);\r\n',b'',1)==subprocess.check_output(['git','show','HEAD:'+p])
E.mkdir(parents=True,exist_ok=True)
for n,p in [('build.json',bp),('focused.json',fp),('package.json',pp),('review.json',R/'reviews/water-fill-facts-review-01.json'),('exits.json',R/'exits.json'),('named-cases.json',R/'named-cases.json'),('GPT_OUTPUT_REVIEW.txt',R/'GPT_OUTPUT_REVIEW.txt')]:copy(n,p)
current={str(p.relative_to('engine')).replace('\\','/'):raw(p) for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
assert len(current)==554
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 for name,b in sorted(current.items()):z.writestr(name,b)
dump(E/'source-inventory.json',[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(current.items())])
saves=[]
for p in sorted((bp.parent/'saves').glob('fill-facts-*.ddsave')):
 b=raw(p);assert b.startswith(b'DDF1');name='saves/'+p.name;copy(name,p);saves.append({'path':name,'sha256':sha(b),'bytes':len(b)})
assert len(saves)==5
dump(E/'save-inventory.json',saves)
manifest={'module':'INT-05','scope':'TEST_ONLY connected C# water-fill assessment facts; no module acceptance or gameplay rule change.',
 'baseCommit':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'registryDefinitions':32,'operationRoutes':4,'orderedReferences':128,
 'cumulative':{'routes':57,'definitions':605,'references':1953},'finalCases':5,'compiledSources':550,'packageCSharpSources':554,'dllHashes':focus['assemblyHashes'],
 'realPublicPath':'Fractional start/pause/resume/completion, intake of actual output, second fill/cancel, continued walking beyond source range; paired deterministic execution, five save/restores, exact retries.',
 'saves':saves,'review':{'path':'review.json','sha256':sha(raw(E/'review.json')),'executedTests':False},
 'sourceArchive':{'local':'engine/artifacts/admitted-command-surface/water-fill-facts/final-sources.zip','sha256':sha(raw(R/'final-sources.zip'))},
 'gptResolution':'Actual Part3 source inspection resolves normalization inheritance: F159/F160 Withheld without an actual output satisfying I_VIEW, no pending/cancelled zero or substituted source/destination permission. Completed transfer uses verified CreatedAmount, not current remaining stock.',
 'resolvedPreBuildFindings':['Removed invented pending-output permission/zero after actual GPT interpretation.','Actual output permission precedes fresh applicability and completed lineage checks.','Denied source owner gets empty authorized claim-ID projection even if hidden claim is missing.'],
 'limitations':['Five saves are checkpoints, not five final complete execution paths.','Malformed completed-output lineage is statically reviewed but not directly exercised by this focused run.','Other work/magic/advancement facts, immediate carriers, descriptions/discovery/choices/results/console, feasibility and full final qualification remain open.','No Unity build or final INT-05 acceptance.']}
dump(E/'MANIFEST.json',manifest);copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Fifty-three fact routes implemented,573 unique registry definitions1825 ordered references.')
fact['current']='Fifty-seven fact routes implemented,605 unique registry definitions1953 ordered references. Added four water-fill routes:32 definitions128refs. Exact own origin, current labor/bookings, owner-filtered claims and independent destination/output permissions preserve native semantics. Actual GPT resolves output facts as Withheld before an authorized child exists, with no pre-completion zero. Current completed transfer retains created quantity after genuine consumption. Five current-build cases/package pass, five genuine save/restores, deterministic replay, source-range loss, owner-only claim and hidden-missing-claim controls. Full1097 definitions2850refs, remaining work/magic/advancement facts, immediate carriers and descriptions/discovery/choices/results/console plus final whole-module qualification remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/water-fill-facts/MANIFEST.json','currentBuildCasesPassed':5,'package':'PASS','fullFinalQualification':'NOT_RUN','review':'Independent bounded static review and actual GPT source/contract interpretation; no reviewer tests.'})
original=raw(p);nl=b'\r\n' if b'\r\n' in original else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl)==original
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl))
files=sorted(runtime+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')]);dump(R/'exact-files.json',files)
print(json.dumps({'exactFiles':len(files),'compiled':550,'cases':5,'saves':5,'cumulative':manifest['cumulative']}))
