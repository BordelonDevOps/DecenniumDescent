import hashlib,json,pathlib,sys
from datetime import datetime,timezone
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-invocation'
def tree(base,pattern='*'):
    extended=pathlib.Path('\\\\?\\'+str(base.resolve()))
    for path in extended.rglob(pattern):yield base/path.relative_to(extended)

final=artifact/sys.argv[1]
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
def sha(p):return hashlib.sha256(data(p)).hexdigest()
def copy(p,d):
    d=pathlib.Path('\\\\?\\'+str(d.resolve()))
    d.parent.mkdir(parents=True,exist_ok=True)
    d.write_bytes(data(p))
for run in sorted(artifact.glob('run-*')):
    for p in tree(run):
        if pathlib.Path('\\\\?\\'+str(p.resolve())).is_file() and (p.name in {'results.json','started.json','cases.jsonl','legacy-save-byte-compatibility.json'}
            or p.name.endswith('.compile.log') or p.name.startswith('campfire-invocation-') and p.suffix in {'.txt','.json'}):
            copy(p,evidence/'runs'/p.relative_to(artifact))
for run in sorted(artifact.glob('static-*')):copy(run/'results.json',evidence/'runs'/run.name/'results.json')
inputs=[]
for directory in sorted(artifact.glob('inputs-*')):
    inventory=json.loads(data(directory/'source-inventory.json'))
    copy(directory/'source-inventory.json',evidence/'inputs'/directory.name/'source-inventory.json')
    inputs.append({'directory':directory.name,'count':len(inventory['sources']),'archiveSha256':sha(directory/'compiler-inputs.zip')})
for p in artifact.iterdir():
    if pathlib.Path('\\\\?\\'+str(p.resolve())).is_file() and p.suffix in {'.py','.ps1'}:copy(p,evidence/'support'/p.name)
for name in ['TERMINAL_EVIDENCE.json','SOURCE_BINDING_VERIFICATION.json','INDEPENDENT_ROOT_INTEGRATION_REVIEW.json',
    'INDEPENDENT_EFFECTS_REVIEW.json','INDEPENDENT_CORE_PERSISTENCE_REVIEW.json']:
    copy(artifact/name,evidence/name)
    if name.startswith('INDEPENDENT_'):
        def verify(value):
            if isinstance(value,dict):
                if 'path' in value and ('rawSha256' in value or 'sha256' in value):
                    assert sha(root/value['path'])==value.get('rawSha256',value.get('sha256')),value['path']
                for child in value.values():verify(child)
            elif isinstance(value,list):
                for child in value:verify(child)
        reviewed=json.loads(data(artifact/name));verify(reviewed)
        for row in reviewed.get('reviewedFiles',[]):
            if 'sha256' in row:assert sha(root/row['path'])==row['sha256'],row['path']
        for addendum in reviewed.get('addenda',[]):
            row=addendum.get('currentFile')
            if row:assert sha(root/row['path'])==row['sha256'],row['path']
report=json.loads(data(final/'results.json'))
assert report['status']=='PASS'
for row in report['sourceHashes']:assert sha(root/'engine'/row['path'])==row['sha256'],row['path']
focused=sorted(final.glob('focused-*/results.json'))[-1]
f=json.loads(data(focused));assert f['status']=='PASS' and f['passed']==6
compatibility=[sorted(final.glob('compatibility'+str(i)+'-*/results.json'))[-1] for i in range(2)]
cs=[json.loads(data(p)) for p in compatibility]
assert all(c['status']=='PASS' for c in cs)
def inventory(value):return {r['path'].replace('\\','/'):r['sha256'] for r in value['sourceHashes']}
for executed in [f]+cs:
    assert inventory(report)==inventory(executed)
    for row in executed['binaryHashes']:assert sha(final/row['path'])==row['sha256'],row['path']
fnames={x['Name'] for x in f['cases']}
cnames=[x['Name'] for c in cs for x in c['cases']]
assert len(cnames)==len(set(cnames))==51 and not fnames.intersection(cnames)
assert {x['Name'] for x in report['cases']}.issubset(fnames)
saves=[{'path':p.relative_to(artifact).as_posix(),'bytes':len(data(p)),'sha256':sha(p)} for p in sorted(tree(final,'*.ddsave'))]
group=[r for r in saves if r['path'].split('/')[-1].startswith('campfire-invocation-path-')]
assert len(group)==5 and len({r['sha256'] for r in group})==1 and all(r['bytes']==136107 for r in group)
legacy=json.loads(data(final/'legacy-save-byte-compatibility.json'))
assert legacy['status']=='PASS' and len(legacy['cases'])==31 and all(x['byteEqual'] for x in legacy['cases'])
summary={'status':'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','baseCommit':'8a2aa8118713e8e46afa915afef38e1334b7c194',
    'build':final.name,'compilerInputs':len(report['sourceHashes']),'directCase':report['cases'],
    'focused':{'report':focused.relative_to(artifact).as_posix(),'passed':f['passed'],'total':f['testsDiscovered']},
    'compatibility':{'reports':[p.relative_to(artifact).as_posix() for p in compatibility],'passed':len(cnames),'distinctCases':cnames},
    'directCaseIncludedInFocused':True,'completePaths':{'modes':5,'commands':98,'bytes':136107,'saves':group},'saveArtifacts':saves,
    'binaryHashes':[{'path':p.name,'bytes':len(data(p)),'sha256':sha(p)} for p in sorted(final.glob('*.dll'))],
    'compilerArchives':inputs,'legacySavedBytes':legacy['cases'],
    'limits':['TEST_ONLY initiative-only exposed calibration; no final encounter/ambush/Unity/production/engine completion.',
        'Positive named cure, Corrupted and same-round cross-producer controls are arranged mechanical inputs, not121 campaign histories.',
        'Positive Dissonance vent is a pure use-record arithmetic control; genuine121 zero-origin vent remains0. No positive source producer is claimed.',
        'No genuine beyond30ft route; outside creation/transition and source-built Undead interactions remain open.',
        'Remaining Paladin/Thief consumers follow separately; genuine poison-to-Cleric-cure remains required.',
        'Prior1813 full regression not restarted; affected selection and actual old saves retained.'],
    'capturedUtc':datetime.now(timezone.utc).isoformat()}
(evidence/'QUALIFICATION_SUMMARY.json').write_bytes((json.dumps(summary,indent=2)+'\n').encode())
print(json.dumps({'build':final.name,'inputs':len(report['sourceHashes']),'focused':f['passed'],'compatibility':len(cnames),'saveCount':len(saves)}))
