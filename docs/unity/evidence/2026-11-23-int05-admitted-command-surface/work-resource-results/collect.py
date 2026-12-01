from pathlib import Path
import json,hashlib,zipfile,subprocess,shutil,difflib
r=Path.cwd();local=r/'engine/artifacts/admitted-command-surface/work-resource-results'
out=r/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/work-resource-results'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def rb(p):return Path('\\\\?\\'+str(p.absolute())).read_bytes()
def sha(p):return hashlib.sha256(rb(p)).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
base='66be2bcf8a3fe52a2aa43f26856cda2928529117'
assert subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()==base
candidate=local/'candidate05';prior=local/'candidate04';main=next(candidate.glob('run-*/results.json'))
reports={'main':main,'fill':next(prior.glob('run-*/results.json')),'focused':prior/'focused/results.json','affected':prior/'affected/results.json','package':next(candidate.glob('package/static-*/results.json'))}
data={k:read(p) for k,p in reports.items()};assert all(x['status']=='PASS' for k,x in data.items() if k!='focused')
assert data['focused']['status']=='FAIL' and data['focused']['failed']==1
assert next(x for x in data['focused']['cases'] if not x['Passed'])['Name']=='int05_work_results_connected_management_and_quality'
sources=read(local/'candidate05-sources.json');assert len(sources)==626
for row in sources:assert sha(r/row['path'])==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==626
for row in data['main']['sourceHashes']:assert sha(r/'engine'/row['path'].replace('\\','/'))==row['sha256'],row['path']
oldSources=read(local/'candidate04-sources.json');oldBy={x['path']:x['sha256'] for x in oldSources}
changed=[x['path'] for x in sources if oldBy[x['path']]!=x['sha256']]
assert changed==['engine/com.decennium.foundation/Tests/EditMode/AdmittedWorkResourceResultCases.cs']
correction=read(local/'TEST_CORRECTION.json')
with zipfile.ZipFile(local/'candidate04-sources.zip') as z:original=z.read(correction['path']).decode().replace('\r\n','\n')
assert original.count(correction['removed'])==1
assert original.replace(correction['removed'],correction['added'])==(r/correction['path']).read_text()
for key in ['focused','affected']:assert data[key]['sourceHashes']==data['fill']['sourceHashes']
subprocess.check_call(['python',str(local/'verify_runtime_equivalence.py')])
equivalence=read(local/'RUNTIME_BINARY_EQUIVALENCE.json');assert len(equivalence['assemblies'])==3 and all(x['allOtherBytesIdentical'] for x in equivalence['assemblies'])
cases=[dict(x,report=k) for k in ['main','fill','focused','affected'] for x in data[k]['cases'] if x['Passed']]
assert len(cases)==len({x['Name'] for x in cases})==6 and all(x['Passed'] for x in cases)
review=read(local/'INDEPENDENT_REVIEW.json');assert review['status']=='NO_REMAINING_BLOCKER_FOUND_IN_REVIEWED_INCREMENT'
pins=[]
for key,rows in review.items():
 if key.endswith('Pins'):
  for row in rows:
   actual=hashlib.sha256(subprocess.check_output(['git','show',row['commit']+':'+row['path']])).hexdigest() if 'commit' in row else sha(r/row['path'])
   assert actual==row['sha256'],row['path'];pins.append(row)
out.mkdir(parents=True,exist_ok=False)
for name in ['INDEPENDENT_REVIEW.json','observed-exits.json','TEST_CORRECTION.json','RUNTIME_BINARY_EQUIVALENCE.json','verify_runtime_equivalence.py','freeze.py','collect.py','verify_commit.py']:shutil.copyfile(local/name,out/name)
shutil.copyfile(local/'candidate05-sources.json',out/'FINAL_SOURCES.json')
shutil.copyfile(r/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/immediate-state-results/Run-SelectedCases.ps1',out/'Run-SelectedCases.ps1')
raw=[]
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as z:
 for p in sorted(local.rglob('*.json')):
  if p.name in ['exact-files.json','commit-verification.json','delivery-verification.json']:continue
  b=rb(p);name=p.relative_to(local).as_posix();z.writestr(name,b);raw.append({'path':name,'sha256':hashlib.sha256(b).hexdigest(),'bytes':len(b)})
 for inv in sorted(local.glob('candidate*-sources.json')):
  name=inv.name.split('-sources.json')[0]
  with zipfile.ZipFile(local/(name+'-sources.zip')) as prior_zip:
   patch=[]
   for path in sorted(set(prior_zip.namelist())|{x['path'] for x in sources}):
    now=(r/path).read_text().splitlines(keepends=True) if (r/path).exists() else []
    old=prior_zip.read(path).decode().replace('\r\n','\n').splitlines(keepends=True) if path in prior_zip.namelist() else []
    patch.extend(difflib.unified_diff(now,old,fromfile=path,tofile=path))
   b=''.join(patch).encode();member=name+'-source-reverse.patch';z.writestr(member,b);raw.append({'path':member,'sha256':hashlib.sha256(b).hexdigest(),'bytes':len(b)})
write(out/'RAW_EVIDENCE.MEMBERS.json',raw)
saves=[]
with zipfile.ZipFile(out/'CONNECTED_SAVES.zip','w',zipfile.ZIP_DEFLATED) as z:
 for build in [prior,candidate]:
  for p in sorted(build.rglob('*.ddsave')):
   name=p.relative_to(local).as_posix();b=rb(p);z.writestr(name,b);saves.append({'path':name,'sha256':hashlib.sha256(b).hexdigest(),'bytes':len(b)})
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
limits=['INT-05 remains open. Physical fresh-result fields and their temporal metadata, actual costs/check modifiers/resolution causes, exact failure origins, native feasibility, console and final frozen qualification remain required.',
 'Thirty-two work/resource/magic state keys are implemented. Five keys lack a new positive execution witness here: three Spare the Dying fields, Purify whole-batch amount and milestone awarded-at. They retain their existing branch/rights checks; this increment is not all operation/profile coverage.',
 'The independent review is static and ran no tests. It identified the aura strict-snapshot binding defect; candidate04 uses the existing owning current snapshot and its real focus case passes. Read guards and native gameplay are unchanged.',
 'Candidate04 management test incorrectly required zero labor on an existing ResumeFormulaWork job; candidate05 corrects only the test assertion/count and reruns management. Five other completed passes are retained from candidate04. All three compiled runtime DLLs are byte-identical except parsed PE timestamps and Module.Mvid GUIDs; every runtime source matches; reused test bodies/helpers are unchanged. This is composite incremental evidence, not one-build final qualification.',
 'Candidates01-03 failed test compilation with zero tests: internal API/property references, nullable CombatCell equality and an unsupported CancelMining test reference. Corrected candidate04 runs the real native mining pause/resume only; no mining cancellation was added.',
 'The complete final regression, five paths, all24 profiles, transitive purity/performance and actual final GPT/Codex acceptance remain open. No successor or Unity integration.']
summary='Actual committed results now expose32 further authorized state fields: four-family work status/labor/retention/remaining, mining actor HP, manufacturing quality-response clock, appraisal/sale/bill/plan work outcomes, earned advancement timestamps/new die, instant-spell target state and whole-batch amount, healing target interval, aura cell and actual Invocation/Consecration recharge. Missing pre-start jobs remain NotApplicable, historical intervals NotRetained, duplicates have no new interval, and the owning family determines disclosure before any value is read. No costs or native completion causes are inferred from state changes.'
(out/'README.md').write_text('# INT-05 work and resource results\n\n'+summary+'\n\nCandidate05 compiles626 sources with warnings as errors. Corrected management passes on candidate05; five other cases pass on candidate04 with Core/Persistence/LabModel DLLs byte-identical except parsed PE timestamps and MVIDs and unchanged reused test bodies/helpers. Package validation passes. The prior management failure is retained and resolved by the precise test-only correction; these are six distinct reconciled incremental passes, not one-build final qualification. Tests exercise fractional fill controls, the genuine106-command management route with mining/research/manufacturing control branches and FullYield settlement, five pinned earned magic transactions, affected permissions/integrity and the existing connected seat route. Comparisons cover exact actual values, manufacturing partial-phase loss versus retained research/mining work, legacy byte parity, supported save/restore, no-repeat retries and immutable results. Source/build bindings, actual failures/exits, static review and indexed saves are retained.\n\nRemaining limitations:\n\n'+'\n'.join('- '+x for x in limits)+'\n')
backlog=r/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(backlog);item=next(x for x in d['items'] if x['id']=='results-console')
item['current']+=' Thirty-two work/resource/magic state keys are now implemented on actual transaction snapshots; candidate626 has six reconciled focused/affected passes plus package: corrected management on05, five unchanged cases on04 with compiled runtime bytes identical except PE timestamps/MVIDs. This is composite incremental evidence, not final one-build qualification. Four-family fractional control results preserve native retention differences; manufacturing quality continuation, economy/plan and pinned earned magic intervals preserve exact legacy bytes and strict restores. Five new magic keys still lack a positive witness in this increment. Physical result-mode fields, actual costs/modifiers/resolution causes, exact origins, native feasibility, console and final qualification remain open. See work-resource-results/MANIFEST.json.'
d.setdefault('validation',[]).append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/work-resource-results/MANIFEST.json','currentBuildCasesPassed':1,'unchangedCasesPassedOnIdenticalRuntime':5,'package':'PASS','fullFinalQualification':'NOT_RUN'});write(backlog,d)
manifest={'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN','baseline':base,'finalCandidate':'candidate05','evidenceMode':'COMPOSITE_INCREMENT_EQUIVALENT_RUNTIME_TEST_ONLY_CORRECTION','compiledSourceCount':626,'sourceInventory':'FINAL_SOURCES.json','build':main.parent.relative_to(r).as_posix(),'runtimeCompatibility':'All compiled runtime bytes identical except parsed COFF timestamps and Module.Mvid GUIDs; see RUNTIME_BINARY_EQUIVALENCE.json','assemblies':[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))],'checks':{k:{'path':p.relative_to(r).as_posix(),'sha256':sha(p),'status':data[k]['status'],'passed':data[k].get('passed')} for k,p in reports.items()},'cases':cases,'reviewPinsVerified':len(pins),'saves':len(saves),'limits':limits}
manifest['files']=[{'path':p.relative_to(r).as_posix(),'sha256':sha(p)} for p in sorted(out.iterdir()) if p.is_file()]+[{'path':backlog.relative_to(r).as_posix(),'sha256':sha(backlog)}];write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines()
assert set(tracked)=={'docs/unity/INT05_CURRENT_BACKLOG.json','engine/com.decennium.foundation/Laboratory/Model/ConnectedSeatResultsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedSeatResultCases.cs'},tracked
new=['engine/com.decennium.foundation/Laboratory/Model/ConnectedWorkResourceResultsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedWorkResourceResultCases.cs']
exact=sorted(tracked+new+[p+'.meta' for p in new]+[p.relative_to(r).as_posix() for p in out.iterdir() if p.is_file()]);assert len(exact)==len(set(exact))
write(local/'exact-files.json',exact);(local/'stage-paths.nul').write_bytes(('\0'.join(exact)+'\0').encode())
print(json.dumps({'files':len(exact),'compiledSources':len(sources),'cases':len(cases),'saves':len(saves),'reviewPins':len(pins)}))
