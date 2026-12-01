from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/operator-results';out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/operator-results'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def hashbytes(b):return hashlib.sha256(b).hexdigest()
def readbytes(p):return Path("\\\\?\\"+str(p.absolute())).read_bytes()
def sha(p):return hashbytes(readbytes(p))
def write(p,data):p.write_text(json.dumps(data,indent=2)+'\n',encoding='utf-8')
base='1094d34eef0dc63896175b4aab18068fcdbf9860';assert subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()==base
candidate=local/'candidate01';main=next(candidate.glob('run-*/results.json'));reports={'main':main,'focused':candidate/'focused/results.json','affected':candidate/'affected/results.json','predecessor':candidate/'predecessor-comparison/results.json','package':next(candidate.glob('package/static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/'candidate01-sources.json');assert len(compiled)==617
for row in compiled:assert sha(root/row['path'])==row['sha256'],row['path']
for row in data['main']['sourceHashes']:assert sha(root/'engine'/row['path'].replace('\\','/'))==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==617
for key in ['focused','affected']:assert data[key]['sourceHashes']==data['main']['sourceHashes']
cases=[dict(row,report=key) for key in ['main','focused','affected'] for row in data[key]['cases']]
assert len(cases)==len(set(x['Name'] for x in cases))==6 and all(x['Passed'] for x in cases)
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
shutil.copyfile(local/'candidate01-sources.json',out/'FINAL_SOURCES.json')
shutil.copyfile(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/discovery-choices/Run-SelectedCases.ps1',out/'Run-SelectedCases.ps1')
verification=(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/discovery-choices/verify_commit.py').read_text().replace('discovery-choices','operator-results')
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
 for section in ['focused','affected',main.parent.name]:
  for p in sorted((candidate/section).rglob('*.ddsave')):
   name=p.relative_to(candidate).as_posix();b=readbytes(p);z.writestr(name,b);saves.append({'path':name,'sha256':hashbytes(b),'bytes':len(b)})
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
limits=['Operator SubmitSessionCommandV1 and ExplainSessionResultV1 implemented; player/trusted-defender/automatic public results, explanations and console remain open.',
'Only actual Core preflight failure origins are retained. Resolver/continuation/commit-validation origin capture and full public diagnostic coverage remain required; unbound resolver diagnostics return opaque RequestUnavailable with explicit ProjectionUnavailable detail.',
'Fault injection removes a derived read publication after a real commit; it is an infrastructure boundary control, not a naturally reachable gameplay condition.',
'Predecessor comparison covers only its three unchanged selected cases and two byte-equal saves; no full regression/profile/performance/five-path qualification or final GPT acceptance.',
'No successor, Unity, source promotion or persistence format change.']
(out/'README.md').write_text("""# INT-05 operator submission results and explanations

SubmitSessionCommandV1 now returns the exact legacy outcome and actual native result/receipt revisions, with authorized before/after clock values, elapsed time, requested target, optional native reached time, native suspension and causally bound encounter closure. It dispatches once through the shared carrier. Duplicate calls retain the original receipt revision alongside the current observation revision and report no new attempt deltas.

ExplainSessionResultV1 performs only the existing exact Core shape/authority/receipt preflight and an owning read. It never reassesses native eligibility, invokes a resolver or rewrites a submitted command revision. Authorized original before/after fields that saves do not retain are NotRetained; retained request/contact/closure facts and current continuation remain distinct. The operator's pending participant identity is always Withheld.

Core Execute retains its actual preflight constraint/stage internally using the unchanged short-circuited checks. No second preflight supplies an alleged result. Existing native outcome/code/revision and legacy response meanings remain unchanged. Optional rich projection failure preserves an already committed or duplicate outcome, receipt and observations; it never re-executes or reports a commit as rejected.

Candidate01 compiles all617 sources with warnings as errors. Six distinct current-build cases plus package validation pass. A genuine106-command route exercises public operator calls, actual closure, committed manufacturing suspension, strict restore, quality continuation and immutable retained results. Controls cover exact retries, principal/shape/conflict/freshness, no-receipt history, opaque uncaptured resolver failure and deliberately unavailable post-commit read projection. Three unchanged affected cases also pass on predecessor614-source DLLs; both saved states match byte for byte.

Independent source-pinned review found no remaining blocker in this bounded delivery and ran no tests. Raw reports, source/build bindings, actual exits and exact saves are retained in MANIFEST.json and its indexed archives. The initial editing assertion failed safely on a mixed-ending Core source anchor before making any edits; matching the original LF span corrected the edit. There was no failed compilation/test candidate in this increment.

## Remaining work

"""+''.join('- '+x+'\n' for x in limits),encoding='utf-8')
backlog=root/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(backlog);item=next(x for x in d['items'] if x['id']=='results-console')
item['current']='Shared internal actual-result capture is implemented across all five legacy session entry points and both controllers, preserving distinct host/grant/payload/receipt ordering and actual primary/fallback provenance. Public operator SubmitSessionCommandV1 and ExplainSessionResultV1 now report real clock/closure facts, original receipt versus current observation revisions, retained/current versus unretained historical semantics, exact actual Core preflight origins, and truthful commit preservation if rich projection fails. They perform no second execution or native eligibility assessment. Current617-source operator candidate passes six selected cases plus package; three predecessor cases pass and both saved states match. Public seat, trusted defender and automatic result/explanation endpoints, console, exact remaining resolver/continuation/commit-validation origins and other families immediate fact projections remain unimplemented. Final module qualification and actual final acceptance remain open. See result-carrier and operator-results evidence within their exact scopes.'
d.setdefault('validation',[]).append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/operator-results/MANIFEST.json','currentBuildCasesPassed':6,'package':'PASS','predecessorDifferentialCases':3,'byteEqualPredecessorSaves':len(comparison),'fullFinalQualification':'NOT_RUN'});write(backlog,d)
manifest={'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN','baseline':base,'finalCandidate':'candidate01','compiledSourceCount':617,'sourceInventory':'FINAL_SOURCES.json','build':main.parent.relative_to(root).as_posix(),'assemblies':[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))],'checks':{k:{'path':p.relative_to(root).as_posix(),'sha256':sha(p),'status':data[k]['status'],'passed':data[k].get('passed')} for k,p in reports.items()},'cases':cases,'reviewPinsVerified':len(pins),'saves':len(saves),'predecessorByteEqualSaves':len(comparison),'limits':limits}
manifest['files']=[{'path':p.relative_to(root).as_posix(),'sha256':sha(p)} for p in sorted(out.iterdir()) if p.is_file()];manifest['files'].append({'path':backlog.relative_to(root).as_posix(),'sha256':sha(backlog)});write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines();expected={'docs/unity/INT05_CURRENT_BACKLOG.json','engine/com.decennium.foundation/Runtime/Core/Simulation.cs','engine/com.decennium.foundation/Laboratory/Model/ExpeditionAssessmentV1.cs','engine/com.decennium.foundation/Laboratory/Model/ConnectedOperatorFactsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'};assert set(tracked)==expected,tracked
new=['engine/com.decennium.foundation/Laboratory/Model/ExpeditionSubmissionV1.cs','engine/com.decennium.foundation/Laboratory/Model/ConnectedOperatorResultsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedOperatorResultCases.cs'];exact=sorted(tracked+new+[p+'.meta' for p in new]+[p.relative_to(root).as_posix() for p in out.iterdir() if p.is_file()]);assert len(exact)==len(set(exact))
write(local/'exact-files.json',exact);(local/'stage-paths.nul').write_bytes(('\0'.join(exact)+'\0').encode());print(json.dumps({'files':len(exact),'sourceCount':len(compiled),'currentCases':len(cases),'predecessorCases':3,'byteEqualPredecessorSaves':len(comparison),'saves':len(saves),'reviewPins':len(pins)}))
