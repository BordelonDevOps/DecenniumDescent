"""Collect existing reports only. Run by the coordinator after final qualification."""
import hashlib,json,pathlib,re,sys
from datetime import datetime,timezone

artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-lay-on-hands'
base='211501602a37cbb6254b6c1e28435fd70eefb642'
final=artifact/sys.argv[1]
assert final.parent==artifact and final.name.startswith('run-')
def extended(p):return pathlib.Path('\\\\?\\'+str(p.resolve()))
def data(p):return extended(p).read_bytes()
def sha(p):return hashlib.sha256(data(p)).hexdigest()
def read(p):return json.loads(data(p).decode('utf-8-sig'))
def tree(base,pattern='*'):
    expanded=extended(base)
    for p in expanded.rglob(pattern):
        if p.is_file():yield base/p.relative_to(expanded)
def copy(p,d):
    dest=extended(d);dest.parent.mkdir(parents=True,exist_ok=True);dest.write_bytes(data(p))
def row(p):return {'path':p.relative_to(artifact).as_posix(),'bytes':len(data(p)),'sha256':sha(p)}
def inventory(value):return {r['path'].replace('\\','/'):r['sha256'] for r in value['sourceHashes']}

report=read(final/'results.json')
assert report['status']=='PASS' and report['coreCompilation']=='PASS'
assert len(report['sourceHashes'])==len(inventory(report))==698
for entry in report['sourceHashes']:assert sha(root/'engine'/entry['path'])==entry['sha256'],entry['path']
focused=sorted(final.glob('focused-*/results.json'))[-1]
compatibility=sorted(final.glob('compatibility-*/results.json'))[-1]
f,c=read(focused),read(compatibility)
assert f['status']=='PASS' and f['passed']==f['testsDiscovered']==7
assert c['status']=='PASS' and c['passed']==c['testsDiscovered']==14
for executed in [f,c]:
    assert inventory(report)==inventory(executed)
    assert len(executed['binaryHashes'])==4
    for entry in executed['binaryHashes']:assert sha(final/entry['path'])==entry['sha256'],entry['path']
fnames={x['Name'] for x in f['cases']}
cnames=[x['Name'] for x in c['cases']]
assert len(fnames)==7 and len(set(cnames))==14 and not fnames.intersection(cnames)
assert all(x['Passed'] for x in f['cases']+c['cases']+report['cases'])
selection=read(artifact/'COMPATIBILITY_SELECTION.json')
assert selection['expected']==14 and set(cnames)==set(selection['cases'])
assert len(report['cases'])==1 and {x['Name'] for x in report['cases']}.issubset(fnames)

# Keep every candidate's raw reports, including the failed parser diagnosis.
retained_reports=[]
for run in sorted(artifact.glob('run-*')):
    for p in sorted(tree(run)):
        if p.suffix.lower() in {'.json','.jsonl','.txt','.log'}:
            copy(p,evidence/'runs'/p.relative_to(artifact));retained_reports.append(row(p))
assert any(r['path'].endswith('/LAY_ON_HANDS_RECEIPT_PARSER_DIAGNOSTIC.json') for r in retained_reports)
static_runs=sorted(artifact.glob('static-*'))
for run in static_runs:copy(run/'results.json',evidence/'runs'/run.name/'results.json')
static=read(static_runs[-1]/'results.json');assert static['status']=='PASS'
inputs=[]
for directory in sorted(artifact.glob('inputs-*')):
    frozen=read(directory/'source-inventory.json')
    copy(directory/'source-inventory.json',evidence/'inputs'/directory.name/'source-inventory.json')
    inputs.append({'directory':directory.name,'count':len(frozen['sources']),
        'archiveBytes':len(data(directory/'compiler-inputs.zip')),'archiveSha256':sha(directory/'compiler-inputs.zip')})
for p in artifact.iterdir():
    if extended(p).is_file() and p.suffix in {'.py','.ps1'}:copy(p,evidence/'support'/p.name)
for name in ['TERMINAL_EVIDENCE.json','FAILED_CANDIDATE_TERMINALS.json','COMPATIBILITY_SELECTION.json',
    'SOURCE_BINDING_VERIFICATION.json','SUPPLEMENTAL_AUTHORITY.json','INDEPENDENT_ROOT_INTEGRATION_REVIEW.json',
    'INDEPENDENT_EFFECTS_REVIEW.json','INDEPENDENT_CORE_PERSISTENCE_REVIEW.json']:
    copy(artifact/name,evidence/name)
    if name.startswith('INDEPENDENT_'):
        review=read(artifact/name)
        # Current addenda supersede a prior reviewed hash, never rewrite that history.
        current={r['path']:r for r in review.get('reviewedFiles',[])}
        for addendum in review.get('addenda',[]):
            r=addendum.get('currentFile')
            if r:current[r['path']]=r
        for r in current.values():assert sha(root/r['path'])==r.get('rawSha256',r.get('sha256')),r['path']
bindings=read(artifact/'SOURCE_BINDING_VERIFICATION.json')
assert bindings['status']=='PASS' and len(bindings['bindings'])==34
for name in ['MODULE_DEFINITION.md','GPT_SOURCE_API_CONCURRENCE.json','GPT_TOUCH_CONCURRENCE.json']:
    assert extended(evidence/name).is_file(),name

saves=[row(p) for p in sorted(tree(final,'*.ddsave'))]
prior_saves=[row(p) for run in sorted(artifact.glob('run-*')) if run!=final for p in sorted(tree(run,'*.ddsave'))]
summaries=list(tree(focused.parent,'campfire-lay-on-hands-five-paths.txt'))
assert len(summaries)==1
path_text='\n'.join(data(summaries[0]).decode('utf-8-sig').splitlines())
matches=re.findall(r'^(Dying|Stable): Commands=(\d+); bytes=(\d+); five equal final saves\.$',path_text,re.M)
assert len(matches)==2 and {m[0] for m in matches}=={'Dying','Stable'}
paths=[]
for state,commands,length in matches:
    names={f'campfire-lay-on-hands-{state.lower()}-path-{i}.ddsave' for i in range(5)}
    group=[r for r in saves if pathlib.PurePosixPath(r['path']).name in names and r['path'].startswith(focused.parent.relative_to(artifact).as_posix()+'/')]
    assert len(group)==5 and {pathlib.PurePosixPath(r['path']).name for r in group}==names
    assert len({r['sha256'] for r in group})==1 and all(r['bytes']==int(length) for r in group)
    paths.append({'state':state,'modes':5,'commands':int(commands),'bytes':int(length),'saves':group})
legacy=read(final/'legacy-save-byte-compatibility.json')
assert legacy['status']=='PASS' and len(legacy['cases'])==36 and all(x['byteEqual'] for x in legacy['cases'])
assert inventory(legacy)==inventory(report)
for r in legacy['cases']:
    p=root/'engine'/r['path']
    assert len(data(p))==r['bytes'] and sha(p)==r['originalSha256']==r['currentCodecSha256'],r['path']
summary={'status':'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','baseCommit':base,
    'build':final.name,'compilerInputs':len(report['sourceHashes']),'directCase':report['cases'],
    'focused':{'report':focused.relative_to(artifact).as_posix(),'passed':f['passed'],'total':f['testsDiscovered']},
    'compatibility':{'reports':[compatibility.relative_to(artifact).as_posix()],'passed':len(cnames),'distinctCases':cnames},
    'staticValidation':{'report':(static_runs[-1]/'results.json').relative_to(artifact).as_posix(),'status':'PASS'},
    'sourceBindingCount':34,'supplementalAuthorityCount':1,'directCaseIncludedInFocused':True,
    'completePaths':paths,'completePathReport':row(summaries[0]),'saveArtifacts':saves,'earlierCandidateSaveArtifacts':prior_saves,
    'retainedRunReports':retained_reports,'binaryHashes':[row(p) for p in sorted(final.glob('*.dll'))],
    'compilerArchives':inputs,'legacySavedBytes':legacy['cases'],
    'limits':['TEST_ONLY initiative-only exposed calibration; no full-fight, ambush, Unity, production or engine completion.',
        'Positive, suppressed and protected Poisoned cures, Corrupted recovery and Dead-target controls are arranged mechanical inputs, not earned122 campaign conditions.',
        'Disease-save mode is explicitly unavailable; no disease producer, DC or save mechanic is invented.',
        'Same-round Lay on Hands to Invocation/Rite Mercy allowance witnesses use genuine paid commands on actual actor turns.',
        'No genuine beyond5ft-touch calibration expansion or new resting/refill producer is claimed.',
        'Remaining Paladin and Thief consumers follow separately; genuine poison-to-Cleric-cure remains required.',
        'Prior full regression was not restarted; affected compatibility and actual accepted old saves retain their own identities.'],
    'capturedUtc':datetime.now(timezone.utc).isoformat()}
extended(evidence/'QUALIFICATION_SUMMARY.json').write_bytes((json.dumps(summary,indent=2)+'\n').encode())
print(json.dumps({'build':final.name,'inputs':len(report['sourceHashes']),'focused':f['passed'],'compatibility':len(cnames),
    'saveCount':len(saves),'earlierCandidateSaveCount':len(prior_saves),'completePaths':[{'state':p['state'],'commands':p['commands'],'bytes':p['bytes']} for p in paths]}))
