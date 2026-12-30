from pathlib import Path as P
import hashlib,json,sys,shutil,re,csv
base=P(__file__).resolve().parent
run=base/sys.argv[1]
evidence=run/'portable'
assert not evidence.exists() and run.resolve().parent==base
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
j=lambda f:json.loads((run/f).read_text(encoding='utf-8-sig'))
summary=j('windows.json'); replayRoot=base/sys.argv[2]
check=json.loads((replayRoot/'summary.json').read_text(encoding='utf-8-sig'))
assert check['status']=='PASS' and check['mode']=='Player' and check['scope']=='All'
assert check['saves']==277 and check['priorRowsMatched']==246 and check['bastionSupported']
assert check['priorBytesMatched']==102789
assert check['strictSha256'].lower()==sha(replayRoot/'strict.tsv')
assert check['exeSha256'].lower()==summary['exeSha256']==j('smoke.json')['exeSha256'].lower()
assert check['unityLaboratorySha256'].lower()==summary['allGameAssemblies']['Decennium.Foundation.UnityLaboratory.dll']
assert check['managedSha256']==j('hud.json')['assemblies']
assert all(v.lower()==summary['allGameAssemblies'][k] for k,v in check['managedSha256'].items())
assert j('smoke.json')['status']=='PASS' and j('smoke.json')['restoreMarkers']==0 and j('smoke.json')['seed']==14
assert j('smoke-1.json')['status']=='PASS' and j('smoke-1.json')['restoreMarkers']==0 and j('smoke-1.json')['seed']==1
assert j('smoke-1.json')['exeSha256']==j('smoke.json')['exeSha256']
assert all(z['identical'] for z in j('hud.json')['checks']) and len(j('hud.json')['checks'])==4
assert sha(base/'replay.ps1')==check['driverSha256'].lower()
with (replayRoot/'strict.tsv').open() as f:rows=list(csv.DictReader(f,delimiter='\t'))
assert len(rows)==277 and all(r['BeforeSha256']==r['StrictSha256'] and r['SourceProfile']==r['ReplayedProfile'] for r in rows)
assert all(r['SourceProfile'].startswith('TEST_ONLY.campfire-finish-v1-c2-') for r in rows[-31:])
assert len([r for r in rows if r['Folder'].startswith('FreshCombat/Hold/c2-14')])==3
for custom in ['Build','Player']:
 folder=run if custom=='Build' else run/'player'
 assert folder.exists()
(evidence/'drivers').mkdir(parents=True)
(evidence/'replay').mkdir()
for src in ('build.ps1','warm.ps1','prewarm.ps1','stage.py','freeze.py','verify.py','build.cs.txt','hud-replay.ps1','smoke.ps1','replay.ps1','pack.py'):
 shutil.copy2(base/src,evidence/'drivers'/src)
for src in ('windows.json','smoke.json','smoke-1.json','BUILD_RESULT.json','hud.json','UNITY_COMPILATION.json','DISCLOSURE.txt','compiled-source.json','build-launch.json'):
 shutil.copy2(run/src,evidence/src)
for src in ('strict.tsv','summary.json','dlls.json'):
 shutil.copy2(replayRoot/src,evidence/'replay'/src)
assert summary['compileSha256']==sha(evidence/'UNITY_COMPILATION.json')
extra=base/'Stall01'
proof=json.loads((extra/'summary.json').read_text(encoding='utf-8-sig'))
assert check['managedSha256']==proof['managedSha256']
assert proof['status']=='PASS' and proof['saves']==7 and proof['driverSha256'].lower()==sha(extra/'driver-full-per-command.ps1')
with (extra/'strict.tsv').open() as f:extraRows=list(csv.DictReader(f,delimiter='\t'))
assert extraRows==rows[-7:]
(evidence/'per-command').mkdir()
for name in ['summary.json','strict.tsv','driver-full-per-command.ps1']:
 shutil.copy2(extra/name,evidence/'per-command'/name)

windows=summary.copy()
windows.update(strictSaves=len(rows),legacyRowsMatched=check['priorRowsMatched'],hudSaves=len(j('hud.json')['checks']),playerStartup=j('smoke.json')['status'],sceneStartup='Seeds 14 and 1, D3D11, dedicated timing storage, no restore',strictReplays='Full simulation replay against the Windows player DLLs in fresh pwsh, outside the player process',holdOutcome=rows[-5]['Outcome'],holdRevision=int(rows[-5]['Revision']),stallOutcome=rows[-1]['Outcome'],stallRevision=int(rows[-1]['Revision']),stallReplayedFromRevision=764,stallInputRows=640,postStallReceiptMatch=int(rows[-1]['Revision'])-764,alternateContinuationChecks=['Full replay on each subsequent command','Full verification then normal player loader'])
(evidence/'windows.json').write_text(json.dumps(windows,indent=2)+'\n')
files={k.relative_to(evidence).as_posix():sha(k) for k in sorted(evidence.rglob('*')) if k.is_file()}
for k in files:
 text=(evidence/k).read_text(encoding='utf-8-sig')
 assert not re.search(r'(?i)[a-z]:[\\/]+users[\\/]+[^\\/]+',text),k
(evidence/'inventory.json').write_text(json.dumps(files,indent=2)+'\n')
print('Windows verified',len(files),'portable files',len(rows),'strict replays',check['rowsChecked'],'combat rows')
print('Stall',rows[-1]['Outcome'],rows[-1]['Revision'],'EXE',summary['exeSha256'])
print('Inventory',sha(evidence/'inventory.json'))
