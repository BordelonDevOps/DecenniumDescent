from pathlib import Path as P
import hashlib, json
root=P(__file__).resolve().parent
prior=root/'Build02'
run=root/'Build03'
def load(f):return json.loads(f.read_text(encoding="utf-8-sig"))
def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
assert digest(run/'frozen.json')=='04fd162c8f93ca060e552508e8170e09fee1c1dbebfc12652eb720427c15b520'
old=load(prior/'windows.json')
new=load(run/'windows.json')
assert new['result']['errors']==0 and new['result']['result']=='Succeeded'
assert digest(run/'player/CampfireAmbush.exe')==new['exeSha256']
assert new['changedSinceBastion']==load(run/'frozen.json')
assert not new['unlistedChangedSources']
assert new['sceneSha256']==old['sceneSha256']
managed=run/'player/CampfireAmbush_Data/Managed'
assert {f.name:digest(f) for f in managed.glob('Decennium*.dll')}==new['allGameAssemblies']
strict=load(root/'Final01/summary.json')
assert strict['status']=='PASS' and strict['saves']==277
for name,h in strict['managedSha256'].items():
 assert old['allGameAssemblies'][name]==new['allGameAssemblies'][name]==h.lower()
changed=[k for k,v in new['allGameAssemblies'].items() if old['allGameAssemblies'].get(k)!=v]
assert changed==['Decennium.Foundation.UnityLaboratory.dll']
print('Verified full player; 11 exact frozen sources,',len(strict['managedSha256']),'game engine DLLs equal strict set, only presentation DLL changed.')
print('Updated UI DLL SHA-256',new['allGameAssemblies'][changed[0]], 'driver',new['launch']['durationSeconds'],'s')
print('Diagnostics:',new['diagnostics'])
