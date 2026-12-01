from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess,sys
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/interaction-catalog';candidate=sys.argv[1]
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/interaction-catalog'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'))
reports={'main':main,'focused':local/candidate/'focused/results.json','affected':local/candidate/'affected/results.json','package':next((local/candidate/'package').glob('static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/(candidate+'-sources.json'));assert len(compiled)==596
for row in compiled:assert sha(root/row['path'])==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==len(compiled)
for row in data['main']['sourceHashes']:assert sha(root/'engine'/row['path'])==row['sha256']
assemblies=[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))];assert len(assemblies)==4
for group in ['focused','affected']:
 assert data[group]['sourceHashes']==data['main']['sourceHashes']
 for row in data[group]['assemblyHashes']:assert sha(main.parent/row['name'])==row['sha256']
review=read(local/'review-final.json');assert review['status']=='NO_REMAINING_BLOCKER_FOUND_IN_REVIEWED_INCREMENT' and not review['findings']
for group in ['sourcePins','dependencyPins','contractPins','inputPins']:
 for row in review.get(group,[]):assert sha(root/row['path'])==row['sha256'],row['path']
out.mkdir(parents=True,exist_ok=True)
for key,src in reports.items():shutil.copyfile(src,out/(key+'-results.json'))
for name in ['review-final.json','observed-exits.json','Diagnose.ps1','DiagnoseCurrent.ps1','DiagnoseAll.ps1','freeze.py','collect.py']:
 if (local/name).exists():shutil.copyfile(local/name,out/name)
runner=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/care-catalog/Run-SelectedCases.ps1';shutil.copyfile(runner,out/runner.name)
earlier=[]
for inv in sorted(local.glob('candidate*-sources.json')):
 name=inv.name.split('-')[0];shutil.copyfile(inv,out/inv.name);oldReports=[]
 for report in sorted((local/name).rglob('results.json')):
  if report in reports.values():continue
  dest=name+'-'+('-'.join(report.relative_to(local/name).parts));shutil.copyfile(report,out/dest)
  d=read(report);oldReports.append({'retained':dest,'status':d['status'],'passed':d.get('passed'),'failed':d.get('failed')})
 with zipfile.ZipFile(local/(name+'-sources.zip')) as z:
  patch=[]
  for path in sorted(set(z.namelist())|{x['path'] for x in compiled}):
   current=(root/path).read_bytes().decode().splitlines(keepends=True) if (root/path).exists() else []
   previous=z.read(path).decode().splitlines(keepends=True) if path in z.namelist() else []
   if current!=previous:patch.extend(difflib.unified_diff(current,previous,fromfile='a/'+path,tofile='b/'+path))
  (out/(name+'-source-reverse.patch')).write_bytes(''.join(patch).encode())
 earlier.append({'candidate':name,'sourceZipSha256':sha(local/(name+'-sources.zip')),'reports':oldReports})
 for src in (local/name).glob('*origin-diagnostics.json'):shutil.copyfile(src,out/(name+'-'+src.name))
saves=[]
for name in ['interaction-trap-complete.ddsave','interaction-retrieval-pending.ddsave','interaction-cache-open.ddsave']:
 srcs=list((local/candidate).rglob(name));assert len(srcs)==1,(name,srcs)
 src=srcs[0];dest=out/'saves'/name;dest.parent.mkdir(exist_ok=True);shutil.copyfile(src,dest)
 saves.append({'path':dest.relative_to(out).as_posix(),'sha256':sha(dest),'producerReport':str(src.relative_to(local/candidate))})
runtime=(root/'engine/com.decennium.foundation/Laboratory/Model/ConnectedInteractionCatalogV1.cs').read_text()
contract=read(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/PHYSICAL_CARE_PARAMETER_CONTRACT_PROPOSAL.json')
variants=[v['variantKey'] for op in contract['operations'] for v in op['variants'] if '"'+v['variantKey']+'"' in runtime];assert len(variants)==12
passed=sum(data[k]['passed'] for k in ['main','focused','affected']);assert passed==7
summary='Implemented90/145 description variants: two operators,23 tactical,15 exploration,15 physical item/container/vessel,7 quantity/intake,16 care/dose/preservation/rest and12 Interact variants. Interact descriptors preserve independently public cache/trap targets, source Action/handling/labor costs, retained schedules/receivers and protected diagnostic origins; cache.key/trap.abandon remain host-unavailable with no executable examples. Seven focused/affected checks and package validation pass against the current596-source build, including generated cache interruption/unlocking/opening and trap cancellation/restart/pause/check/retrieval, strict restore and deterministic continuation. Player remains ProjectionUnavailable while selected composers are absent. Remaining55 variants, defender catalogs, remaining domains/choices and discovery remain missing implementation. Generated positive stabilization/Guidance/ConsumeDecay, tactical cache description execution, all24-factory/branch coverage, positive counted-lot/tactical handling and waiting-running-activity execution remain missing evidence. Generic-harvest host route stays unestablished; separate ReinforcementAlreadyAttempted126 mapping remains to implement. Final full frozen regression/five paths and actual module acceptance remain open.'
p=root/'docs/unity/INT05_CURRENT_BACKLOG.json';backlog=read(p);backlog['updated']='2026-12-01'
next(x for x in backlog['items'] if x['id']=='descriptions-discovery-choices')['current']=summary
entry={'manifest':'evidence/2026-11-23-int05-admitted-command-surface/interaction-catalog/MANIFEST.json','currentBuildCasesPassed':passed,'package':'PASS','fullFinalQualification':'NOT_RUN'}
backlog['validation']=[v for v in backlog['validation'] if v.get('manifest')!=entry['manifest']]+[entry];write(p,backlog)
(out/'README.md').write_text('''# INT-05 interaction descriptions

Twelve fixed-contract variants describe cache picking/opening/interruption and trap setup, pauses, cancellation and retrieval. Cache key unlocking and trap abandonment remain host-unavailable, with no executable recipes or costs. Public target identities remain separate from native eligibility. Ordinary cache picking spends an Action and reserves six seconds without immediately advancing the clock; opening advances one second. Trap descriptions preserve native bait units, exact remaining labor, original check schedule and retained receiver reservations.

Three new cases and four affected cases pass against the final frozen build, plus static package validation. Generated commands traverse real cache interruption/unlocking/opening and trap cancellation/restart/setup pause/resume/check/retrieval pause/resume/completion. Strict restore, exact retries, read purity, remote target/receiver boundaries and deterministic continuation are checked. All Interact example assessments are checked at each generated lifecycle checkpoint. Earlier missing mappings and two compilation failures are retained with separate source identities; no passes transfer across builds. Exact diagnostic origins use the established owning projection; deliberately omitted setup/check status remains protected.

Descriptions are90/145;55 remain. Tactical cache description execution, all-profile/branch/performance coverage, remaining discovery/choices/results/console and final frozen regression/five paths/actual INT-05 acceptance remain open. This is an implementation increment, not module completion or production promotion. No successor or Unity integration.
''')
sourcePaths=['Laboratory/Model/ConnectedInteractionCatalogV1.cs','Laboratory/Model/ConnectedInteractionCatalogV1.cs.meta','Laboratory/Model/ConnectedAssessmentV1.cs','Laboratory/Model/ConnectedPlayerCatalogV1.cs','Laboratory/Model/ExpeditionCommandCatalogV1.cs','Laboratory/Model/ExpeditionFactsV1.cs','Tests/EditMode/AdmittedInteractionCatalogCases.cs','Tests/EditMode/AdmittedInteractionCatalogCases.cs.meta','Tests/EditMode/AdmittedPlayerCatalogCases.cs','Tests/EditMode/AdmittedPublicAssessmentCases.cs']
files=['engine/com.decennium.foundation/'+x for x in sourcePaths]+['docs/unity/INT05_CURRENT_BACKLOG.json']
files+=[x.relative_to(root).as_posix() for x in out.rglob('*') if x.is_file() and x.name!='MANIFEST.json']
manifest={'module':'INT-05','status':'IMPLEMENTED_INCREMENT_NOT_FINAL_ACCEPTANCE','baseline':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'finalCandidate':candidate,'variants':variants,'descriptionCount':90,'remainingDescriptions':55,'compiledSourceCount':len(compiled),'sourceInventory':candidate+'-sources.json','build':str(main.parent.relative_to(root)),'assemblies':assemblies,'checks':{k:{'status':v['status'],'passed':v.get('passed'),'failed':v.get('failed')} for k,v in data.items()},'earlierCandidates':earlier,'saves':saves,'files':[{'path':x,'sha256':sha(root/x)} for x in sorted(files)],'limits':summary}
write(out/'MANIFEST.json',manifest);files.append((out/'MANIFEST.json').relative_to(root).as_posix());files=sorted(set(files));write(local/'exact-files.json',files);(local/'stage-paths.nul').write_bytes(b''.join(x.encode()+b'\0' for x in files))
print(json.dumps({'exactFiles':len(files),'sources':len(compiled),'currentPasses':passed,'retainedSaves':len(saves)}))
