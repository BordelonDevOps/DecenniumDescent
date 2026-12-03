from pathlib import Path
import json,hashlib,zipfile,re,subprocess
W=Path('/workspace/scratch/d6e493f47afd/soldier_sniper_review');O=W.parent/'soldier_sniper_review_output'
E=W/'docs/unity/evidence/2026-12-03-soldier-sniper-shot';F=E/'validation/run-20261203T192953559Z-a64e347d';R=W.parent/'DecenniumDescent';C='1cf42894bb48cf39acaf8a6553c6ca612b65387e'
sha=lambda b:hashlib.sha256(b).hexdigest();read=lambda p:json.loads(p.read_text(encoding='utf-8-sig'))
a={'scope':'Read-only packaged-byte, source/Git and retained-producer-report audit. No fresh gameplay execution/compilation/Unity.','errors':[]}
def ck(v,s):
 if not v:a['errors'].append(s)
zp=W.parent/'upload/Soldier_Sniper_Review_run-20261203T192953559Z-a64e347d.zip';b=zp.read_bytes();a['outer']={'bytes':len(b),'sha256':sha(b)}
ck(len(b)==6712972 and sha(b)=='d1de2b80150529e398c6b23144658ef46b8db871c5c873ed7bf23edbd9a31b22','outer identity')
m=read(W/'REVIEW_PACKET_MANIFEST.json')['items']
with zipfile.ZipFile(zp) as z:
 ns=z.namelist();ck(len(ns)==len(set(ns))==74 and len(m)==73,'outer membership counts');ck(set(ns)=={x['path'] for x in m}|{'REVIEW_PACKET_MANIFEST.json'},'outer membership set')
 for x in m:
  b=z.read(x['path']);ck(len(b)==x['bytes'] and sha(b)==x['sha256'],'manifest '+x['path']);ck(b==(W/x['path']).read_bytes(),'extraction '+x['path'])
a['outer'].update(members=74,manifest_items=73)
build=read(F/'results.json');sm={x['path'].replace('\\','/'):x['sha256'] for x in build['sourceHashes']};ck(len(sm)==len(build['sourceHashes'])==643,'build source count')
sb={}
with zipfile.ZipFile(W/'artifacts/compiled-sources.zip') as z:
 ns=z.namelist();ck(len(ns)==len(set(ns))==643 and set(ns)==set(sm),'nested inventory')
 for n in ns:
  b=z.read(n);sb[n]=b;ck(sha(b)==sm[n],'nested hash '+n);ck(b==(W/'source'/n).read_bytes(),'nested extracted '+n)
a['compiler_inputs']={'nested_count':len(sb),'final_build_inventory_count':len(sm)}
g={'engine/'+n:b for n,b in sb.items()}
for x in m:
 if x['path'].startswith(('docs/','DescentReviewChanges/','engine/')):g[x['path']]=(W/x['path']).read_bytes()
import os,io
batch=''.join(C+':'+n+'\n' for n in g).encode()
proc=subprocess.run(['git','-C',str(R),'cat-file','--batch'],input=batch,capture_output=True,env=dict(os.environ,GIT_NO_LAZY_FETCH='1',GIT_TERMINAL_PROMPT='0'),timeout=90)
stream=io.BytesIO(proc.stdout)
missing_local=[];direct_matches=0
for n,b in g.items():
 h=stream.readline().decode().strip()
 if h.endswith(' missing'):missing_local.append(n);continue
 if not h:ck(False,'Git empty output '+n);continue
 _,typ,size=h.split();raw=stream.read(int(size));assert stream.read(1)==b'\n';ck(typ=='blob' and raw==b,'Git bytes '+n);direct_matches+=int(typ=='blob' and raw==b)
ck(proc.returncode==0,'Git cat-file exit')
tree=subprocess.run(['git','-C',str(R),'ls-tree','-r','-z',C],capture_output=True,env=dict(os.environ,GIT_NO_LAZY_FETCH='1',GIT_TERMINAL_PROMPT='0'),timeout=30)
ck(tree.returncode==0,'Git ls-tree exit')
entries={}
for row in tree.stdout.split(b'\0'):
 if not row:continue
 meta,path=row.split(b'\t',1);mode,kind,oid=meta.decode().split();entries[path.decode()]=(kind,oid)
for n,b in g.items():
 oid=hashlib.sha1(('blob '+str(len(b))+'\0').encode()+b).hexdigest()
 ck(entries.get(n)==('blob',oid),'Git tree blob identity '+n)
a['git_binding']={'commit':C,'compiler_inputs':643,'additional_tracked_packet_files':len(g)-643,'total_tree_blob_identities_compared':len(g),'direct_local_blob_bytes_compared':direct_matches,'locally_absent_blob_objects':missing_local,'method':'All archive bytes independently Git-blob SHA1 hashed and matched to exact commit tree IDs; available local blob objects also byte-compared. No missing object hydrated and no checkout/ref mutation.'}
q=read(E/'QUALIFICATION_SUMMARY.json');dll={p.name:sha(p.read_bytes()) for p in (W/'artifacts').glob('*.dll')};ck(len(dll)==4,'dll count')
for x in q['binaryHashes']:ck(dll[Path(x['path']).name]==x['sha256'],'qualification dll '+x['path'])
ck(sha((W/'artifacts/compiled-sources.zip').read_bytes())==q['compiledSourceArchive']['sha256'],'qualification source zip')
rs={str(p.relative_to(F)):read(p) for p in sorted(F.glob('*/results.json'))}
for n,d in rs.items():
 ck({x['path'].replace('\\','/'):x['sha256'] for x in d['sourceHashes']}==sm,'final source identity '+n)
 ck({Path(x['path']).name:x['sha256'] for x in d['binaryHashes']}==dll,'final dll identity '+n);ck(d['status']=='PASS','final nonPASS '+n)
a['same_candidate']={'reports_compared':len(rs),'source_count_each':643,'binary_count_each':4,'dll_hashes':dll}
f=next(d for n,d in rs.items() if n.startswith('focused'));fn=[c['Name'] for c in f['cases']]
ck(f['passed']==f['selectedTotal']==f['testsDiscovered']==len(fn)==len(set(fn))==26 and f['failed']==0,'focused counts')
ck(all(c['Passed'] and not c['Error'] for c in f['cases']),'focused rows')
a['focused']={'count':26,'isolated_names':sum('isolated' in n for n in fn),'other_names':sum('isolated' not in n for n in fn),'names':fn}
s=sorted([d for n,d in rs.items() if n.startswith('regression')],key=lambda x:x['shardIndex']);rn=[c['Name'] for d in s for c in d['cases']];ordered=sorted(rn)
ck(len(rn)==len(set(rn))==1813,'regression name count')
for i,d in enumerate(s):
 ck(d['shardIndex']==i and d['shardCount']==4 and d['selectedTotal']==1813,'shard identity '+str(i))
 ck(d['passed']==d['testsDiscovered']==len(d['cases'])==[454,453,453,453][i] and d['failed']==0,'shard counts '+str(i))
 ck(all(c['Passed'] and not c['Error'] for c in d['cases']),'shard rows '+str(i));ck([c['Name'] for c in d['cases']]==ordered[i::4],'shard modulo partition '+str(i))
src=W/'source/com.decennium.foundation/Tests/EditMode';regs=[]
for p in src.glob('*.cs'):regs+=re.findall(r'\bcases\.Add\(\s*"([^"\r\n]+)"\s*,',p.read_text())
add_count=len(regs);regs+=re.findall(r'\["([^"\r\n]+)"\]\s*=\s*\(\)\s*=>',(src/'FoundationCases.cs').read_text());dict_count=len(regs)-add_count
regs+=['mgt02_work_control_model_mining_pending_native_advance','mgt02_work_control_model_mining_pending_explicit_resume']
ck(len(regs)==len(set(regs))==1813 and set(regs)==set(rn),'static source registration reconciliation')
t=read(E/'REGRESSION_TERMINALS.json');ck(len(t['runs'])==4 and all(x['exitCode']==0 for x in t['runs']),'retained terminal exits')
a['regression']={'unique_reported_cases':1813,'shard_counts':[len(d['cases']) for d in s],'source_registration_reconstruction':{'literal_Add_calls':add_count,'dictionary_entries':dict_count,'explicit_two_variant_registration':2},'static_source_set_equals_report_set':set(regs)==set(rn),'retained_terminal_exit_codes':[x['exitCode'] for x in t['runs']],'latest_finish':max(d['finishedUtc'] for d in s)}
five=next(d for n,d in rs.items() if n.startswith('five-paths'));names=[x['name'] for x in five['paths']];ck(names==['native','typed','console','file-restore-typed','file-restore-console'],'five paths names')
ck(len(five['paths'])==5 and all(x['status']=='PASS' for x in five['paths']) and five['checks']==53,'five paths results');shots=[x['shot'] for x in five['paths']];ck(all(x==shots[0] for x in shots),'five shot equality')
expected={'ActionCostCommitted':1,'BonusActionCostCommitted':1,'ProjectilesCommitted':1,'SelectedAttackDie':18,'DamageDice':[6],'BaseDieSides':12,'DexterityModifier':0,'OtherModifier':2,'AmmunitionModifier':3,'Concealed':False,'DamageBeforeDefense':11,'DamageAfterDefense':11}
for k,v in expected.items():ck(shots[0].get(k)==v,'shot arithmetic '+k)
sv=W/'artifacts/five-paths-20261203T193141144Z';raw=[(sv/(n+'.ddsave')).read_bytes() for n in names];ck(all(x==raw[0] for x in raw),'five canonical save equality')
a['five_paths']={'names':names,'checks':53,'check_source_derivation':'9 unconditional checks per path*5 +4 committed comparisons +4 continued comparisons','continued_save_bytes':len(raw[0]),'continued_save_sha256':sha(raw[0]),'all_continued_bytes_equal':all(x==raw[0] for x in raw),'reported_shot':shots[0],'scope':five['scope']}
for x in q['publishedReports']:
 p=W/x['path'];ck(p.is_file() and len(p.read_bytes())==x['bytes'] and sha(p.read_bytes())==x['sha256'],'published report pin '+x['path'])
for x in q['localFocusedSaveInventory']:
 p=W/'artifacts'/x['path'].split('run-20261203T192953559Z-a64e347d/',1)[1];ck(p.is_file() and len(p.read_bytes())==x['bytes'] and sha(p.read_bytes())==x['sha256'],'selected save pin '+x['path'])
st=read(E/'validation/static-20261203T193139210Z-b243795e/results.json');ck(st['status']=='PASS','static package status');a['package']={'status':st['status']}
a['limitations']=['No new compilation, gameplay tests, full regression or Unity execution performed by this auditor. Historical exits are retained observations, not newly witnessed terminals.','FoundationCases.Names() was not executed; source registration set was reconstructed and compared exactly to the reported1813 names.','Existing tools/ConnectedExpeditionV1.ps1 is pinned by five-path report but absent from this packet; exact Git object is available for root inspection.','Remote refs and working-tree/index cleanliness not established by packet audit. Exact existing Git blobs were independently compared.','Five paths qualify the bounded Soldier1 prepared shot and two starts, not exact Campfire Soldier4 or complete explore/acquire/manage gameplay.']
a['pass']=not a['errors'];(O/'evidence_audit.json').write_text(json.dumps(a,indent=2)+'\n');(O/'regression_names.txt').write_text('\n'.join(ordered)+'\n')
print(json.dumps({k:a[k] for k in ['outer','compiler_inputs','git_binding','same_candidate','regression','package','errors','pass']},indent=2))
