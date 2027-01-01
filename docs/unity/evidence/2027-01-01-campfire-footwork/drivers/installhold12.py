from pathlib import Path
import json,sys,difflib,hashlib
r=Path(__file__).resolve().parent
arm=sys.argv[1]
name=sys.argv[2]
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
layer={}
for src in dict.fromkeys(['r0','r3','q3','s1','j1','k2',arm]):
 d=r/(src+'Source')
 for k,h in json.loads((d/'source.json').read_text()).items():layer[k]=(d/k,h)
target=r/(name+'Source')
target.mkdir(exist_ok=True)
changes=[]
updated={}
for f,orig,new in [
 ('CampfireAmbushView.cs','System.Threading.Volatile.Write(ref paidStep,publishedState.Copy());','{System.Threading.Volatile.Write(ref paidStep,publishedState.Copy());RelayProbe.BeforeWarm();}'),
 ('CampfireTacticalWorld.cs','            SetStride(body,paid,id,end,false);','''            SetStride(body,paid,id,end,false);
            if(RelayProbe.StaleControl&&paid.Revision==142&&current.Revision==141&&id==CampfireSourceRosterContent.Paladin){
                RelayProbe.Injections++;
                Synchronize(current);
                RelayProbe.release.Set();
            }''')]:
 key='com.decennium.foundation/Laboratory/Unity/'+f
 p,h=layer[key];assert sha(p)==h
 raw=p.read_text(encoding='utf8')
 assert raw.count(orig)==1,(f,orig)
 modified=raw.replace(orig,new)
 changes.append(''.join(difflib.unified_diff(raw.splitlines(True),modified.splitlines(True),fromfile=key,tofile=key)))
 dst=target/key;dst.parent.mkdir(exist_ok=True,parents=True)
 dst.write_text(modified,encoding='utf8')
 updated[key]=sha(dst)
(target/'held.patch.txt').write_text(''.join(changes))
(target/'source.json').write_text(json.dumps(updated,indent=2)+'\n')
print(name,sha(target/'source.json'))
