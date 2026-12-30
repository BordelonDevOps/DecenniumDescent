from pathlib import Path as P
import os,json,hashlib,sys,csv,re,collections
v=P(__file__).resolve().parent
ro=v/'FreshCombat'
h=v.parents[1]/'shade'
p=v.parents[2]/'com.decennium.foundation'
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def text(f):return f.read_text(encoding='utf-8-sig',errors='replace')
def read(f):return json.loads(text(f))
def rows(f,skip=0):
 return [r for r in csv.DictReader(text(f).splitlines()[skip:],delimiter='\t') if r.get('Revision','').isnumeric()]
def check(a,why):
 if not a: raise AssertionError(why)
def log_info(path):
 src=text(path).splitlines()
 notes=[];known=[];unknown=[];warn=collections.Counter()
 for i,line in enumerate(src):
  if 'Exception:' in line:
   context='\n'.join(src[i:i+16])
   if 'UnityEditor.Search.SearchDatabase' in context:known.append('UnityEditor.Search.SearchDatabase startup indexing exception')
   elif 'ILPostProcessingProgram.KillLingeringILPPRunner' in context:known.append('UnityEditor ILPP cleanup exception')
   else:unknown.append(line[:115])
  if 'Curl error' in line:notes.append('Unity '+line[line.index('Curl error'):].split(':')[0][:18])
  for code in re.findall(r'warning (CS\d+)',line): warn[code]+=1
  if re.search(r'\berror CS\d+|Aborting batchmode|Assertion failed|Crash!!!|Shader error in',line):unknown.append(line[:115])
 return dict(editorLog=sha(path),startupOrCleanup=known,environment=notes,warningOccurrences=dict(warn),unclassified=unknown,d3d11=any('Forcing GfxDevice: Direct3D 11' in l for l in src))
def compare(n,hold,stall=False,base='Unity',alt='Hold',head='Headless',headalt='HeadlessHold'):
 a=ro/('Stall' if stall else alt if hold else base)/f'c2-{n}'; b=ro/('HeadlessStall' if stall else headalt if hold else head)/f'c2-{n}'
 q=h/f'FreshCombat/Cohesion/x1-{n}'
 prior=v.parents[1]/'rampart/validation/FreshCombat'/('Stall' if stall else 'Hold' if hold else 'Unity')/f'b2-{n}'
 priorSeal=read(prior/'sealed.json')
 for name,sig in priorSeal['sha256'].items():
  if name.endswith(('.tsv','.ddsave')):check(sha(prior/name)==sig.lower(),(prior,name,'prior seal mismatch'))
 for path in [a,b]:
  seal=read(path/'sealed.json')
  for name,signature in seal['sha256'].items():
   check(sha(path/name)==signature.lower(),(path,name,'seal'))
  g=read(path/'genesis.json');start=read(path/'launch.json');end=read(path/'finished.json')
  check(start['pid']==g['processId']==end['pid']==seal['pid'],(path,'pid mismatch'))
  check(start['hold']==hold and start['stall']==stall and start['arm']==g['arm']==end['arm']=='c2' and g['seed']==n==end['seed']==start['seed']==seal['seed'],(path,'labels'))
  check(g['profile'].startswith('TEST_ONLY.campfire-finish-v1-c2-') and g['receipts']==g['revision']==0 and g['rng']==n and not g['encounter'] and not g['combat'],(path,'initial'))
  check(g['genesisSha256'].lower()==sha(path/f'seed{n}.genesis.ddsave'),(path,'wrong initial bytes'))
  if path==a:
   check(all(g[k] for k in ('fresh','emptyCache','emptySave','preferencesDisabled')) and end['finished'] and end['oneSession'],(path,'editor clean'))
   check(g['unity']=='6000.3.28f1' and g['scene']=='Assets/DecenniumTestOnly/CampfireAmbush3D.unity',(path,'editor and scene'))
   check(start['sha256']['verified.json'].lower()==sha(v/'verified.json') and start['sha256']['ColdPlayTrial.cs'].lower()==sha(v/'BastionTrial.cs.txt'),(path,'launch manifest'))
   ustart,ugen,uend=start,g,end
  else:
   check(g['canonicalEqual'] and g['hold']==hold and g['stall']==stall and start['verifiedSha256'].lower()==sha(v/'verified.json'),(path,'standalone clean'))
   check(g['driverSha256'].lower()==sha(v/'full.cs.txt') and g['verifierSha256'].lower()==sha(v/'fullBirth.cs.txt'),(path,'driver manifest'))
   check(all(end[k]==uend[k] for k in ('round','outcome','rng','revision')),(path,'end'))
   check(g['profile']==ugen['profile'],(path,'profile'))
 log=text(a/'play.txt').splitlines()
 check('PASS finished' in log[-1] and not [l for l in log if 'unavailable' in l and 'unavailable 0' not in l],(a,'play'))
 saveNames=[f'seed{n}.{k}.ddsave' for k in ('genesis','opening','terminal')]
 if stall:saveNames.append('stall.c2.ddsave')
 traceNames=[f'seed{n}.tsv','control.tsv','defense.tsv','thief.tsv']
 saves={fn:sha(a/fn) for fn in saveNames}
 for fn in saveNames:check(saves[fn]==sha(b/fn),(a,'save mismatch',fn))
 raw=[fn for fn in traceNames if sha(a/fn)==sha(b/fn)]
 hpOrder=[]
 for fn in set(traceNames)-set(raw):
  check(fn==traceNames[0],(a,'trace mismatch',fn))
  u=text(a/fn).splitlines();c=text(b/fn).splitlines()
  check(len(u)==len(c),(a,'line count'))
  for left,right in zip(u,c):
   if left==right:continue
   L,R=left.split('\t'),right.split('\t')
   check(L[0].isdigit() and L[:6]+L[7:]==R[:6]+R[7:] and sorted(L[6].split(', '))==sorted(R[6].split(', ')),(a,'trace row',L[0]))
   hpOrder.append(int(L[0]))
 lines=text(a/traceNames[0]).splitlines()
 opening=lines[3].split()[1]
 check(lines[2].startswith('opening r124 hash ') and lines[3]==text(q/traceNames[0]).splitlines()[3]==text(prior/traceNames[0]).splitlines()[3],(a,'opening key'))
 stream=rows(a/traceNames[0],4)
 check([int(r['Revision']) for r in stream]==list(range(125,int(uend['revision'])+1)),(a,'missing revision'))
 if stall:
  check(sum(x['Reason']=='recorded x1 input' for x in stream)==309,(a,'player script rows'))
  check(stream[640]['Revision']=='765' and stream[640]['Command']=='HandleMeleeWeapon',(a,'no sidearm transition'))
  check(sha(v/'stall-input.tsv')==read(v/'stall-origin.json')['commandsSha256'].lower(),(a,'source script drift'))
  original=rows(h/'FreshCombat/Cohesion/hold-14.tsv')
  check(all(x[field]==y[field] for x,y in zip(stream[:640],original[:640]) for field in ('Revision','Round','Actor','Command','Target','Position','Roll')),(a,'pre-stall drift'))
 elif hold:
  decision=stream[130-125]
  check(decision['Command']=='EndRegularTurn' and decision['Actor']=='camp.party.thief' and decision['Position']=='5,9' and decision['Reason'].startswith(('manual instead of','hold already selected')),(a,'hold mismatch'))
 else:check(not any(x['Reason'].startswith(('manual instead of','hold already selected')) for x in stream),(a,'manual input in primary'))
 stepChain=maxChain=0
 for x in stream:
  stepChain=stepChain+1 if x['Command'] in ('OfferCommandStep','RespondCommandStep') else 0
  maxChain=max(maxChain,stepChain)
 blank=0;worst=0
 byround=collections.defaultdict(set)
 for r in stream:byround[int(r['Round'])].add(r['Command'])
 for actions in byround.values():
  blank=blank+1 if actions.issubset({'EndRegularTurn','SelectCombatStance'}) else 0
  worst=max(blank,worst)
 messages=log_info(a/'editor.log')
 check(messages['d3d11'],(a,'d3d11'))
 hp={k:dict(hp=int(life),state=status)for k,life,status in re.findall(r'camp\.party\.(\w+):(\d+):(\w+)',lines[-2])}
 return dict(seed=n,hold=hold,stall=stall,lane=ustart['lane'],unity=ugen['unity'],profile=g['profile'],startedUtc=ustart['startedUtc'],editor=uend,standalone=end,hp=hp,openingKey=opening,openingMatchedX1=True,openingMatchedB2=True,priorSealSha256=sha(prior/"sealed.json"),verifiedSaveSha256=saves,rawEqualTraces=raw,hpDisplayOrderOnly=hpOrder,sampledScenes=sum('stable' in row for row in log),maxConsecutiveStanceEndOnlyRounds=worst,maxConsecutiveCommandStepRecords=maxChain,dlls=g['dlls'],editorAssemblies=read(a/'assemblies.json'),diagnostics=messages,openingHoldReason=stream[5]['Reason'] if hold else None)
if __name__=='__main__':
 check('verified.json' in [k.name for k in v.iterdir()],'sync required')
 man=read(v/'verified.json')
 for name,digest in man['probes'].items():check(sha(v/name)==digest,(name,'driver drift'))
 if '--partial' not in sys.argv:
  from concurrent.futures import ThreadPoolExecutor
  for lane in ('A','B'):
   root=v/'_u'/lane/p.name
   with ThreadPoolExecutor(max_workers=8) as pool:
    for (name,digest),actual in zip(man['package'].items(),pool.map(sha,(root/k for k in man['package']))):
     check(digest==actual,(name,lane,'source drift'))
 trials=[]
 for n,hold,stall in [(14,False,True),(14,True,False)]+[(n,False,False)for n in (14,1,3,19,9,2,816,4)]:
  u=ro/('Stall' if stall else 'Hold' if hold else 'Unity')/f'c2-{n}'
  b=ro/('HeadlessStall' if stall else 'HeadlessHold' if hold else 'Headless')/f'c2-{n}'
  if '--partial' in sys.argv and not all((k/'sealed.json').exists()for k in (u,b)):continue
  result=compare(n,hold,stall)
  trials.append(result)
  print('Stall' if stall else 'Hold' if hold else 'Unity',n,result['editor']['outcome'],result['editor']['revision'],' '.join(x[0]+str(val['hp']) for x,val in result['hp'].items()),'traces raw',len(result['rawEqualTraces']),'unknown',len(result['diagnostics']['unclassified']))
 if '--partial' not in sys.argv:
  check(len({r['editor']['pid'] for r in trials})==len(trials)==10,'process reuse')
  report=dict(sourceManifest=sha(v/'verified.json'),unityPackageFiles=len(man['package']),trials=trials,totalSavePairs=sum(len(r["verifiedSaveSha256"])for r in trials),tracePairs=4*len(trials),rawEqualTracePairs=sum(len(r['rawEqualTraces'])for r in trials),sceneObservations=sum(r['sampledScenes'] for r in trials))
  (v/'checks.json').write_bytes((json.dumps(report,indent=2)+'\n').encode())
  print('wrote checks.json',sha(v/'checks.json'))
