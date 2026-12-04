"""Stage only the exact qualified module. Coordinator must review before invoking."""
import hashlib,io,json,pathlib,subprocess
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-smite'
base='32f7b616f8bbaa53c9f6fa89ca935f6f581885d2'
assert subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()==base
assert subprocess.check_output(['git','branch','--show-current'],cwd=root,text=True).strip()=='Engine'
assert subprocess.check_output(['git','diff','--cached','--name-only'],cwd=root)==b''
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
summary=json.loads(data(evidence/'QUALIFICATION_SUMMARY.json').decode('utf-8-sig'))
assert summary['status']=='PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING' and summary['baseCommit']==base
report=json.loads(data(artifact/summary['build']/'results.json').decode('utf-8-sig'))
assert len(report['sourceHashes'])==708
for row in report['sourceHashes']:assert hashlib.sha256(data(root/'engine'/row['path'])).hexdigest()==row['sha256'],row['path']
expected={
 'Laboratory/Model/CampfireSourceScenario.cs',
 'Laboratory/Model/SharedCommandAssessmentV1.cs',
 'Laboratory/Model/SharedTypedDamage.cs',
 'Laboratory/Model/SharedWorldCombatPolicy.cs',
 'Laboratory/Model/SharedWorldCommandQueries.cs',
 'Laboratory/Model/SharedWorldRangedCombat.cs',
 'Laboratory/Model/SoldierTacticalFeatures.cs',
 'Laboratory/Model/SourceMercyRules.cs',
 'Laboratory/Model/TestOnlyClubAttackPolicy.cs',
 'Laboratory/Model/TestOnlySharedWorldPolicy.cs',
 'Runtime/Core/CampfireHealingProfile.cs',
 'Runtime/Core/CampfireInvocationProfile.cs',
 'Runtime/Core/CampfireLayOnHandsProfile.cs',
 'Runtime/Core/ClubAttackRecords.cs',
 'Runtime/Core/CommandHistory.cs',
 'Runtime/Core/Simulation.cs',
 'Runtime/Core/SourceMeleeRecords.cs',
 'Runtime/Core/SourceMercyRecords.cs',
 'Runtime/Core/TypedDamageRecords.cs',
 'Runtime/Persistence/ClubAttackCodec.cs',
 'Runtime/Persistence/SnapshotCodec.cs',
 'Tests/EditMode/FoundationCases.cs',
}
expected_new={
 'Laboratory/Model/SourceCampfireSmite.cs',
 'Laboratory/Model/SourceSmiteDamageRules.cs',
 'Laboratory/Model/SourceSmiteHealingRules.cs',
 'Runtime/Core/CampfireSmiteProfile.cs',
 'Runtime/Core/SourceSmiteRecords.cs',
 'Runtime/Persistence/SourceSmiteCodec.cs',
 'Tests/EditMode/CampfireSmiteCases.cs',
 'Tests/EditMode/CampfireSmiteContinuationCases.cs',
 'Tests/EditMode/CampfireSmiteIntegrityCases.cs',
 'Tests/EditMode/CampfireSmiteMechanicalCases.cs',
}
prefix='engine/com.decennium.foundation/'
changed=set(subprocess.check_output(['git','diff','--name-only','--','engine/com.decennium.foundation'],cwd=root,text=True).splitlines())
assert changed=={prefix+p for p in expected},changed
tracked=set(subprocess.check_output(['git','ls-files','-z','--','engine/com.decennium.foundation'],cwd=root).decode().strip('\0').split('\0'))
new={'engine/'+row['path'].replace('\\','/') for row in report['sourceHashes']} - tracked
assert new=={prefix+p for p in expected_new},new
paths=changed|new|{p+'.meta' for p in new};assert len(paths)==42
expanded=pathlib.Path('\\\\?\\'+str(evidence.resolve()))
for p in expanded.rglob('*'):
    if p.is_file():paths.add((evidence/p.relative_to(expanded)).relative_to(root).as_posix())
paths.add('docs/unity/evidence/2026-12-03-campfire-lay-on-hands/PUBLICATION_CONFIRMATION.json')
ordered=sorted(paths)
subprocess.run(['git','-c','core.autocrlf=false','-c','core.longpaths=true','add','--pathspec-from-file=-','--pathspec-file-nul'],
    input=b'\0'.join((':(literal)'+p).encode() for p in ordered)+b'\0',cwd=root,check=True)
staged=set(subprocess.check_output(['git','diff','--cached','--name-only','-z'],cwd=root).decode().strip('\0').split('\0'))
assert staged==paths,(staged-paths,paths-staged)
out=subprocess.check_output(['git','cat-file','--batch'],input=('\n'.join(':'+p for p in ordered)+'\n').encode(),cwd=root)
stream=io.BytesIO(out)
for path in ordered:
    header=stream.readline().split();assert len(header)==3 and header[1]==b'blob',path
    staged_data=stream.read(int(header[2]));assert stream.read(1)==b'\n' and staged_data==data(root/path),path
assert stream.read()==b''
subprocess.run(['git','-c','core.whitespace=cr-at-eol','diff','--cached','--check'],cwd=root,check=True)
print(json.dumps({'exactStagedFiles':ordered,'engineFiles':42,'totalFiles':len(ordered),'allRawIndexBytesVerified':True}))
