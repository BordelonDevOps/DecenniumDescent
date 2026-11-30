exec(open('/tmp/int05-audit.py').read().split('results=[]')[0])
base='docs/unity/evidence/2026-11-23-int05-admitted-command-surface/'
def method(s,name):
 hit=re.search(r'(?:public|private|internal|protected)[^\n]*?\b'+name+r'\s*\(',s)
 if not hit:return None
 tail=s[hit.start():];first=tail.find('{');arr=tail.find('=>')
 if arr>=0 and (first<0 or arr<first):return re.sub(r'\s+','',tail[:tail.find(';',arr)+1])
 n=0
 for i,c in enumerate(tail[first:],first):
  if c=='{':n+=1
  elif c=='}':
   n-=1
   if n==0:return re.sub(r'\s+','',tail[:i+1])
out=[]
for ref,d in [('79faa966','tactical-facts'),('33e22ff8','boundary-facts'),('2ffc6619','attack-facts'),('d8662837','movement-facts'),('127a8972','knockout-facts')]:
 tree=git('ls-tree','-r','--name-only',ref,'engine').decode().splitlines();review=js(ref,base+d+'/review.json');row={'commit':ref,'methodComparisons':[]}
 for x in review['comparisons']:
  label=x['id'];
  if label in ['attack-renderer-suffix-extracted-unchanged','direct-attack-prefix-unchanged','movement-prefix-only-unused-local-removed','movement-renderer-suffix-null-input-guard-only','boundary-non-knockout-paths-unchanged']:continue
  parts=label.split(':');oldname=None
  if ':' in label:fn,name=parts[-2:]
  elif label.startswith('seat-assessment'):fn,name,oldname='ConnectedAssessmentV1.cs','AssessSeatCommandBaseV1','AssessCommandV1'
  elif label.startswith('defender-assessment'):fn,name,oldname='ConnectedAssessmentV1.cs','AssessDefenderCommandBaseV1','AssessDefenderCommandV1'
  elif label.startswith('operator-assessment'):fn,name='ConnectedAssessmentV1.cs','AssessSessionCommandV1'
  elif label.startswith('session-'):fn,name='ConnectedExpeditionSession.cs',label[8:].replace('-unchanged','')
  else:
   name=label.replace('-unchanged','');fn={'CurrentPressOffer':'TacticalMovementPolicy.cs','PendingMove':'TacticalMovementPolicy.cs','ActiveStance':'TestOnlyClubAttackPolicy.cs','DashLocked':'SharedDailyProvisioning.cs','PendingSanctuary':'SharedSanctuary.cs'}[name]
  p=next(p for p in tree if p.endswith('/'+fn));oldref=review['nativeOriginAuthority'] if label.startswith('native-origin:') else ref+'^'
  a=method(blob(oldref,p).decode(),oldname or name);c=method(blob(ref,p).decode(),name)
  if oldname and a:a=a.replace('publicExpeditionAssessmentV1'+oldname,'privateExpeditionAssessmentV1'+name)
  row['methodComparisons'].append({'claim':label,'source':p,'baseline':oldref,'equal':a is not None and a==c})
 out.append(row)
pathlib.Path('/tmp/int05-methods.json').write_text(json.dumps(out,indent=2))
for r in out:print(r['commit'],len(r['methodComparisons']),[x for x in r['methodComparisons'] if not x['equal']])
