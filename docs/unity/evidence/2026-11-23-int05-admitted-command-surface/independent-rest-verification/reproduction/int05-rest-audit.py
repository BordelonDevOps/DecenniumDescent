exec(open('/tmp/int05-audit.py').read().split('results=[]')[0])
import zipfile,collections
ref='50dbab36';e=base+'rest-facts/';errors=[]
review=js(ref,e+'review.json');fmt=js(ref,e+'final-format-review.json')
def apply(source,patchname):
 patch=blob(ref,e+patchname).decode().splitlines(keepends=True);edits={};i=0
 while i<len(patch):
  line=patch[i]
  if line.startswith('+++ b/'):p=line[6:].rstrip('\r\n');edits[p]=[]
  elif line.startswith('@@'):
   m=re.match(r'@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))?',line);start=int(m[1]);n=int(m[2] or 1);old=[];new=[];i+=1
   while i<len(patch) and not patch[i].startswith(('@@','--- a/')):
    s=patch[i]
    if s.startswith('-'):old.append(s[1:])
    elif s.startswith('+'):new.append(s[1:])
    elif s.startswith(' '):old.append(s[1:]);new.append(s[1:])
    i+=1
   edits[p].append((start,n,old,new));continue
  i+=1
 out=dict(source)
 for p,hs in edits.items():
  lines=source[p].decode().splitlines(keepends=True)
  for start,n,old,new in reversed(hs):
   at=start-1 if n else start
   assert lines[at:at+n]==old,(p,start,'patch context')
   lines[at:at+n]=new
  out[p]=''.join(lines).encode()
 return out
paths=[x['path'].replace('\\','/') for x in js(ref,e+'final-source-inventory.json')['files']];final={p:blob(ref,p) for p in paths};qualified=apply(final,'qualified-from-final.patch');initial=apply(qualified,'initial-from-qualified.patch');sources={'final':final,'qualified':qualified,'initial':initial};reconstruction=[]
for name,src in sources.items():
 inv=js(ref,e+name+'-source-inventory.json')['files'];b=js(ref,e+{'final':'final-build.json','qualified':'build.json','initial':'initial-failure.json'}[name]);bad=[x['path'] for x in inv if sha(src[x['path'].replace('\\','/')])!=x['sha256']];compiled=sum(sha(src['engine/'+x['path'].replace('\\','/')])==x['sha256'] for x in b['sourceHashes']);errors.extend(bad)
 reconstruction.append({'candidate':name,'inventory':len(inv),'verified':len(inv)-len(bad),'compiledVerified':compiled,'status':b['status'],'passed':b['passed'],'failed':b['failed'],'errors':bad})
changes=[{'path':p,'newlineOnly':qualified[p].replace(b'\r\n',b'\n')==final[p].replace(b'\r\n',b'\n'),'qualifiedSha256':sha(qualified[p]),'finalSha256':sha(final[p])} for p in final if final[p]!=qualified[p]]
pathlib.Path('/tmp/int05-rest-reconstruction.json').write_text(json.dumps({'inventories':reconstruction,'qualifiedToFinalChanges':changes,'allNormalizedEqual':all(qualified[p].replace(b'\r\n',b'\n')==final[p].replace(b'\r\n',b'\n') for p in final)},indent=2))
checks={}
for group,rows,version in [('manifest',js(ref,e+'MANIFEST.json')['files'],'final'),('reviewSourcePins',review['sourcePins'],'qualified'),('dependencyPins',review['dependencyPins'],'qualified'),('inputPins',review['inputPins'],'qualified'),('finalSourcePins',fmt['finalSourcePins'],'final')]:
 ok=0
 for x in rows:
  p=(e if group=='manifest' else '')+x['path'].replace('\\','/');raw=sources[version].get(p)
  if raw is None:raw=blob(ref,p)
  if sha(raw)==x['sha256']:ok+=1
  else:errors.append([group,p,'pin mismatch'])
 checks[group]=ok
checks['qualifiedFocusedSources']=all(sha(qualified['engine/'+x['path'].replace('\\','/')])==x['sha256'] for x in js(ref,e+'focused.json')['sourceHashes'])
code=blob(ref,'engine/com.decennium.foundation/Laboratory/Model/ConnectedRestFactMetadataV1.cs').decode();bindings=js(ref,e+'field-bindings.json')['rows'];registry=js(ref,base+'CARE_REST_FACT_REGISTRY_PROPOSAL.json');supp=js(ref,base+'CARE_FACT_REGISTRY_SUPPLEMENT.json');ops=collections.defaultdict(list)
for r in bindings:
 ops[r['operation']].append(r['key']);fn,pointer=r['definition'].split('#');d=js(ref,base+fn)
 for part in pointer.strip('/').split('/'):d=d[int(part)] if isinstance(d,list) else d[part]
 m=re.search(r'new ExpeditionFactDefinitionV1\("'+re.escape(r['key'])+r'",ExpeditionValueKindV1\.(\w+),ExpeditionTemporalMeaningV1\.(\w+)([^\n]+)',code);norm=r['normalized'];assert m
 if m[1]!=norm['kind'] or m[2]!=r['temporalMeaning'] or m[2]!=d['temporalMeaning'] or r['key']!=d['key']:errors.append(['binding',r['key']])
 if norm['kind']=='Integer' and ('integerWidth:ExpeditionIntegerWidthV1.Int'+str(norm['nativeWidth'])) not in m[3]:errors.append(['width',r['key']])
 if norm['kind']=='Code' and 'codeFamily:"'+norm['codeFamily']+'"' not in m[3]:errors.append(['codeFamily',r['key']])
for op,keys in ops.items():
 actual=re.findall(r'"([^"]+)"',re.search(r'\b'+op+r'FactKeysV1\s*=\s*\{(.*?)\};',code,re.S)[1]);o=next(x for x in registry['operations'] if x['kind']==op);expected=[x['key'] for g in o['fieldGroups'] for x in registry['fieldGroups'][g]['fields']]
 for a in supp['operationAdditions']:
  if a['kind']==op:expected.extend(x['key'] for g in a['appendGroups'] for x in supp['fieldGroups'][g]['fields'])
 if actual!=keys or keys!=expected:errors.append(['ordered keys',op])
checks['routeCounts']={k:len(v) for k,v in ops.items()};allkeys=set();arrays={}
for n in ['ConnectedTacticalFactsV1.cs','ConnectedOperatorFactsV1.cs','ConnectedRestFactMetadataV1.cs']:
 s=blob(ref,'engine/com.decennium.foundation/Laboratory/Model/'+n).decode();allkeys.update(re.findall(r'new ExpeditionFactDefinitionV1\("([^"]+)"',s))
 for n,b in re.findall(r'private static readonly string\[\] (\w+FactKeysV1)\s*=\s*\{(.*?)\};',s,re.S):arrays[n]=re.findall(r'"([^"]+)"',b)
checks['combinedCounts']={'routes':len(arrays),'definitions':len(allkeys),'references':sum(map(len,arrays.values()))};checks['addedDefinitions']=len(set(re.findall(r'new ExpeditionFactDefinitionV1\("([^"]+)"',code)))
z=zipfile.ZipFile('/workspace/scratch/d6e493f47afd/INT05-presence-verification-2026-11-30.zip');imports=[]
for n in z.namelist():
 data=blob(ref,base+'independent-presence-verification/'+n);imports.append({'path':n,'equal':data==z.read(n),'sha256':sha(data)})
pathlib.Path('/tmp/int05-rest-import.json').write_text(json.dumps(imports,indent=2));checks['importedFiles']=len(imports);errors.extend(['import',x['path']] for x in imports if not x['equal']);checks['changedFiles']=len(git('diff-tree','--no-commit-id','--name-only','-r',ref).splitlines());checks['parent']=git('rev-parse',ref+'^').decode().strip();checks['runtimeFilesChanged']=git('diff','--name-only',ref+'^',ref,'--','engine/com.decennium.foundation/Runtime').decode().splitlines()
result={'checks':checks,'errors':errors};pathlib.Path('/tmp/int05-rest-audit.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2));print('reconstruction',reconstruction,'newline changes',len(changes))
