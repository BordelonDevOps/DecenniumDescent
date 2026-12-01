from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/seat-results';out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/seat-results'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def hashbytes(b):return hashlib.sha256(b).hexdigest()
def readbytes(p):return Path("\\\\?\\"+str(p.absolute())).read_bytes()
def sha(p):return hashbytes(readbytes(p))
def write(p,data):p.write_text(json.dumps(data,indent=2)+'\n',encoding='utf-8')
base='d7891b9b2001b612642b9f793fafb92063851223';assert subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()==base
candidate=local/'candidate02';main=next(candidate.glob('run-*/results.json'));reports={'main':main,'focused':candidate/'focused/results.json','affected':candidate/'affected/results.json','predecessor':candidate/'predecessor-comparison/results.json','package':next(candidate.glob('package/static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/'candidate02-sources.json');assert len(compiled)==619
for row in compiled:assert sha(root/row['path'])==row['sha256'],row['path']
for row in data['main']['sourceHashes']:assert sha(root/'engine'/row['path'].replace('\\','/'))==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==619
for key in ['focused','affected']:assert data[key]['sourceHashes']==data['main']['sourceHashes']
cases=[dict(row,report=key) for key in ['main','focused','affected'] for row in data[key]['cases']]
assert len(cases)==len(set(x['Name'] for x in cases))==5 and all(x['Passed'] for x in cases)
assert len(data['predecessor']['cases'])==3 and all(x['Passed'] for x in data['predecessor']['cases'])
assert {x['Name'] for x in data['predecessor']['cases']}=={x['Name'] for x in data['affected']['cases']}
# Differential comparison is confined to the three unchanged predecessor cases.
new_saves={p.relative_to(candidate/'affected').as_posix():p for p in (candidate/'affected').rglob('*.ddsave')}
old_saves={p.relative_to(candidate/'predecessor-comparison').as_posix():p for p in (candidate/'predecessor-comparison').rglob('*.ddsave')}
assert new_saves.keys()==old_saves.keys() and new_saves
comparison=[]
for name,p in sorted(new_saves.items()):
 assert readbytes(p)==readbytes(old_saves[name]),name
 comparison.append({'path':name,'currentSha256':sha(p),'predecessorSha256':sha(old_saves[name]),'bytes':p.stat().st_size})
review=read(local/'INDEPENDENT_REVIEW.json');assert review['status']=='NO_REMAINING_BLOCKER_FOUND_IN_REVIEWED_INCREMENT'
pins=[]
for group,rows in review.items():
 if group.endswith('Pins'):
  for row in rows:
   actual=hashbytes(subprocess.check_output(['git','show',row['commit']+':'+row['path']])) if 'commit' in row else sha(root/row['path'])
   assert actual==row['sha256'],(group,row['path']);pins.append(row)
out.mkdir(parents=True,exist_ok=False)
for name in ['INDEPENDENT_REVIEW.json','observed-exits.json','freeze.py','collect.py']:
 shutil.copyfile(local/name,out/name)
shutil.copyfile(local/'candidate02-sources.json',out/'FINAL_SOURCES.json')
shutil.copyfile(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/discovery-choices/Run-SelectedCases.ps1',out/'Run-SelectedCases.ps1')
verification=(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/discovery-choices/verify_commit.py').read_text().replace('discovery-choices','seat-results')
verification=verification.replace("for group in ['sourcePins','dependencyPins','contractPins','inputPins']:","for group in [key for key in review if key.endswith('Pins')]:")
verification=verification.replace("assert sha((root/pin['path']).read_bytes())==pin['sha256']", "assert (sha(subprocess.check_output(['git','show',pin['commit']+':'+pin['path']])) if 'commit' in pin else sha((root/pin['path']).read_bytes()))==pin['sha256']")
(out/'verify_commit.py').write_text(verification)
write(out/'PREDECESSOR_COMPARISON.json',{'currentSourceInventory':'FINAL_SOURCES.json','predecessorBuild':data['predecessor']['sourceRun'],'predecessorSourceCount':len(data['predecessor']['sourceHashes']),'cases':[x['Name'] for x in data['predecessor']['cases']],'byteEqualSaves':comparison,'scope':'Three unchanged affected operator, tactical assessment and connected carrier cases only; not full regression or exhaustive legacy equivalence.'})
raw=[]
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as z:
 for p in sorted(local.rglob('*.json')):
  if p.name in ['exact-files.json','commit-verification.json','delivery-verification.json']:continue
  name=p.relative_to(local).as_posix();b=readbytes(p);z.writestr(name,b);raw.append({'path':name,'sha256':hashbytes(b),'bytes':len(b)})
 for inv in sorted(local.glob('candidate*-sources.json')):
  name=inv.name.split('-sources.json')[0]
  with zipfile.ZipFile(local/(name+'-sources.zip')) as previous:
   patch=[]
   for path in sorted(set(previous.namelist())|{r['path'] for r in compiled}):
    current=(root/path).read_text().splitlines(keepends=True) if (root/path).exists() else []
    old=previous.read(path).decode().replace('\r\n','\n').splitlines(keepends=True) if path in previous.namelist() else []
    patch.extend(difflib.unified_diff(current,old,fromfile=path,tofile=path))
   b=''.join(patch).encode();member=name+'-source-reverse.patch';z.writestr(member,b);raw.append({'path':member,'sha256':hashbytes(b),'bytes':len(b)})
write(out/'RAW_EVIDENCE.MEMBERS.json',raw)
saves=[]
with zipfile.ZipFile(out/'CONNECTED_SAVES.zip','w',zipfile.ZIP_DEFLATED) as z:
 for section in ['focused','affected',main.parent.name]:
  for p in sorted((candidate/section).rglob('*.ddsave')):
   name=p.relative_to(candidate).as_posix();b=readbytes(p);z.writestr(name,b);saves.append({'path':name,'sha256':hashbytes(b),'bytes':len(b)})
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
limits=[
'Public seat and operator result/explanation endpoints are implemented incrementally. Trusted defender/automatic public results and console remain open.',
'Immediate seat support currently covers authorized actual clocks, ledgers and surviving travel edges. Other registered per-family immediate fields explicitly report ProjectionUnavailable until implemented, including actual cost and native travel-completion events. This is not complete result coverage.',
'Only actual Core preflight failure origins are captured; resolver/continuation/commit-validation origins remain required. No fresh assessment or token inference supplies an execution result.',
'Detached read-publication fault injection is an infrastructure control, not a gameplay reachability claim.',
'Predecessor comparison is bounded to three unchanged cases. Full final regression, five paths, all-profile/purity/performance qualification and final GPT acceptance remain open. No successor or Unity.']
(out/'README.md').write_text("""# INT-05 seat submission results and receipt explanations

SubmitCommandV1 executes exactly once through the existing seat carrier and returns its exact legacy outcome, actual native and receipt revisions, authorized retained/current facts, and supported immediate clock, ledger and travel-edge observations. ExplainResultV1 revalidates the current seat and exact transaction grant before Core receipt recognition. It neither reassesses native eligibility nor replays or changes the original command revision. Original interval fields absent from saves are explicitly NotRetained where implemented. Duplicate requests report no new interval.

The existing fact-family dispatcher is extracted without changing its predicates or its assessment callers. Result projection runs in the native owning condition-read scope under the same session gate. An optional projection failure preserves actual commit/duplicate and receipt metadata. Historical receipt access does not restore a revoked seat or grant inventory/target visibility.

This is an incremental implementation: unimplemented interval fields are explicit ProjectionUnavailable defects. Actual cost is not inferred from a ledger difference across refreshes, and edge disappearance is not reported as native travel completion. No gameplay predicate, persistence format, RNG or production authority changes.

Candidate02 compiles619 sources with warnings as errors. Five distinct current cases plus package validation pass. Two new checks cover genuine106-command current/legacy parity, actual interval observations, immutable results, old-receipt explanation after state changes, duplicate avoidance, strict restore and deterministic quality continuation, authority-before-history, stale observations, conflicts and post-commit projection faults. Three unchanged affected checks pass both current and predecessor617-source builds; saved states are compared byte for byte by the collector.

Candidate01 failed compilation before discovering tests: the extracted dispatcher was declared static while four existing family projectors are instance methods. Candidate02 preserves their existing ownership by making only the dispatcher and its caller instance methods. Original failure, source inventories and reverse patches are retained. Independent static review scope and pins are in INDEPENDENT_REVIEW.json; it ran no tests.

## Remaining work

"""+''.join('- '+x+'\n' for x in limits),encoding='utf-8')
backlog=root/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(backlog);item=next(x for x in d['items'] if x['id']=='results-console')
item['current']='Actual internal result capture spans all five legacy session entry points and both controllers. Public operator and seat submission/receipt-explanation APIs now preserve actual execution, receipt versus observation revision, current authority, immutable retained/current facts and projection-failure containment without reassessment or replay. Operator clock/closure fields are implemented; seat immediate coverage currently includes authorized actual clock/ledger/surviving travel-edge fields. Other seat per-family intervals/costs/native completion events explicitly remain ProjectionUnavailable coverage defects. Trusted defender and automatic public results/explanations, console, remaining native failure-origin capture and complete immediate-field qualification remain open. Current619-source seat candidate passes five selected checks and package; three bounded predecessor comparisons retained. Full final qualification and actual module acceptance remain open. See result-carrier, operator-results and seat-results evidence within their exact scopes.'
d.setdefault('validation',[]).append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/seat-results/MANIFEST.json','currentBuildCasesPassed':5,'package':'PASS','predecessorDifferentialCases':3,'byteEqualPredecessorSaves':len(comparison),'fullFinalQualification':'NOT_RUN'});write(backlog,d)
manifest={'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN','baseline':base,'finalCandidate':'candidate02','compiledSourceCount':619,'sourceInventory':'FINAL_SOURCES.json','build':main.parent.relative_to(root).as_posix(),'assemblies':[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))],'checks':{k:{'path':p.relative_to(root).as_posix(),'sha256':sha(p),'status':data[k]['status'],'passed':data[k].get('passed')} for k,p in reports.items()},'cases':cases,'reviewPinsVerified':len(pins),'saves':len(saves),'predecessorByteEqualSaves':len(comparison),'limits':limits}
manifest['files']=[{'path':p.relative_to(root).as_posix(),'sha256':sha(p)} for p in sorted(out.iterdir()) if p.is_file()];manifest['files'].append({'path':backlog.relative_to(root).as_posix(),'sha256':sha(backlog)});write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines();expected={'docs/unity/INT05_CURRENT_BACKLOG.json','engine/com.decennium.foundation/Laboratory/Model/ConnectedTacticalFactsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'};assert set(tracked)==expected,tracked
new=['engine/com.decennium.foundation/Laboratory/Model/ConnectedSeatResultsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedSeatResultCases.cs'];exact=sorted(tracked+new+[p+'.meta' for p in new]+[p.relative_to(root).as_posix() for p in out.iterdir() if p.is_file()]);assert len(exact)==len(set(exact))
write(local/'exact-files.json',exact);(local/'stage-paths.nul').write_bytes(('\0'.join(exact)+'\0').encode());print(json.dumps({'files':len(exact),'sourceCount':len(compiled),'currentCases':len(cases),'predecessorCases':3,'byteEqualPredecessorSaves':len(comparison),'saves':len(saves),'reviewPins':len(pins)}))
