from pathlib import Path
import hashlib,json,zipfile,re
root=Path('/workspace/scratch/d6e493f47afd')
p=root/'campfire_melee_review';out=root/'campfire_melee_review_output'
def sha(b): return hashlib.sha256(b).hexdigest()
def blob(b): return hashlib.sha1(b'blob '+str(len(b)).encode()+b'\0'+b).hexdigest()
def readj(rel): return json.loads((p/rel).read_text())
def norm(s):return s.replace('\\','/')
report={'checks':{},'limits':['No fresh compilation, DLL/codec/gameplay execution or Unity run.','Actual candidate Git tree and packaging-only chain inspected separately by parent.'], 'findings':[]}
outer=root/'upload/Campfire_Melee_Review_e0240b106.zip'
assert outer.stat().st_size==18049153 and sha(outer.read_bytes())=='196ae4df1a6441d020813fd28474ed35ba30e5a5ad657d96d037aefc3c4220ed'
with zipfile.ZipFile(outer) as z:
 assert z.testzip() is None and len(z.namelist())==193 and len(set(z.namelist()))==193
 manifest=readj('MANIFEST.json');assert len(manifest['members'])==192
 assert set(x['path'] for x in manifest['members'])|{'MANIFEST.json'}==set(z.namelist())
 for x in manifest['members']:
  b=z.read(x['path']);assert len(b)==x['bytes'] and sha(b)==x['sha256'] and b==(p/x['path']).read_bytes()
report['checks']['outer_packet']={'bytes':outer.stat().st_size,'sha256':sha(outer.read_bytes()),'members':193,'manifest_pins':192,'crc':'PASS'}
summary=readj('evidence/QUALIFICATION_SUMMARY.json')
inventories={}; archive_checks=[]
for arc in summary['compilerArchives']:
 d=arc['directory'];inv=readj(f'evidence/inputs/{d}/source-inventory.json');zp=p/f'compiler-inputs/{d}/compiler-inputs.zip'
 assert sha(zp.read_bytes())==inv['archiveSha256']==arc['archiveSha256']
 with zipfile.ZipFile(zp) as z:
  assert z.testzip() is None
  data={norm(n):z.read(n) for n in z.namelist()};assert len(data)==len(z.namelist())==len(inv['sources'])==arc['count']
  for x in inv['sources']:
   b=data[norm(x['path'])];assert len(b)==x['bytes'] and sha(b)==x['sha256']
  inventories[d]={norm(x['path']):x['sha256'] for x in inv['sources']}
 archive_checks.append({'directory':d,'count':len(data),'sha256':sha(zp.read_bytes())})
report['checks']['source_archives']=archive_checks
final=inventories['inputs-20261204T003939618944Z'];assert len(final)==662
build='run-20261204T003940873Z-85ac645e'
reports={}
for label,rel in [('build',f'evidence/runs/{build}/results.json'),('focused','evidence/runs/'+summary['focused']['report']),('compatibility','evidence/runs/'+summary['compatibility']['report']),('legacy',f'evidence/runs/{build}/legacy-save-byte-compatibility.json')]:
 d=readj(rel);reports[label]=d
 assert {norm(x['path']):x['sha256'] for x in d['sourceHashes']}==final
 assert d['status']=='PASS'
for label in ['build','focused','compatibility']:
 d=reports[label];assert d['failed']==0 and all(x['Passed'] for x in d['cases'])
assert reports['build']['passed']==1 and reports['focused']['passed']==17 and reports['compatibility']['passed']==165
names={k:{x['Name'] for x in reports[k]['cases']} for k in ['build','focused','compatibility']}
assert names['build']<=names['focused'] and not names['focused']&names['compatibility'] and len(names['focused'])==17 and len(names['compatibility'])==165
for label in ['focused','compatibility']:
 path=p/('evidence/runs/'+summary[label]['report']);events=[json.loads(s) for s in path.with_name('cases.jsonl').read_text().splitlines()]
 assert [e['result'] for e in events]==reports[label]['cases']
report['checks']['final_cases']={'build':reports['build']['cases'],'focused':reports['focused']['cases'],'compatibility_count':165,'total_distinct':182,'direct_case_included_in_focused':True,'final_source_hash_inventories_match':True,'jsonl_matches':True}
for x in summary['binaryHashes']:
 b=(p/'final-build'/x['path']).read_bytes();assert len(b)==x['bytes'] and sha(b)==x['sha256']
 for label in ['focused','compatibility']:
  y=next(v for v in reports[label]['binaryHashes'] if v['path']==x['path']);assert x['sha256']==y['sha256']
report['checks']['actual_dlls']=summary['binaryHashes']
files=list((p/'saved-artifacts').rglob('*.ddsave'));assert len(files)==len(summary['saveArtifacts'])==78
for x in summary['saveArtifacts']:
 b=(p/'saved-artifacts'/x['path']).read_bytes();assert len(b)==x['bytes'] and sha(b)==x['sha256']
paths=summary['completePaths']['saves'];assert len(paths)==5
blobs=[]
for x in paths:
 b=(p/'saved-artifacts'/x['path']).read_bytes();assert len(b)==127042 and sha(b)==x['sha256']=='f750e87cb9d6492f2146002d43a9da2ce3e6853f140b1e71d3f054ccc4b6b095';blobs.append(b)
assert all(b==blobs[0] for b in blobs)
report['checks']['saved_artifacts']={'count':78,'five_mode_bytes':127042,'five_mode_sha256':sha(blobs[0]),'all_equal':True,'forged_negative_files':[str(x.relative_to(p/'saved-artifacts')) for x in files if 'forged' in x.name]}
legacy=reports['legacy']['cases'];assert len(legacy)==len(summary['legacySavedBytes'])==11
oldmatches=[]
# The six accepted old inputs were retained in prior reviewed packets; the five117 saves were actual final correction outputs.
prior_dirs=[root/'campfire_roster_correction01',root/'campfire_source_roster_review',root/'soldier_sniper_review']
for row in legacy:
 name=Path(norm(row['path'])).name;b=(p/'accepted-save-inputs'/name).read_bytes()
 assert len(b)==row['bytes'] and sha(b)==row['originalSha256']==row['currentCodecSha256'] and row['byteEqual']
 matches=[]
 for d in prior_dirs:
  for f in d.rglob(name):
   if f.is_file() and f.read_bytes()==b:matches.append(str(f.relative_to(root)))
 assert matches, (name,'no prior packet byte match')
 oldmatches.append({'name':name,'wire':row['wire'],'bytes':len(b),'sha256':sha(b),'prior_packet_matches':matches})
report['checks']['legacy_inputs']=oldmatches
# Every compiled binding matches the packaged exact authority bytes and its pinned Git blob identity.
text=(p/'source/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs').read_text()
bindings=re.findall(r'new CampfireSourceBinding\("([^\"]+)","([^\"]+)","([^\"]+)","([^\"]+)"\)',text)
assert len(bindings)==34
recorded=readj('evidence/SOURCE_BINDING_VERIFICATION.json');assert len(recorded['bindings'])==34
for id,rev,path,h in bindings:
 f=p/'authority'/id/Path(path).name;b=f.read_bytes();assert sha(b)==h
 row=next(v for v in recorded['bindings'] if v['id']==id)
 assert row['revision']==rev and row['path']==path and row['expectedSha256']==row['actualGitFileSha256']==h and row['matches'] and row['gitBlob']==blob(b)
report['checks']['authority_bindings']={'count':34,'compiled_source_ids_hashes_match':True,'computed_git_blob_matches_retained_binding':True}
term=readj('evidence/TERMINAL_EVIDENCE.json')['records'];finalterms=[r for r in term if r['operation'].startswith('Final')]
assert len(finalterms)==5 and all(x['exit']==0 for x in finalterms)
report['checks']['final_terminals']=finalterms
prior=[]
for path in sorted((p/'evidence/runs').rglob('results.json')):
 if build in str(path) or 'static' in str(path):continue
 d=json.loads(path.read_text());src={norm(x['path']):x['sha256'] for x in d.get('sourceHashes',[])}
 bound=[k for k,v in inventories.items() if v==src]
 # Failed compilation may report zero input hashes; original inventories remain separately retained.
 if src:assert len(bound)==1
 prior.append({'path':str(path.relative_to(p)),'status':d.get('status'),'passed':d.get('passed'),'failed':d.get('failed'),'coreCompilation':d.get('coreCompilation'),'matching_inventory':bound,'case_errors':[c for c in d.get('cases',[]) if not c.get('Passed')]})
report['checks']['prior_results']=prior
review=readj('evidence/INDEPENDENT_REVIEW.json')
report['checks']['producer_review_limit']={'tests_run':review['testsRun'],'independenceDisclosure':review['independenceDisclosure'],'reviewedAtUtc':review['reviewedAtUtc']}
report['findings'].append({'type':'label_clarification','blocker':False,'detail':'README_FOR_GPT and MANIFEST label packaging head e024 as implementation; owner message distinguishes runtime d612 and packaging e024. Parent independently verifies chain and identical engine tree. Use both explicit identities in final acceptance; no inferred runtime change or rerun.'})
(out/'evidence_audit.json').write_text(json.dumps(report,indent=2)+'\n')
print(json.dumps({'checks':'PASS','members':193,'final_inputs':662,'distinct_tests':182,'source_archives':archive_checks,'legacy':len(oldmatches),'saves':78,'findings':report['findings']},indent=2))
