"""Build a review packet from already committed, qualified inputs; no test execution."""
import hashlib,io,json,pathlib,subprocess,zipfile
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-03-campfire-blessing'
base='8030d44b4786592b2d6a46e73427e61f1b576e54'
bundle_base='c31870916b2f1aba9b601805fe55840341edb688'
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
assert summary['compilerInputs']==len(report['sourceHashes'])>0
specs=[head+':engine/'+r['path'].replace('\\','/') for r in report['sourceHashes']]
for row,committed in zip(report['sourceHashes'],blobs(specs)):
    raw=data(root/'engine'/row['path']);verify(raw,row);assert raw==committed,row['path']
required=['README.md','MODULE_DEFINITION.md','GPT_COMPONENT_ACTIVITY_CONCURRENCE.json','QUALIFICATION_SUMMARY.json',
    'INDEPENDENT_ROOT_REVIEW.json','INDEPENDENT_EFFECTS_REVIEW.json','INDEPENDENT_CORE_PERSISTENCE_REVIEW.json','INDEPENDENT_TEST_REVIEW.json',
    'PREBUILD_TERMINALS.json','TERMINAL_EVIDENCE.json','FAILED_CANDIDATE_TERMINALS.json']
for name in required:assert (evidence/name).is_file(),name
evidence_files=sorted(tree(evidence))
for p,committed in zip(evidence_files,blobs([head+':'+p.relative_to(root).as_posix() for p in evidence_files])):
    assert data(p)==committed,p
prior_publication=root/'docs/unity/evidence/2026-12-03-campfire-smite/PUBLICATION_CONFIRMATION.json'
assert data(prior_publication)==blobs([head+':'+prior_publication.relative_to(root).as_posix()])[0]
packet=root.parent/('Campfire_BlessingOfTheMeek_Review_'+head[:9]+'.zip')
assert not packet.exists(),'Refuse to overwrite an existing review packet.'
bundle=artifact/('campfire-blessing-'+head[:9]+'.bundle')
assert not bundle.exists(),'Refuse to overwrite an existing review bundle.'
subprocess.run(['git','bundle','create',str(bundle),bundle_base+'..HEAD'],cwd=root,check=True,capture_output=True)
subprocess.run(['git','bundle','verify',str(bundle)],cwd=root,check=True,capture_output=True)
rows=[];seen=set()
with zipfile.ZipFile(packet,'w',zipfile.ZIP_DEFLATED) as z:
    def put(name,raw):
        assert name not in seen,name
        seen.add(name);z.writestr(name,raw);rows.append({'path':name,'bytes':len(raw),'sha256':hashlib.sha256(raw).hexdigest()})
    path_lines='\n'.join(f"- {p['state']}: {p['modes']} complete modes, {p['commands']} commands each, identical {p['bytes']}-byte final saves." for p in summary['completePaths'])
    limits='\n'.join('- '+x for x in summary['limits'])
    readme=f'''# Actual Campfire Blessing of the Meek review

Exact implementation/evidence head: {head}
Published accepted predecessor: {base}
Git bundle prerequisite: {bundle_base} (accepted Merciful Smite implementation).

The bundle includes Smite's documentation-only acceptance/publication commit and this exact Blessing candidate. Runtime diff is against the published predecessor. This packet makes no publication or GPT-acceptance claim for the candidate.

Start with evidence/README.md, MODULE_DEFINITION.md, GPT_COMPONENT_ACTIVITY_CONCURRENCE.json, QUALIFICATION_SUMMARY.json and the four independent static reviews. All {summary['compilerInputs']} compiler inputs match raw committed Git blobs. All evidence files match their committed bytes. Exact archives from every retained candidate, {len(summary['binaryHashes'])} final DLLs and {len(summary['earlierCandidateBinaryHashes'])} separately identified earlier-candidate DLLs, actual reports/saves, {len(summary['legacySavedBytes'])} accepted old-save inputs, {summary['sourceBindingCount']} compiled source bindings and {summary['supplementalAuthorityCount']} separately pinned supplemental references are included. The manifest binds every payload.

The verified qualification summary records {summary['focused']['passed']}/{summary['focused']['total']} focused and {summary['compatibility']['passed']} distinct disjoint compatibility cases. The direct build case is included in focused, not counted again. Actual final terminal exits are retained separately from report statuses. Every earlier candidate's reports, source archive and saved artifacts remains separately identified; failed static reports also remain unchanged.

{path_lines}

Review the exact retained cases for actual healing, strict preheal half threshold, caster-nextStart AC, original-gain Mercy, source-owned RP/Dissonance/Refrain, one-use direct-hit entitlement including OA, explicit V/S/F hand/focus binding, paid-activity versus passive cooling, authority, retries, restoration and integrity controls. This paragraph describes the requested review surface; individual genuine/mechanical distinctions are controlled by the retained evidence and source, not this packaging script. No unreachable high-strain state is promoted to an earned finite-RP4 history.

{limits}

Return bounded acceptance or concrete blockers, distinguishing fresh execution from source/retained-report inspection. Genuine Thief poison-to-Cleric-cure and the later encounter/full-fight dependencies retain their approved order. No successor implementation is included here.
'''
    put('README_FOR_GPT.md',readme.encode())
    put('git/campfire-blessing.bundle',data(bundle))
    put('git/candidate.diff',subprocess.check_output(['git','diff','--binary',base,head,'--','engine/com.decennium.foundation'],cwd=root))
    put('predecessor/PUBLICATION_CONFIRMATION.json',data(prior_publication))
    for p in evidence_files:put('evidence/'+p.relative_to(evidence).as_posix(),data(p))
    for row in summary['compilerArchives']:
        p=artifact/row['directory']/'compiler-inputs.zip';raw=data(p)
        assert hashlib.sha256(raw).hexdigest()==row['archiveSha256'] and len(raw)==row['archiveBytes']
        put('compiler-inputs/'+row['directory']+'/'+p.name,raw)
    for row in summary['binaryHashes']:
        raw=data(artifact/row['path']);verify(raw,row);put('final-build/'+pathlib.PurePosixPath(row['path']).name,raw)
    for row in summary['earlierCandidateBinaryHashes']:
        raw=data(artifact/row['path']);verify(raw,row);put('earlier-candidate-builds/'+row['path'],raw)
    for key,destination in [('saveArtifacts','saved-artifacts/'),('earlierCandidateSaveArtifacts','earlier-candidate-saved-artifacts/')]:
        for row in summary[key]:
            raw=data(artifact/row['path']);verify(raw,row);put(destination+row['path'],raw)
    for row in summary['legacySavedBytes']:
        raw=data(root/'engine'/row['path']);verify(raw,row,'originalSha256')
        put('accepted-save-inputs/'+row['path'].replace('\\','/'),raw)
    bindings=read(evidence/'SOURCE_BINDING_VERIFICATION.json')['bindings'];assert len(bindings)==34
    for row,raw in zip(bindings,blobs([r['revision']+':'+r['path'] for r in bindings])):
        verify(raw,row,'expectedSha256');put('authority/'+row['id']+'/'+pathlib.Path(row['path']).name,raw)
    extras=read(evidence/'SUPPLEMENTAL_AUTHORITIES.json')['authorities'];assert len(extras)==4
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
    'evidenceFilesMatchedGit':len(evidence_files),'sourceBindings':34,'supplementalAuthorities':4}
(artifact/'REVIEW_PACKET.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps(result))
