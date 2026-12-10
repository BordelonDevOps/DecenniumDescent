"""Reuse qualified source127 tooling for the distinct source128 evidence set."""
import hashlib,json,pathlib
A=pathlib.Path(__file__).resolve().parent;R=A.parents[2];P=A.parent/'campfire-techniques'
for name in ('Freeze-Inputs.py','Run-Focused.ps1','Check-Sources.py','Collect-Evidence.py','Stage-Exact-Files.py','Build-Review-Packet.py'):
 text=(P/name).read_text(encoding='utf-8-sig')
 text=text.replace('campfire-techniques','campfire-reposition').replace('campfire_techniques_','campfire_reposition_')
 text=text.replace('Campfire_Techniques','Campfire_Reposition').replace('source127','source128')
 text=text.replace('Covering Fire and Warning Shot','Tactical Reposition')
 text=text.replace('2dae9a2c42d47363c4643bed1d7818f28ad6bf8a','cee0996b269d785b341a587c3779119c5e914e09')
 text=text.replace('4f006f8a7e17ec1d6d822347a8f5f1bf8c01048e','f7bba63781b4b03a73b9c08d17e0f0d8b38946d9')
 text=text.replace("len(inventory)==746","len(inventory)==751").replace("len(set(fn))==7","len(set(fn))==6")
 text=text.replace("len(legacy['cases'])==61","len(legacy['cases'])==66").replace("for x in legacy['cases']})==61","for x in legacy['cases']})==66")
 text=text.replace('len(sources)==19','len(sources)==17').replace("'legacy':61","'legacy':66").replace("'wire':127","'wire':128")
 if name=='Stage-Exact-Files.py':text=text.replace('2026-12-10-campfire-overwatch','2026-12-10-campfire-techniques')
 if name=='Collect-Evidence.py':
  text=text.replace("'Mechanical replacement/combined-effect controls are not earned one-Soldier histories'","'Controlled-party Press is not a hostile enemy Press capability; any arranged controls retain their labels'")
 if name=='Build-Review-Packet.py':
  text=text.replace("('SOLDIER_TACTICAL_TECHNIQUE_RULE_DECISIONS.md','SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md')", "('SOLDIER_TACTICAL_TECHNIQUE_RULE_DECISIONS.md','SOLDIER_SNIPER_SHOT_RULE_DECISIONS.md','CHARACTER_ADVANCEMENT_RULE_DECISIONS.md')")
 (A/name).write_text(text,encoding='utf-8')
for name in ('SUPPLEMENTAL_AUTHORITIES.json',):(A/name).write_bytes((P/name).read_bytes())

# Start from the pre-correction runner selection shape, then select the accepted
# source127 summary's61 original inputs plus its five genuine final paths.
text=(A.parent/'campfire-overwatch/Check-LegacySaves.ps1').read_text(encoding='utf-8-sig')
text=text.replace('2026-12-04-campfire-poison','2026-12-10-campfire-techniques')
text=text.replace('Count -ne 51','Count -ne 61').replace('Exactly51','Exactly61')
text=text.replace('Count -ne 56','Count -ne 66').replace('Expected56','Expected66').replace('of56 actual','of66 actual')
text=text.replace('$prior.saveArtifacts','$prior.fivePaths.saves').replace('campfire-poison-path','campfire-techniques-path')
text=text.replace('artifacts/campfire-poison/','artifacts/campfire-techniques/').replace('wire125','wire127').replace('wire=125','wire=127')
text=text.replace('Accepted67dc37f96fe6411e09d69b0e12a4dbd72bfb0ae8 actual poison continuation mode','Acceptedf7bba63781b4b03a73b9c08d17e0f0d8b38946d9 actual selected-technique continuation mode').replace('paid melee/healing continuation saves','selected-technique continuation saves')
# The inherited implementation list is background, not the exact input identity;
# retain its existing hashes unchanged by number replacement.
line=next(x for x in (A.parent/'campfire-overwatch/Check-LegacySaves.ps1').read_text().splitlines() if 'priorImplementations=' in x)
text='\n'.join(line if 'priorImplementations=' in x else x for x in text.splitlines())+'\n'
(A/'Check-LegacySaves.ps1').write_text(text,encoding='utf-8')
prior=json.loads((P/'OPERATIONAL_AUTHORITY_VERIFICATION.json').read_text(encoding='utf-8-sig'));rows=prior['files']
p=R/'docs/unity/CHARACTER_ADVANCEMENT_RULE_DECISIONS.md';b=p.read_bytes();digest=hashlib.sha256(b).hexdigest()
assert digest=='6a53f8cfb9ac6e197c38b4b73c082f36bfbc8f4791893e8ca0abd97b8f3d41e9'
rows.append({'path':p.relative_to(R).as_posix(),'bytes':len(b),'sha256':digest})
for row in rows:assert hashlib.sha256((R/row['path']).read_bytes()).hexdigest()==row['sha256']
(A/'OPERATIONAL_AUTHORITY_VERIFICATION.json').write_text(json.dumps({'status':'PASS','scope':'Existing accepted Reposition movement procedure and inherited technique/ammunition decisions; no legacy acquisition entitlement transferred','files':rows},indent=2)+'\n',encoding='utf-8')
(A/'PACKAGING_NOTES.json').write_text(json.dumps({'scope':'Source128 tooling derived from the accepted source127 helpers; prior packaging corrections retained in tooling. Native qualification not started.','events':[]},indent=2)+'\n',encoding='utf-8')
print('Prepared source128 evidence tooling; verified accepted advancement procedure and inherited decisions.')
