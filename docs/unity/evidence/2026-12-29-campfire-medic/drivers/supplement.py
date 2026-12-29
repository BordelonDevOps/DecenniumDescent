from audit import *
import re
proof=z/'proof'
def supplement():
 evidence=[]
 for label,base in sets.items():
  rows=[]
  for f in sorted(base.glob('*-*/seed*.tsv')):
   seed=int(f.stem[4:])
   lines=f.read_text(encoding='utf-8-sig').splitlines()
   if 'Lives ' not in lines[-2]:continue
   body=[l for l in lines[5:] if re.match('^[0-9]+\t',l)]
   allrows=list(csv.DictReader([lines[4]]+body,delimiter='\t'))
   assert len(body)==int(allrows[-1]['Revision'])-124
   assert int(allrows[0]['ClericRP'])==9 and int(allrows[0]['Conviction'])==5
   r=dict(seed=seed,rpSpent=0,convictionSpent=0,convictionGained=0,kitUses=[],spareUses=[],kitLeft=(10 if label=='candidate' else None))
   for prev,now in zip(allrows,allrows[1:]):
    d=int(prev['ClericRP'])-int(now['ClericRP'])
    assert d>=0
    r['rpSpent']+=d
    delta=int(now['Conviction'])-int(prev['Conviction'])
    r['convictionSpent']+=max(0,-delta)
    r['convictionGained']+=max(0,delta)
    if now['Command'] in ('UseTraumaResponse','CastSpareTheDying'):
     a=now['Command']=='UseTraumaResponse'
     assert d==delta==0 and now['Actor']=='camp.party.cleric'
     if a:
      assert label=='candidate' and now['HP']==now['Target']+' 0>1'
      r['kitLeft']-=1
     else:assert now['Stable']=='True' and now['HP']==''
     r['kitUses' if a else 'spareUses'].append({key:now[key] for key in ['Revision','Round','Target','HP','ClericRP','Conviction','RNG']})
   if label=='candidate':
    ref=(sets['position']/('d1-'+str(seed))/f.name).read_text(encoding='utf-8-sig').splitlines()
    old=[l for l in ref[5:] if re.match('^[0-9]+\t',l)]
    r['firstCommandDifferenceVsPosition']=next((i+125 for i,(x,y) in enumerate(zip(body,old)) if x!=y),None)
    r['sameCommandRowsAsPosition']=body==old
   editor=f.parent/'editor.log'
   if editor.exists():
    log=editor.read_text(errors='replace')
    r['editorLogSha256']=sha(editor)
    r['editorSearchStartupExceptions']=log.count('at UnityEditor.Search.SearchInit.IndexationOnStartup')
    r['certificateWarnings']=log.count('Curl error 35:')
    r['exceptions']=[l[:150] for l in log.splitlines() if 'Exception:' in l or 'error CS' in l or 'Assertion failed' in l]
   rows.append(r)
  agg={k:sum(r[k] for r in rows) for k in ('rpSpent','convictionSpent','convictionGained')}
  agg.update({k:sum(len(r[k]) for r in rows) for k in ['kitUses','spareUses']})
  print(label,len(rows),agg)
  for r in rows:
   if r.get('kitUses'):print(r['seed'],r['kitLeft'],[k['Revision'] for k in r['kitUses']])
   if len(r.get('exceptions',[]))!=r.get('editorSearchStartupExceptions',0):print('Check editor log',r['seed'],r['exceptions'])
  evidence.append({'group':label,'total':agg,'seeds':rows})
 if all(len(g['seeds'])==8 for g in evidence):store(proof/'resource-use.json',evidence)
if __name__=='__main__':supplement()