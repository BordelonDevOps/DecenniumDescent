from pathlib import Path
import json,hashlib,shutil,difflib,sys
r=Path(__file__).parent
base=sys.argv[1];trial=sys.argv[2]
src=r/(base+'Source')
out=r/(trial+'Source')
shutil.copytree(src,out)
m=json.loads((src/'source.json').read_text())
key='com.decennium.foundation/Laboratory/Unity/CampfirePreparationPlayback.cs'
candidate=out/key if key in m else r/key
text=candidate.read_bytes().decode()
assert text.count('preparationPaused||menu||!Application.isFocused;')==1
fixed=text.replace('preparationPaused||menu||!Application.isFocused;', 'preparationPaused||menu||(!Application.isFocused&&!RelayFocus);')
(out/key).parent.mkdir(exist_ok=True,parents=True)
(out/key).write_bytes(fixed.encode())
m[key]=hashlib.sha256((out/key).read_bytes()).hexdigest()
(out/'focus.patch.txt').write_text(''.join(difflib.unified_diff(text.splitlines(True),fixed.splitlines(True),fromfile=key,tofile=key)))
(out/'source.json').write_text(json.dumps(m,indent=2)+'\n')
print(trial,len(m),hashlib.sha256((out/'source.json').read_bytes()).hexdigest())