import hashlib
import json
import pathlib
import shutil
import subprocess
from datetime import datetime, timezone

root = pathlib.Path(__file__).resolve().parents[3]
engine = root / 'engine'
art = pathlib.Path(__file__).parent
build = art / 'run-20261203T231900490Z-0b8742b5'
focused = build / 'focused-20261203T232008005Z'
compat = build / 'compatibility-20261203T232008003Z'
static = art / 'static-20261203T232007301Z-dc23e728'
evidence = root / 'docs/unity/evidence/2026-12-03-campfire-source-roster'
evidence.mkdir(exist_ok=True)
def fs(path): return pathlib.Path('\\\\?\\' + str(path.resolve()))
def read(path): return json.loads(fs(path).read_text(encoding='utf-8-sig'))
def digest(path): return hashlib.sha256(fs(path).read_bytes()).hexdigest()
def copy(source,target): fs(target).write_bytes(fs(source).read_bytes())
build_report = read(build / 'results.json')
assert build_report['status'] == 'PASS' and build_report['coreCompilation'] == 'PASS'
for row in build_report['sourceHashes']:
    assert digest(engine / row['path']) == row['sha256'], row['path']
for directory, count in [(focused,5),(compat,10)]:
    report = read(directory / 'results.json')
    assert report['status'] == 'PASS' and report['passed'] == report['testsDiscovered'] == count
    assert sorted(report['sourceHashes'], key=lambda row:row['path']) == sorted(build_report['sourceHashes'], key=lambda row:row['path'])
assert read(static / 'results.json')['status'] == 'PASS'
assert read(build / 'legacy-save-byte-compatibility.json')['status'] == 'PASS'
assert read(art / 'SOURCE_BINDING_VERIFICATION.json')['status'] == 'PASS'
copies = {
    'CURRENT_BUILD.json':build/'results.json', 'FOCUSED_RESULTS.json':focused/'results.json',
    'FOCUSED_TERMINALS.jsonl':focused/'cases.jsonl', 'COMPATIBILITY_RESULTS.json':compat/'results.json',
    'COMPATIBILITY_TERMINALS.jsonl':compat/'cases.jsonl', 'STATIC_PACKAGE.json':static/'results.json',
    'LEGACY_SAVE_BYTE_COMPATIBILITY.json':build/'legacy-save-byte-compatibility.json',
    'SOURCE_BINDING_VERIFICATION.json':art/'SOURCE_BINDING_VERIFICATION.json',
    'INDEPENDENT_REVIEW.json':art/'independent-review.json',
    'FIVE_PATHS.txt':focused/'saves/campfire_source_real_reload_sniper_and_five_execution_paths_agree/campfire-source-five-paths.txt'
}
for name,path in copies.items(): copy(path,evidence/name)
for name in ['Freeze-Inputs.py','Check-Sources.py','Check-LegacySaves.ps1','Run-Focused.ps1','Collect-Evidence.py']:
    copy(art/name,evidence/name)
attempts=[]
for directory in sorted(art.glob('run-*')):
    path=directory/'results.json'
    if not path.exists(): continue
    report=read(path)
    if directory!=build:
        output=evidence/'retained-attempts'/directory.name
        fs(output).mkdir(parents=True,exist_ok=True)
        copy(path,output/'results.json')
        for nested in sorted(directory.glob('*/results.json')):
            sub=output/nested.parent.name;fs(sub).mkdir(exist_ok=True)
            copy(nested,sub/'results.json')
    attempts.append({'directory':str(directory.relative_to(engine)).replace('\\','/'),'status':report['status'],
        'passed':report['passed'],'testsDiscovered':report['testsDiscovered'],'error':report.get('error')})
inputs=[]
for directory in sorted(art.glob('inputs-*')):
    output=evidence/'retained-inputs'/directory.name;fs(output).mkdir(parents=True,exist_ok=True)
    copy(directory/'source-inventory.json',output/'source-inventory.json')
    inputs.append({'directory':str(directory.relative_to(engine)).replace('\\','/'),
        'archiveSha256':digest(directory/'compiler-inputs.zip')})
saves=[]
for i in range(5):
    path=focused/'saves/campfire_source_real_reload_sniper_and_five_execution_paths_agree'/('campfire-source-path-'+str(i)+'.ddsave')
    saves.append({'path':str(path.relative_to(engine)).replace('\\','/'),'bytes':fs(path).stat().st_size,'sha256':digest(path)})
assert len(saves)==5 and len({row['sha256'] for row in saves})==1
new=[]
for relative in ['Runtime/Core/CampfireGenesisRecords.cs','Runtime/Persistence/CampfireGenesisCodec.cs',
                 'Runtime/Persistence/CreatureActorCodec.cs','Laboratory/Model/CampfireSourceRosterContent.cs',
                 'Laboratory/Model/CampfireSourceScenario.cs','Tests/EditMode/CampfireSourceRosterCases.cs']:
    for suffix in ['', '.meta']: new.append('engine/com.decennium.foundation/'+relative+suffix)
changed=subprocess.check_output(['git','diff','--name-only'],cwd=root,text=True).splitlines()
assert all(path.startswith('engine/com.decennium.foundation/') for path in changed), changed
allowlist=sorted(set(changed+new))
summary={'schemaVersion':1,'status':'QUALIFIED_CANDIDATE_PENDING_ACTUAL_GPT_REVIEW','scope':'First source-built Campfire roster composition, not complete fight or Unity',
    'baselineCommit':subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip(),
    'compilerInputs':len(build_report['sourceHashes']),'buildCasePass':1,'focusedCases':5,'compatibilityCases':10,
    'fullRegression':'NOT REPEATED; accepted predecessor1813/1813 retained separately',
    'pathCommands':72,'completePaths':5,'continuedSaves':saves,'legacyActualSaveByteChecks':6,
    'sourceGitBindings':34,'binaries':[{'name':p.name,'sha256':digest(p),'bytes':p.stat().st_size} for p in sorted(build.glob('*.dll'))],
    'attempts':attempts,'retainedSourceInputs':inputs,'codeAndMetadataAllowlist':allowlist,
    'independentReview':'Source/report inspection only; no independent execution',
    'unityCompilation':'NOT RUN','playMode':'NOT RUN','playerBuild':'NOT RUN',
    'collectedUtc':datetime.now(timezone.utc).isoformat()}
(evidence/'QUALIFICATION_SUMMARY.json').write_text(json.dumps(summary,indent=2)+'\n',encoding='utf-8')
(art/'PUBLICATION_ALLOWLIST.json').write_text(json.dumps(allowlist,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'status':'PASS','compilerInputs':len(build_report['sourceHashes']),'codeAndMetadataFiles':len(allowlist),'evidence':str(evidence)}))
