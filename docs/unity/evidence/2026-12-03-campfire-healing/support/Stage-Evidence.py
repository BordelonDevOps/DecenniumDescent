import hashlib,json,pathlib,subprocess
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-healing'
def git(*args):return subprocess.check_output(['git',*args],cwd=root)
assert not git('diff','--cached','--name-only').strip(),'Preserve any existing staged work separately.'
tracked=git('diff','--name-only','--','engine/com.decennium.foundation').decode().splitlines()
expected={
'Laboratory/Model/'+name+'.cs' for name in ['CampfireSourceScenario','SharedAuraOfFaith','SharedCommandAssessmentV1',
'SharedRadiance','SharedResonance','SharedTypedDamage','SharedWorldCombatPolicy','SharedWorldRangedCombat',
'SourceQualifiedConditionCure','TestOnlySharedWorldPolicy']}
expected|={'Runtime/Core/'+name+'.cs' for name in ['CampfireGenesisRecords','ClericSettlementValidation',
'CommandHistory','ResonanceRecords','Simulation','SourceMeleeRecords']}
expected|={'Runtime/Persistence/ResonanceCodec.cs','Runtime/Persistence/SnapshotCodec.cs','Tests/EditMode/FoundationCases.cs'}
prefix='engine/com.decennium.foundation/'
assert set(tracked)=={prefix+p for p in expected},tracked
new=[]
for relative in ['Runtime/Core/SourceHealingRecords.cs','Runtime/Core/SourceMercyRecords.cs','Runtime/Core/CampfireHealingProfile.cs',
'Runtime/Persistence/SourceHealingCodec.cs','Laboratory/Model/SourceCampfireHealing.cs','Laboratory/Model/SourceHealingClassRules.cs',
'Laboratory/Model/SourceMercyRules.cs','Tests/EditMode/CampfireHealingCases.cs','Tests/EditMode/CampfireHealingContinuationCases.cs',
'Tests/EditMode/CampfireHealingMechanicalCases.cs','Tests/EditMode/CampfireHealingIntegrityCases.cs']:
    new.extend([prefix+relative,prefix+relative+'.meta'])
docs=[p.relative_to(root).as_posix() for p in evidence.rglob('*') if p.is_file()]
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
