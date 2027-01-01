from pathlib import Path as P
import hashlib,shutil,json,re,difflib,sys
root=P(__file__).resolve().parent
subject=sys.argv[1]
source=root/(subject+'Source')
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
for kind in ('Gate','Edge','Sight'):
 out=root/(subject+kind+'Source')
 out.mkdir(exist_ok=True)
 manifest=json.loads((source/'source.json').read_text())
 av='com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs'
 if av not in manifest:
  src=root/'q3Source'/av
  manifest[av]=sha(src)
 for name,expected in manifest.items():
  src=source/name
  if not src.is_file():src=root/'q3Source'/name
  assert sha(src)==expected
  f=out/name;f.parent.mkdir(exist_ok=True,parents=True)
  if name!=av:
   shutil.copy2(src,f);continue
  body=src.read_bytes()
  if kind=='Gate':
   marker=b'System.Threading.Volatile.Write(ref paidStep,publishedState.Copy());'
   assert body.count(marker)==1
   body=body.replace(marker,b'{global::RelayProbe.BeforePayment();'+marker+b'global::RelayProbe.AfterPayment();}')
  else:
   before=b'var result=Resolve();'
   assert body.count(before)==1
   body=body.replace(before,b'if(firstClock||tacticalStep)global::RelayProbe.BeforeResolve(); '+before+b' if(firstClock||tacticalStep)global::RelayProbe.Accepted(result);')
   line=re.search(rb'(?m)^\s*WarmChoices\(owner,selection,publishedState[^;]*\);',body)
   assert line
   marker=line.group(0).strip()
   body=body.replace(marker,b'if(firstClock||tacticalStep)global::RelayProbe.BeforeWarm(publishedState,paidStep); '+marker,1)
  f.write_bytes(body)
  manifest[name]=sha(f)
  (out/(kind.lower()+'.patch.txt')).write_text(''.join(difflib.unified_diff(src.read_text().splitlines(keepends=True),f.read_text().splitlines(keepends=True),fromfile='a/'+name,tofile='b/'+name)))
 (out/'source.json').write_text(json.dumps(manifest,indent=2))
 assert sha(root/(kind+'Probe.cs.txt'))==sha(root/('q3'+kind+('2'if kind=='Sight'else''))/(kind+'Probe.cs.txt'))
 print(subject+kind,manifest[av][:12])