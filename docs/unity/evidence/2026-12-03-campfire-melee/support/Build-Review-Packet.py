import hashlib,json,pathlib,subprocess,zipfile
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-melee'
base='680643d9e8406412dc54fd1c9a01c935bb46ce93'
head=subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()
assert head!=base,'Commit the exact qualified module first.'
summary=json.loads((evidence/'QUALIFICATION_SUMMARY.json').read_text(encoding='utf-8'))
final=artifact/summary['build']
packet=root.parent/('Campfire_Melee_Review_'+head[:9]+'.zip')
bundle=artifact/('campfire-melee-'+head[:9]+'.bundle')
subprocess.run(['git','bundle','create',str(bundle),base+'..'+head],cwd=root,check=True,capture_output=True)
subprocess.run(['git','bundle','verify',str(bundle)],cwd=root,check=True,capture_output=True)
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
report=json.loads(data(final/'results.json'))
for row in report['sourceHashes']:
    raw=data(root/'engine'/row['path']);committed=subprocess.check_output(['git','show',head+':engine/'+row['path'].replace('\\','/')],cwd=root)
    assert hashlib.sha256(raw).hexdigest()==row['sha256'] and raw==committed,row['path']
rows=[]
with zipfile.ZipFile(packet,'w',zipfile.ZIP_DEFLATED) as z:
    def put(name,blob):
        assert name not in {r['path'] for r in rows},name
        z.writestr(name,blob);rows.append({'path':name,'bytes':len(blob),'sha256':hashlib.sha256(blob).hexdigest()})
    put('README_FOR_GPT.md',('''# Actual Campfire melee review

Please review the bounded source-built melee increment, not full-fight or Unity completion.

Implementation commit: '''+head+'''\nPublished prerequisite: '''+base+'''

Start evidence/README.md, QUALIFICATION_SUMMARY.json, INDEPENDENT_REVIEW.json and MODULE_DEFINITION.md. Then inspect git/candidate.diff and the exact compiler-input archives. Final DLLs and actual saved artifacts are supplied separately. Every final compiler input matches the exact committed blob. Older failed candidates remain separately identified; no results are transferred across inventories.

The 17 distinct new-profile cases include the direct Command Step regression. Five complete49-command paths exercise ten actual attackers and produce identical final saves. Affected compatibility and eleven actual accepted old-save byte results are recorded exactly. Review retained process/report evidence accurately; do not imply independent execution unless you actually run it.

Use the Git bundle in an existing repository containing the prerequisite. No push has happened for this candidate. Return bounded acceptance or concrete source/authority/payment/persistence/coverage blockers. Full-fight/encounter/Unity remain open; no successor begins before actual review and concurrence.
''').encode())
    put('git/campfire-melee.bundle',data(bundle))
    put('git/candidate.diff',subprocess.check_output(['git','diff','--binary',base,head,'--','engine/com.decennium.foundation'],cwd=root))
    for p in sorted(evidence.rglob('*')):
        if p.is_file():put('evidence/'+p.relative_to(evidence).as_posix(),data(p))
    for p in sorted(artifact.glob('inputs-*/compiler-inputs.zip')):put('compiler-inputs/'+p.parent.name+'/'+p.name,data(p))
    for p in sorted(final.glob('*.dll')):put('final-build/'+p.name,data(p))
    for row in summary['saveArtifacts']:put('saved-artifacts/'+row['path'],data(artifact/row['path']))
    for row in summary['legacySavedBytes']:put('accepted-save-inputs/'+pathlib.Path(row['path']).name,data(root/'engine'/row['path']))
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
result={'implementation':head,'packet':str(packet),'bytes':len(data(packet)),'sha256':hashlib.sha256(data(packet)).hexdigest(),'members':len(rows),'sourceInputsMatchedGit':len(report['sourceHashes'])}
(artifact/'REVIEW_PACKET.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps(result))
