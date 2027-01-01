from pathlib import Path
import json,hashlib,re
r=Path(__file__).parent
def evidence(tag):
 p=r/tag
 log=(p/'play.txt').read_text()
 rows=[x.split('Z ',1)[-1]for x in log.splitlines()]
 focus=[x for x in rows if 'implicitClickEvents='in x]
 t=dict(hashes={x.name:hashlib.sha256(x.read_bytes()).hexdigest() for x in [p/'play.txt',p/'PointerProbe.cs.txt']},passes=[x for x in rows if x.startswith('PASS ')],failures=[x for x in rows if x.startswith('FAIL ')],focus=focus,order=[x for x in rows if ' mask 'in x and ' order 'in x],ended='END OF PROBE'in log)
 assert len(focus)==5
 assert all('down=1 up='+('1'if tag.endswith('2')else'0')+' click=1 implicitClickEvents=1 focused='in x and x.split('slot=initiative-',1)[1].split()[0]==x.split('focused=')[-1] for x in focus)
 assert t['ended']==tag.endswith('2')and len(t['failures'])==(0 if tag.endswith('2')else 5)
 print(tag,len(t['passes']),len(t['failures']),t['ended'])
 return t
one=evidence('j1Pointer');two=evidence('j1Pointer2')
assert one['order']==two['order']and len(two['order'])==4
(r/'comparison-j1Pointer2.json').write_text(json.dumps(dict(notes=['Both trials use fresh seed 1 in Play Mode. UI Toolkit pointer events target the picked button at the slot center, with actual generated ClickEvent and ActorFocusRequested observed. No physical mouse was used.','Trial one wrongly expected a captured PointerUp to arrive at an ancestor via trickle-down. It recorded no such arrivals in five checks. All five clicks and focus requests fired. Trial two places the pointer-up observer on the target button and drops the unused synthetic click fallback. No game code changed.','One isolated stale-callback invocation uses reflection, first on a visible target as a positive control, then on the same detached slot after real sight loss. The five pointer interactions are separate from this control.'],initial=one,corrected=two),indent=2)+'\n')
