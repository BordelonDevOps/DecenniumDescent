exec(open('/tmp/int05-audit.py').read().split('results=[]')[0])
import zipfile,collections
ref='56e94e5e7';e=base+'presence-facts/';review=js(ref,e+'review.json');manifest=js(ref,e+'MANIFEST.json');errors=[];checks={}
for group,rows in [('manifest',manifest['files'])]+[(x,review[x]) for x in ['sourcePins','metadataPins','dependencyPins']]:
 ok=0
 for x in rows:
  p=(e if group=='manifest' else '')+x['path'].replace('\\','/');actual=sha(blob(ref,p))
  if actual==x['sha256']:ok+=1
  else:errors.append([group,p,'hash mismatch'])
 checks[group]=ok
for f in ['build.json','focused.json']:
 rows=js(ref,e+f)['sourceHashes'];checks[f+' sourceHashes']=len(rows)
 for x in rows:
  if sha(blob(ref,'engine/'+x['path'].replace('\\','/')))!=x['sha256']:errors.append([f,x['path'],'hash mismatch'])
checks['sameBuildSources']=js(ref,e+'build.json')['sourceHashes']==js(ref,e+'focused.json')['sourceHashes'];checks['changedFiles']=len(git('diff-tree','--no-commit-id','--name-only','-r',ref).splitlines());checks['runtimeFilesChanged']=git('diff','--name-only',ref+'^',ref,'--','engine/com.decennium.foundation/Runtime').decode().splitlines()
code=blob(ref,'engine/com.decennium.foundation/Laboratory/Model/ConnectedTacticalFactsV1.cs').decode();bindings=js(ref,e+'field-bindings.json')['rows'];ops=collections.defaultdict(list)
registry=js(ref,base+'TACTICAL_OPERATOR_FACT_REGISTRY_PROPOSAL.json')
def maps(o):
 if isinstance(o,dict):
  if 'TO-F001' in o:yield o
  for v in o.values():yield from maps(v)
 elif isinstance(o,list):
  for v in o:yield from maps(v)
reg=next(maps(registry))
for r in bindings:
 ops[r['operation']].append(r['key']);d=reg[r['definition']];norm=r['normalized'];m=re.search(r'new ExpeditionFactDefinitionV1\("'+re.escape(r['key'])+r'",ExpeditionValueKindV1\.(\w+),ExpeditionTemporalMeaningV1\.(\w+)([^\n]+)',code)
 if not m or m[1]!=norm['kind'] or m[2]!=r['temporalMeaning'] or r['temporalMeaning']!=d['temporalMeaning'] or r['key']!=d['key']:errors.append(['binding',r['key']])
 if norm['cardinality']=='List' and 'cardinality:ExpeditionCardinalityV1.List' not in m[3]:errors.append(['cardinality',r['key']])
for op,keys in ops.items():
 actual=re.findall(r'"([^"]+)"',re.search(r'\b'+op+r'FactKeysV1\s*=\s*\{(.*?)\};',code,re.S)[1])
 if actual!=keys:errors.append(['order',op])
checks['newRoutes']={k:len(v) for k,v in ops.items()};checks['newRouteDistinctDefinitions']=len({r['definition'] for r in bindings});checks['newReferences']=len(bindings)
allkeys=set();arrays={}
for k in ['Tactical','Operator']:
 s=blob(ref,'engine/com.decennium.foundation/Laboratory/Model/Connected'+k+'FactsV1.cs').decode();allkeys.update(re.findall(r'new ExpeditionFactDefinitionV1\("([^"]+)"',s))
 for n,b in re.findall(r'private static readonly string\[\] (\w+FactKeysV1)\s*=\s*\{(.*?)\};',s,re.S):arrays[n]=re.findall(r'"([^"]+)"',b)
checks['combinedCounts']={'routes':len(arrays),'definitions':len(allkeys),'references':sum(map(len,arrays.values()))}
oldkeys=set(re.findall(r'new ExpeditionFactDefinitionV1\("([^"]+)"',blob(ref+'^','engine/com.decennium.foundation/Laboratory/Model/ConnectedTacticalFactsV1.cs').decode()));checks['addedDefinitions']=len(set(re.findall(r'new ExpeditionFactDefinitionV1\("([^"]+)"',code))-oldkeys)
z=zipfile.ZipFile('/workspace/scratch/d6e493f47afd/INT05-observation-verification-2026-11-30.zip');imports=[]
for n in z.namelist():
 if n.endswith('/'):continue
 data=blob(ref,base+'independent-observation-verification/'+n);imports.append({'path':n,'equal':data==z.read(n),'sha256':sha(data)})
checks['importedFiles']=len(imports);errors.extend(['import',x['path']] for x in imports if not x['equal']);pathlib.Path('/tmp/int05-presence-import.json').write_text(json.dumps(imports,indent=2))
result={'commit':git('rev-parse',ref).decode().strip(),'checks':checks,'errors':errors};pathlib.Path('/tmp/int05-presence-audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
