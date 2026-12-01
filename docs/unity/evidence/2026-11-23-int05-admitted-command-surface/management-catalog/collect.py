from pathlib import Path
import json, hashlib, zipfile, difflib, shutil, subprocess, sys
root=Path.cwd(); local=root/'engine/artifacts/admitted-command-surface/management-catalog'
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/management-catalog'
candidate=sys.argv[1]
def read(p): return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d): p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'))
reports={'main':main,'focused':local/candidate/'focused/results.json','affected':local/candidate/'affected/results.json',
    'package':next((local/candidate/'package').glob('static-*/results.json'))}
data={k:read(v) for k,v in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/(candidate+'-sources.json'));assert len(compiled)==603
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
for name in ['INDEPENDENT_REVIEW.json','observed-exits.json','freeze.py','collect.py','Diagnose.ps1','collection-attempt01.json']:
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
    for p in sorted((main.parent/'saves').glob('management-*.ddsave')):
        z.writestr(p.name,p.read_bytes());saves.append({'path':p.name,'sha256':sha(p)})
assert len(saves)==14
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
baseline=subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip()
passed=sum(data[k]['passed'] for k in ['main','focused','affected'])
readme='''# INT-05 management command descriptions

Nine fixed variants describe appraisal, sale, meal purchase, billing, episode close, charter planning, assent, admission and direct observation through existing handlers. Current terms permission is separate from service identity and actual inventory disclosure. Sale work is one shared 1800-second interval; quote7/3 copper differs from final2 coins. Meal reservations precede conditional1-second delivery; purchase is acquisition, not intake. Charter food and two distinct water supplies are planned/nonexclusive, never reservations or guaranteed readiness.

The generated nine requests execute in a genuine90-command route with14 strict-restored checkpoints, byte-equal independent continuation and exact retries. Exact approved diagnostic origins retain independent report/receipt permissions. Known service/report identities do not publish desk or staging coordinates. No native gameplay handler, save schema or command serialization changes.

Candidate01 failed compilation on two new test-helper mistakes. Candidate02 compiled and executed the nine commands and14 restores, then failed its missing-diagnostic assertion. Its raw collector incorrectly reported Core inventory rejection for sale/meal; a separately retained corrected collector applies the actual transaction grant and identifies27 exact native origins. Candidate03 adds these mappings, meal reservations and stronger public/protected diagnostic assertions; its main and focused tests passed, while affected checks retained5 PASS/1 FAIL from an obsolete assertion that every Player catalog must remain incomplete. Candidate04 corrects that assertion in the combat, physical and exploration test helpers: complete selected profiles return Available, and profiles selecting unfinished magic/advancement remain ProjectionUnavailable. Reports and source reverse patches preserve every build; no passes transfer.

'''
readme+=f'Current frozen build:603 C# sources; {passed} selected cases PASS plus package validation. Details are in MANIFEST.json.\n\n'
readme+='Descriptions are125/145, with20 magic variants remaining. This is an implementation increment, not final INT-05 acceptance. Defender catalogs, discovery/choices, execution results/console, deterministic feasibility, genuine producer/branch/profile/performance gaps, final regression/five paths and actual final GPT/Codex acceptance remain open. Prior accepted modules remain intact; no successor or Unity integration.\n'
(out/'README.md').write_text(readme,encoding='utf-8')
backlog=root/'docs/unity/INT05_CURRENT_BACKLOG.json';b=read(backlog);b['updated']='2026-12-01'
item=next(i for i in b['items'] if i['id']=='descriptions-discovery-choices')
item['current']=item['current'].replace('Implemented116/145 description variants: the prior90 plus26 filling/mining/research/manufacturing variants.',
    'Implemented125/145 description variants: the prior116 plus9 management/service/charter variants. The nine generated commands execute through a genuine90-command route with14 restore checkpoints and exact retries; terms, quotes, reservations, conditional delivery and planned/nonexclusive supply remain distinct. Exact public diagnostics require current independent permission and actual receipt joins; service names do not publish station geometry.')
item['current']=item['current'].replace('Remaining29 variants (management9 and magic20)','Remaining20 magic variants')
item['current']=item['current'].replace('Five new and four affected cases plus package validation pass against the current600-source build.',
    f'The current603-source management build passes {passed} selected cases plus package validation; prior work evidence remains scoped to its earlier600-source build.')
item['current']=item['current'].replace('Player remains ProjectionUnavailable while selected composers are absent.', 'Selected profiles with every family described now return Available; profiles selecting remaining magic/advancement composers still return ProjectionUnavailable.')
b['validation'].append({'manifest':str(out.relative_to(root/'docs/unity')/'MANIFEST.json').replace('\\','/'),
    'currentBuildCasesPassed':passed,'package':'PASS','fullFinalQualification':'NOT_RUN'})
write(backlog,b)
files=[{'path':p.relative_to(root).as_posix(),'sha256':sha(p)} for p in sorted(out.rglob('*')) if p.is_file() and p.name!='MANIFEST.json']
manifest={'module':'INT-05','status':'IMPLEMENTED_INCREMENT_FINAL_ACCEPTANCE_OPEN','baseline':baseline,'finalCandidate':candidate,
    'variants':9,'descriptionCount':125,'remainingDescriptions':20,'compiledSourceCount':len(compiled),'sourceInventory':candidate+'-sources.json',
    'build':main.parent.relative_to(root).as_posix(),'assemblies':assemblies,
    'checks':{k:{'status':v['status'],'passed':v.get('passed'),'failed':v.get('failed')} for k,v in data.items()},
    'earlierCandidates':earlier,'saves':saves,'files':files,
    'limits':['Increment only; final INT-05 acceptance open.','Full final regression/five paths and profile/performance qualification not run.',
        'No next module, Unity integration or source promotion.']}
write(out/'MANIFEST.json',manifest)
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines()
new=[p.relative_to(root).as_posix() for p in out.rglob('*') if p.is_file()]
new+=['engine/com.decennium.foundation/'+p for p in ['Laboratory/Model/ConnectedManagementCatalogV1.cs','Laboratory/Model/ConnectedManagementCatalogV1.cs.meta',
    'Laboratory/Model/ConnectedManagementCatalogDiagnosticsV1.cs','Laboratory/Model/ConnectedManagementCatalogDiagnosticsV1.cs.meta',
    'Tests/EditMode/AdmittedManagementCatalogCases.cs','Tests/EditMode/AdmittedManagementCatalogCases.cs.meta']]
exact=sorted(set(tracked+new));write(local/'exact-files.json',exact)
(local/'stage-paths.nul').write_bytes(b'\0'.join(p.encode() for p in exact)+b'\0')
print(json.dumps({'files':len(exact),'passed':passed,'sources':len(compiled),'saves':len(saves)}))
