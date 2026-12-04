"""Build a review packet from already committed, qualified inputs; no test execution."""
import hashlib,io,json,pathlib,subprocess,zipfile
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-smite'
base='32f7b616f8bbaa53c9f6fa89ca935f6f581885d2'
bundle_base='56b1207120a2ab95647406ce339bbb467d756b9a'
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
assert summary['compilerInputs']==len(report['sourceHashes'])==708
specs=[head+':engine/'+r['path'].replace('\\','/') for r in report['sourceHashes']]
for row,committed in zip(report['sourceHashes'],blobs(specs)):
    raw=data(root/'engine'/row['path']);verify(raw,row);assert raw==committed,row['path']
evidence_files=sorted(tree(evidence))
for p,committed in zip(evidence_files,blobs([head+':'+p.relative_to(root).as_posix() for p in evidence_files])):
    assert data(p)==committed,p
prior_publication=root/'docs/unity/evidence/2026-12-03-campfire-lay-on-hands/PUBLICATION_CONFIRMATION.json'
assert data(prior_publication)==blobs([head+':'+prior_publication.relative_to(root).as_posix()])[0]
packet=root.parent/('Campfire_MercifulSmite_Review_'+head[:9]+'.zip')
bundle=artifact/('campfire-smite-'+head[:9]+'.bundle')
subprocess.run(['git','bundle','create',str(bundle),bundle_base+'..HEAD'],cwd=root,check=True,capture_output=True)
subprocess.run(['git','bundle','verify',str(bundle)],cwd=root,check=True,capture_output=True)
rows=[];seen=set()
with zipfile.ZipFile(packet,'w',zipfile.ZIP_DEFLATED) as z:
    def put(name,raw):
        assert name not in seen,name
        seen.add(name);z.writestr(name,raw);rows.append({'path':name,'bytes':len(raw),'sha256':hashlib.sha256(raw).hexdigest()})
    path_lines='\n'.join(f"- {p['state']}: {p['modes']} complete modes, {p['commands']} commands each, identical {p['bytes']}-byte final saves." for p in summary['completePaths'])
    limits='\n'.join('- '+x for x in summary['limits'])
    readme=f'''# Actual Campfire Merciful Smite review

Exact implementation/evidence head: {head}
Published accepted predecessor: {base}
Git bundle prerequisite: {bundle_base} (accepted Lay on Hands implementation).

The bundle includes Lay on Hands' documentation-only acceptance/publication commit and this exact Merciful Smite candidate. The runtime diff is against the published predecessor. This packet makes no publication or GPT-acceptance claim for the candidate.

Start with evidence/README.md, MODULE_DEFINITION.md, GPT_COMPOSITION_CONCURRENCE.json, QUALIFICATION_SUMMARY.json and the three independent static reviews. All {summary['compilerInputs']} compiler inputs match raw committed Git blobs. All evidence files match their committed bytes. Exact compiler archives from every retained candidate, {len(summary['binaryHashes'])} final DLLs, actual reports/saves, {len(summary['legacySavedBytes'])} accepted old-save inputs, {summary['sourceBindingCount']} compiled source bindings and {summary['supplementalAuthorityCount']} separately pinned supplemental references are included. The manifest binds every payload.

The final qualification summary records {summary['focused']['passed']}/{summary['focused']['total']} focused and {summary['compatibility']['passed']} distinct affected compatibility cases passing on the same assemblies. The direct build case is included in the focused count. Static validation and actual older-save byte compatibility passed. Failed candidate reports, source archives and original outcomes are retained separately; no failed run is relabeled as a final pass.

{path_lines}

The complete paths use actual Heavy Blow injuries, frozen own-turn hit offers, normal and critical elected Smite, separately retained weapon/radiant damage, full total healing allocation, actual Cleric Rite, shared Mercy, positive caps, finite RP exhaustion and continued attack. Separate focused routes retain genuine composite KO/stability/death and dropped hammer, zero radiant-derived pool, off-turn exclusion, current caster/inventory/recipient authority, pure finite discovery, rollback/retry and malformed-save rejection. Mechanical controls retain their explicit labels.

{limits}

Return bounded acceptance or concrete blockers, distinguishing fresh execution from source/retained-report inspection. Blessing of the Meek and remaining selected consumers follow the approved order only after actual review, concurrence and verified publication. No successor implementation is included here.
'''
    put('README_FOR_GPT.md',readme.encode())
    put('git/campfire-smite.bundle',data(bundle))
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
    extras=read(evidence/'SUPPLEMENTAL_AUTHORITIES.json')['authorities'];assert len(extras)==3
    for extra,raw in zip(extras,blobs([x['revision']+':'+x['path'] for x in extras])):
        verify(raw,extra,'expectedSha256')
        assert subprocess.check_output(['git','rev-parse',extra['revision']+':'+extra['path']],cwd=root,text=True).strip()==extra['pinnedGitBlob']
        put('supplemental-authority/'+extra['id']+'/'+pathlib.Path(extra['path']).name,raw)
    put('MANIFEST.json',(json.dumps({'implementation':head,'base':base,'bundlePrerequisite':bundle_base,'members':rows},indent=2)+'\n').encode())
with zipfile.ZipFile(packet) as z:
    assert z.testzip() is None
    for row in json.loads(z.read('MANIFEST.json'))['members']:verify(z.read(row['path']),row)
result={'implementation':head,'base':base,'bundlePrerequisite':bundle_base,'packet':str(packet),'bytes':len(data(packet)),
    'sha256':hashlib.sha256(data(packet)).hexdigest(),'members':len(rows),'sourceInputsMatchedGit':len(report['sourceHashes']),
    'evidenceFilesMatchedGit':len(evidence_files),'sourceBindings':34,'supplementalAuthorities':3}
(artifact/'REVIEW_PACKET.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps(result))
