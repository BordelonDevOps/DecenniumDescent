from pathlib import Path as P
import hashlib, json
base=P(__file__).resolve().parent
p=base/'P'
origin=base.parent.parent/'UnityLaboratory'
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
m={str(f.relative_to(p)).replace(chr(92),'/'):sha(f) for k in ['Assets','Packages','ProjectSettings'] for f in (p/k).rglob('*') if f.is_file()}
assert all(sha(origin/k)==v for k,v in m.items())
(base/'project-original.json').write_text(json.dumps(m,indent=2))
print('checked',len(m),m['Assets/DecenniumTestOnly/CampfireAmbush3D.unity'])
