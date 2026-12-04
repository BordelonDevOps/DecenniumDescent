import hashlib,json,pathlib,shutil,sys
from datetime import datetime,timezone
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-melee'
final=artifact/'run-20261204T003940873Z-85ac645e'
def data(p): return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
def copy(p,d):
    d.parent.mkdir(parents=True,exist_ok=True)
    pathlib.Path('\\\\?\\'+str(d.resolve())).write_bytes(data(p))
def sha(p): return hashlib.sha256(data(p)).hexdigest()
for run in sorted(artifact.glob('run-*')):
    for p in run.rglob('*'):
        if p.is_file() and (p.name in {'results.json','started.json','cases.jsonl','genesis-probe.json','COMMAND_STEP_LEVEL_DIAGNOSTIC.json','legacy-save-byte-compatibility.json','campfire-melee-five-paths.txt'} or p.name.endswith('.compile.log')):
            copy(p,evidence/'runs'/p.relative_to(artifact))
for run in sorted(artifact.glob('static-*')):
    copy(run/'results.json',evidence/'runs'/run.name/'results.json')
inputs=[]
for directory in sorted(artifact.glob('inputs-*')):
    inventory=json.loads(data(directory/'source-inventory.json'))
    copy(directory/'source-inventory.json',evidence/'inputs'/directory.name/'source-inventory.json')
    inputs.append({'directory':directory.name,'count':len(inventory['sources']),'archiveSha256':sha(directory/'compiler-inputs.zip')})
for p in artifact.iterdir():
    if p.is_file() and p.suffix in {'.py','.ps1'}: copy(p,evidence/'support'/p.name)
for name in ['TERMINAL_EVIDENCE.json','SOURCE_BINDING_VERIFICATION.json']:
    copy(artifact/name,evidence/name)
report=json.loads(data(final/'results.json'))
for row in report['sourceHashes']:
    assert sha(root/'engine'/row['path'])==row['sha256'],row['path']
focused=sorted(final.glob('focused-*/results.json'))[-1]
compatibility=sorted(final.glob('compatibility-*/results.json'))[-1]
f=json.loads(data(focused));c=json.loads(data(compatibility))
assert f['status']=='PASS' and c['status']=='PASS'
saves=[]
for p in sorted(final.rglob('*.ddsave')):
    saves.append({'path':p.relative_to(artifact).as_posix(),'bytes':len(data(p)),'sha256':sha(p)})
connected=[r for r in saves if r['path'].split('/')[-1].startswith('campfire-melee-path-')]
assert len(connected)==5 and len({r['sha256'] for r in connected})==1
summary={'status':'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','baseCommit':'680643d9e8406412dc54fd1c9a01c935bb46ce93',
 'build':final.name,'compilerInputs':len(report['sourceHashes']),'directCase':report['cases'],
 'focused':{'report':focused.relative_to(artifact).as_posix(),'passed':f['passed'],'total':f['testsDiscovered']},
 'compatibility':{'report':compatibility.relative_to(artifact).as_posix(),'passed':c['passed'],'total':c['testsDiscovered']},
 'distinctMeleeCases':f['testsDiscovered'],'directCaseIncludedInFocused':True,
 'completePaths':{'commands':49,'actualAttackers':10,'modes':5,'saves':connected},
 'saveArtifacts':saves,'binaryHashes':[{'path':p.name,'bytes':len(data(p)),'sha256':sha(p)} for p in sorted(final.glob('*.dll'))],
 'compilerArchives':inputs,'legacySavedBytes':json.loads(data(final/'legacy-save-byte-compatibility.json'))['cases'],
 'limits':['TEST_ONLY fully exposed calibration; inherited five-by-five floor with blocked cell (2,1). Not the final Campfire scene.',
 'No full-fight/encounter closure/initiative/ambush/Unity/production/engine-completion acceptance.',
 'No new Thief ranged/poison/Crippled producer or Oath spell consumer. Fixed armor remains worn.',
 'Full prior1813 regression not restarted; affected regression selection retained.'],
 'capturedUtc':datetime.now(timezone.utc).isoformat()}
(evidence/'QUALIFICATION_SUMMARY.json').write_text(json.dumps(summary,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'status':summary['status'],'inputs':len(report['sourceHashes']),'focused':f['passed'],'compatibility':c['passed'],'saveCount':len(saves),'path':str(evidence)}))
