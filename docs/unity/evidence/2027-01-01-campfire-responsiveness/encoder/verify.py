"""Verify that the control assembly source inventory is the intended baseline by path and normalized source text."""
from pathlib import Path
import json,hashlib,subprocess,sys
build,ref=Path(sys.argv[1]),sys.argv[2]
ref=subprocess.check_output(['git','rev-parse',ref],text=True).strip()
previous=json.loads((build/'results.json').read_text(encoding='utf-8-sig'))['sourceHashes']
entries={e['path'].replace('\\','/'):e['sha256'].lower() for e in previous}
base='engine/com.decennium.foundation/'
sources=subprocess.check_output(['git','ls-tree','-r','--name-only','--full-tree',ref],text=True).splitlines()
files=sorted(x[len('engine/'):] for x in sources if x.startswith(tuple(base+p for p in ['Runtime/Core/','Runtime/Persistence/','Laboratory/Model/'])) and x.endswith('.cs'))
assert set(files)==set(entries),(set(files)-set(entries),set(entries)-set(files))
raw=subprocess.check_output(['git','cat-file','--batch'],input=''.join(f'{ref}:engine/{f}\n' for f in files).encode())
cursor=0
normalized=0
textHash=hashlib.sha256()
for name in files:
    end=raw.index(b'\n',cursor)
    length=int(raw[cursor:end].split()[-1])
    body=raw[end+1:end+1+length]
    cursor=end+2+length
    saved=(build.parent.parent/name).read_bytes()
    assert hashlib.sha256(saved).hexdigest()==entries[name],name
    if body!=saved: normalized+=1
    left=body.decode('utf-8-sig').replace('\r\n','\n')
    right=saved.decode('utf-8-sig').replace('\r\n','\n')
    assert left==right,name
    textHash.update((name+'\n'+left+'\n').encode())
print(json.dumps(dict(revision=ref,sourceFiles=len(files),identicalBytes=len(files)-normalized,onlyEolOrBom=normalized,normalizedUtf8Inventory=textHash.hexdigest(),status="PASS"),indent=2))
