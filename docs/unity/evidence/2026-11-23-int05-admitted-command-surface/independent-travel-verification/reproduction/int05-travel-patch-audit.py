exec(open('/tmp/int05-audit.py').read().split('results=[]')[0])
base='docs/unity/evidence/2026-11-23-int05-admitted-command-surface/'
results=[]
for ref,d,pairs in [('ed6c4e758','travel-facts',[(x,x) for x in ['initial','corrected','final','qualified']])]:
 for prefix,buildname in pairs:
  patch=[] if prefix=='qualified' else blob(ref,base+d+'/'+prefix+'-from-qualified.patch').decode().splitlines()
  edits={};i=0;p=None
  while i<len(patch):
   line=patch[i]
   if line.startswith('+++ b/'):p=line[6:];edits[p]=[]
   elif line.startswith('@@'):
    m=re.match(r'@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))?',line);oldstart=int(m[1]);oldn=int(m[2] or 1);old=[];new=[];i+=1
    while i<len(patch) and not patch[i].startswith(('@@','--- a/')):
     s=patch[i]
     if s.startswith('-'):old.append(s[1:])
     elif s.startswith('+'):new.append(s[1:])
     elif s.startswith(' '):old.append(s[1:]);new.append(s[1:])
     i+=1
    edits[p].append((oldstart,oldn,old,new));continue
   i+=1
  reconstructed={};errors=[]
  for p,hs in edits.items():
   raw=blob(ref,p);eol='\r\n' if b'\r\n' in raw else '\n';lines=raw.decode().splitlines()
   for start,n,old,new in reversed(hs):
    at=start-1 if n else start
    if lines[at:at+n]!=old:errors.append([p,'patch context mismatch',start])
    lines[at:at+n]=new
   reconstructed[p]=(eol.join(lines)+eol).encode()
  b=js(ref,base+d+'/'+{'initial':'initial-build-failure.json','corrected':'corrected-travel-build.json','final':'earlier-profile-test-failure.json','qualified':'build.json'}[prefix]); inventory=js(ref,base+d+'/'+prefix+'-source-inventory.json')
  verified=0
  for x in inventory:
   p='engine/'+x['path'].replace('\\','/');raw=reconstructed.get(p)
   if raw is None:raw=blob(ref,p)
   if sha(raw)!=x['sha256']:errors.append([p,'hash mismatch',sha(raw),x['sha256']])
   else:verified+=1
  compiledVerified=sum(sha(reconstructed.get('engine/'+x['path'].replace('\\','/'),blob(ref,'engine/'+x['path'].replace('\\','/'))))==x['sha256'] for x in b.get('sourceHashes',[]))
  results.append({'compiledVerified':compiledVerified,'commit':ref,'candidate':prefix,'reconstructedFiles':len(edits),'verifiedSourceHashes':verified,'retainedStatus':b['status'],'compiledSources':len(b.get('sourceHashes',[])),'errors':errors})
pathlib.Path('/tmp/int05-travel-patch-results.json').write_text(json.dumps(results,indent=2));print(json.dumps(results,indent=1))
