from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess,sys
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/physical-catalog';candidate=sys.argv[1]
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/physical-catalog'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'));focused=local/candidate/'focused/results.json';package=next((local/candidate/'package').glob('static-*/results.json'))
a,b,c=map(read,[main,focused,package]);assert a['status']==b['status']==c['status']=='PASS'
compiled=read(local/(candidate+'-sources.json'))
for x in compiled:assert sha(root/x['path'])==x['sha256'],x['path']
assert len(a['sourceHashes'])==len(compiled)==590
for x in a['sourceHashes']:assert sha(root/'engine'/x['path'])==x['sha256']
for x in b['assemblyHashes']:assert sha(main.parent/x['name'])==x['sha256']
assert b['sourceHashes']==a['sourceHashes']
out.mkdir(parents=True,exist_ok=True)
for src,name in [(main,'main-results.json'),(focused,'focused-results.json'),(package,'package-results.json')]:shutil.copyfile(src,out/name)
for name in ['review.json','review-before-diagnostics.json','review-before-pack.json','GPT_EXACT_ORIGIN_RAW.txt','observed-exits.json','Diagnose.ps1','freeze.py','collect.py']:
 if (local/name).exists():shutil.copyfile(local/name,out/name)
runner=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/exploration-catalog/Run-SelectedCases.ps1';shutil.copyfile(runner,out/runner.name)
shutil.copyfile(local/'candidate02/origin-diagnostics.json',out/'candidate02-origin-diagnostics.json')
earlier=[]
for inv in sorted(local.glob('candidate*-sources.json')):
 name=inv.name.split('-')[0];shutil.copyfile(inv,out/inv.name)
 reports=[]
 for report in sorted((local/name).rglob('results.json')):
  if report==main or report==focused or report==package:continue
  rel=report.relative_to(local/name);dest=name+'-'+('-'.join(rel.parts[1:]) if rel.parts[0].startswith(('run-','static-')) else '-'.join(rel.parts));shutil.copyfile(report,out/dest)
  d=read(report);reports.append({'retained':dest,'status':d['status'],'passed':d.get('passed'),'failed':d.get('failed')})
 with zipfile.ZipFile(local/(name+'-sources.zip')) as z:
  patch=[]
  for key in sorted(set(z.namelist())|{x['path'] for x in compiled}):
   current=(root/key).read_bytes().decode('utf-8').splitlines(keepends=True) if (root/key).exists() else []
   old=z.read(key).decode('utf-8').splitlines(keepends=True) if key in z.namelist() else []
   if current!=old:patch.extend(difflib.unified_diff(current,old,fromfile='a/'+key,tofile='b/'+key))
  (out/(name+'-source-reverse.patch')).write_bytes(''.join(patch).encode('utf-8'))
 earlier.append({'candidate':name,'localSourceZipSha256':sha(local/(name+'-sources.zip')),'reports':reports})
saves=[]
for path in sorted((local/candidate).rglob('physical-*-completed.ddsave')):
 dest=out/path.name;shutil.copyfile(path,dest);saves.append({'path':dest.name,'sha256':sha(dest)})
assert len(saves)==3,saves
variants=['portable.pickup','portable.drop','portable.retrieve','vial.stow','focus.handover','cleric.club-pickup','container.open','container.close','focus.wear','focus.remove','flask.pickup','flask.drop','flask.handover','flask.retrieve','flask.stow']
write(out/'EXACT_ORIGIN_SUPPLEMENT.json',{'status':'GPT_CONCURRENCE_AND_CODEX_CONCURRENCE','date':'2026-12-01','receipt':'GPT_EXACT_ORIGIN_RAW.txt','receiptSha256':sha(out/'GPT_EXACT_ORIGIN_RAW.txt'),'origin':{'path':'engine/com.decennium.foundation/Laboratory/Model/SharedConnectedRecipe4Batch.cs','line':126,'token':'ConnectedRecipe4ApparatusIsFixed'},'kinds':['HandlePortableEquipment','OpenPortableContainer','ClosePortableContainer'],'publicCode':'OperationNotSelected','predicate':'Current Player observation controls actual actor; actual target independently satisfies ProjectItems, inventory-owner/custodian and KnownTarget; selected actual batch exists and target equals actual batch.ApparatusId. Fixed profile restriction only.','otherwise':'RequestUnavailable; null stage/eligibility/feasibility; withheld stage availability; truthful coarse outcome and independently public fields retained.','exclusions':['Destination-only disclosure','Origin129','Other kinds or token-wide mappings','Batch contents/status/claims','Gameplay changes','Final module acceptance']})
limits=['Four inventory quantity variants remain unimplemented; target-dependent exact units and bounds must be represented without merging sources.','Positive tactical handling examples and all-profile/branch qualification remain to be completed; these checks do not prove exhaustive privacy or purity.','Independent diagnostic scan also found ReinforcementAlreadyAttempted original126 outside this physical increment; existing physical row36 mapping remains to implement.','Player remains ProjectionUnavailable while selected composers are missing. Final regression, five complete paths, actual GPT module acceptance and Codex concurrence remain open.']
write(out/'MANIFEST.json',{'module':'INT-05','scope':'15 physical-item/container/vessel description variants across6 kinds','baseCommit':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'candidate':candidate,'variants':variants,'compiledSources':len(compiled),'implementedDescriptionVariants':55,'remainingDescriptionVariants':90,'mainPassed':a['passed'],'focusedPassed':b['passed'],'package':'PASS','assemblyHashes':b['assemblyHashes'],'reviewSha256':sha(out/'review.json'),'reviewTestsExecuted':False,'newCheckpoints':saves,'candidates':earlier,'limits':limits,'moduleAcceptance':'OPEN','unity':'NOT_RUN','production':'NOT_PROMOTED'})
(out/'README.md').write_text("""# Physical command descriptions

DescribeCommandsV1 adds15 physical-item, equipment, container and Flask variants using authorized existing item views and fixed native targets. It preserves denied alternatives, whole-item command scalars, one-second ordinary handling, tactical interaction/second-Action requirements, and protected-specimen exposure obligations. Flask storage remains explicitly unavailable. Native execution, persistence and gameplay rules are unchanged.

Four new focused cases exercise generated Club pickup, complete focus handling, manufactured-vial stow/close/open/retrieve, Flask pickup/drop/handover, strict restore/retry and independent disclosure boundaries. Three affected existing catalog cases are rerun on the same final build. Earlier failures and source inventories are retained separately; no passes transfer. The exact missing apparatus-origin supplement has actual GPT concurrence in Part3, retained verbatim, and Codex concurrence. This is not final module acceptance.

Description implementation is55/145;90 remain, including four quantity variants needing explicit target/unit/bounds coupling. Positive tactical handling, all-profile/branch qualification, the separate Reinforcement126 mapping, final regression and five complete execution paths remain open. Unity integration remains deferred.
""",encoding='utf-8')
p=root/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(p);d['updated']='2026-12-01';item=next(x for x in d['items'] if x['id']=='descriptions-discovery-choices')
item['current']='Implemented55/145 description variants: two operators,23 tactical,15 exploration and15 physical item/container/vessel variants. Genuine generated Club/focus/vial/container/Flask handling and strict restore/retry checks pass. Player remains ProjectionUnavailable while selected composers are absent. Remaining90 variants include four inventory quantity variants requiring exact target-to-unit/bounds coupling; defender catalogs, remaining domains/choices and discovery remain missing implementation. Positive tactical handling and waiting-running-activity execution, all24-factory/branch coverage and final integrated qualification remain missing evidence. Separate ReinforcementAlreadyAttempted126 mapping identified by physical candidate diagnosis remains to implement under existing physical row36.'
d['validation'].append({'manifest':'evidence/2026-11-23-int05-admitted-command-surface/physical-catalog/MANIFEST.json','currentBuildCasesPassed':a['passed']+b['passed'],'package':'PASS','fullFinalQualification':'NOT_RUN'});write(p,d)
changed=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines()
new=['Laboratory/Model/ConnectedPhysicalCatalogV1.cs','Laboratory/Model/ConnectedPhysicalCatalogV1.cs.meta','Laboratory/Model/ConnectedPhysicalCatalogDiagnosticsV1.cs','Laboratory/Model/ConnectedPhysicalCatalogDiagnosticsV1.cs.meta','Tests/EditMode/AdmittedPhysicalCatalogCases.cs','Tests/EditMode/AdmittedPhysicalCatalogCases.cs.meta']
files=sorted(set(changed+['engine/com.decennium.foundation/'+x for x in new]+[x.relative_to(root).as_posix() for x in out.rglob('*') if x.is_file()]))
write(local/'exact-files.json',files)
print('Collected',len(files),'exact files;',len(compiled),'sources; focused total',a['passed']+b['passed'],'PASS; checkpoints',len(saves))
