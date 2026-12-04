"""Build a review packet from already committed, qualified inputs; no test execution."""
import hashlib,io,json,pathlib,subprocess,zipfile
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-lay-on-hands'
base='211501602a37cbb6254b6c1e28435fd70eefb642'
bundle_base='ecb3c9d4388c726cd7ddb2cdc4b30cd4198ad439'
head=subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()
assert head!=base,'Commit the exact qualified module first.'
assert subprocess.check_output(['git','branch','--show-current'],cwd=root,text=True).strip()=='Engine'
subprocess.run(['git','merge-base','--is-ancestor',base,head],cwd=root,check=True)
def data(p):return pathlib.Path('\\\\?\\'+str(p.resolve())).read_bytes()
def read(p):return json.loads(data(p).decode('utf-8-sig'))
def tree(base):
    expanded=pathlib.Path('\\\\?\\'+str(base.resolve()))
    for p in expanded.rglob('*'):
        if p.is_file():yield base/p.relative_to(expanded)
def blobs(specifications):
    output=subprocess.check_output(['git','cat-file','--batch'],input=('\n'.join(specifications)+'\n').encode(),cwd=root)
    stream=io.BytesIO(output);result=[]
    for specification in specifications:
        header=stream.readline().split();assert len(header)==3 and header[1]==b'blob',specification
        raw=stream.read(int(header[2]));assert stream.read(1)==b'\n';result.append(raw)
    assert stream.read()==b''
    return result
def verify(raw,row,hashkey='sha256'):
    assert hashlib.sha256(raw).hexdigest()==row[hashkey],row
    if 'bytes' in row:assert len(raw)==row['bytes'],row

summary=read(evidence/'QUALIFICATION_SUMMARY.json')
assert summary['status']=='PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING' and summary['baseCommit']==base
final=artifact/summary['build'];report=read(final/'results.json')
assert summary['compilerInputs']==len(report['sourceHashes'])==698
specs=[head+':engine/'+r['path'].replace('\\','/') for r in report['sourceHashes']]
for row,committed in zip(report['sourceHashes'],blobs(specs)):
    raw=data(root/'engine'/row['path']);verify(raw,row);assert raw==committed,row['path']
evidence_files=sorted(tree(evidence))
for p,committed in zip(evidence_files,blobs([head+':'+p.relative_to(root).as_posix() for p in evidence_files])):
    assert data(p)==committed,p
prior_publication=root/'docs/unity/evidence/2026-12-03-campfire-invocation/PUBLICATION_CONFIRMATION.json'
assert data(prior_publication)==blobs([head+':'+prior_publication.relative_to(root).as_posix()])[0]
packet=root.parent/('Campfire_LayOnHands_Review_'+head[:9]+'.zip')
bundle=artifact/('campfire-lay-on-hands-'+head[:9]+'.bundle')
subprocess.run(['git','bundle','create',str(bundle),bundle_base+'..HEAD'],cwd=root,check=True,capture_output=True)
subprocess.run(['git','bundle','verify',str(bundle)],cwd=root,check=True,capture_output=True)
rows=[];seen=set()
with zipfile.ZipFile(packet,'w',zipfile.ZIP_DEFLATED) as z:
    def put(name,raw):
        assert name not in seen,name
        seen.add(name);z.writestr(name,raw);rows.append({'path':name,'bytes':len(raw),'sha256':hashlib.sha256(raw).hexdigest()})
    path_lines='\n'.join(f"- {p['state']}: {p['modes']} complete modes, {p['commands']} commands each, identical {p['bytes']}-byte final saves." for p in summary['completePaths'])
    limits='\n'.join('- '+x for x in summary['limits'])
    readme=f'''# Actual Campfire Lay on Hands review

Exact implementation/evidence head: {head}
Published accepted predecessor: {base}
Git bundle prerequisite: {bundle_base} (accepted Invocation implementation).

The bundle includes Invocation's documentation-only acceptance/publication commit and this exact Lay on Hands candidate. The runtime diff is against the published predecessor. This packet makes no publication or GPT-acceptance claim for the candidate.

Start with evidence/README.md, MODULE_DEFINITION.md, GPT_SOURCE_API_CONCURRENCE.json, GPT_TOUCH_CONCURRENCE.json, QUALIFICATION_SUMMARY.json and the three independent static reviews. All {summary['compilerInputs']} compiler inputs match raw committed Git blobs. All evidence files match their committed bytes. Exact compiler archives from every retained candidate, {len(summary['binaryHashes'])} final DLLs, actual reports/saves, {len(summary['legacySavedBytes'])} accepted old-save inputs, {summary['sourceBindingCount']} compiled source bindings and {summary['supplementalAuthorityCount']} separately pinned resource reference are included. The manifest binds every payload.

The final qualification summary records {summary['focused']['passed']}/{summary['focused']['total']} focused and {summary['compatibility']['passed']} distinct affected compatibility cases passing on the same assemblies. The direct build case is included in the focused count. Static validation and actual older-save byte compatibility passed. Failed candidate reports, source archives and the isolated receipt-parser diagnosis are retained separately; no failed run is relabeled as a final pass.

{path_lines}

The complete paths use actual Heavy Blows, genuine pending knockout, Dying/Stable recovery, elected touch healing, finite pool payment, typed Mercy, standing, actual mace pickup and continued attack. The other focused cases cover actual free-hand handling, elected/capped/zero recovery, finite exhaustion, current caster/recipient authority before retries, authorized living nonallies and malformed-save rejection. Same-round cross-producer Mercy witnesses use actual paid Paladin and Cleric commands.

{limits}

Return bounded acceptance or concrete blockers, distinguishing fresh execution from source/retained-report inspection. Merciful Smite and remaining selected consumers follow the approved order only after actual review, concurrence and verified publication. No successor implementation is included here.
'''
    put('README_FOR_GPT.md',readme.encode())
    put('git/campfire-lay-on-hands.bundle',data(bundle))
    put('git/candidate.diff',subprocess.check_output(['git','diff','--binary',base,head,'--','engine/com.decennium.foundation'],cwd=root))
    put('predecessor/PUBLICATION_CONFIRMATION.json',data(prior_publication))
    for p in evidence_files:put('evidence/'+p.relative_to(evidence).as_posix(),data(p))
    for row in summary['compilerArchives']:
        p=artifact/row['directory']/'compiler-inputs.zip';raw=data(p)
        assert hashlib.sha256(raw).hexdigest()==row['archiveSha256'] and len(raw)==row['archiveBytes']
        put('compiler-inputs/'+row['directory']+'/'+p.name,raw)
    for row in summary['binaryHashes']:
        raw=data(artifact/row['path']);verify(raw,row);put('final-build/'+pathlib.PurePosixPath(row['path']).name,raw)
    for key,destination in [('saveArtifacts','saved-artifacts/'),('earlierCandidateSaveArtifacts','earlier-candidate-saved-artifacts/')]:
        for row in summary[key]:
            raw=data(artifact/row['path']);verify(raw,row);put(destination+row['path'],raw)
    for row in summary['legacySavedBytes']:
        raw=data(root/'engine'/row['path']);verify(raw,row,'originalSha256')
        put('accepted-save-inputs/'+row['path'].replace('\\','/'),raw)
    bindings=read(evidence/'SOURCE_BINDING_VERIFICATION.json')['bindings'];assert len(bindings)==34
    for row,raw in zip(bindings,blobs([r['revision']+':'+r['path'] for r in bindings])):
        verify(raw,row,'expectedSha256');put('authority/'+row['id']+'/'+pathlib.Path(row['path']).name,raw)
    extra=read(evidence/'SUPPLEMENTAL_AUTHORITY.json')
    raw=blobs([extra['revision']+':'+extra['path']])[0];verify(raw,extra)
    assert subprocess.check_output(['git','rev-parse',extra['revision']+':'+extra['path']],cwd=root,text=True).strip()==extra['gitBlob']
    put('supplemental-authority/'+extra['id']+'/'+pathlib.Path(extra['path']).name,raw)
    put('MANIFEST.json',(json.dumps({'implementation':head,'base':base,'bundlePrerequisite':bundle_base,'members':rows},indent=2)+'\n').encode())
with zipfile.ZipFile(packet) as z:
    assert z.testzip() is None
    for row in json.loads(z.read('MANIFEST.json'))['members']:verify(z.read(row['path']),row)
result={'implementation':head,'base':base,'bundlePrerequisite':bundle_base,'packet':str(packet),'bytes':len(data(packet)),
    'sha256':hashlib.sha256(data(packet)).hexdigest(),'members':len(rows),'sourceInputsMatchedGit':len(report['sourceHashes']),
    'evidenceFilesMatchedGit':len(evidence_files),'sourceBindings':34,'supplementalAuthorities':1}
(artifact/'REVIEW_PACKET.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps(result))
