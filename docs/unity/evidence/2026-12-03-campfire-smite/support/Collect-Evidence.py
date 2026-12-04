"""Collect existing reports only. Run by the coordinator after final qualification."""
import hashlib,json,pathlib,re,sys
from datetime import datetime,timezone

artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-smite'
base='32f7b616f8bbaa53c9f6fa89ca935f6f581885d2'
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
assert len(report['sourceHashes'])==len(inventory(report))==708
for entry in report['sourceHashes']:assert sha(root/'engine'/entry['path'])==entry['sha256'],entry['path']
focused=sorted(final.glob('focused-*/results.json'))[-1]
compatibility=sorted(final.glob('compatibility-*/results.json'))[-1]
f,c=read(focused),read(compatibility)
assert f['status']=='PASS' and f['passed']==f['testsDiscovered']==7
assert c['status']=='PASS' and c['passed']==c['testsDiscovered']==20
for executed in [f,c]:
    assert inventory(report)==inventory(executed)
    assert len(executed['binaryHashes'])==4
    for entry in executed['binaryHashes']:assert sha(final/entry['path'])==entry['sha256'],entry['path']
fnames={x['Name'] for x in f['cases']}
cnames=[x['Name'] for x in c['cases']]
assert len(fnames)==7 and len(set(cnames))==20 and not fnames.intersection(cnames)
assert all(x['Passed'] for x in f['cases']+c['cases']+report['cases'])
selection=read(artifact/'COMPATIBILITY_SELECTION.json')
assert selection['expected']==20 and set(cnames)==set(selection['cases'])
assert len(report['cases'])==1 and {x['Name'] for x in report['cases']}.issubset(fnames)

# Keep every candidate's raw reports, including failed compilations and failed focused runs.
retained_reports=[]
for run in sorted(artifact.glob('run-*')):
    for p in sorted(tree(run)):
        if p.suffix.lower() in {'.json','.jsonl','.txt','.log'}:
            copy(p,evidence/'runs'/p.relative_to(artifact));retained_reports.append(row(p))
# All earlier failed candidate reports and compilation logs remain separately retained.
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
    'SOURCE_BINDING_VERIFICATION.json','SUPPLEMENTAL_AUTHORITIES.json','SUPPLEMENTAL_AUTHORITY_VERIFICATION.json',
    'GPT_COMPOSITION_CONCURRENCE.json','INDEPENDENT_ROOT_REVIEW.json',
    'INDEPENDENT_EFFECTS_REVIEW.json','INDEPENDENT_CORE_PERSISTENCE_REVIEW.json']:
    copy(artifact/name,evidence/name)
    if name.startswith('INDEPENDENT_'):
        review=read(artifact/name)
        # Current addenda supersede a prior reviewed hash, never rewrite that history.
        current={r['path']:r for r in review.get('reviewedFiles',review.get('files',[]))}
        for addendum in review.get('addenda',[]):
            r=addendum.get('currentFile')
            if r:current[r['path']]=r
        for r in current.values():assert sha(root/r['path'])==r.get('rawSha256',r.get('sha256')),r['path']
bindings=read(artifact/'SOURCE_BINDING_VERIFICATION.json')
assert bindings['status']=='PASS' and len(bindings['bindings'])==34
supplement=read(artifact/'SUPPLEMENTAL_AUTHORITY_VERIFICATION.json')
assert supplement['status']=='PASS' and len(supplement['authorities'])==3
copy(artifact/'CORE_API.md',evidence/'support/CORE_API.md')
for name in ['MODULE_DEFINITION.md','GPT_COMPOSITION_CONCURRENCE.json']:
    assert extended(evidence/name).is_file(),name

saves=[row(p) for p in sorted(tree(final,'*.ddsave'))]
prior_saves=[row(p) for run in sorted(artifact.glob('run-*')) if run!=final for p in sorted(tree(run,'*.ddsave'))]
summaries=list(tree(focused.parent,'campfire-smite-five-paths.txt'))
assert len(summaries)==1
path_text='\n'.join(data(summaries[0]).decode('utf-8-sig').splitlines())
matches=re.findall(r'^Commands=(\d+); bytes=(\d+); five equal final saves\.$',path_text,re.M)
assert len(matches)==1
commands,length=map(int,matches[0])
names={f'campfire-smite-path-{i}.ddsave' for i in range(5)}
group=[r for r in saves if pathlib.PurePosixPath(r['path']).name in names and r['path'].startswith(focused.parent.relative_to(artifact).as_posix()+'/')]
assert len(group)==5 and {pathlib.PurePosixPath(r['path']).name for r in group}==names
assert len({r['sha256'] for r in group})==1 and all(r['bytes']==length for r in group)
paths=[{'state':'genuine paid melee/healing continuation','modes':5,'commands':commands,'bytes':length,'saves':group}]
legacy=read(final/'legacy-save-byte-compatibility.json')
assert legacy['status']=='PASS' and len(legacy['cases'])==41 and all(x['byteEqual'] for x in legacy['cases'])
assert inventory(legacy)==inventory(report)
for r in legacy['cases']:
    p=root/'engine'/r['path']
    assert len(data(p))==r['bytes'] and sha(p)==r['originalSha256']==r['currentCodecSha256'],r['path']
summary={'status':'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','baseCommit':base,
    'build':final.name,'compilerInputs':len(report['sourceHashes']),'directCase':report['cases'],
    'focused':{'report':focused.relative_to(artifact).as_posix(),'passed':f['passed'],'total':f['testsDiscovered']},
    'compatibility':{'reports':[compatibility.relative_to(artifact).as_posix()],'passed':len(cnames),'distinctCases':cnames},
    'staticValidation':{'report':(static_runs[-1]/'results.json').relative_to(artifact).as_posix(),'status':'PASS'},
    'sourceBindingCount':34,'supplementalAuthorityCount':3,'directCaseIncludedInFocused':True,
    'completePaths':paths,'completePathReport':row(summaries[0]),'saveArtifacts':saves,'earlierCandidateSaveArtifacts':prior_saves,
    'retainedRunReports':retained_reports,'binaryHashes':[row(p) for p in sorted(final.glob('*.dll'))],
    'compilerArchives':inputs,'legacySavedBytes':legacy['cases'],
    'limits':['TEST_ONLY initiative-only exposed calibration; no complete encounter/ambush, Unity, production or whole-engine acceptance.',
        'Generic/type defense, resistance/immunity, TempHP, overkill/prevention-counter and Corrupted controls are explicitly mechanical, not earned source123 creature/condition histories.',
        'Actual Deep Dwarves have no radiant resistance or generic flat DR. No such source producer was invented.',
        'Paladin4 has one ordinary attack Action and no level7 reactive Smite. Genuine off-turn exclusion/consumed-offer evidence and malformed once-round history remain distinct; no extra Action was fabricated.',
        'Full positive-budget allocation is required among legal recipients; no partial allocation, voluntary forfeit or silent redistribution is implied.',
        'The separate genuine same-round Cleric healing witness uses actual paid actor turns and unchanged shared Mercy allowances.',
        'Blessing of the Meek and its component binding, genuine Thief poison-to-Cleric-cure and full-fight qualification remain open before Unity.',
        'Prior full regression was not restarted;20 disjoint affected cases and41 actual older-save inputs retain their own identities.'],
    'capturedUtc':datetime.now(timezone.utc).isoformat()}
extended(evidence/'QUALIFICATION_SUMMARY.json').write_bytes((json.dumps(summary,indent=2)+'\n').encode())
print(json.dumps({'build':final.name,'inputs':len(report['sourceHashes']),'focused':f['passed'],'compatibility':len(cnames),
    'saveCount':len(saves),'earlierCandidateSaveCount':len(prior_saves),'completePaths':[{'state':p['state'],'commands':p['commands'],'bytes':p['bytes']} for p in paths]}))
