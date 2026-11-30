import subprocess,json,hashlib,re,pathlib
root=pathlib.Path('/workspace/scratch/d6e493f47afd/int05-review')
def git(*a):return subprocess.check_output(['git','-C',str(root),*a])
proc=subprocess.Popen(['git','-C',str(root),'cat-file','--batch'],stdin=subprocess.PIPE,stdout=subprocess.PIPE)
def blob(ref,path):
 proc.stdin.write((ref+':'+path+'\n').encode());proc.stdin.flush();h=proc.stdout.readline().decode().split()
 if h[-1]=='missing': raise FileNotFoundError(path)
 b=proc.stdout.read(int(h[2]));proc.stdout.read(1);return b
def sha(b):return hashlib.sha256(b).hexdigest()
def js(ref,path):return json.loads(blob(ref,path).decode('utf-8-sig'))
base='docs/unity/evidence/2026-11-23-int05-admitted-command-surface/'
results=[]
for ref,d in [('79faa966','tactical-facts'),('33e22ff8','boundary-facts'),('2ffc6619','attack-facts'),('d8662837','movement-facts'),('127a8972','knockout-facts')]:
 path=base+d+'/'
 m=js(ref,path+'MANIFEST.json');report={'commit':git('rev-parse',ref).decode().strip(),'files':len(git('diff-tree','--no-commit-id','--name-only','-r',ref).splitlines()),'checks':{},'failures':[]}
 checks=report['checks'];bad=report['failures']
 for group,rows in [('manifest',m['files'])]+[(k,js(ref,path+'review.json').get(k,[])) for k in ['sourcePins','metadataPins','dependencyPins','evidencePins']]:
  ok=0
  for x in rows:
   p=x.get('path');h=x.get('sha256')
   if not p or not h:continue
   p=p.replace('\\','/');p=path+p if group=='manifest' else p
   try: actual=sha(blob(ref,p))
   except FileNotFoundError:bad.append([group,p,'missing']);continue
   if h!=actual:bad.append([group,p,'hash mismatch',h,actual])
   else:ok+=1
  checks[group]=ok
 b=js(ref,path+'build.json');f=js(ref,path+'focused.json')
 for label,data in [('build',b),('focused',f)]:
  ok=0
  for x in data['sourceHashes']:
   p='engine/'+x['path'].replace('\\','/');actual=sha(blob(ref,p))
   if actual!=x['sha256']:bad.append([label,p,'hash mismatch'])
   else:ok+=1
  checks[label+'SourceHashes']=ok
 checks['sameBuildSources']=b['sourceHashes']==f['sourceHashes']
 checks['buildPasses']=b['passed']; checks['focusedCases']=f['cases']; checks['retainedStatus']=[b['status'],f['status'],js(ref,path+'package.json')['status']]
 checks['corePersistenceChanged']=git('diff','--name-only',ref+'^',ref,'--','engine/com.decennium.foundation/Runtime').decode().splitlines()
 defs=js(ref,path+'field-bindings.json');checks['definitions']=len(defs['definitions']);checks['operations']=defs.get('operations',[defs.get('operation')])
 results.append(report)
pathlib.Path('/tmp/int05-audit-results.json').write_text(json.dumps(results,indent=2))
for r in results:print(json.dumps(r,indent=1)[:7000])
