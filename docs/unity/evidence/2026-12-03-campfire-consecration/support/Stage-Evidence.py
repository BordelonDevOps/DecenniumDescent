import hashlib,json,pathlib,subprocess
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-consecration'
def tree(base,pattern='*'):
    extended=pathlib.Path('\\\\?\\'+str(base.resolve()))
    for path in extended.rglob(pattern):yield base/path.relative_to(extended)

def git(*args):return subprocess.check_output(['git',*args],cwd=root)
assert not git('diff','--cached','--name-only').strip(),'Preserve any existing staged work separately.'
tracked=git('diff','--name-only','--','engine/com.decennium.foundation').decode().splitlines()
expected={'Laboratory/Model/'+name+'.cs' for name in ['CampfireSourceScenario','SharedCommandAssessmentV1','SharedConsecration','SharedWorldRangedCombat','SourceCampfireHealing']}
expected|={'Runtime/Core/'+name+'.cs' for name in ['CampfireHealingProfile','ConsecrationRecords','FrightenedRecords','Simulation']}
expected|={'Runtime/Persistence/SnapshotCodec.cs','Tests/EditMode/FoundationCases.cs'}
prefix='engine/com.decennium.foundation/'
assert set(tracked)=={prefix+p for p in expected},tracked
new=[]
for relative in ['Runtime/Core/CampfireConsecrationProfile.cs','Runtime/Core/SourceConsecrationRecords.cs',
'Runtime/Persistence/SourceConsecrationCodec.cs','Laboratory/Model/SourceCampfireConsecration.cs','Laboratory/Model/SourceConsecrationRules.cs',
'Tests/EditMode/CampfireConsecrationCases.cs','Tests/EditMode/CampfireConsecrationMechanicalCases.cs','Tests/EditMode/CampfireConsecrationIntegrityCases.cs']:
    new.extend([prefix+relative,prefix+relative+'.meta'])
docs=[p.relative_to(root).as_posix() for p in tree(evidence) if pathlib.Path('\\\\?\\'+str(p.resolve())).is_file()]
docs.append('docs/unity/evidence/2026-12-03-campfire-healing/PUBLICATION_CONFIRMATION.json')
files=sorted(set(tracked+new+docs))
assert not any(p.endswith(('.dll','.zip','.bundle','.ddsave')) for p in files)
rows=[]
for relative in files:
    raw=pathlib.Path('\\\\?\\'+str((root/relative).resolve())).read_bytes()
    rows.append({'path':relative,'bytes':len(raw),'sha256':hashlib.sha256(raw).hexdigest()})
subprocess.run(['git','-c','core.autocrlf=false','add','--',*files],cwd=root,check=True)
assert set(git('diff','--cached','--name-only').decode().splitlines())==set(files)
for row in rows:assert hashlib.sha256(git('show',':'+row['path'])).hexdigest()==row['sha256'],row['path']
(artifact/'PUBLICATION_FILES.json').write_text(json.dumps({'files':rows,'count':len(rows)},indent=2)+'\n',encoding='utf-8')
print(json.dumps({'stagedFiles':len(rows),'sourceAndMeta':len(tracked+new),'evidenceFiles':len(docs)}))
