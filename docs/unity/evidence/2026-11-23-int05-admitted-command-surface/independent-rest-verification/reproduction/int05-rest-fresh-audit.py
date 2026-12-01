exec(open('/tmp/int05-audit.py').read().split('results=[]')[0])
ref='50dbab36';r=pathlib.Path('/tmp/int05-verification/rest');b=json.loads(next(r.glob('run-*/results.json')).read_text());rows=b['sourceHashes'];paths=git('ls-tree','-r','--name-only',ref,'engine/com.decennium.foundation').decode().splitlines();paths=[p for p in paths if p.endswith('.cs')];known={'engine/'+x['path'].replace('\\','/') for x in rows};out={'count':len(rows),'matches':sum(sha(blob(ref,'engine/'+x['path'].replace('\\','/')))==x['sha256'] for x in rows),'packageSources':len(paths),'excluded':[{'path':p,'unchanged':blob(ref,p)==blob(ref+'^',p)} for p in paths if p not in known]};pathlib.Path('/tmp/int05-rest-fresh-binding.json').write_text(json.dumps(out,indent=2));print(out)
e=base+'rest-facts/';relocated=[];files=git('ls-tree','-r','--name-only',ref,e).decode().splitlines();byhash={}
for p in files:byhash.setdefault(sha(blob(ref,p)),[]).append(p)
for reviewname in ['review.json','final-format-review.json']:
 for x in js(ref,e+reviewname)['evidencePins']:
  relocated.append({'review':reviewname,'pin':x['path'],'sha256':x['sha256'],'retainedCopies':byhash.get(x['sha256'],[]),'verified':x['sha256'] in byhash})
pathlib.Path('/tmp/int05-rest-relocated.json').write_text(json.dumps(relocated,indent=2));print('evidence pins',len(relocated),'matched',sum(x['verified'] for x in relocated),'unavailable',[x['pin'] for x in relocated if not x['verified']])
