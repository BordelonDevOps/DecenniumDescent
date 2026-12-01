from pathlib import Path
import json,hashlib,zipfile,subprocess,shutil,difflib
r=Path.cwd();local=r/'engine/artifacts/admitted-command-surface/physical-results'
out=r/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/physical-results'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def rb(p):return Path('\\\\?\\'+str(p.absolute())).read_bytes()
def sha(p):return hashlib.sha256(rb(p)).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
base='f28c1992cbb60f71223b04ba618a6fb0679f6a4c'
assert subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()==base
candidate=local/'candidate02';prior=local/'candidate01';main=next(candidate.glob('run-*/results.json'))
reports={'main':main,'focused':prior/'focused/results.json','affected':prior/'affected/results.json','package':next(candidate.glob('package/static-*/results.json'))}
data={k:read(p) for k,p in reports.items()};assert all(x['status']=='PASS' for x in data.values())
previous=read(next(prior.glob('run-*/results.json')));assert previous['status']=='FAIL' and previous['failed']==1
assert previous['cases'][0]['Name']=='int05_physical_results_meal_portion_intake_restore'
sources=read(local/'candidate02-sources.json');assert len(sources)==628
for row in sources:assert sha(r/row['path'])==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==628
for row in data['main']['sourceHashes']:assert sha(r/'engine'/row['path'].replace('\\','/'))==row['sha256'],row['path']
oldSources=read(local/'candidate01-sources.json');oldBy={x['path']:x['sha256'] for x in oldSources}
changed=[x['path'] for x in sources if oldBy[x['path']]!=x['sha256']]
assert changed==['engine/com.decennium.foundation/Tests/EditMode/AdmittedPhysicalResultCases.cs']
correction=read(local/'TEST_CORRECTION.json')
with zipfile.ZipFile(local/'candidate01-sources.zip') as z:original=z.read(correction['path']).decode().replace('\r\n','\n')
assert original.count(correction['removed'])==1
assert original.replace(correction['removed'],correction['added'])==(r/correction['path']).read_text()
for key in ['focused','affected']:assert data[key]['sourceHashes']==previous['sourceHashes']
subprocess.check_call(['python',str(local/'verify_runtime_equivalence.py')])
equivalence=read(local/'RUNTIME_BINARY_EQUIVALENCE.json');assert len(equivalence['assemblies'])==3 and all(x['allOtherBytesIdentical'] for x in equivalence['assemblies'])
cases=[dict(x,report=k) for k in ['main','focused','affected'] for x in data[k]['cases'] if x['Passed']]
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
shutil.copyfile(local/'candidate02-sources.json',out/'FINAL_SOURCES.json')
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
limits=['INT-05 remains open. Actual costs/check modifiers/resolution causes, exact failure origins, native feasibility, console and final frozen qualification remain required.',
 'All45 selected physical fresh-result keys now have result-mode implementation (40 current observations and5 actual unretained intervals). This is not complete all-profile/branch qualification or entire engine completion. Tactical cache, positive trap catch/retrieval and some physical ownership/quantity branches require final coverage.',
 'Independent review is static and ran no tests. Existing field-specific permission and units are reused from the exact owning current snapshot; no new gameplay rule, save format, migration or production authority.',
 'Candidate01 meal test failed strict restore because it selected the work-control factory for an authentic ordinary Start save. Candidate02 changes only that test factory and reruns the meal/portion/intake case. Five other completed passes are retained from01. All compiled runtime bytes are identical except parsed PE timestamps/Module.Mvid GUIDs, with separate raw hashes and an exact single test replacement. This is composite incremental evidence, not one-build final qualification.',
 'The earlier work/resource increment still lacks positive witnesses for five magic fields (Spare3, Purify amount, milestone timestamp). Final full regression, five paths, all24 profiles, transitive purity/performance and actual final GPT/Codex acceptance remain open. No successor or Unity.']
summary='Forty authorized current physical facts now become Immediate/AttemptInterval observations only on a fresh committed submission. Five unretained owner/intake/HP fields use the actual captured transaction; duplicates are NotApplicable after permission and history stays NotRetained. Original retained history keeps its exact own causes. Cache interruption binds the actual pre-attempt Working pick, its original principal receipt and the same stopped record; a later active pick cannot replace it. Current units, nullable quantities, spent-dose visibility and inventory/recipient rights remain unchanged.'
(out/'README.md').write_text('# INT-05 physical interaction results\n\n'+summary+'\n\nCandidate02 compiles628 sources with warnings as errors and passes the corrected meal/portion/intake case. Five other cases pass on candidate01: cache interruption/trap controls, positive loose-dose healing with inventory disappearance, the genuine106-command connected legacy route, and two affected cases. Static package validation passes. Exact test-only factory correction, runtime binary equivalence except parsed build metadata, prior failure, source/build identities, static review and indexed saves are retained. This is six reconciled incremental passes across explicitly identified builds, not final one-build qualification.\n\nRemaining limitations:\n\n'+'\n'.join('- '+x for x in limits)+'\n')
backlog=r/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(backlog);item=next(x for x in d['items'] if x['id']=='results-console')
item['current']='All contracted public submission and receipt-explanation entry points exist for seat, operator, explicit trusted Presence/Sanctuary and automatic defender. Actual admission/terminal/executed candidates stay separate, waiting invents no execution, and projection failures preserve truthful committed outcomes. Authorized clock/ledger/travel, life/observation/magic Action/Resonance and32 work/resource/magic state keys are implemented. Forty current physical fields now use fresh Immediate/AttemptInterval metadata; five unretained physical owner/intake/HP fields use captured state, with duplicate NotApplicable and historical NotRetained after permission. Cache interruption binds its actual prior pick and original owned receipt. Per-family costs, check modifiers, completion/resolution causes, exact resolver/continuation/commit-validation/automatic-admission origins, native feasibility and console remain implementation gaps. Positive witnesses for five magic fields and broader physical/profile branches remain open. Latest physical evidence compiles628 sources, reconciles six incremental passes on runtime bytes differing only in parsed build metadata, and preserves the corrected wrong-factory restore failure. Work/resource and physical evidence explicitly remain composite incremental checks; final single-frozen-build regression/five-path/profile/purity/performance qualification and actual GPT/Codex module acceptance remain required. See physical-results and work-resource-results manifests for exact scopes.'
d.setdefault('validation',[]).append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/physical-results/MANIFEST.json','currentBuildCasesPassed':1,'unchangedCasesPassedOnEquivalentRuntime':5,'package':'PASS','fullFinalQualification':'NOT_RUN'});write(backlog,d)
manifest={'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN','baseline':base,'finalCandidate':'candidate02','evidenceMode':'COMPOSITE_INCREMENT_EQUIVALENT_RUNTIME_TEST_ONLY_CORRECTION','compiledSourceCount':628,'sourceInventory':'FINAL_SOURCES.json','build':main.parent.relative_to(r).as_posix(),'runtimeCompatibility':'All compiled runtime bytes identical except parsed COFF timestamps and Module.Mvid GUIDs; see RUNTIME_BINARY_EQUIVALENCE.json','assemblies':[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))],'checks':{k:{'path':p.relative_to(r).as_posix(),'sha256':sha(p),'status':data[k]['status'],'passed':data[k].get('passed')} for k,p in reports.items()},'cases':cases,'reviewPinsVerified':len(pins),'saves':len(saves),'limits':limits}
manifest['files']=[{'path':p.relative_to(r).as_posix(),'sha256':sha(p)} for p in sorted(out.iterdir()) if p.is_file()]+[{'path':backlog.relative_to(r).as_posix(),'sha256':sha(backlog)}];write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines()
assert set(tracked)=={'docs/unity/INT05_CURRENT_BACKLOG.json','engine/com.decennium.foundation/Laboratory/Model/ConnectedSeatResultsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedSeatResultCases.cs'},tracked
new=['engine/com.decennium.foundation/Laboratory/Model/ConnectedPhysicalResultsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedPhysicalResultCases.cs']
exact=sorted(tracked+new+[p+'.meta' for p in new]+[p.relative_to(r).as_posix() for p in out.iterdir() if p.is_file()]);assert len(exact)==len(set(exact))
write(local/'exact-files.json',exact);(local/'stage-paths.nul').write_bytes(('\0'.join(exact)+'\0').encode())
print(json.dumps({'files':len(exact),'compiledSources':len(sources),'cases':len(cases),'saves':len(saves),'reviewPins':len(pins)}))
