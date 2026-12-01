from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/defender-results';out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/defender-results'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def hashbytes(b):return hashlib.sha256(b).hexdigest()
def readbytes(p):return Path("\\\\?\\"+str(p.absolute())).read_bytes()
def sha(p):return hashbytes(readbytes(p))
def write(p,data):p.write_text(json.dumps(data,indent=2)+'\n',encoding='utf-8')
base='9c3976abd105e7520db87d99ddd1c9169fe9a329';assert subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()==base
candidate=local/'candidate01';main=next(candidate.glob('run-*/results.json'));reports={'main':main,'focused':candidate/'focused/results.json','affected':candidate/'affected/results.json','predecessor':candidate/'predecessor-comparison/results.json','package':next(candidate.glob('package/static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/'candidate01-sources.json');assert len(compiled)==622
for row in compiled:assert sha(root/row['path'])==row['sha256'],row['path']
for row in data['main']['sourceHashes']:assert sha(root/'engine'/row['path'].replace('\\','/'))==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==622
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
verification=(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/discovery-choices/verify_commit.py').read_text().replace('discovery-choices','defender-results')
verification=verification.replace("for group in ['sourcePins','dependencyPins','contractPins','inputPins']:","for group in [key for key in review if key.endswith('Pins')]:")
verification=verification.replace("assert sha((root/pin['path']).read_bytes())==pin['sha256']", "assert (sha(subprocess.check_output(['git','show',pin['commit']+':'+pin['path']])) if 'commit' in pin else sha((root/pin['path']).read_bytes()))==pin['sha256']")
(out/'verify_commit.py').write_text(verification)
write(out/'PREDECESSOR_COMPARISON.json',{'currentSourceInventory':'FINAL_SOURCES.json','predecessorBuild':data['predecessor']['sourceRun'],'predecessorSourceCount':len(data['predecessor']['sourceHashes']),'cases':[x['Name'] for x in data['predecessor']['cases']],'byteEqualSaves':comparison,'scope':'Three unchanged affected seat-result, actual-controller provenance and defender catalog cases only; not full regression or exhaustive legacy equivalence.'})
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
'All contracted public result/explanation entry points now exist, but per-family immediate facts, costs and native event capture remain incomplete. Entry-point presence is not complete result capability.',
'Actual execution Core preflight origins are captured; resolver/continuation/commit-validation and automatic admission origins remain required. Protected automatic RuleDenied versus Rejected admission causes collapse to opaque Unavailable with explicit ProjectionUnavailable detail.',
'Automatic candidate identities expose bounded per-dispatch ordinals and own actor/kind, not target/payload/fingerprint or Authority. Accepted executed operation ID binds the actual receipt; terminal and executed candidates stay separate.',
'The fallback projection case uses the existing counted controller policy test double, not a new gameplay profile or genuine producer.',
'Full immediate-field/console/native feasibility closure, final regression/five paths/all-profile/purity/performance qualification and final GPT acceptance remain open. No successor or Unity.']
(out/'README.md').write_text("""# INT-05 defender and automatic submission results

SubmitDefenderIntimidatingPresenceV1 and SubmitDefenderSanctuaryV1 return one actual dispatch through their existing trusted routes. ExplainDefenderResultV1 retains the exact supplied explicit grant versus canonical automatic grant, current authority and observation freshness, and exact receipt recognition without fresh native/controller eligibility or replay. Trusted defender control does not confer ordinary party inventory, life, target-save or source-seat observation.

AdvanceAutomaticDefenderV1 captures the existing single plan/dispatch and actual ordered zero-to-two admissions. The candidate that determined native terminal status stays separate from the candidate actually executed. Waiting without a command has no invented assessment, submission or receipt. Ferry retains its native primary terminal-status rule after a denied fallback. A successful fallback is the sole executed candidate. Public admissions preserve coarse admissibility while withholding unchecked native denial causes; required origin details remain explicit coverage defects.

Automatic identities expose only bounded candidate ordinal and own actor/kind; accepted executed operation ID names the actual receipt. Target, raw payload/fingerprint and Authority are not exported. Actual execution details reuse the existing owning result projector with separate observation rights: current Ferry seat for Ferry and no ordinary actor view for trusted Later Defender. Projection identity failure preserves outcome and marks details unavailable.

Candidate01 compiles622 sources with warnings as errors. Six distinct current checks plus package validation pass. New tests exercise authentic recharged Presence and Sanctuary checkpoints, genuinely generated Later opportunity attack, authentic Ferry Claw, no-command Waiting, current authority/revocation, old exact receipts, legacy state parity and strict restore. The bounded counted-controller case independently covers primary/fallback order, Ferry versus Later terminal identity, zero/one execution and opaque admission diagnostics. Three unchanged affected cases also pass on predecessor619-source DLLs; their saved states are compared byte for byte by the collector.

The independent review is static and source-pinned; it ran no tests. Exact report scope, source/build bindings, terminal exits, authentic input/current saves and remaining gaps are retained in the manifest and indexed archives. No native gameplay predicates, persistence format, RNG behavior or production authority changed.

## Remaining work

"""+''.join('- '+x+'\n' for x in limits),encoding='utf-8')
backlog=root/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(backlog);item=next(x for x in d['items'] if x['id']=='results-console')
item['current']='All contracted public result and receipt-explanation entry points are implemented over actual existing capture: seat, operator, explicit trusted Presence/Sanctuary and automatic defender, with exact current grants, pure owning projection, bounded actual admission/terminal/executed candidate separation and truthful optional-detail failure containment. Waiting has no invented execution/receipt. Trusted control is separate from ordinary party/target observation; protected automatic admission causes remain opaque. Operator clock/closure fields and selected seat actual clock/ledger/travel fields are implemented. Remaining per-family intervals/costs/native completion events, exact resolver/continuation/commit-validation/automatic-admission origins and console are still required coverage defects, not waived by entry-point presence. Candidate622 passes six selected cases plus package and three bounded predecessor comparisons. Final frozen full qualification and actual final module acceptance remain open. See result-carrier, operator-results, seat-results and defender-results evidence within exact scopes.'
d.setdefault('validation',[]).append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/defender-results/MANIFEST.json','currentBuildCasesPassed':6,'package':'PASS','predecessorDifferentialCases':3,'byteEqualPredecessorSaves':len(comparison),'fullFinalQualification':'NOT_RUN'});write(backlog,d)
manifest={'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN','baseline':base,'finalCandidate':'candidate01','compiledSourceCount':622,'sourceInventory':'FINAL_SOURCES.json','build':main.parent.relative_to(root).as_posix(),'assemblies':[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))],'checks':{k:{'path':p.relative_to(root).as_posix(),'sha256':sha(p),'status':data[k]['status'],'passed':data[k].get('passed')} for k,p in reports.items()},'cases':cases,'reviewPinsVerified':len(pins),'saves':len(saves),'predecessorByteEqualSaves':len(comparison),'limits':limits}
manifest['files']=[{'path':p.relative_to(root).as_posix(),'sha256':sha(p)} for p in sorted(out.iterdir()) if p.is_file()];manifest['files'].append({'path':backlog.relative_to(root).as_posix(),'sha256':sha(backlog)});write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines();expected={'docs/unity/INT05_CURRENT_BACKLOG.json','engine/com.decennium.foundation/Laboratory/Model/ConnectedSeatResultsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs'};assert set(tracked)==expected,tracked
new=['engine/com.decennium.foundation/Laboratory/Model/ConnectedDefenderResultsV1.cs','engine/com.decennium.foundation/Laboratory/Model/ExpeditionAutomaticSubmissionV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedDefenderResultCases.cs'];exact=sorted(tracked+new+[p+'.meta' for p in new]+[p.relative_to(root).as_posix() for p in out.iterdir() if p.is_file()]);assert len(exact)==len(set(exact))
write(local/'exact-files.json',exact);(local/'stage-paths.nul').write_bytes(('\0'.join(exact)+'\0').encode());print(json.dumps({'files':len(exact),'sourceCount':len(compiled),'currentCases':len(cases),'predecessorCases':3,'byteEqualPredecessorSaves':len(comparison),'saves':len(saves),'reviewPins':len(pins)}))
