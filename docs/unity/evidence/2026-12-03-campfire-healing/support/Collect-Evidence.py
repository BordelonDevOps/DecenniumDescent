import hashlib,json,pathlib,sys
from datetime import datetime,timezone
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-healing'
final=artifact/sys.argv[1]
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
def sha(p):return hashlib.sha256(data(p)).hexdigest()
def copy(p,d):
    d.parent.mkdir(parents=True,exist_ok=True)
    pathlib.Path('\\\\?\\'+str(d.resolve())).write_bytes(data(p))
for run in sorted(artifact.glob('run-*')):
    for p in run.rglob('*'):
        if p.is_file() and (p.name in {'results.json','started.json','cases.jsonl','legacy-save-byte-compatibility.json'}
            or p.name.endswith('.compile.log') or p.name.startswith('campfire-healing-') and p.suffix in {'.txt','.json'}):
            copy(p,evidence/'runs'/p.relative_to(artifact))
for run in sorted(artifact.glob('static-*')):copy(run/'results.json',evidence/'runs'/run.name/'results.json')
inputs=[]
for directory in sorted(artifact.glob('inputs-*')):
    inventory=json.loads(data(directory/'source-inventory.json'))
    copy(directory/'source-inventory.json',evidence/'inputs'/directory.name/'source-inventory.json')
    inputs.append({'directory':directory.name,'count':len(inventory['sources']),'archiveSha256':sha(directory/'compiler-inputs.zip')})
for p in artifact.iterdir():
    if p.is_file() and p.suffix in {'.py','.ps1'}:copy(p,evidence/'support'/p.name)
for name in ['TERMINAL_EVIDENCE.json','SOURCE_BINDING_VERIFICATION.json','INDEPENDENT_ROOT_INTEGRATION_REVIEW.json',
    'INDEPENDENT_EFFECTS_REVIEW.json','INDEPENDENT_CORE_REVIEW.json']:
    copy(artifact/name,evidence/name)
    if name.startswith('INDEPENDENT_'):
        def verify(value):
            if isinstance(value,dict):
                if 'path' in value and 'rawSha256' in value:assert sha(root/value['path'])==value['rawSha256'],value['path']
                for child in value.values():verify(child)
            elif isinstance(value,list):
                for child in value:verify(child)
        verify(json.loads(data(artifact/name)))
report=json.loads(data(final/'results.json'))
assert report['status']=='PASS'
for row in report['sourceHashes']:assert sha(root/'engine'/row['path'])==row['sha256'],row['path']
focused=sorted(final.glob('focused-*/results.json'))[-1]
compatibility=sorted(final.glob('compatibility-*/results.json'))[-1]
f=json.loads(data(focused));c=json.loads(data(compatibility))
assert f['status']=='PASS' and c['status']=='PASS'
def inventory(value):return {r['path'].replace('\\','/'):r['sha256'] for r in value['sourceHashes']}
assert inventory(report)==inventory(f)==inventory(c)
for executed in [f,c]:
    for row in executed['binaryHashes']:assert sha(final/row['path'])==row['sha256'],row['path']
assert not {x['Name'] for x in f['cases']} & {x['Name'] for x in c['cases']}
saves=[{'path':p.relative_to(artifact).as_posix(),'bytes':len(data(p)),'sha256':sha(p)} for p in sorted(final.rglob('*.ddsave'))]
paths={}
for kind in ['dying','stable']:
    group=[r for r in saves if r['path'].split('/')[-1].startswith('campfire-healing-'+kind+'-path-')]
    assert len(group)==5 and len({r['sha256'] for r in group})==1
    paths[kind]={'modes':5,'saves':group}
summary={'status':'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','baseCommit':'5ba741f7a20416004012f4b72d3caed50b66a65f',
    'build':final.name,'compilerInputs':len(report['sourceHashes']),'directCase':report['cases'],
    'focused':{'report':focused.relative_to(artifact).as_posix(),'passed':f['passed'],'total':f['testsDiscovered']},
    'compatibility':{'report':compatibility.relative_to(artifact).as_posix(),'passed':c['passed'],'total':c['testsDiscovered']},
    'directCaseIncludedInFocused':True,'completePaths':paths,'saveArtifacts':saves,
    'binaryHashes':[{'path':p.name,'bytes':len(data(p)),'sha256':sha(p)} for p in sorted(final.glob('*.dll'))],
    'compilerArchives':inputs,'legacySavedBytes':json.loads(data(final/'legacy-save-byte-compatibility.json'))['cases'],
    'limits':['TEST_ONLY fully exposed calibration; no final Campfire encounter/ambush/Unity/production/engine completion.',
        'Frightened/Poisoned/Corrupted/necrotic controls use explicitly arranged mechanical inputs; no genuine producer or supported campaign claim.',
        'Genuine poison preparation/cure cross-class witness remains required before full fight; no new Ground zone or Oath consumer.',
        'Actual floor cannot reach beyond30ft; single caster cannot pay another Rite with an extra same-turn Action.',
        'Prior1813 full regression not restarted; affected selection and actual old saves retained.'],
    'capturedUtc':datetime.now(timezone.utc).isoformat()}
(evidence/'QUALIFICATION_SUMMARY.json').write_text(json.dumps(summary,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'build':final.name,'inputs':len(report['sourceHashes']),'focused':f['passed'],'compatibility':c['passed'],'saveCount':len(saves)}))
