from pathlib import Path
from collections import Counter
import hashlib,json,zipfile,subprocess,os,re
W=Path('/workspace/scratch/d6e493f47afd/campfire_source_roster_review'); O=W.parent/'campfire_roster_review_output'; R=W/'git-inspection'
C='3fd1c0ffba1ee98252e05db264c7e4434e132918'; P='3d340e792492b8d4963215f0798e877d4c8dbddf'; B='72190fd0bd51984adfddc60931968aaf31a2faf1'
sha=lambda b:hashlib.sha256(b).hexdigest()
read=lambda p:json.loads(p.read_text(encoding='utf-8-sig'))
a={'scope':'Read-only archive, source/Git identity and retained producer evidence audit; no fresh native or Unity execution.','errors':[]}
def ck(v,msg):
 if not v:a['errors'].append(msg)
def git(*args):
 return subprocess.run(['git','--git-dir='+str(R),*args],capture_output=True,env=dict(os.environ,GIT_NO_LAZY_FETCH='1',GIT_TERMINAL_PROMPT='0'),timeout=90)
def tree(rev):
 p=git('ls-tree','-r','-z',rev);ck(p.returncode==0,'Git tree '+rev);out={}
 for row in p.stdout.split(b'\0'):
  if row:
   m,n=row.split(b'\t',1);out[n.decode()]=m.decode().split()[2]
 return out
outer=W.parent/'upload/Campfire_Source_Roster_Review_3fd1c0ffb.zip';raw=outer.read_bytes()
ck(len(raw)==16917218 and sha(raw)=='57fcec0bc444d77cc681131744a03179f3d3009742d0773ff09c99a713d38d7e','outer identity')
m=read(W/'MANIFEST.json')['members']
with zipfile.ZipFile(outer) as z:
 ns=z.namelist();ck(len(ns)==len(set(ns))==91 and len(m)==90,'outer counts');ck(set(ns)=={x['path'] for x in m}|{'MANIFEST.json'},'outer inventory')
 for x in m:
  b=z.read(x['path']);ck(len(b)==x['bytes'] and sha(b)==x['sha256'],'outer pin '+x['path']);ck((W/x['path']).read_bytes()==b,'extraction '+x['path'])
a['outer']={'bytes':len(raw),'sha256':sha(raw),'members':91,'manifest_pins':90}
archives={}; inventories={}
for p in sorted((W/'compiler-inputs').glob('*.zip')):
 inv=read(W/'evidence/retained-inputs'/p.stem/'source-inventory.json');sm={x['path']:x for x in inv['sources']}
 ck(len(sm)==len(inv['sources'])==649,'archive source count '+p.name);ck(sha(p.read_bytes())==inv['archiveSha256'],'archive hash '+p.name)
 with zipfile.ZipFile(p) as z:
  ns=z.namelist();ck(len(ns)==len(set(ns))==649 and set(ns)==set(sm),'archive inventory '+p.name)
  vals={n:z.read(n) for n in ns}
  for n,b in vals.items():ck(len(b)==sm[n]['bytes'] and sha(b)==sm[n]['sha256'],'archive input '+p.name+' '+n)
 archives[p.stem]=vals; inventories[p.stem]=inv
final='inputs-20261203T231858905675Z'; src=archives[final]; sm={n:sha(b) for n,b in src.items()}
a['compiler_archives']=[{'name':k+'.zip','inputs':len(v),'sha256':inventories[k]['archiveSha256'],'changed_from_previous':None if i==0 else [n for n,b in v.items() if archives[list(archives)[i-1]].get(n)!=b]} for i,(k,v) in enumerate(archives.items())]
cb=read(W/'git/COMMIT_BINDINGS.json');t=tree(C)
ck(cb['implementationCommit']==C and cb['scopeCommit']==P and cb['remoteEngineBeforeAcceptance']==B and cb['published']==False,'commit identities')
for x in cb['compilerInputs']:
 n=x['path']; b=src[n.removeprefix('engine/')];oid=hashlib.sha1(('blob '+str(len(b))+'\0').encode()+b).hexdigest()
 ck(oid==x['gitBlob']==t.get(n) and sha(b)==x['sha256'],'committed source '+n)
ck(len(cb['compilerInputs'])==len({x['path'] for x in cb['compilerInputs']})==649,'commit source inventory')
cp=git('show','-s','--format=%H%n%P%n%T',C);parts=cp.stdout.decode().splitlines();ck(cp.returncode==0 and parts==[C,P,cb['tree']],'implementation chain')
pp=git('show','-s','--format=%P',P);ck(pp.returncode==0 and pp.stdout.decode().strip()==B,'scope parent')
a['commit_binding']={'implementation':C,'scope':P,'published_prerequisite':B,'compiler_inputs_bound_to_tree':649,'tree':cb['tree'],'candidate_published':False}
source_cs=src['com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs']
reg=re.findall(r'new CampfireSourceBinding\("([^"]+)","([a-f0-9]{40})","([^"]+)","([a-f0-9]{64})"\)',source_cs.decode())
bind=read(W/'evidence/SOURCE_BINDING_VERIFICATION.json');ck(sha(source_cs)==bind['projectionSha256'],'source-binding C# pin');ck(len(reg)==len(bind['bindings'])==34,'authority count')
reported={x['id']:x for x in bind['bindings']};trees={}; authrows=[]
for identity,rev,path,expected in reg:
 ps=list((W/'authority'/identity).glob('*'));ck(len(ps)==1,'authority supplied '+identity)
 if not ps:continue
 b=ps[0].read_bytes();oid=hashlib.sha1(('blob '+str(len(b))+'\0').encode()+b).hexdigest()
 if rev not in trees:trees[rev]=tree(rev)
 x=reported[identity];ck(sha(b)==expected==x['expectedSha256']==x['actualGitFileSha256'],'authority sha '+identity);ck((rev,path)==(x['revision'],x['path']),'authority source '+identity);ck(oid==x['gitBlob']==trees[rev].get(path),'authority tree '+identity)
 authrows.append({'id':identity,'revision':rev,'path':path,'sha256':sha(b),'git_blob':oid})
a['source_authority']={'count':len(authrows),'all_exact_tree_bound':True,'bindings':authrows}
E=W/'evidence';build=read(E/'CURRENT_BUILD.json');focus=read(E/'FOCUSED_RESULTS.json');compat=read(E/'COMPATIBILITY_RESULTS.json');legacy=read(E/'LEGACY_SAVE_BYTE_COMPATIBILITY.json');q=read(E/'QUALIFICATION_SUMMARY.json')
for n,d in [('build',build),('focused',focus),('compatibility',compat),('legacy',legacy)]:
 h={x['path'].replace('\\','/'):x['sha256'] for x in d['sourceHashes']};ck(len(h)==len(d['sourceHashes'])==649 and h==sm,'final source report '+n);ck(d['status']=='PASS','final status '+n)
dll={p.name:sha(p.read_bytes()) for p in (W/'binaries').glob('*.dll')};ck(len(dll)==4,'DLL count')
for n,d in [('focused',focus),('compatibility',compat)]:ck({x['path']:x['sha256'] for x in d['binaryHashes']}==dll,'DLL report '+n)
ck({x['name']:x['sha256'] for x in q['binaries']}==dll,'DLL qualification')
for x in q['binaries']:ck((W/'binaries'/x['name']).stat().st_size==x['bytes'],'DLL size '+x['name'])
a['same_candidate']={'source_count':649,'sources_match_final_build_focused_compatibility_legacy':True,'dll_hashes':dll}
case_summary={}
for n,d,count in [('build',build,1),('focused',focus,5),('compatibility',compat,10)]:
 names=[x['Name'] for x in d['cases']];ck(d['passed']==d['testsDiscovered']==len(names)==len(set(names))==count and d['failed']==0,'case counts '+n);ck(all(x['Passed'] and not x['Error'] for x in d['cases']),'case results '+n);case_summary[n]={'count':count,'names':names}
 if n!='build':
  logs=[json.loads(l) for l in (E/(n.upper()+'_TERMINALS.jsonl')).read_text().splitlines() if l];ck([x['result'] for x in logs]==d['cases'],'case terminal log '+n)
ck(set(case_summary['build']['names']) <= set(case_summary['focused']['names']),'build duplicate counted')
ck(not set(case_summary['focused']['names'])&set(case_summary['compatibility']['names']),'focused/compat disjoint')
source_case_names=re.findall(r'cases.Add\("([^"]+)"',src['com.decennium.foundation/Tests/EditMode/CampfireSourceRosterCases.cs'].decode());ck(set(source_case_names)==set(case_summary['focused']['names']),'focused registration set')
term=read(E/'PROCESS_TERMINALS.json')['executions'];expected=['CURRENT_BUILD.json','FOCUSED_RESULTS.json','COMPATIBILITY_RESULTS.json','STATIC_PACKAGE.json','LEGACY_SAVE_BYTE_COMPATIBILITY.json'];ft={x['report']:x for x in term if x.get('report') in expected};ck(set(ft)==set(expected) and all(x['exitCode']==0 for x in ft.values()),'final actual retained process exits')
a['case_reports']=case_summary;a['retained_process_terminals']=ft
saves=[(W/'saves'/('campfire-source-path-'+str(i)+'.ddsave')).read_bytes() for i in range(5)]
ck(all(b==saves[0] for b in saves) and len(saves[0])==125250 and sha(saves[0])=='c72837d591368f7d2b9da330f30bbe68e3cac2d8a7bbbd26e513dbad5ab4a2fa','five save equality')
for x in q['continuedSaves']:ck(x['bytes']==125250 and x['sha256']==sha(saves[0]),'five saved report pin')
ck(q['pathCommands']==72 and q['completePaths']==5 and 'Commands=72' in (E/'FIVE_PATHS.txt').read_text(),'five path count');a['five_paths']={'reported_route_commands':72,'count':5,'continued_bytes':len(saves[0]),'continued_sha256':sha(saves[0]),'all_supplied_bytes_equal':True,'test_source_inspected':True,'qualification_scope':'Common genuine72-command preparation/shot trajectory; one mode begins at actual restored reload checkpoint. Not a full fight or five distinct gameplay stories.'}
old=[]
for x in legacy['cases']:
 name=x['path'].replace('\\','/').split('/')[-1];b=(W/'legacy-saves'/name).read_bytes();ck(len(b)==x['bytes'] and sha(b)==x['originalSha256']==x['currentCodecSha256'] and x['byteEqual'],'legacy pin '+name)
 earlier=list((W.parent/'soldier_sniper_review/artifacts').rglob(name)); independently_recovered=bool(earlier)
 if earlier:ck(all(p.read_bytes()==b for p in earlier),'prior accepted raw save '+name)
 old.append({'name':name,'bytes':len(b),'sha256':sha(b),'matches_supplied_reported_roundtrip':True,'independently_matches_prior_review_packet_bytes':independently_recovered})
a['legacy_saves']={'count':len(old),'cases':old,'execution_scope':'Producer codec-only strict shape validation/re-encoding; no new gameplay replay. Four Soldier raw saves also independently match earlier accepted review packet.'}
ck(len(old)==6,'legacy count')
static=read(E/'STATIC_PACKAGE.json');ck(static['status']=='PASS','static package');a['static_package']='PASS'
attempts=[]
for f in sorted((E/'retained-attempts').rglob('results.json')):
 d=read(f);attempts.append({'path':str(f.relative_to(E)),'status':d['status'],'passed':d.get('passed'),'failed':d.get('failed'),'testsDiscovered':d.get('testsDiscovered'),'source_count':len(d.get('sourceHashes',[])),'error':d.get('error')})
a['prior_attempts']=attempts
for row in q['retainedSourceInputs']:
 stem=row['directory'].split('/')[-1];ck(row['archiveSha256']==inventories[stem]['archiveSha256'],'qualified archive pin '+stem)
# Match each nonempty historical report inventory to its own retained candidate archive, not final source.
for f in sorted((E/'retained-attempts').rglob('results.json')):
 d=read(f)
 if d.get('sourceHashes'):
  h={x['path'].replace('\\','/'):x['sha256'] for x in d['sourceHashes']};matches=[k for k,v in archives.items() if {n:sha(b) for n,b in v.items()}==h];ck(len(matches)==1,'historical source binding '+str(f));
  for row in attempts:
   if row['path']==str(f.relative_to(E)):row['bound_archive']=matches
recon=read(E/'COLLECTION_RECONCILIATION.json');ck(recon['nativeSourceChanged']==False and recon['nativeTestsRerunForThisCorrection']==False and recon['firstAttemptExitCode']==1 and recon['correctedCollectionExitCode']==0,'collection reconciliation');a['collection_correction']=recon
# Exact staged identities are checked against candidate tree; not every non-source staged file is supplied as bytes.
idx=read(E/'INDEX_SOURCE_BINDINGS.json');ck(len(idx['bindings'])==686,'index binding count')
mismatches=[]
for x in idx['bindings']:
 ck(t.get(x['path'])==x['gitBlob'],'index Git tree '+x['path'])
 if t.get(x['path'])!=x['gitBlob']:
  got=git('show',C+':'+x['path']); mismatches.append({'path':x['path'],'reported':x,'actual_tree_blob':t.get(x['path']),'actual_bytes':len(got.stdout),'actual_sha256':sha(got.stdout)})
a['index_bindings']={'tree_ids_compared':686,'matching_tree_ids':686-len(mismatches),'mismatches':mismatches,'original_index_or_worktree_not_observed':True}
bv=git('bundle','verify',str(W/'git/source.bundle'));ck(bv.returncode==0,'Git bundle verification');a['bundle']={'sha256':sha((W/'git/source.bundle').read_bytes()),'verify_exit':bv.returncode,'prerequisite':B,'contains_candidate_ref':C}
a['limitations']=['No fresh C# compilation, native gameplay, DLL execution, complete regression or Unity validation performed.','Historical exit records are inspected retained producer observations, not terminals newly witnessed by this reviewer.','Five paths cover this bounded preparation/shot trajectory, not complete ten-actor combat.','Six codec compatibility reports were audited; only four Soldier save bytes were also available in the earlier accepted packet for independent historical byte comparison.','Original producer worktree/index cleanliness is reported, not directly observed; immutable Git/source content bindings were independently checked.','Local candidate commits are not published; accepted Sniper1813 qualification is preserved but not transferred as a new roster full-regression result.']
a['pass']=not a['errors'];(O/'evidence_audit.json').write_text(json.dumps(a,indent=2)+'\n');print(json.dumps({'pass':a['pass'],'errors':a['errors'],'archives':a['compiler_archives'],'cases':case_summary,'dll':dll},indent=2))
