import hashlib,json,pathlib,subprocess,zipfile
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-consecration'
def tree(base,pattern='*'):
    extended=pathlib.Path('\\\\?\\'+str(base.resolve()))
    for path in extended.rglob(pattern):yield base/path.relative_to(extended)

base='0c7e1b22ff6c8d1597c7922dae88a673cdc1108d'
head=subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()
assert head!=base,'Commit the exact qualified module first.'
runtime=subprocess.check_output(['git','log','-1','--format=%H','--','engine/com.decennium.foundation'],cwd=root,text=True).strip()
summary=json.loads((evidence/'QUALIFICATION_SUMMARY.json').read_text(encoding='utf-8'))
final=artifact/summary['build']
packet=root.parent/('Campfire_Consecration_Review_'+head[:9]+'.zip')
bundle=artifact/('campfire-consecration-'+head[:9]+'.bundle')
subprocess.run(['git','bundle','create',str(bundle),base+'..HEAD'],cwd=root,check=True,capture_output=True)
subprocess.run(['git','bundle','verify',str(bundle)],cwd=root,check=True,capture_output=True)
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
report=json.loads(data(final/'results.json'))
for row in report['sourceHashes']:
    raw=data(root/'engine'/row['path'])
    committed=subprocess.check_output(['git','show',head+':engine/'+row['path'].replace('\\','/')],cwd=root)
    assert hashlib.sha256(raw).hexdigest()==row['sha256'] and raw==committed,row['path']
rows=[]
with zipfile.ZipFile(packet,'w',zipfile.ZIP_DEFLATED) as z:
    def put(name,blob):
        assert name not in {r['path'] for r in rows},name
        z.writestr(name,blob);rows.append({'path':name,'bytes':len(blob),'sha256':hashlib.sha256(blob).hexdigest()})
    put('README_FOR_GPT.md',('# Actual source-built Campfire Consecrate and Ground review\n\nReview this bounded wire120 increment against actual responsee82e9e9b-26fc-5c49-97ce-2e5d3f51fd4f. Accepted healing/Mercy, melee, TAC10 and INT05 stand. This is not full-fight, Unity, production or engine completion.\n\nExact submitted head: {head}\nRuntime implementation: {runtime}\nPublished prerequisite: {base}\n\nRead evidence/README.md, MODULE_DEFINITION.md, GPT_SOURCE_API_CONCURRENCE.json, QUALIFICATION_SUMMARY.json and three independent static reviews. Inspect the exact Git delta and compiler input archive. All681 final compiler inputs must match their committed raw blobs. Four final DLLs, original failed candidate, reports and actual saved inputs/outputs are retained.\n\nSeven focused cases qualify actual source Consecrate Action+2RP, Ground S1 before Radiance/cure/Faith/Mercy, zero/capped base healing, fixed terrain and real15/20ft membership, actual non-Undead attacks with zero penalty, genuine creator incapacitation, recharge/expiry and paid recast, authority/read/retry boundaries and seven save forgeries. Five complete75-command modes produce the same129442-byte result. The direct case is included in the seven. Forty-two disjoint affected compatibility cases run on the same compiled assemblies, and26 older actual saves re-encode unchanged. Actual terminals are retained; no prior full1813 restart.\n\nActive replacement and positive Undead contribution are explicitly mechanical controls. Separate retained genuine115/116 witnesses retain their original profile/build identity. The current120 initiative chronology can only expire before tied recast; no new outside-initiative transition, unearned reset or Undead actor is claimed as gameplay. Named-cure/Corrupted controls likewise remain arranged. Source-built outside creation, genuine poison/cure, remaining selected consumers, complete encounter/fight and Unity remain open.\n\nThe first candidate compiled but its new99-character fingerprint exceeded the existing96-character bound at genesis. Only the new prefix was shortened, to a93-character fingerprint; the corrected source was recompiled and all final selected checks executed again. Preserve both inventories and failures.\n\nUse git/campfire-consecration.bundle with the existing repository containing the prerequisite. No candidate push has occurred yet. Return bounded acceptance or concrete blockers, distinguishing source/retained evidence inspection from fresh execution. Selected Divine Invocation follows separately, preserving its classification as an Invocation rather than a Rite; no successor implementation precedes actual acceptance.\n').format(head=head,base=base,runtime=runtime).encode())
    put('git/campfire-consecration.bundle',data(bundle))
    put('git/candidate.diff',subprocess.check_output(['git','diff','--binary',base,head,'--','engine/com.decennium.foundation'],cwd=root))
    for p in sorted(tree(evidence)):
        if pathlib.Path('\\\\?\\'+str(p.resolve())).is_file():put('evidence/'+p.relative_to(evidence).as_posix(),data(p))
    for p in sorted(artifact.glob('inputs-*/compiler-inputs.zip')):put('compiler-inputs/'+p.parent.name+'/'+p.name,data(p))
    for p in sorted(final.glob('*.dll')):put('final-build/'+p.name,data(p))
    for row in summary['saveArtifacts']:put('saved-artifacts/'+row['path'],data(artifact/row['path']))
    for row in summary['legacySavedBytes']:put('accepted-save-inputs/'+pathlib.Path(row['path']).name,data(root/'engine'/row['path']))
    prior=json.loads(data(artifact/'PRIOR_PROFILE_WITNESSES.json'))
    for row in prior['files']:
        blob=data(root/row['path'])
        assert len(blob)==row['bytes'] and hashlib.sha256(blob).hexdigest()==row['sha256'],row['path']
        put('prior-profile-witnesses/'+row['path'],blob)
    bindings=json.loads((artifact/'SOURCE_BINDING_VERIFICATION.json').read_text())
    for row in bindings['bindings']:
        put('authority/'+row['id']+'/'+pathlib.Path(row['path']).name,
            subprocess.check_output(['git','show',row['revision']+':'+row['path']],cwd=root))
    put('MANIFEST.json',(json.dumps({'implementation':head,'base':base,'members':rows},indent=2)+'\n').encode())
with zipfile.ZipFile(packet) as z:
    assert z.testzip() is None
    manifest=json.loads(z.read('MANIFEST.json'))
    for row in manifest['members']:
        blob=z.read(row['path']);assert len(blob)==row['bytes'] and hashlib.sha256(blob).hexdigest()==row['sha256']
result={'implementation':head,'runtimeImplementation':runtime,'packet':str(packet),'bytes':len(data(packet)),'sha256':hashlib.sha256(data(packet)).hexdigest(),
    'members':len(rows),'sourceInputsMatchedGit':len(report['sourceHashes'])}
(artifact/'REVIEW_PACKET.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps(result))
