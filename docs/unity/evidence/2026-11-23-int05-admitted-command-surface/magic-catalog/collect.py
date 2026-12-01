from pathlib import Path
import json, hashlib, zipfile, difflib, shutil, subprocess, sys
root=Path.cwd(); local=root/'engine/artifacts/admitted-command-surface/magic-catalog'
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/magic-catalog'
candidate=sys.argv[1]
def read(p): return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d): p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'))
reports={'main':main,'focused':local/candidate/'focused/results.json','affected':local/candidate/'affected/results.json',
    'package':next((local/candidate/'package').glob('static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/(candidate+'-sources.json'));assert len(compiled)==607
for row in compiled: assert sha(root/row['path'])==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==len(compiled)
for row in data['main']['sourceHashes']: assert sha(root/'engine'/row['path'])==row['sha256']
assemblies=[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))];assert len(assemblies)==4
for group in ['focused','affected']:
    assert data[group]['sourceHashes']==data['main']['sourceHashes']
    for row in data[group]['assemblyHashes']:assert sha(main.parent/row['name'])==row['sha256']
review=read(local/'INDEPENDENT_REVIEW.json')
for group in ['sourcePins','dependencyPins','contractPins','inputPins']:
    for row in review[group]:assert sha(root/row['path'])==row['sha256'],row['path']
out.mkdir(parents=True,exist_ok=True)
for key,src in reports.items():shutil.copyfile(src,out/(key+'-results.json'))
for name in ['INDEPENDENT_REVIEW.json','observed-exits.json','freeze.py','collect.py','Diagnose.ps1','Diagnose-Objective.ps1','README.template.md','verify_commit.py']:
    shutil.copyfile(local/name,out/name)
runner=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/work-catalog/Run-SelectedCases.ps1'
shutil.copyfile(runner,out/runner.name)
earlier=[]
for inv in sorted(local.glob('candidate*-sources.json')):
    name=inv.name.split('-')[0];shutil.copyfile(inv,out/inv.name);retained=[]
    for report in sorted((local/name).rglob('results.json')):
        if report in reports.values():continue
        dest=name+'-'+'-'.join(report.relative_to(local/name).parts);shutil.copyfile(report,out/dest)
        d=read(report);retained.append({'path':dest,'status':d['status'],'passed':d.get('passed'),'failed':d.get('failed')})
    with zipfile.ZipFile(local/(name+'-sources.zip')) as z:
        patch=[]
        for path in sorted(set(z.namelist())|{x['path'] for x in compiled}):
            current=(root/path).read_bytes().decode().splitlines(keepends=True) if (root/path).exists() else []
            previous=z.read(path).decode().splitlines(keepends=True) if path in z.namelist() else []
            if current!=previous:patch.extend(difflib.unified_diff(current,previous,fromfile='a/'+path,tofile='b/'+path))
        (out/(name+'-source-reverse.patch')).write_bytes(''.join(patch).encode())
    earlier.append({'candidate':name,'sourceZipSha256':sha(local/(name+'-sources.zip')),'reports':retained})
    for src in (local/name).glob('*diagnostic*.json'):shutil.copyfile(src,out/(name+'-'+src.name))
    for src in (local/name).rglob('unmapped-management-origins.txt'):
        shutil.copyfile(src,out/(name+'-unmapped-management-origins.txt'))
saves=[]
with zipfile.ZipFile(out/'CONNECTED_SAVES.zip','w',zipfile.ZIP_DEFLATED) as z:
    for p in sorted((local/candidate/'focused').rglob('magic-*.ddsave')):
        name=p.relative_to(local/candidate).as_posix();z.writestr(name,p.read_bytes());saves.append({'path':name,'sha256':sha(p)})
assert len(saves)==10,len(saves)
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
baseline=subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()
passed=sum(data[k]['passed'] for k in ['main','focused','affected'])
readme=(local/'README.template.md').read_text().replace('{passed}',str(passed)).replace('{candidate}',candidate)
(out/'README.md').write_text(readme,encoding='utf-8')
backlog=root/'docs/unity/INT05_CURRENT_BACKLOG.json';b=read(backlog);b['updated']='2026-12-01'
item=next(i for i in b['items'] if i['id']=='descriptions-discovery-choices')
item['current']=('Implemented144/145 registered description variants: the prior125 plus19 magic/advancement variants. '
    'The earlier remaining20 magic classification was wrong: fixed contracts contain19 magic/advancement variants and one separate presence.later-defender variant. '
    'All selected Player families now have descriptions. Exact earned advancement constructors, current recipient/opaque-aura domains, seven-spell denial controls, '
    'Int64 Action/RP/Conviction costs and independent effect durations/concentration/zone radius are preserved. Null Rite payload remains distinct from explicit None; '
    'Invocation enumerates eleven controlled two-party subset/cure tuples without private life/condition filtering or per-recipient payment. '
    'Generated Cleric2/Bishop3 advancement, Guidance/Detect/Focus/free-End/Ground and Invocation/Consecrate execute through genuine public routes with ten retained saves, '
    'strict restore, exact retries and independent generated utility replay. Current607-source candidate passes '+str(passed)+' selected cases plus package validation; '
    'prior management/work evidence stays pinned to its own603/600-source builds. '
    'Remaining later-defender variant/trusted catalogs, discovery/pending choices and final all-profile qualification remain open. '
    'Research/mining-payload deterministic commit feasibility remains open at native candidate validation. '
    'Existing genuine AwaitingCheck/Masterwork, tactical cache, positive stabilization/Guidance/ConsumeDecay, counted-lot/tactical handling, waiting-running-activity '
    'and generic-harvest gaps remain. Exact postobjective revision216 probe additionally retains unresolved existing SharedHavenMeal251 handling, SharedPortableEquipment164 '
    'club pickup and SharedReinforcement126 diagnostics; these are not closed by magic-only tests. '
    'Results/console, final frozen full regression/five paths and actual final GPT/Codex INT-05 acceptance remain open.')
entry={'manifest':str(out.relative_to(root/'docs/unity')/'MANIFEST.json').replace('\\','/'),
    'currentBuildCasesPassed':passed,'package':'PASS','fullFinalQualification':'NOT_RUN'}
assert not any(v.get('manifest')==entry['manifest'] for v in b['validation'])
b['validation'].append(entry);write(backlog,b)
files=[{'path':p.relative_to(root).as_posix(),'sha256':sha(p)} for p in sorted(out.rglob('*')) if p.is_file() and p.name!='MANIFEST.json']
manifest={'module':'INT-05','status':'IMPLEMENTED_INCREMENT_FINAL_ACCEPTANCE_OPEN','baseline':baseline,'finalCandidate':candidate,
    'variants':19,'descriptionCount':144,'remainingDescriptions':1,'compiledSourceCount':len(compiled),'sourceInventory':candidate+'-sources.json',
    'build':main.parent.relative_to(root).as_posix(),'assemblies':assemblies,
    'checks':{k:{'status':v['status'],'passed':v.get('passed'),'failed':v.get('failed')} for k,v in data.items()},
    'earlierCandidates':earlier,'saves':saves,'files':files,
    'limits':['Increment only; final INT-05 acceptance open.','Full final regression/five paths and profile/performance qualification not run.',
        'No next module, Unity integration or source promotion.']}
write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines()
new=[p.relative_to(root).as_posix() for p in out.rglob('*') if p.is_file()]
new+=['engine/com.decennium.foundation/'+p+suffix for p in [
    'Laboratory/Model/ConnectedMagicCatalogV1.cs','Laboratory/Model/ConnectedAdvancementCatalogV1.cs',
    'Laboratory/Model/ConnectedMagicCatalogDiagnosticsV1.cs','Tests/EditMode/AdmittedMagicCatalogCases.cs'] for suffix in ['', '.meta']]
exact=sorted(set(tracked+new));write(local/'exact-files.json',exact)
(local/'stage-paths.nul').write_bytes(b'\0'.join(p.encode() for p in exact)+b'\0')
print(json.dumps({'files':len(exact),'passed':passed,'sources':len(compiled),'saves':len(saves)}))
