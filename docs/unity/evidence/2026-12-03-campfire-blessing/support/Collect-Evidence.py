"""Collect existing reports only. Run by the coordinator after final qualification."""
import argparse,hashlib,json,pathlib,re,zipfile
from datetime import datetime,timezone

artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-blessing'
base='8030d44b4786592b2d6a46e73427e61f1b576e54'
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--build',required=True,help='Exact final run-* directory name under this artifact directory')
parser.add_argument('--focused',required=True,help='Exact focused-*/results.json path relative to --build')
parser.add_argument('--compatibility',required=True,help='Exact compatibility-*/results.json path relative to --build')
parser.add_argument('--static',required=True,help='Exact final static-* directory name under this artifact directory')
parser.add_argument('--inputs',required=True,help='Exact final inputs-* directory name under this artifact directory')
parser.add_argument('--expected-inputs',type=int,help='Optional coordinator-specified count; otherwise derive from exact frozen inventory')
args=parser.parse_args()
final=(artifact/args.build).resolve()
assert final.parent==artifact and final.name.startswith('run-')
focused=(final/args.focused).resolve();compatibility=(final/args.compatibility).resolve()
assert focused.parent.parent==final and focused.parent.name.startswith('focused-') and focused.name=='results.json'
assert compatibility.parent.parent==final and compatibility.parent.name.startswith('compatibility-') and compatibility.name=='results.json'
static_run=(artifact/args.static).resolve();frozen_run=(artifact/args.inputs).resolve()
assert static_run.parent==frozen_run.parent==artifact and static_run.name.startswith('static-') and frozen_run.name.startswith('inputs-')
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
frozen_final=read(frozen_run/'source-inventory.json')
expected_inputs=len(frozen_final['sources'])
assert expected_inputs>0 and (args.expected_inputs is None or expected_inputs==args.expected_inputs)
assert frozen_final['baselineCommit']==base
assert len(report['sourceHashes'])==len(inventory(report))==expected_inputs
assert inventory(report)=={r['path'].replace('\\','/'):r['sha256'] for r in frozen_final['sources']}
assert sha(frozen_run/'compiler-inputs.zip')==frozen_final['archiveSha256']
with zipfile.ZipFile(extended(frozen_run/'compiler-inputs.zip')) as archive:
    assert archive.testzip() is None
    assert len(archive.namelist())==len(set(archive.namelist()))==expected_inputs
    assert set(archive.namelist())=={r['path'] for r in frozen_final['sources']}
    for source in frozen_final['sources']:
        raw=archive.read(source['path'])
        assert len(raw)==source['bytes'] and hashlib.sha256(raw).hexdigest()==source['sha256'],source['path']
for entry in report['sourceHashes']:assert sha(root/'engine'/entry['path'])==entry['sha256'],entry['path']
f,c=read(focused),read(compatibility)
assert f['status']=='PASS' and f['passed']==f['testsDiscovered']==7
assert c['status']=='PASS' and c['passed']==c['testsDiscovered']==27
for executed in [f,c]:
    assert inventory(report)==inventory(executed)
    assert len(executed['binaryHashes'])==4
    for entry in executed['binaryHashes']:assert sha(final/entry['path'])==entry['sha256'],entry['path']
fnames={x['Name'] for x in f['cases']}
cnames=[x['Name'] for x in c['cases']]
assert len(f['cases'])==len(fnames)==7 and len(c['cases'])==len(set(cnames))==27 and not fnames.intersection(cnames)
assert all(x['Passed'] for x in f['cases']+c['cases']+report['cases'])
assert all(name.startswith('campfire_blessing_') for name in fnames)
selection=read(artifact/'COMPATIBILITY_SELECTION.json')
assert selection['expected']==27 and set(cnames)==set(selection['cases'])
assert len(report['cases'])==1 and {x['Name'] for x in report['cases']}.issubset(fnames)

# Reports do not establish process exit status: require separately retained actual terminals.
terminals=read(artifact/'TERMINAL_EVIDENCE.json')
assert terminals['build']==final.name and terminals['compilerInputs']==expected_inputs
for key in ['freeze','direct','focused','compatibility','legacy','static','source']:
    assert terminals[key]['exit_code']==0,('Missing observed final successful terminal',key)
assert final.name in terminals['direct'].get('output','')
assert focused.parent.name in terminals['focused'].get('output','')
assert compatibility.parent.name in terminals['compatibility'].get('output','')
assert static_run.name in terminals['static'].get('output','')
assert pathlib.PureWindowsPath(terminals['freeze']['directory']).name==frozen_run.name
assert terminals['freeze']['archiveSha256']==sha(frozen_run/'compiler-inputs.zip')
failures=read(artifact/'FAILED_CANDIDATE_TERMINALS.json')
prebuild=read(artifact/'PREBUILD_TERMINALS.json')
assert prebuild['source']['value']['exit_code']==0
assert prebuild['earlyStatic']['value']['exit_code']!=0
earlier_runs={p.name for p in artifact.glob('run-*') if p.is_dir() and p!=final}
assert earlier_runs=={r['build'] for r in failures.get('candidates',[]) if r.get('build')},'Retain every prior build terminal separately.'
# Standalone failed static invocations may be retained in additional fields of the failure file.
# Preserve every candidate's raw reports, including failed compilations and focused runs.
retained_reports=[]
for run in sorted(artifact.glob('run-*')):
    for p in sorted(tree(run)):
        if p.suffix.lower() in {'.json','.jsonl','.txt','.log'}:
            copy(p,evidence/'runs'/p.relative_to(artifact));retained_reports.append(row(p))
# All earlier failed candidate reports and compilation logs remain separately retained.
static_runs=sorted(artifact.glob('static-*'))
for run in static_runs:
    for p in sorted(tree(run)):
        if p.suffix.lower() in {'.json','.jsonl','.txt','.log'}:copy(p,evidence/'runs'/p.relative_to(artifact))
assert any(run.name in prebuild['earlyStatic']['value'].get('output','') and read(run/'results.json')['status']!='PASS' for run in static_runs)
assert static_run in static_runs
static=read(static_run/'results.json');assert static['status']=='PASS'
inputs=[]
for directory in sorted(artifact.glob('inputs-*')):
    frozen=read(directory/'source-inventory.json')
    copy(directory/'source-inventory.json',evidence/'inputs'/directory.name/'source-inventory.json')
    assert sha(directory/'compiler-inputs.zip')==frozen['archiveSha256']
    inputs.append({'directory':directory.name,'count':len(frozen['sources']),
        'archiveBytes':len(data(directory/'compiler-inputs.zip')),'archiveSha256':sha(directory/'compiler-inputs.zip')})
for p in artifact.iterdir():
    if extended(p).is_file() and p.suffix in {'.py','.ps1'}:copy(p,evidence/'support'/p.name)
for name in ['TERMINAL_EVIDENCE.json','FAILED_CANDIDATE_TERMINALS.json','PREBUILD_TERMINALS.json','COMPATIBILITY_SELECTION.json',
    'SOURCE_BINDING_VERIFICATION.json','SUPPLEMENTAL_AUTHORITIES.json','SUPPLEMENTAL_AUTHORITY_VERIFICATION.json',
    'GPT_COMPONENT_ACTIVITY_CONCURRENCE.json','INDEPENDENT_ROOT_REVIEW.json',
    'INDEPENDENT_EFFECTS_REVIEW.json','INDEPENDENT_CORE_PERSISTENCE_REVIEW.json','INDEPENDENT_TEST_REVIEW.json']:
    copy(artifact/name,evidence/name)
    if name.startswith('INDEPENDENT_'):
        review=read(artifact/name)
        # Current addenda supersede a prior reviewed hash, never rewrite that history.
        reviewed=review.get('reviewedFiles',review.get('files',[]))+review.get('metas',[])
        if review.get('registrationContext'):reviewed.append(review['registrationContext'])
        current={r['path']:r for r in reviewed}
        for addendum in review.get('addenda',[]):
            r=addendum.get('currentFile')
            if r:current[r['path']]=r
        for r in current.values():assert sha(root/r['path'])==r.get('rawSha256',r.get('sha256')),r['path']
bindings=read(artifact/'SOURCE_BINDING_VERIFICATION.json')
assert bindings['status']=='PASS' and len(bindings['bindings'])==34
assert bindings['projectionSha256']==sha(root/'engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs')
supplement=read(artifact/'SUPPLEMENTAL_AUTHORITY_VERIFICATION.json')
assert supplement['status']=='PASS' and len(supplement['authorities'])==4
copy(artifact/'CORE_API.md',evidence/'support/CORE_API.md')
for name in ['MODULE_DEFINITION.md','GPT_COMPONENT_ACTIVITY_CONCURRENCE.json']:
    assert extended(evidence/name).is_file(),name

saves=[row(p) for p in sorted(tree(final,'*.ddsave'))]
prior_saves=[row(p) for run in sorted(artifact.glob('run-*')) if run!=final for p in sorted(tree(run,'*.ddsave'))]
prior_binaries=[]
for run in sorted(artifact.glob('run-*')):
    if not run.is_dir() or run==final:continue
    for p in sorted(tree(run,'results.json')):
        for entry in read(p).get('binaryHashes',[]):
            assert sha(run/entry['path'])==entry['sha256'],entry['path']
    prior_binaries.extend(row(p) for p in sorted(run.glob('*.dll')))
summaries=list(tree(focused.parent,'campfire-blessing-five-paths.txt'))
assert len(summaries)==1
path_text='\n'.join(data(summaries[0]).decode('utf-8-sig').splitlines())
matches=re.findall(r'^Commands=(\d+); bytes=(\d+); five equal final saves\.$',path_text,re.M)
assert len(matches)==1
commands,length=map(int,matches[0])
names={f'campfire-blessing-path-{i}.ddsave' for i in range(5)}
group=[r for r in saves if pathlib.PurePosixPath(r['path']).name in names and r['path'].startswith(focused.parent.relative_to(artifact).as_posix()+'/')]
assert len(group)==5 and {pathlib.PurePosixPath(r['path']).name for r in group}==names
assert len({r['sha256'] for r in group})==1 and all(r['bytes']==length for r in group)
paths=[{'state':'genuine paid Blessing and caster-start lifecycle','modes':5,'commands':commands,'bytes':length,'saves':group}]
legacy=read(final/'legacy-save-byte-compatibility.json')
assert legacy['status']=='PASS' and len(legacy['cases'])==46 and all(x['byteEqual'] for x in legacy['cases'])
assert len({r['path'] for r in legacy['cases']})==46
assert inventory(legacy)==inventory(report)
for r in legacy['cases']:
    p=root/'engine'/r['path']
    assert len(data(p))==r['bytes'] and sha(p)==r['originalSha256']==r['currentCodecSha256'],r['path']
summary={'status':'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','baseCommit':base,
    'build':final.name,'finalCompilerArchive':frozen_run.name,'compilerInputs':len(report['sourceHashes']),'directCase':report['cases'],
    'focused':{'report':focused.relative_to(artifact).as_posix(),'passed':f['passed'],'total':f['testsDiscovered']},
    'compatibility':{'reports':[compatibility.relative_to(artifact).as_posix()],'passed':len(cnames),'distinctCases':cnames},
    'staticValidation':{'report':(static_run/'results.json').relative_to(artifact).as_posix(),'status':'PASS'},
    'sourceBindingCount':34,'supplementalAuthorityCount':4,'directCaseIncludedInFocused':True,
    'completePaths':paths,'completePathReport':row(summaries[0]),'saveArtifacts':saves,'earlierCandidateSaveArtifacts':prior_saves,
    'retainedRunReports':retained_reports,'retainedStaticReports':[dict(row(p/'results.json'),status=read(p/'results.json')['status']) for p in static_runs],
    'terminalEvidence':row(artifact/'TERMINAL_EVIDENCE.json'),'failedCandidateTerminals':row(artifact/'FAILED_CANDIDATE_TERMINALS.json'),
    'prebuildTerminals':row(artifact/'PREBUILD_TERMINALS.json'),'earlierCandidateBinaryHashes':prior_binaries,'binaryHashes':[row(p) for p in sorted(final.glob('*.dll'))],
    'compilerArchives':inputs,'legacySavedBytes':legacy['cases'],
    'limits':['TEST_ONLY fixed initiative/exposed calibration; no complete encounter, Unity, production or whole-engine acceptance.',
        'V/S/F is an explicit bounded Blessing completion, not recovered canon or a default for other Oath spells.',
        'High-strain surcharge/block and unavailable condition/defense controls remain mechanical: actual finite RP4 supports only two base-cost Blessings, with no refill, rest, Grounding or extra spell invented.',
        'Primary healing, timed AC and fixed Mercy remain distinct; source124 does not add Ground or Rite-only benefits.',
        'Genuine Thief preparation-to-Poisoned-to-Cleric-cure and full-fight qualification remain open before Unity.',
        'Prior full regression was not restarted;27 disjoint affected cases and46 actual older-save input paths retain their identities.',
        'Compiler-input count is derived from the explicitly selected frozen archive; final reports, paths, hashes and process exits are verified rather than assumed.'],
    'capturedUtc':datetime.now(timezone.utc).isoformat()}
extended(evidence/'QUALIFICATION_SUMMARY.json').write_bytes((json.dumps(summary,indent=2)+'\n').encode())
print(json.dumps({'build':final.name,'inputs':len(report['sourceHashes']),'focused':f['passed'],'compatibility':len(cnames),
    'saveCount':len(saves),'earlierCandidateSaveCount':len(prior_saves),'completePaths':[{'state':p['state'],'commands':p['commands'],'bytes':p['bytes']} for p in paths]}))
