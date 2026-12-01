from pathlib import Path
import json,hashlib,zipfile,difflib,shutil,subprocess,sys
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/quantity-catalog';candidate=sys.argv[1]
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/quantity-catalog'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'));focused=local/candidate/'focused/results.json';package=next((local/candidate/'package').glob('static-*/results.json'))
a,b,c=map(read,[main,focused,package]);assert a['status']==b['status']==c['status']=='PASS'
compiled=read(local/(candidate+'-sources.json'))
for x in compiled:assert sha(root/x['path'])==x['sha256'],x['path']
assert len(a['sourceHashes'])==len(compiled)==592
for x in a['sourceHashes']:assert sha(root/'engine'/x['path'])==x['sha256']
for x in b['assemblyHashes']:assert sha(main.parent/x['name'])==x['sha256']
assert b['sourceHashes']==a['sourceHashes']
out.mkdir(parents=True,exist_ok=True)
for src,name in [(main,'main-results.json'),(focused,'focused-results.json'),(package,'package-results.json')]:shutil.copyfile(src,out/name)
for name in ['review.json','review-before-corrections.json','GPT_SCOPE_ACK_RAW.txt','GPT_EXACT_ORIGIN_RAW.txt','EXACT_ORIGIN_SUPPLEMENT.json','observed-exits.json','Diagnose.ps1','Diagnose-Expanded.ps1','Diagnose-Candidate03.ps1','freeze.py','collect.py']:
 if (local/name).exists():shutil.copyfile(local/name,out/name)
runner=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/exploration-catalog/Run-SelectedCases.ps1';shutil.copyfile(runner,out/runner.name)
for stage in ['candidate02','candidate03']:
 for src in (local/stage).glob('origin-diagnostics*.json'):shutil.copyfile(src,out/(stage+'-'+src.name))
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
for name in ['cache-managed-complete.ddsave','food-complete.ddsave','water-complete.ddsave','rational-portion.ddsave']:
 matches=list((local/candidate).rglob(name));assert len(matches)==1,(name,matches)
 path=matches[0];dest=out/name;shutil.copyfile(path,dest);saves.append({'path':dest.name,'sha256':sha(dest)})
variants=['cache.ration-pickup','inventory.portion-nutrition','inventory.portion-counted','inventory.portion-generic-harvest-mass','intake.food','intake.water','intake.interrupt']
limits=['Positive counted-lot execution and all24-factory/branch qualification remain open; generic-harvest mass is explicitly HostRouteNotEstablished, without invented targets.','Positive tactical handling, waiting-running-activity execution and the separate ReinforcementAlreadyAttempted126 mapping remain open.','Player remains ProjectionUnavailable while selected composers are missing. Final regression, five complete paths, actual final GPT module acceptance and Codex concurrence remain open.','These focused checks are not exhaustive privacy/purity proof or full module qualification.']
write(out/'MANIFEST.json',{'module':'INT-05','scope':'Seven target-bound inventory quantity/intake descriptions across4 kinds','baseCommit':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),'candidate':candidate,'variants':variants,'compiledSources':len(compiled),'implementedDescriptionVariants':62,'remainingDescriptionVariants':83,'mainPassed':a['passed'],'focusedPassed':b['passed'],'package':'PASS','assemblyHashes':b['assemblyHashes'],'reviewSha256':sha(out/'review.json'),'reviewTestsExecuted':False,'newCheckpoints':saves,'candidates':earlier,'limits':limits,'moduleAcceptance':'OPEN','unity':'NOT_RUN','production':'NOT_PROMOTED'})
(out/'README.md').write_text("""# Inventory quantity and intake descriptions

DescribeCommandsV1 adds seven cache pickup, portioning, food/water intake and interruption variants. Every disclosed amount is bound to its actual public target and exact approved source unit. Unapproved quantity metadata is explicitly withheld without removing an independently public target. Existing Purify discovery supplies different linked identities only through its actual controlled caster and host filters; quantity disclosure still requires its own visible item/lot witness.

Cache pickup retains ordinary one-second or tactical interaction costs. Portioning and intake commands take no immediate time. Intake describes its exact future stock/labor reservation at900 seconds per pound or60 per pint; actual shared time governs consumption. Unrepresentable duration totals retain an exact rate expression; unrepresentable half examples are explicitly recorded. Interruption preserves consumed credit, releases untouched stock and cancels future work. The generic-harvest route is HostRouteNotEstablished, not a fabricated native prohibition.

Five focused cases cover genuine cache acquisition through measured intake, meal portioning/partial consumption/interruption/restart, carried purified-water consumption, large rational boundaries, independently disclosed domains and protected denials. Strict restore, exact retries, stock conservation and continued play are checked. Four affected existing catalog cases share the same final DLLs. Earlier compilation/test failures retain their own source identities and reports. Actual GPT concurrence for the three exact contamination origin/operation pairs is retained verbatim; it is not module acceptance.

Description implementation is62/145;83 remain. Positive counted/tactical handling and all-profile coverage remain open, together with discovery/choices/results/console and final frozen qualification. No successor module, Unity integration or production promotion.
""",encoding='utf-8')
p=root/'docs/unity/INT05_CURRENT_BACKLOG.json';d=read(p);d['updated']='2026-12-01';item=next(x for x in d['items'] if x['id']=='descriptions-discovery-choices')
item['current']='Implemented62/145 description variants: two operators,23 tactical,15 exploration,15 physical item/container/vessel and7 inventory quantity/intake variants. Exact target/unit/bounds coupling, source-qualified withheld metadata and rational duration limits are implemented. Genuine generated cache acquisition/portion/intake, meal interruption/restart and carried-water completion pass strict restore/retry and resource-conservation checks. Player remains ProjectionUnavailable while selected composers are absent. Remaining83 variants, defender catalogs, remaining domains/choices and discovery remain missing implementation. Positive counted-lot and tactical handling, waiting-running-activity execution, all24-factory/branch coverage and final integrated qualification remain missing evidence. Generic-harvest host route remains explicitly unestablished. Separate ReinforcementAlreadyAttempted126 mapping remains to implement under existing physical row36.'
entry={'manifest':'evidence/2026-11-23-int05-admitted-command-surface/quantity-catalog/MANIFEST.json','currentBuildCasesPassed':a['passed']+b['passed'],'package':'PASS','fullFinalQualification':'NOT_RUN'}
d['validation']=[v for v in d['validation'] if v.get('manifest')!=entry['manifest']]+[entry]
supplement={'path':'evidence/2026-11-23-int05-admitted-command-surface/quantity-catalog/EXACT_ORIGIN_SUPPLEMENT.json','scope':'SpellCastingProfile original35/StartIntake and37/PortionInventory+HandleInventory protected diagnostics only; actual GPT and Codex concurrence; no module acceptance.'}
if supplement not in d['contractSupplements']:d['contractSupplements'].append(supplement)
write(p,d)
changed=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines()
new=['Laboratory/Model/ConnectedQuantityCatalogV1.cs','Laboratory/Model/ConnectedQuantityCatalogV1.cs.meta','Tests/EditMode/AdmittedQuantityCatalogCases.cs','Tests/EditMode/AdmittedQuantityCatalogCases.cs.meta']
files=sorted(set(changed+['engine/com.decennium.foundation/'+x for x in new]+[x.relative_to(root).as_posix() for x in out.rglob('*') if x.is_file()]))
write(local/'exact-files.json',files)
print('Collected',len(files),'exact files;',len(compiled),'sources; focused total',a['passed']+b['passed'],'PASS; checkpoints',len(saves))
