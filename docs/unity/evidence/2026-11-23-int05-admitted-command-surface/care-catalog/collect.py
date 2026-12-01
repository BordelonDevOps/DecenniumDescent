from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess,sys
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/care-catalog';candidate=sys.argv[1]
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/care-catalog'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'))
reports={'main':main,'focused':local/candidate/'focused/results.json','affected':local/candidate/'affected/results.json','package':next((local/candidate/'package').glob('static-*/results.json'))}
data={k:read(v) for k,v in reports.items()}
assert all(x['status']=='PASS' for x in data.values())
compiled=read(local/(candidate+'-sources.json'));assert len(compiled)==594
for x in compiled:assert sha(root/x['path'])==x['sha256'],x['path']
assert len(data['main']['sourceHashes'])==len(compiled)
for x in data['main']['sourceHashes']:assert sha(root/'engine'/x['path'])==x['sha256']
assemblies=[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))];assert len(assemblies)==4
for key in ['focused','affected']:
 assert data[key]['sourceHashes']==data['main']['sourceHashes']
 for x in data[key]['assemblyHashes']:assert sha(main.parent/x['name'])==x['sha256']
review=read(local/'review-final.json')
assert review['status']=='NO_REMAINING_BLOCKER_FOUND_IN_REVIEWED_INCREMENT' and not review['findings']
for group in ['sourcePins','dependencyPins','contractPins','inputPins']:
 for pin in review[group]:assert sha(root/pin['path'])==pin['sha256'],pin['path']
out.mkdir(parents=True,exist_ok=True)
for key,src in reports.items():shutil.copyfile(src,out/(key+'-results.json'))
for name in ['review-final.json','review-candidate02.json','GPT_DOSE_FORMULA_CORRECTION_RAW.txt','observed-exits.json','Diagnose.ps1','DiagnoseSaves.ps1','freeze.py','collect.py']:
 if (local/name).exists():shutil.copyfile(local/name,out/name)
runner=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/quantity-catalog/Run-SelectedCases.ps1';shutil.copyfile(runner,out/runner.name)
earlier=[]
for inv in sorted(local.glob('candidate*-sources.json')):
 name=inv.name.split('-')[0];shutil.copyfile(inv,out/inv.name)
 oldReports=[]
 for report in sorted((local/name).rglob('results.json')):
  if report in reports.values():continue
  dest=name+'-'+('-'.join(report.relative_to(local/name).parts));shutil.copyfile(report,out/dest)
  d=read(report);oldReports.append({'retained':dest,'status':d['status'],'passed':d.get('passed'),'failed':d.get('failed')})
 with zipfile.ZipFile(local/(name+'-sources.zip')) as z:
  patch=[]
  for key in sorted(set(z.namelist())|{x['path'] for x in compiled}):
   current=(root/key).read_bytes().decode().splitlines(keepends=True) if (root/key).exists() else []
   old=z.read(key).decode().splitlines(keepends=True) if key in z.namelist() else []
   if current!=old:patch.extend(difflib.unified_diff(current,old,fromfile='a/'+key,tofile='b/'+key))
  (out/(name+'-source-reverse.patch')).write_bytes(''.join(patch).encode())
 earlier.append({'candidate':name,'sourceZipSha256':sha(local/(name+'-sources.zip')),'reports':oldReports})
 for src in (local/name).glob('*origin-diagnostics.json'):shutil.copyfile(src,out/(name+'-'+src.name))
saves=[]
for src in sorted((local/candidate).rglob('care-*.ddsave')):
 if 'before-' in src.name:continue
 dest=out/'saves'/src.name;dest.parent.mkdir(exist_ok=True);shutil.copyfile(src,dest)
 saves.append({'path':dest.relative_to(out).as_posix(),'sha256':sha(dest),'producerReport':str(src.relative_to(local/candidate))})
care=(root/'engine/com.decennium.foundation/Laboratory/Model/ConnectedCareCatalogV1.cs').read_text()
contract=read(root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/PHYSICAL_CARE_PARAMETER_CONTRACT_PROPOSAL.json')
variants=[v['variantKey'] for op in contract['operations'] for v in op['variants'] if '"'+v['variantKey']+'"' in care];assert len(variants)==16
passed=sum(data[k]['passed'] for k in ['main','focused','affected']);assert passed==10
summary='Implemented78/145 description variants: two operators,23 tactical,15 exploration,15 physical item/container/vessel,7 quantity/intake and16 care/dose/preservation/rest variants. Care descriptors preserve independently public targets, exact source costs, native late eligibility and current pending-point identity; no reads advance time or draw RNG. Ten focused/affected checks and package validation pass against the current594-source build, including genuine generated doses, preservation settlement, wound interruption/restart/check, short/mutation rest and pending strain recovery through resumed clock and Long Rest interruption. Player remains ProjectionUnavailable while selected composers are absent. Remaining67 variants, defender catalogs, remaining domains/choices and discovery remain missing implementation. Generated positive stabilization/Guidance/ConsumeDecay, all24-factory/branch coverage, positive counted-lot/tactical handling and waiting-running-activity execution remain missing evidence. Generic-harvest host route stays unestablished; separate ReinforcementAlreadyAttempted126 mapping remains to implement. Final full frozen regression/five paths and actual module acceptance remain open.'
p=root/'docs/unity/INT05_CURRENT_BACKLOG.json';backlog=read(p);backlog['updated']='2026-12-01'
next(x for x in backlog['items'] if x['id']=='descriptions-discovery-choices')['current']=summary
entry={'manifest':'evidence/2026-11-23-int05-admitted-command-surface/care-catalog/MANIFEST.json','currentBuildCasesPassed':passed,'package':'PASS','fullFinalQualification':'NOT_RUN'}
backlog['validation']=[v for v in backlog['validation'] if v.get('manifest')!=entry['manifest']]+[entry];write(p,backlog)
(out/'README.md').write_text('''# INT-05 care and rest descriptions

Sixteen fixed-contract variants describe doses, preservation, stabilization, wound care, Consume Decay, short/mutation/Long Rest and current strain-recovery points. Public identities remain separate from native eligibility; fixed costs are prospective source semantics. Starting work/rest does not advance the clock. Resolving an actual strain choice can resume an already suspended clock, as its continuation obligation states.

Six new cases and four affected cases pass on the final frozen build, with package validation. Genuine generated commands cover two dose routes, exact specimen/supply treatment settlement, paid wound interruption/restart/check, short/mutation rest interruption/completion and pending strain recovery followed by Long Rest interruption. Strict restore, once-only retries, resource claims and deterministic continuation are checked. Original failing candidate01 and successful candidate02 remain separately bound; no passes transfer across sources. Two independent review findings were corrected: request-only dose scalar representation and healer-work disclosure authority. GPT confirmed the zero-based dice calculation correctly implements 2d4+2; no gameplay rule changed.

Descriptions are78/145;67 remain. Generated positive stabilization, Guidance and Consume Decay are not qualified by this increment. Full branch/profile/performance coverage, discovery/choices/results/console and final frozen regression/five paths/actual module acceptance remain open. INT-05 only; no successor, Unity integration or production promotion.
''')
sourcePaths=['Laboratory/Model/ConnectedCareCatalogV1.cs','Laboratory/Model/ConnectedCareCatalogV1.cs.meta','Laboratory/Model/ConnectedAssessmentV1.cs','Laboratory/Model/ConnectedPlayerCatalogV1.cs','Laboratory/Model/ExpeditionCommandCatalogV1.cs','Laboratory/Model/ExpeditionFactsV1.cs','Tests/EditMode/AdmittedCareCatalogCases.cs','Tests/EditMode/AdmittedCareCatalogCases.cs.meta','Tests/EditMode/AdmittedPlayerCatalogCases.cs','Tests/EditMode/AdmittedPublicAssessmentCases.cs']
files=['engine/com.decennium.foundation/'+x for x in sourcePaths]+['docs/unity/INT05_CURRENT_BACKLOG.json']
files+=[x.relative_to(root).as_posix() for x in out.rglob('*') if x.is_file() and x.name!='MANIFEST.json']
manifest={'module':'INT-05','status':'IMPLEMENTED_INCREMENT_NOT_FINAL_ACCEPTANCE','baseline':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'finalCandidate':candidate,'variants':variants,'descriptionCount':78,'remainingDescriptions':67,'compiledSourceCount':len(compiled),'sourceInventory':candidate+'-sources.json','build':str(main.parent.relative_to(root)),'assemblies':assemblies,'checks':{k:{'status':v['status'],'passed':v.get('passed'),'failed':v.get('failed')} for k,v in data.items()},'earlierCandidates':earlier,'saves':saves,'files':[{'path':x,'sha256':sha(root/x)} for x in sorted(files)],'limits':summary}
write(out/'MANIFEST.json',manifest);files.append((out/'MANIFEST.json').relative_to(root).as_posix());files=sorted(set(files));write(local/'exact-files.json',files);(local/'stage-paths.nul').write_bytes(b''.join(x.encode()+b'\0' for x in files))
print(json.dumps({'exactFiles':len(files),'sources':len(compiled),'currentPasses':passed,'retainedSaves':len(saves)}))
