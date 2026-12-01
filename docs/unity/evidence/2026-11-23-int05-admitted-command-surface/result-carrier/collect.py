from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/result-carrier';out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/result-carrier'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def hashbytes(b):return hashlib.sha256(b).hexdigest()
def readbytes(p):return Path("\\\\?\\"+str(p.absolute())).read_bytes()
def sha(p):return hashbytes(readbytes(p))
def write(p,data):p.write_text(json.dumps(data,indent=2)+'\n',encoding='utf-8')
base='99236402f3a7eab3f2acef1eb0cfd58ceb68b41f';assert subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()==base
candidate=local/'candidate02';main=next(candidate.glob('run-*/results.json'));reports={'main':main,'focused':candidate/'focused/results.json','affected':candidate/'affected/results.json','predecessor':candidate/'predecessor-comparison/results.json','package':next(candidate.glob('package/static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/'candidate02-sources.json');assert len(compiled)==614
for row in compiled:assert sha(root/row['path'])==row['sha256'],row['path']
for row in data['main']['sourceHashes']:assert sha(root/'engine'/row['path'].replace('\\','/'))==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==614
for key in ['focused','affected']:assert data[key]['sourceHashes']==data['main']['sourceHashes']
cases=[dict(row,report=key) for key in ['main','focused','affected'] for row in data[key]['cases']]
assert len(cases)==len(set(x['Name'] for x in cases))==7 and all(x['Passed'] for x in cases)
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
for name in ['INDEPENDENT_REVIEW.json','INDEPENDENT_REVIEW_RUNTIME_ONLY.json','INDEPENDENT_REVIEW_CANDIDATE01.json','observed-exits.json','freeze.py','collect.py']:
 shutil.copyfile(local/name,out/name)
shutil.copyfile(local/'candidate02-sources.json',out/'FINAL_SOURCES.json')
shutil.copyfile(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/discovery-choices/Run-SelectedCases.ps1',out/'Run-SelectedCases.ps1')
verification=(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/discovery-choices/verify_commit.py').read_text().replace('discovery-choices','result-carrier')
verification=verification.replace("for group in ['sourcePins','dependencyPins','contractPins','inputPins']:","for group in [key for key in review if key.endswith('Pins')]:")
verification=verification.replace("assert sha((root/pin['path']).read_bytes())==pin['sha256']", "assert (sha(subprocess.check_output(['git','show',pin['commit']+':'+pin['path']])) if 'commit' in pin else sha((root/pin['path']).read_bytes()))==pin['sha256']")
(out/'verify_commit.py').write_text(verification)
write(out/'PREDECESSOR_COMPARISON.json',{'currentSourceInventory':'FINAL_SOURCES.json','predecessorBuild':data['predecessor']['sourceRun'],'predecessorSourceCount':len(data['predecessor']['sourceHashes']),'cases':[x['Name'] for x in data['predecessor']['cases']],'byteEqualSaves':comparison,'scope':'Three unchanged real controller continuation cases only; not full regression or exhaustive legacy equivalence.'})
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
 for section in ['focused','affected']:
  for p in sorted((candidate/section).rglob('*.ddsave')):
   name=p.relative_to(candidate).as_posix();b=readbytes(p);z.writestr(name,b);saves.append({'path':name,'sha256':hashbytes(b),'bytes':len(b)})
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
limits=['Internal transaction carrier only; public rich submissions/explanations/console remain unimplemented.','Exact native rejection origin/stage, authorized immediate and retained facts, continuation projection and projection-failure isolation remain required.','Controller admission double proves dispatch mechanics, not genuine gameplay reachability.','Current legacy-wrapper parity shares the refactored dispatcher. Separate predecessor-binary comparison covers only its three listed cases.','No full regression, five-path, all-profile, performance or final GPT acceptance claim; no successor or Unity.']
(out/'README.md').write_text('''# INT-05 actual submission result capture

The shared session/controller dispatch now retains the actual native result, exact host rejection branch, selected authority/route and before/after snapshots for subsequent rich projection. Legacy methods return the same compatibility result and never construct public V1 details. Player/operator/Presence/Sanctuary prefixes, retry authority and target-bypass order are preserved. Automatic controllers retain each actual admission, the terminal-status candidate and the actually executed command separately; Ferry retains its primary-derived terminal status after an unsuccessful fallback.

Candidate02 compiles all614 C# sources with warnings as errors; seven distinct selected cases and package validation pass. Genuine connected quality suspension and continuation, native receipt versus current observation revisions, automatic OA and trusted Sanctuary, byte equality after strict restore and exact retries are exercised. A bounded dispatch double independently counts admission and Resolve calls, covering distinct fallback outcomes, rejected execution and no-command Waiting. It is not gameplay reachability evidence.

Three unchanged affected cases were also executed on the preceding612-source build. All generated/input saves listed in PREDECESSOR_COMPARISON.json match byte for byte. This is bounded predecessor compatibility, not final regression. Authentic predecessor inputs remain identified by member hashes; no new production content was added.

Candidate01 failed compilation before running any cases because its test invoked internal intent constructors. The corrected tests box default intent values and fix an independently identified CatalogInput argument-order defect. Actual failed report, earlier source inventory/reverse patch and original review findings are retained. Runtime sources did not change between candidates.

Source-pinned independent review found no remaining blocker in this increment; reviewer ran no tests. The actual source/build inventories, all raw reports, observed exits and save hashes are in MANIFEST.json and the indexed archives.

## Remaining work

'''+''.join('- '+x+'\n' for x in limits),encoding='utf-8')
backlog=root/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(backlog);item=next(x for x in d['items'] if x['id']=='results-console');item['current']='Internal actual-result capture implemented and verified on614-source candidate02. All five legacy session entry points and both native controllers share bounded carriers preserving host origin, actual grant/route, native result (including original duplicate receipt revision), pre/post state and ordered primary/fallback admission versus terminal/executed identities. Seven selected cases and package PASS; three unchanged predecessor cases produce identical saves. No native rule/persistence change. Public rich Submit/Explain/automatic DTOs, exact native origin/stage, authorized immediate/retained facts, continuation projections, projection-failure isolation and console remain unimplemented. See result-carrier evidence; final module qualification/acceptance remains open.'
d.setdefault('validation',[]).append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/result-carrier/MANIFEST.json','currentBuildCasesPassed':7,'package':'PASS','predecessorDifferentialCases':3,'byteEqualPredecessorSaves':len(comparison),'fullFinalQualification':'NOT_RUN'});write(backlog,d)
manifest={'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN','baseline':base,'finalCandidate':'candidate02','compiledSourceCount':614,'sourceInventory':'FINAL_SOURCES.json','build':main.parent.relative_to(root).as_posix(),'assemblies':[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))],'checks':{k:{'path':p.relative_to(root).as_posix(),'sha256':sha(p),'status':data[k]['status'],'passed':data[k].get('passed')} for k,p in reports.items()},'cases':cases,'reviewPinsVerified':len(pins),'saves':len(saves),'predecessorByteEqualSaves':len(comparison),'limits':limits}
manifest['files']=[{'path':p.relative_to(root).as_posix(),'sha256':sha(p)} for p in sorted(out.iterdir()) if p.is_file()];manifest['files'].append({'path':backlog.relative_to(root).as_posix(),'sha256':sha(backlog)});write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines();expected={'docs/unity/INT05_CURRENT_BACKLOG.json','engine/com.decennium.foundation/Laboratory/Model/ConnectedExpeditionSession.cs','engine/com.decennium.foundation/Laboratory/Model/LaterDefenderController.cs','engine/com.decennium.foundation/Laboratory/Model/FerryWraithController.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'};assert set(tracked)==expected,tracked
new=['engine/com.decennium.foundation/Laboratory/Model/SubmissionAttemptV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedSubmissionCarrierCases.cs'];exact=sorted(tracked+new+[p+'.meta' for p in new]+[p.relative_to(root).as_posix() for p in out.iterdir() if p.is_file()]);assert len(exact)==len(set(exact))
write(local/'exact-files.json',exact);(local/'stage-paths.nul').write_bytes(('\0'.join(exact)+'\0').encode());print(json.dumps({'files':len(exact),'sourceCount':len(compiled),'currentCases':len(cases),'predecessorCases':3,'byteEqualPredecessorSaves':len(comparison),'saves':len(saves),'reviewPins':len(pins)}))
