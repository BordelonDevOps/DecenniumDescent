from pathlib import Path
import json, hashlib, zipfile, difflib, shutil, subprocess, sys
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/discovery-choices';candidate=sys.argv[1]
out=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/discovery-choices'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,d):p.write_text(json.dumps(d,indent=2)+'\n',encoding='utf-8')
main=next((local/candidate).glob('run-*/results.json'))
reports={'main':main,'focused':local/candidate/'focused/results.json','affected':local/candidate/'affected/results.json',
    'package':next((local/candidate/'package').glob('static-*/results.json'))}
data={k:read(p) for k,p in reports.items()};assert all(d['status']=='PASS' for d in data.values())
compiled=read(local/(candidate+'-sources.json'));assert len(compiled)==612
for row in compiled:assert sha(root/row['path'])==row['sha256'],row['path']
assert len(data['main']['sourceHashes'])==len(compiled)
for row in data['main']['sourceHashes']:assert sha(root/'engine'/row['path'])==row['sha256']
assemblies=[{'path':p.name,'sha256':sha(p)} for p in sorted(main.parent.glob('*.dll'))];assert len(assemblies)==4
for key in ['focused','affected']:
    assert data[key]['sourceHashes']==data['main']['sourceHashes']
    for row in data[key]['assemblyHashes']:assert sha(main.parent/row['name'])==row['sha256']
cases=[c for key in ['main','focused','affected'] for c in data[key]['cases']]
assert len(cases)==9 and len({c['Name'] for c in cases})==9 and all(c['Passed'] for c in cases)
review=read(local/'INDEPENDENT_REVIEW.json')
for group in ['sourcePins','dependencyPins','contractPins','inputPins']:
    for row in review[group]:assert sha(root/row['path'])==row['sha256'],row['path']
assert not out.exists(),'Delivery packet already exists; do not overwrite committed evidence.'
out.mkdir(parents=True)
shutil.copyfile(local/(candidate+'-sources.json'),out/'FINAL_SOURCES.json')
for name in ['INDEPENDENT_REVIEW.json','observed-exits.json','freeze.py','collect.py','verify_commit.py','README.md','Diagnose-DefenderOpportunity.ps1','candidate01-defender-opportunity-diagnostic.json']:
    shutil.copyfile(local/name,out/name)
for p in local.glob('INDEPENDENT_REVIEW_CANDIDATE*.json'):shutil.copyfile(p,out/p.name)
runner=root/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/work-catalog/Run-SelectedCases.ps1'
shutil.copyfile(runner,out/runner.name)
# Raw reports retain their complete original bytes and repeated source inventories,
# compressed together rather than publishing duplicate long JSON tables separately.
raw=[];earlier=[]
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as z:
    for inv in sorted(local.glob('candidate*-sources.json')):
        name=inv.name.split('-')[0];files=[inv]+sorted((local/name).rglob('results.json'))
        for p in files:
            rel=p.relative_to(local).as_posix();z.writestr(rel,p.read_bytes());raw.append({'path':rel,'sha256':sha(p)})
        with zipfile.ZipFile(local/(name+'-sources.zip')) as sources:
            patch=[]
            for path in sorted(set(sources.namelist())|{r['path'] for r in compiled}):
                final=(root/path).read_bytes().decode().splitlines(keepends=True) if (root/path).exists() else []
                prior=sources.read(path).decode().splitlines(keepends=True) if path in sources.namelist() else []
                if final!=prior:patch.extend(difflib.unified_diff(final,prior,fromfile='a/'+path,tofile='b/'+path))
            content=''.join(patch).encode();rel=name+'-source-reverse.patch';z.writestr(rel,content)
            raw.append({'path':rel,'sha256':hashlib.sha256(content).hexdigest()})
        earlier.append({'candidate':name,'sourceZipSha256':sha(local/(name+'-sources.zip'))})
write(out/'RAW_EVIDENCE.MEMBERS.json',raw)
saves=[]
with zipfile.ZipFile(out/'CONNECTED_SAVES.zip','w',zipfile.ZIP_DEFLATED) as z:
    for p in sorted((local/candidate).rglob('choices-*.ddsave')):
        rel=p.relative_to(local/candidate).as_posix();z.writestr(rel,p.read_bytes());saves.append({'path':rel,'sha256':sha(p)})
assert len(saves)==15,len(saves)
write(out/'CONNECTED_SAVES.MEMBERS.json',saves)
backlog=root/'docs/unity/INT05_CURRENT_BACKLOG.json';b=read(backlog);b['updated']='2026-12-01'
item=next(i for i in b['items'] if i['id']=='descriptions-discovery-choices')
item['current']=item['current'].replace('Discovery/pending-choice APIs, subject-dependent diagnostic coverage,',
    'Discovery/pending-choice APIs are implemented on existing descriptions and pure assessments. Subject-dependent diagnostic coverage,')
item['current']+=' Current612-source discovery/choices delivery passes nine selected cases plus package validation. Discovery preserves denied candidates, constrained domains, first canonical command/assessment and all recipe associations. Actual owned Sanctuary/knockout/current Opportunity/Press/quality choices retain native priority; recovery is a distinct context with actual offer identity and point-target alternatives. Embedded operation elections have no fabricated pending identity. Genuine player and trusted-defender response routes, quality and recovery execute with fifteen retained saves/checkpoints, strict restore and exact retries. This is bounded validation, not all-profile/purity/performance or final module qualification. Empty-response/coexisting-lane/duplicate-recipe synthetic control coverage is not claimed by these nine cases.'
entry={'manifest':(out.relative_to(root/'docs/unity')/'MANIFEST.json').as_posix(),'currentBuildCasesPassed':9,'package':'PASS','fullFinalQualification':'NOT_RUN'}
assert not any(x.get('manifest')==entry['manifest'] for x in b['validation']);b['validation'].append(entry);write(backlog,b)
files=[{'path':p.relative_to(root).as_posix(),'sha256':sha(p)} for p in sorted(out.rglob('*')) if p.is_file()]
manifest={'module':'INT-05','status':'IMPLEMENTED_INCREMENT_FINAL_ACCEPTANCE_OPEN','baseline':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),
    'finalCandidate':candidate,'compiledSourceCount':612,'sourceInventory':'FINAL_SOURCES.json','build':main.parent.relative_to(root).as_posix(),
    'assemblies':assemblies,'checks':{k:{'status':v['status'],'passed':v.get('passed'),'failed':v.get('failed'),
        'rawReport':reports[k].relative_to(local).as_posix(),'rawReportSha256':sha(reports[k])} for k,v in data.items()},
    'cases':cases,'earlierCandidates':earlier,'saves':saves,'files':files,
    'limits':['No final INT-05 acceptance.','No full frozen regression/five paths/profile/performance qualification.',
        'Source/API/runtime scope unchanged; no successor, Unity, storage cleanup or source promotion.']}
write(out/'MANIFEST.json',manifest)
new=[p.relative_to(root).as_posix() for p in out.rglob('*') if p.is_file()]
new+=['engine/com.decennium.foundation/'+p+s for p in ['Laboratory/Model/ExpeditionDiscoveryV1.cs','Laboratory/Model/ConnectedDiscoveryV1.cs','Tests/EditMode/AdmittedDiscoveryCases.cs'] for s in ['', '.meta']]
tracked=subprocess.check_output(['git','diff','--name-only'],text=True).splitlines();exact=sorted(set(new+tracked))
write(local/'exact-files.json',exact);(local/'stage-paths.nul').write_bytes(b'\0'.join(p.encode() for p in exact)+b'\0')
print(json.dumps({'files':len(exact),'passed':9,'sources':612,'saves':len(saves),'rawEvidenceBytes':(out/'RAW_EVIDENCE.zip').stat().st_size}))
