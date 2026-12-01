from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess,sys
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/work-catalog';candidate=sys.argv[1]
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/work-catalog'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'))
reports={'main':main,'focused':local/candidate/'focused/results.json','affected':local/candidate/'affected/results.json','package':next((local/candidate/'package').glob('static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/(candidate+'-sources.json'));assert len(compiled)==600
for row in compiled:assert sha(root/row['path'])==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==len(compiled)
for row in data['main']['sourceHashes']:assert sha(root/'engine'/row['path'])==row['sha256']
assemblies=[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))];assert len(assemblies)==4
for group in ['focused','affected']:
 assert data[group]['sourceHashes']==data['main']['sourceHashes']
 for row in data[group]['assemblyHashes']:assert sha(main.parent/row['name'])==row['sha256']
review=read(local/'INDEPENDENT_REVIEW.json')
for group in ['sourcePins','dependencyPins','contractPins','inputPins']:
 for row in review[group]:assert sha(root/row['path'])==row['sha256'],row['path']
out.mkdir(parents=True,exist_ok=True)
for key,src in reports.items():shutil.copyfile(src,out/(key+'-results.json'))
for name in ['INDEPENDENT_REVIEW.json','observed-exits.json','GPT_EXACT_ORIGIN_RAW.txt','freeze.py','collect.py','Diagnose.ps1','DiagnoseControls.ps1','DiagnoseControls-attempt01.ps1','DiagnoseLegacy.ps1','DiagnoseLegacy-attempt01.ps1']:
 shutil.copyfile(local/name,out/name)
runner=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/interaction-catalog/Run-SelectedCases.ps1';shutil.copyfile(runner,out/runner.name)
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
 for src in (local/name).glob('*diagnostic*.json'):shutil.copyfile(src,out/(name+'-'+src.name))
saves=[]
for name in ['work-fill-complete.ddsave','work-fill-pending.ddsave','work-mining-complete.ddsave','work-mining-pending.ddsave','work-quality-continued.ddsave','work-research-cancelled.ddsave','work-manufacture-cancelled.ddsave']:
 srcs=list((local/candidate).rglob(name));assert len(srcs)==1,(name,srcs)
 src=srcs[0];dest=out/'saves'/name;dest.parent.mkdir(exist_ok=True);shutil.copyfile(src,dest)
 saves.append({'path':dest.relative_to(out).as_posix(),'sha256':sha(dest),'producer':str(src.relative_to(local/candidate))})
contract=read(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/MANAGEMENT_WORK_PARAMETER_CONTRACT_PROPOSAL.json')
variants=[v['variantKey'] for operation in contract['operations'][9:] for v in operation['variants']];assert len(variants)==26
passed=sum(data[k]['passed'] for k in ['main','focused','affected']);assert passed==9
summary='Implemented116/145 description variants: the prior90 plus26 filling/mining/research/manufacturing variants. Work descriptions retain exact rational source/capacity bounds, native units and remaining labor, research retention versus manufacturing phase loss, real quality choices and saved clock continuation. Mining preclaim mass remains symbolic; recipe costs require current source/knowledge access. Five new and four affected cases plus package validation pass against the current600-source build. Player remains ProjectionUnavailable while selected composers are absent. Remaining29 variants (management9 and magic20), defender catalogs, remaining domains/choices and discovery remain missing implementation. Genuine AwaitingCheck/Masterwork and other existing positive-branch/profile/performance gaps remain open. Research/mining-payload combination passes initial eligibility but is atomically refused by later native receipt validation: described at CommitValidation, CommitFeasibility still unknown; pure deterministic feasibility closure remains open. Prior tactical cache, positive stabilization/Guidance/ConsumeDecay, counted-lot/tactical handling, waiting-running-activity and generic-harvest limits remain. ReinforcementAlreadyAttempted126 mapping remains to implement. Final frozen full regression/five paths and actual INT-05 acceptance remain open.'
p=root/'docs/unity/INT05_CURRENT_BACKLOG.json';backlog=read(p);backlog['updated']='2026-12-01'
next(x for x in backlog['items'] if x['id']=='descriptions-discovery-choices')['current']=summary
native=next(x for x in backlog['items'] if x['id']=='native-closure')
native['current']+=' Work-catalog genuine research legacy-payload probe confirms an additional deterministic commit refusal: an unused MiningSelection passes initial guards, but CommandHistory requires StartMining and selected candidate validation returns InvalidResult atomically. The exact initial/commit distinction is retained and described; implementing pure feasibility at the existing commit-validation stage remains required (work-catalog evidence).'
entry={'manifest':'evidence/2026-11-23-int05-admitted-command-surface/work-catalog/MANIFEST.json','currentBuildCasesPassed':passed,'package':'PASS','fullFinalQualification':'NOT_RUN'}
backlog['validation']=[v for v in backlog['validation'] if v.get('manifest')!=entry['manifest']]+[entry];write(p,backlog)
(out/'README.md').write_text('''# INT-05 work descriptions

Twenty-six fixed variants describe filling, mining, recipe-4 research and manufacturing using their existing handlers. Source and destination bounds intersect without rounding. Mining visible members do not disclose private mass. Recipe quantities and phase durations require current knowledge/source access. Costs separate reservations, phase durations and immediate elapsed time; controls retain native claims, schedules, labor and settlement rules.

Five new and four affected cases pass against the same frozen 600-source build, plus static package validation. Generated commands demonstrate fractional filling, mining setup pause/resume/completion, research retention, manufacturing partial-phase loss/cancellation and the genuine 106-command route through Exceptional Durability and continued play. Saves, once-only retries and byte-equal continuation are checked. Source and destination contamination receive the identical GPT-agreed protected diagnostic. Detached cause controls are not claimed as gameplay producers.

Candidate01 compiled but failed four tests (three test-helper null dereferences and one missing rejection mapping). Candidate02 compiled: filling failed on another unmapped mining rejection; three focused cases and one affected case passed, while the legacy-payload test incorrectly expected successful commitment. The existing native receipt validator instead rejects that payload atomically. Candidate03 corrects the expectation, retains the initial/commit distinction and describes the later restriction. Two diagnostic-helper launch/runtime failures and their retries are retained separately. No passes transfer between builds.

Descriptions are116/145, with29 remaining. This increment does not close deterministic commit feasibility, genuine AwaitingCheck/Masterwork producers, full branch/profile/performance qualification, remaining discovery/choices/results/console or final frozen regression/five paths and actual INT-05 acceptance. The new mining route exercises setup interruption; prior evidence owns the first-positive-removal boundary. No successor, Unity integration or production promotion.
''',encoding='utf-8')
files=[r['path'] for r in review['sourcePins']]+['docs/unity/INT05_CURRENT_BACKLOG.json']
files+=[x.relative_to(root).as_posix() for x in out.rglob('*') if x.is_file() and x.name!='MANIFEST.json']
manifest={'module':'INT-05','status':'IMPLEMENTED_INCREMENT_NOT_FINAL_ACCEPTANCE','baseline':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'finalCandidate':candidate,'variants':variants,'descriptionCount':116,'remainingDescriptions':29,'compiledSourceCount':len(compiled),'sourceInventory':candidate+'-sources.json','build':str(main.parent.relative_to(root)),'assemblies':assemblies,'checks':{k:{'status':v['status'],'passed':v.get('passed'),'failed':v.get('failed')} for k,v in data.items()},'earlierCandidates':earlier,'saves':saves,'files':[{'path':x,'sha256':sha(root/x)} for x in sorted(files)],'limits':summary}
write(out/'MANIFEST.json',manifest);files.append((out/'MANIFEST.json').relative_to(root).as_posix());files=sorted(set(files));write(local/'exact-files.json',files);(local/'stage-paths.nul').write_bytes(b''.join(x.encode()+b'\0' for x in files))
print(json.dumps({'exactFiles':len(files),'sources':len(compiled),'currentPasses':passed,'retainedSaves':len(saves)}))
