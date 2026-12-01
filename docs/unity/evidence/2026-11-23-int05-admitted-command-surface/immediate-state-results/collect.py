from pathlib import Path
import json,hashlib,zipfile,subprocess,shutil,difflib
r=Path.cwd();local=r/'engine/artifacts/admitted-command-surface/immediate-state-results'
out=r/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/immediate-state-results'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def rb(p):return Path('\\\\?\\'+str(p.absolute())).read_bytes()
def sha(p):return hashlib.sha256(rb(p)).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
base='cfd4a2739babc3bc457637d7d5e20a7aa227db47'
assert subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()==base
candidate=local/'candidate05';main=next(candidate.glob('run-*/results.json'))
reports={'main':main,'focused':candidate/'focused/results.json','affected':candidate/'affected/results.json','package':next(candidate.glob('package/static-*/results.json'))}
data={k:read(p) for k,p in reports.items()};assert all(x['status']=='PASS' for x in data.values())
sources=read(local/'candidate05-sources.json');assert len(sources)==624
for row in sources:assert sha(r/row['path'])==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==624
for row in data['main']['sourceHashes']:assert sha(r/'engine'/row['path'].replace('\\','/'))==row['sha256'],row['path']
for key in ['focused','affected']:assert data[key]['sourceHashes']==data['main']['sourceHashes']
cases=[dict(x,report=k) for k in ['main','focused','affected'] for x in data[k]['cases']]
assert len(cases)==len({x['Name'] for x in cases})==7 and all(x['Passed'] for x in cases)
review=read(local/'INDEPENDENT_REVIEW.json');assert review['status']=='NO_REMAINING_BLOCKER_FOUND_IN_REVIEWED_INCREMENT'
pins=[]
for key,rows in review.items():
 if key.endswith('Pins'):
  for row in rows:
   actual=hashlib.sha256(subprocess.check_output(['git','show',row['commit']+':'+row['path']])).hexdigest() if 'commit' in row else sha(r/row['path'])
   assert actual==row['sha256'],row['path'];pins.append(row)
out.mkdir(parents=True,exist_ok=False)
for name in ['INDEPENDENT_REVIEW.json','observed-exits.json','freeze.py','collect.py','verify_commit.py']:shutil.copyfile(local/name,out/name)
shutil.copyfile(local/'candidate05-sources.json',out/'FINAL_SOURCES.json')
shutil.copyfile(r/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/defender-results/Run-SelectedCases.ps1',out/'Run-SelectedCases.ps1')
raw=[]
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as z:
 for p in sorted(local.rglob('*.json')):
  if p.name in ['exact-files.json','commit-verification.json','delivery-verification.json']:continue
  name=p.relative_to(local).as_posix();b=rb(p);z.writestr(name,b);raw.append({'path':name,'sha256':hashlib.sha256(b).hexdigest(),'bytes':len(b)})
 for inv in sorted(local.glob('candidate*-sources.json')):
  name=inv.name.split('-sources.json')[0]
  with zipfile.ZipFile(local/(name+'-sources.zip')) as prior:
   patch=[]
   for path in sorted(set(prior.namelist())|{x['path'] for x in sources}):
    now=(r/path).read_text().splitlines(keepends=True) if (r/path).exists() else []
    old=prior.read(path).decode().replace('\r\n','\n').splitlines(keepends=True) if path in prior.namelist() else []
    patch.extend(difflib.unified_diff(now,old,fromfile=path,tofile=path))
   b=''.join(patch).encode();member=name+'-source-reverse.patch';z.writestr(member,b);raw.append({'path':member,'sha256':hashlib.sha256(b).hexdigest(),'bytes':len(b)})
write(out/'RAW_EVIDENCE.MEMBERS.json',raw)
saves=[]
with zipfile.ZipFile(out/'CONNECTED_SAVES.zip','w',zipfile.ZIP_DEFLATED) as z:
 for section in ['focused','affected',main.parent.name]:
  for p in sorted((candidate/section).rglob('*.ddsave')):
   name=p.relative_to(candidate).as_posix();b=rb(p);z.writestr(name,b);saves.append({'path':name,'sha256':hashlib.sha256(b).hexdigest(),'bytes':len(b)})
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
limits=['Physical fresh-result fields still require their contracted result-mode temporal metadata and actual pre-attempt interruption subjects; assessment/current metadata is not complete submission behavior.',
 'Thirty immediate state field keys are implemented; this is not all result fields or full INT-05 completion.',
 'Actual costs and native completion events are not inferred from ledger or state differences. Remaining per-family fields, exact failure origins, console and native feasibility remain required.',
 'Static independent review ran no tests. Candidate01 test comparison used a retired Simulation reference after restore; corrected assertions and expanded bishop coverage are rerun on candidate05. Earlier results are retained with this limit. The existing catalog census also failed on predecessor622-source DLLs: it omitted three unsupported rest declarations admitted to the Cleric catalog. Corrected test conditions follow the existing host kind boundary; no native predicates changed. Candidate03 still failed the catalog-wide portable.pickup assertion. Exact inspection on candidate04 identified meal251, reinforcement126 and long-rest56; their fixed source-bound mappings were then completed. The already tracked casting-club origin164 mapping is also completed and separately asserted. The exact existing PUBLIC_GEOMETRY fallback is now bound: the owning item view discloses no ground cell, so RequestUnavailable hides stage, eligibility and feasibility.',
 'Final full regression, five paths, all-profile/purity/performance qualification and actual final GPT/Codex acceptance remain open. No successor or Unity.']
(out/'README.md').write_text('''# INT-05 immediate state result fields

Actual accepted submissions now expose thirty additional authorized before/after fields: life values and interval changes, ordinary Hide/Search status, Presence recharge, torn seal state, seven magic Action-ledger pairs and advancement Resonance current/maximum pairs. All use the real captured transaction and existing owning disclosure predicates. Target life remains protected; temporary HP follows its existing profile-specific view. State differences are not labeled as rule costs or initiating damage. Historical explanations report NotRetained rather than reconstructing unretained intervals; duplicates do not create another interval.

Candidate05 compiles624 sources with warnings as errors. Seven distinct focused/affected cases and package validation pass. Genuine ordinary observation, recovery Presence, seal, Ferry target privacy, earned Cleric/Bishop magic, advancement, connected seat submissions and explicit defender routes are exercised. State-result tests compare actual legacy effects after strict restore and verify exact retries, receipt explanations and retained immutable result objects. The initial test helper's retired-simulation reference was corrected before these comparisons were accepted. The same run closes the previously tracked casting-club pickup origin164 mapping with its agreed protected fallback; owned item identity does not disclose the ground cell. The same genuine catalog also exposed SharedHavenMeal251, SharedReinforcement126 and SharedClericLongRest56; their exact agreed disclosure predicates are now implemented and asserted, with the failed reports and concrete origin inspection retained. The catalog test census now counts three already exposed but denied Cleric rest variants. This changes no native gameplay rule, save format or production authority.

Source/build identities, actual reports and exit results, static review and indexed saves are retained. The source-pinned review is static and did not run tests.

## Remaining work

'''+''.join('- '+x+'\n' for x in limits),encoding='utf-8')
backlog=r/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(backlog);item=next(x for x in d['items'] if x['id']=='results-console')
item['current']+=' Thirty further immediate state keys now project actual authorized life/observation/Presence/seal/magic Action/Resonance intervals; history remains NotRetained and retries do not create intervals. Candidate624 passes seven focused/affected cases plus package validation; corrected post-restore comparisons use the active Simulation. Physical fresh-result metadata/subjects and the remaining work/resource/event intervals still require implementation, in addition to exact origins, console and final qualification. See immediate-state-results evidence for bounded coverage and open limits.'
for row in d['items']:
 if row['id']=='descriptions-discovery-choices':row['current']=row['current'].replace('exact SharedHavenMeal251/SharedPortableEquipment164/SharedReinforcement126 diagnostic gaps','other subject-dependent diagnostic gaps')
 if row['id']=='assessment':row['current']+=' The exact casting-club pickup origin SharedPortableEquipment164 now uses its agreed protected fallback because the owning item view does not disclose the ground cell; genuine catalog regression asserts null stage/eligibility/feasibility. Exact SharedHavenMeal251 retains protected counter geometry; SharedReinforcement126 uses the existing owned retained-approach predicate; SharedClericLongRest56 explains only a public berth/own-position mismatch or own traversal, leaving hidden walkability protected.'
d.setdefault('validation',[]).append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/immediate-state-results/MANIFEST.json','currentBuildCasesPassed':7,'package':'PASS','fullFinalQualification':'NOT_RUN'});write(backlog,d)
manifest={'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN','baseline':base,'finalCandidate':'candidate05','compiledSourceCount':624,'sourceInventory':'FINAL_SOURCES.json','build':main.parent.relative_to(r).as_posix(),'assemblies':[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))],'checks':{k:{'path':p.relative_to(r).as_posix(),'sha256':sha(p),'status':data[k]['status'],'passed':data[k].get('passed')} for k,p in reports.items()},'cases':cases,'reviewPinsVerified':len(pins),'saves':len(saves),'limits':limits}
manifest['files']=[{'path':p.relative_to(r).as_posix(),'sha256':sha(p)} for p in sorted(out.iterdir()) if p.is_file()]+[{'path':backlog.relative_to(r).as_posix(),'sha256':sha(backlog)}];write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines()
assert set(tracked)=={'docs/unity/INT05_CURRENT_BACKLOG.json','engine/com.decennium.foundation/Laboratory/Model/ConnectedSeatResultsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedSeatResultCases.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedPlayerCatalogCases.cs','engine/com.decennium.foundation/Laboratory/Model/ConnectedPhysicalCatalogDiagnosticsV1.cs','engine/com.decennium.foundation/Laboratory/Model/ConnectedCareCatalogV1.cs'},tracked
new=['engine/com.decennium.foundation/Laboratory/Model/ConnectedImmediateStateFactsV1.cs','engine/com.decennium.foundation/Tests/EditMode/AdmittedImmediateStateResultCases.cs']
exact=sorted(tracked+new+[p+'.meta' for p in new]+[p.relative_to(r).as_posix() for p in out.iterdir() if p.is_file()]);assert len(exact)==len(set(exact))
write(local/'exact-files.json',exact);(local/'stage-paths.nul').write_bytes(('\0'.join(exact)+'\0').encode())
print(json.dumps({'files':len(exact),'compiledSources':len(sources),'cases':len(cases),'saves':len(saves),'reviewPins':len(pins)}))
