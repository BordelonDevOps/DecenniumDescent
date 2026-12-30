from pathlib import Path as P
import hashlib, shutil, json
base=P(chr(92)*2+'?'+chr(92)+str(P('artifacts/teamWin').resolve()))
p=base/'P'
origin=P(chr(92)*2+'?'+chr(92)+str(P('UnityLaboratory').resolve()))
assert not (origin/'Temp/UnityLockfile').exists()
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
for sub in ['Assets','Packages','ProjectSettings','Library/Artifacts','Library/PackageCache','Library/ShaderCache','Library/ArtifactDB','Library/SourceAssetDB','Library/ShaderCache.db']:
    src=origin/sub;dest=p/sub
    if sub in ["Assets","Packages","ProjectSettings","Library/Artifacts"] and dest.exists():continue
    if src.is_file(): shutil.copy2(src,dest)
    else: shutil.copytree(src,dest,dirs_exist_ok=True,copy_function=lambda a,b: b if P(b).exists() and P(b).stat().st_size==P(a).stat().st_size else shutil.copy2(a,b))
    print('copied',sub,flush=True)
m={str(f.relative_to(p)).replace(chr(92),'/'):sha(f) for k in ['Assets','Packages','ProjectSettings'] for f in (p/k).rglob('*') if f.is_file()}
assert all(sha(origin/k)==v for k,v in m.items())
(base/'project-original.json').write_text(json.dumps(m,indent=2))
print('checked',len(m),m['Assets/DecenniumTestOnly/CampfireAmbush3D.unity'])

