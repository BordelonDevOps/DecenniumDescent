import json,hashlib,zipfile,subprocess,difflib
from pathlib import Path
R=Path('engine/artifacts/admitted-command-surface/magic-utility-facts')
E=Path('docs/unity/evidence/2026-11-23-int05-admitted-command-surface/magic-utility-facts')
def raw(p):return Path('\\\\?\\'+str(Path(p).resolve())).read_bytes()
def sha(b):return hashlib.sha256(b).hexdigest()
def read(p):return json.loads(raw(p).decode('utf-8-sig'))
def dump(p,v):Path(p).write_bytes((json.dumps(v,indent=2,ensure_ascii=False)+'\n').encode())
def copy(n,p):q=E/n;q.parent.mkdir(parents=True,exist_ok=True);q.write_bytes(raw(p))
candidate=R/'candidate03';bp=next(candidate.glob('run-*/results.json'));fp=candidate/'focused/results.json';pp=next(candidate.glob('static-*/results.json'))
build,focus,package=map(read,[bp,fp,pp]);assert build['status']=='PASS' and build['passed']==1 and build['failed']==0
assert focus['status']=='PASS' and all(x['Passed'] for x in focus['cases']) and len(focus['cases'])==len(read(R/'named-cases.json'))
assert package['status']=='PASS'
assert {x['path']:x['sha256'] for x in build['sourceHashes']}=={x['path']:x['sha256'] for x in focus['sourceHashes']}
for report in [build,package]:
 for pin in report['sourceHashes']:assert sha(raw(Path('engine')/pin['path']))==pin['sha256'],pin
for pin in focus['assemblyHashes']:assert sha(raw(bp.parent/pin['name']))==pin['sha256'],pin
review=read(R/'reviews/magic-utility-facts-review-02.json');assert review['status']=='NO_REMAINING_BLOCKER_FOUND_IN_REVIEWED_INCREMENT' and not review['findings']
for group in ['sourcePins','dependencyPins','contractPins']:
 for pin in review[group]:assert sha(raw(pin['path']))==pin['sha256'],pin
runtime=[x['path'] for x in review['sourcePins']];assert len(runtime)==10 and len(set(runtime))==10
assert set(subprocess.check_output(['git','diff','--name-only'],text=True).splitlines())<=set(runtime)
p='engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'
assert raw(p).replace(b'            AddAdmittedMagicUtilityFactCases(cases,directory);\r\n',b'',1)==subprocess.check_output(['git','show','HEAD:'+p])
for n,p in [('build.json',bp),('focused.json',fp),('package.json',pp),('review.json',R/'reviews/magic-utility-facts-review-02.json'),('exits.json',R/'exits.json'),('named-cases.json',R/'named-cases.json')]:copy(n,p)
current={str(p.relative_to('engine')).replace('\\','/'):raw(p) for p in Path('engine/com.decennium.foundation').rglob('*.cs')}
with zipfile.ZipFile(R/'final-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 for name,b in sorted(current.items()):z.writestr(name,b)
dump(E/'source-inventory.json',[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(current.items())])
saves=[]
for label,parent in [('main',bp.parent/'saves'),('focused',candidate/'focused')]:
 for p in sorted(parent.rglob('magic-utility-*.ddsave')):
  b=raw(p);assert b.startswith(b'DDF1');name='saves/'+label+'/'+str(p.relative_to(parent)).replace('\\','/');copy(name,p)
  saves.append({'path':name,'sha256':sha(b),'bytes':len(b)})
assert len(saves)==7;dump(E/'save-inventory.json',saves)
prior=R/'candidate01';priorBuild=next(prior.glob('run-*/results.json'));assert read(priorBuild)['status']=='FAIL'
for n,p in [('candidate01-build.json',priorBuild),('candidate01-package.json',next(prior.glob('static-*/results.json'))),('candidate01-diagnose.ps1',prior/'diagnose.ps1'),('candidate01-diagnostic-ground.json',prior/'diagnostic-ground.json')]:copy(n,p)
with zipfile.ZipFile(R/'candidate01-sources.zip') as z:old={n:z.read(n) for n in z.namelist()}
changed=[p for p in current if current[p]!=old[p]]
patch=''.join(''.join(difflib.unified_diff(current[p].decode().splitlines(keepends=True),old[p].decode().splitlines(keepends=True),fromfile='a/engine/'+p,tofile='b/engine/'+p,n=0)) for p in changed)
(E/'candidate01-from-final.patch').write_bytes(patch.encode());subprocess.run(['git','apply','--check','--unidiff-zero',str(E/'candidate01-from-final.patch')],capture_output=True,check=True)
dump(E/'candidate01-source-inventory.json',[{'path':n,'sha256':sha(b),'bytes':len(b)} for n,b in sorted(old.items())])
previous=R/'candidate02'
for label,path in [('build',next(previous.glob('run-*/results.json'))),('focused',previous/'focused/results.json'),('package',next(previous.glob('static-*/results.json'))),('review',R/'reviews/magic-utility-facts-review-01.json')]:copy('candidate02-'+label+'.json',path)
with zipfile.ZipFile(R/'candidate02-sources.zip') as z:priorPassed={n:z.read(n) for n in z.namelist()}
changedPassed=[p for p in current if current[p]!=priorPassed[p]]
patchPassed=''.join(''.join(difflib.unified_diff(current[p].decode().splitlines(keepends=True),priorPassed[p].decode().splitlines(keepends=True),fromfile='a/engine/'+p,tofile='b/engine/'+p,n=0)) for p in changedPassed)
(E/'candidate02-from-final.patch').write_bytes(patchPassed.encode());subprocess.run(['git','apply','--check','--unidiff-zero',str(E/'candidate02-from-final.patch')],capture_output=True,check=True)
dump(E/'candidate02-source-inventory.json',[{'path':n,'sha256':sha(v),'bytes':len(v)} for n,v in sorted(priorPassed.items())])
manifest={'module':'INT-05','scope':'TEST_ONLY GroundCastingStrain, EndSpellConcentration and FocusDetectedAura assessment facts; no gameplay or save changes.',
 'baseCommit':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'registryDefinitions':58,'additionalDefinitions':49,'sharedCurrentDefinitions':9,'operationRoutes':3,'orderedReferences':76,
 'cumulative':{'routes':76,'definitions':959,'references':2661},'remainingFacts':{'routes':4,'definitions':138,'references':189},
 'finalCases':1+len(focus['cases']),'compiledSources':len(build['sourceHashes']),'packageCSharpSources':len(current),'dllHashes':focus['assemblyHashes'],'saves':saves,
 'review':{'path':'review.json','sha256':sha(raw(E/'review.json')),'executedTests':False},'sourceArchiveLocalSha256':sha(raw(R/'final-sources.zip')),
 'failedCandidates':[{'candidate':'candidate01','sourceArchiveLocalSha256':sha(raw(R/'candidate01-sources.zip')),'changedSourcesFromFinal':changed,
 'outcome':'Compilation PASS; main FAIL0/1. Test incorrectly dereferenced protected operator-clock cause; authentic checkpoint diagnostic confirms retained scalar settlement and Withheld cause. Two separate static findings corrected before candidate02: settlement status proof ordering and later current aura school protection. No pass transfer.'}],
 'supersededPassingCandidates':[{'candidate':'candidate02','mainPassed':1,'focusedPassed':3,'package':'PASS','sourceArchiveLocalSha256':sha(raw(R/'candidate02-sources.zip')),'changedSourcesFromFinal':changedPassed,'reason':'Final per-field review required cause authorization before missing-receipt integrity. Both protected cause/revision pairs now remain Withheld for absent independently authorized receipts. Prior passes retain only their exact scope; candidate03 executes final added regressions.'}],
 'realPublicPath':'Existing actual Cleric objective and earned Detect Magic route on work-control profile, twice from genesis: explore/encounter/acquire/manage/advance, Guidance, Detect Magic, paid focus, free concentration End, Grounding, actual operator clock settlement; two restore-and-continue branches per run. Separate predecessor tactical positive-strain Ground/End and restore. Focus preserves source Universal school and its actual opaque observation; ending detection removes current aura and historical school permission while safe paid history remains. Ground uses recorded PB2/actual1-to0 ordinary settlement, not immediate reduction.',
 'regressions':['Exact matching activity and OMA context precede pending/settled status; matching settlement validates receipt/time before Settled.','Foreign operator-clock cause is withheld while scalar own Ground outcome survives; exact tactical owner end remains independently authorized.','Current aura school Unavailable suppresses earlier unprotected Focus school, independently of original record SchoolWithheld.','Original foreign cast identity is separately withheld from permitted own voluntary-end outcome.','Full origin, not segment ordinal, joins OMA settlement.','Independently protected cause identity/revision remain Withheld when required referenced receipts are missing, while authorized outcome integrity reports ProjectionUnavailable.'],
 'limitations':['Seven saves are checkpoints including paired replay counterparts, not the five frozen final qualification paths.','Altered receipt, missing record, changed segment and later school-protection probes are detached controls, not new supported saves or genuine producers.','No new genuine OMA carried-use or school-protection producer is claimed.','Four magic fact routes, descriptions/discovery/choices, execution carriers/results/console, feasibility and final qualification/acceptance remain open.','No Unity integration, successor module or production authority.']}
dump(E/'MANIFEST.json',manifest);copy('collect.py',R/'collect.py')
p=Path('docs/unity/INT05_CURRENT_BACKLOG.json');data=read(p);fact=next(x for x in data['items'] if x['id']=='facts')
assert fact['current'].startswith('Seventy-three fact routes implemented,910 unique registry definitions2585 ordered references.')
fact['current']='Seventy-six fact routes implemented,959 unique registry definitions2661 ordered references. Added GroundCastingStrain, EndSpellConcentration and FocusDetectedAura:49 new definitions plus9 shared current definitions,76refs. Exact owned activity/effect/focus receipts, independent target and original/resolving cause rights, full OMA origin and current opaque aura visibility preserve safe retained/current facts. '+str(manifest['finalCases'])+' current-build cases/package pass, genuine earned magic loop twice from genesis with restores and continued play, plus tactical predecessor. Candidate01 failure and source preserved; test operator-cause expectation corrected. Candidate02 passes retained within their exact scope; candidate03 additionally corrects protected cause authorization before missing-receipt integrity. All three bounded static findings have direct regressions. Detached missing-record/foreign-cause/segment/school controls are not genuine producer claims. Full1097 definitions2850refs: four magic routes138 additional definitions189refs remain. Descriptions/discovery/choices, actual execution carriers/results/console, feasibility and final whole-module qualification/acceptance remain open.'
data['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/magic-utility-facts/MANIFEST.json','currentBuildCasesPassed':manifest['finalCases'],'package':'PASS','fullFinalQualification':'NOT_RUN','review':'Independent bounded static review; settlement-binding order, later school withholding and protected cause authorization findings corrected and regressed; no reviewer execution.'})
original=raw(p);nl=b'\r\n' if b'\r\n' in original else b'\n';assert (json.dumps(read(p),indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl)==original
p.write_bytes((json.dumps(data,indent=2,ensure_ascii=False)+'\n').encode().replace(b'\n',nl))
files=sorted(runtime+[str(x).replace('\\','/') for x in E.rglob('*') if x.is_file()]+[str(p).replace('\\','/')]);dump(R/'exact-files.json',files)
print(json.dumps({'exactFiles':len(files),'compiled':manifest['compiledSources'],'cases':manifest['finalCases'],'saves':len(saves),'cumulative':manifest['cumulative']}))
