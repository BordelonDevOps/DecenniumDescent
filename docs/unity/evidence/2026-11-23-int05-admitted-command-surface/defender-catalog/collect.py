from pathlib import Path
import json, hashlib, zipfile, difflib, shutil, subprocess, sys
root=Path.cwd(); local=root/'engine/artifacts/admitted-command-surface/defender-catalog'
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/defender-catalog'
candidate=sys.argv[1]
def read(p): return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d): p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'))
reports={'main':main,'focused':local/candidate/'focused/results.json','affected':local/candidate/'affected/results.json',
    'package':next((local/candidate/'package').glob('static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/(candidate+'-sources.json'));assert len(compiled)==609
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
for name in ['INDEPENDENT_REVIEW.json','observed-exits.json','freeze.py','collect.py','Diagnose.ps1','README.template.md','verify_commit.py']:
    shutil.copyfile(local/name,out/name)
runner=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/work-catalog/Run-SelectedCases.ps1'
shutil.copyfile(runner,out/runner.name)
for src in local.glob('candidate*-*origins.json'):shutil.copyfile(src,out/src.name)
for name in ['candidate01-genesis.json','INDEPENDENT_REVIEW_CANDIDATE03.json']:
    if (local/name).exists():shutil.copyfile(local/name,out/name)
shutil.copyfile(local/'predecessor-oa-check/results.json',out/'predecessor-oa-check-results.json')
earlier=[]
for inv in sorted(local.glob('candidate*-sources.json')):
    name=inv.name.split('-')[0];shutil.copyfile(inv,out/inv.name);retained=[]
    for report in sorted((local/name).rglob('results.json')):
        if report in reports.values():continue
        dest=name+'-'+'-'.join(report.relative_to(local/name).parts);shutil.copyfile(report,out/dest)
        d=read(report);retained.append({'path':dest,'status':d['status'],'passed':d.get('passed'),'failed':d.get('failed')})
    legacy=local/(name+'-focused/results.json')
    if legacy.exists():
        dest=name+'-focused-results.json';shutil.copyfile(legacy,out/dest);d=read(legacy)
        retained.append({'path':dest,'status':d['status'],'passed':d.get('passed'),'failed':d.get('failed')})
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
    for p in sorted((local/candidate/'focused').rglob('defender-catalog-*.ddsave')):
        name=p.relative_to(local/candidate).as_posix();z.writestr(name,p.read_bytes());saves.append({'path':name,'sha256':sha(p)})
assert len(saves)==6,len(saves)
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
baseline=subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()
passed=sum(data[k]['passed'] for k in ['main','focused','affected'])
assert passed==9
assert len({c['Name'] for k in ['main','focused','affected'] for c in data[k]['cases']})==9
readme=(local/'README.template.md').read_text().replace('{passed}',str(passed)).replace('{candidate}',candidate)
(out/'README.md').write_text(readme,encoding='utf-8')
backlog=root/'docs/unity/INT05_CURRENT_BACKLOG.json';b=read(backlog);b['updated']='2026-12-01'
item=next(i for i in b['items'] if i['id']=='descriptions-discovery-choices')
item['current']=('Implemented145/145 registered description variants, including the trusted presence.later-defender route. '
    'Player, session and trusted defender descriptions retain the fixed source-bound parameter recipes; this is implementation coverage, not all-profile qualification. '
    'The current609-source defender candidate passes nine distinct selected cases and package validation. Six authentic saves cover automatic controller continuation, '
    'generated Presence after actual recharge and Sanctuary forgo/retarget with strict restore and exact retries. Wider defender grants cannot expand observation; '
    'movement costs dependent on private conditions and out-of-turn coordinate examples are withheld. Exact protected refusal mappings preserve stage/eligibility/feasibility redaction. '
    'Affected testing exposed existing pending work diagnostic gaps and reproduced the same failure on predecessor851cd607-source DLLs. Exact research1036/manufacturing450 '
    'mappings now use the already agreed actual-owning-seat pending decision predicate; manufacturing450 was a genuine baseline guard omitted by the exact-origin index. '
    'Prior607/603/600-source magic, management and work evidence remains pinned to its own builds. '
    'Discovery/pending-choice APIs, subject-dependent diagnostic coverage, deterministic native commit feasibility, all24-profile/branch/purity/performance qualification remain open. '
    'Retain research/mining-payload InvalidResult feasibility, genuine AwaitingCheck/Masterwork, tactical cache, positive stabilization/Guidance/ConsumeDecay, counted-lot/tactical handling, '
    'waiting-running-activity, generic-harvest and exact SharedHavenMeal251/SharedPortableEquipment164/SharedReinforcement126 diagnostic gaps. '
    'Detailed results/console, final frozen full regression/five paths and actual final GPT/Codex INT-05 acceptance remain open.')
entry={'manifest':str(out.relative_to(root/'docs/unity')/'MANIFEST.json').replace('\\','/'),
    'currentBuildCasesPassed':passed,'package':'PASS','fullFinalQualification':'NOT_RUN'}
assert not any(v.get('manifest')==entry['manifest'] for v in b['validation'])
b['validation'].append(entry);write(backlog,b)
files=[{'path':p.relative_to(root).as_posix(),'sha256':sha(p)} for p in sorted(out.rglob('*')) if p.is_file() and p.name!='MANIFEST.json']
manifest={'module':'INT-05','status':'IMPLEMENTED_INCREMENT_FINAL_ACCEPTANCE_OPEN','baseline':baseline,'finalCandidate':candidate,
    'variants':1,'descriptionCount':145,'remainingDescriptions':0,'compiledSourceCount':len(compiled),'sourceInventory':candidate+'-sources.json',
    'build':main.parent.relative_to(root).as_posix(),'assemblies':assemblies,
    'checks':{k:{'status':v['status'],'passed':v.get('passed'),'failed':v.get('failed')} for k,v in data.items()},
    'earlierCandidates':earlier,'saves':saves,'files':files,
    'limits':['Increment only; final INT-05 acceptance open.','Full final regression/five paths and profile/performance qualification not run.',
        'No next module, Unity integration or source promotion.']}
write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines()
new=[p.relative_to(root).as_posix() for p in out.rglob('*') if p.is_file()]
new+=['engine/com.decennium.foundation/'+p+suffix for p in [
    'Laboratory/Model/ConnectedDefenderCatalogV1.cs','Tests/EditMode/AdmittedDefenderCatalogCases.cs'] for suffix in ['', '.meta']]
exact=sorted(set(tracked+new));write(local/'exact-files.json',exact)
(local/'stage-paths.nul').write_bytes(b'\0'.join(p.encode() for p in exact)+b'\0')
print(json.dumps({'files':len(exact),'passed':passed,'sources':len(compiled),'saves':len(saves)}))
