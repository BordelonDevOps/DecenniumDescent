from pathlib import Path as P
import hashlib,json,sys,shutil,re,csv
base=P(__file__).resolve().parent
run=base/sys.argv[1]
evidence=run/'portable'
assert not evidence.exists() and run.resolve().parent==base
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
j=lambda f:json.loads((run/f).read_text(encoding='utf-8-sig'))
summary=j('windows.json'); replayRoot=base/sys.argv[2]
reused=replayRoot.name=='Final01'
old=base/'Build02'
tested=json.loads((old/'windows.json').read_text()) if reused else summary
engine={f'Decennium.Foundation.{k}.dll' for k in ['Core','LabModel','Persistence']}
for k in engine:
 assert tested['allGameAssemblies'][k]==summary['allGameAssemblies'][k]==sha(run/'player/CampfireAmbush_Data/Managed'/k)
if reused:
 before=json.loads((old/'compiled-source.json').read_text())
 after=j('compiled-source.json')
 diff=sorted(k for k in set(before)|set(after) if before.get(k)!=after.get(k))
 assert diff and all(k.startswith('com.decennium.foundation/Laboratory/Unity/') for k in diff)
check=json.loads((replayRoot/'summary.json').read_text(encoding='utf-8-sig'))
assert check['status']=='PASS' and check['mode']=='Player' and check['scope']=='All'
assert check['saves']==277 and check['priorRowsMatched']==277 and check['bastionSupported']
assert check['priorBytesMatched']==115684
assert check['strictSha256'].lower()==sha(replayRoot/'strict.tsv')=='a1d630b5225fc98c244b73dbd38acc5f21b77057f42dbdcca4ce3d29bde1c785'
assert check['exeSha256'].lower()==summary['exeSha256']==j('smoke.json')['exeSha256'].lower()
assert check['unityLaboratorySha256'].lower()==tested['allGameAssemblies']['Decennium.Foundation.UnityLaboratory.dll']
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
for src in ('build.ps1','warm.ps1','prewarm.ps1','stage.py','freeze.py','verify.py','build.cs.txt','hud-replay.ps1','smoke.ps1','replay.ps1','pack03.py','timing.py','baseline-smoke.ps1','qualify03.ps1','resume03.ps1','check03.py'):
 shutil.copy2(base/src,evidence/'drivers'/src)
for src in ('windows.json','smoke.json','smoke-1.json','BUILD_RESULT.json','hud.json','UNITY_COMPILATION.json','DISCLOSURE.txt','compiled-source.json','build-launch.json','frozen.json','timing.json'):
 shutil.copy2(run/src,evidence/src)
if (run/'smoke-cleanup.json').exists():shutil.copy2(run/'smoke-cleanup.json',evidence/'smoke-cleanup.json')
for seed in [1,14]:
 shutil.copy2(base/f'baseline-{seed}.json',evidence/f'baseline-{seed}.json')
for src in ('strict.tsv','summary.json','dlls.json'):
 shutil.copy2(replayRoot/src,evidence/'replay'/src)
assert summary['compileSha256']==sha(evidence/'UNITY_COMPILATION.json')
recent=base/'Recent03'
result=json.loads((recent/'summary.json').read_text(encoding='utf-8-sig'))
assert set(check['managedSha256'])==engine
assert check['managedSha256']==result['managedSha256']
assert result['unityLaboratorySha256'].lower()==summary['allGameAssemblies']['Decennium.Foundation.UnityLaboratory.dll']
assert result['exeSha256'].lower()==summary['exeSha256']
assert result['status']=='PASS' and result['saves']==31 and result['driverSha256'].lower()==sha(base/'replay.ps1')
assert result['strictSha256'].lower()==sha(recent/'strict.tsv')
with (recent/'strict.tsv').open() as f:recentRows=list(csv.DictReader(f,delimiter='\t'))
assert recentRows==rows[-31:]
(evidence/'recent').mkdir()
for name in ['summary.json','strict.tsv']:
 shutil.copy2(recent/name,evidence/'recent'/name)
extra=base/('Stall01' if reused else 'Stall03')
proof=json.loads((extra/'summary.json').read_text(encoding='utf-8-sig'))
assert check['managedSha256']==proof['managedSha256']
assert proof['unityLaboratorySha256'].lower()==tested['allGameAssemblies']['Decennium.Foundation.UnityLaboratory.dll']
assert proof['status']=='PASS' and proof['saves']==7 and proof['driverSha256'].lower()==sha(extra/'driver-full-per-command.ps1')
with (extra/'strict.tsv').open() as f:extraRows=list(csv.DictReader(f,delimiter='\t'))
assert extraRows==rows[-7:]
(evidence/'per-command').mkdir()
for name in ['summary.json','strict.tsv','driver-full-per-command.ps1']:
 shutil.copy2(extra/name,evidence/'per-command'/name)

windows=summary.copy()
if reused:
 (evidence/'previous').mkdir()
 for name in ['windows.json','compiled-source.json','frozen.json']:
  shutil.copy2(old/name,evidence/'previous'/name)
 windows['strictReuse']={'scope':'277 strict saves and 7 alternate controls executed on Build02 before final UI changes. No UnityLaboratory assembly loaded for simulation replay. Only three byte-identical game engine DLLs used. 31 current-profile strict saves, four HUD saves and both startup smokes repeated against Build03.', 'priorBuild':tested['result']['executable'], 'changedCompiledFiles':diff, 'matchingGameDLLs':dict(sorted(check['managedSha256'].items()))}
else:windows['strictReuse']=False
windows.update(strictSaves=len(rows),legacyRowsMatched=check['priorRowsMatched'],hudSaves=len(j('hud.json')['checks']),playerStartup=j('smoke.json')['status'],sceneStartup='Seeds 14 and 1, D3D11, dedicated timing storage, no restore',strictReplays='Full simulation replay in fresh pwsh outside the player process. See strictReuse for exact DLL provenance.',holdOutcome=rows[-5]['Outcome'],holdRevision=int(rows[-5]['Revision']),stallOutcome=rows[-1]['Outcome'],stallRevision=int(rows[-1]['Revision']),stallReplayedFromRevision=764,stallInputRows=640,postStallReceiptMatch=int(rows[-1]['Revision'])-764,alternateContinuationChecks=['Full replay on each subsequent command','Full verification then normal player loader'])
(evidence/'windows.json').write_text(json.dumps(windows,indent=2)+'\n')
files={k.relative_to(evidence).as_posix():sha(k) for k in sorted(evidence.rglob('*')) if k.is_file()}
for k in files:
 text=(evidence/k).read_text(encoding='utf-8-sig')
 assert not re.search(r'(?i)[a-z]:[\\/]+users[\\/]+[^\\/]+',text),k
(evidence/'inventory.json').write_text(json.dumps(files,indent=2)+'\n')
print('Windows verified',len(files),'portable files',len(rows),'strict replays',check['rowsChecked'],'combat rows')
print('Stall',rows[-1]['Outcome'],rows[-1]['Revision'],'EXE',summary['exeSha256'])
print('Inventory',sha(evidence/'inventory.json'))
