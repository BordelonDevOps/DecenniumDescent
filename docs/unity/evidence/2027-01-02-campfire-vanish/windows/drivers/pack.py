from pathlib import Path as P
import hashlib,json,sys,shutil,re,csv
base=P(__file__).resolve().parent
run=base/sys.argv[1]
prior=base.parent.parent.parent/'docs/unity/evidence/2027-01-01-campfire-contact/windows'
recent=base/(run.name+'-Recent')
evidence=run/'portable'
assert not evidence.exists() and run.resolve().parent==base
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
read=lambda f:json.loads(f.read_text(encoding='utf-8-sig'))
j=lambda f:read(run/f)
summary=j('windows.json')
assert sha(run/'frozen.json')==sys.argv[2].lower()
assert summary['changedSince27ed7de5d']=={k:h.lower() for k,h in j('frozen.json').items() if k.endswith('.cs') and '/Tests/' not in k}
assert summary['compileSha256']==sha(run/'UNITY_COMPILATION.json')
assert summary['result']['result']=='Succeeded' and not summary['result']['errors']
assert sha(run/'player/CampfireAmbush.exe')==summary['exeSha256']
actual={f.name:sha(f) for f in (run/'player/CampfireAmbush_Data/Managed').glob('Decennium*.dll')}
assert actual==summary['allGameAssemblies']
assert summary['sceneSha256']==read(prior/'windows.json')['sceneSha256']
assert sha(base/'build.cs.txt')==summary['launch']['driverSha256'].lower()
for seed,file in [(1,'smoke-1.json'),(14,'smoke.json')]:
 smoke=j(file)
 assert smoke['seed']==seed and smoke['status']=='PASS' and not smoke['restoreMarkers'] and smoke['frameBatches']>=6
 assert smoke['exeSha256'].lower()==summary['exeSha256']
 assert smoke['graphicsApi']=='Direct3D 11'
 assert any('resolution=1280x720' in l for l in smoke['markers'])
 assert [l for l in smoke['markers'] if l.startswith('CampfireInfiltration ')]==[
  f'CampfireInfiltration seed={seed} revision=1 time=0 doses=3 actor=camp.party.thief phase=Approach']
new=j('infiltration.json')
assert new['status']=='PASS' and new['fullReplay']
assert sha(prior/'inventory.json')=='7b9f710e373f85fbe005867a10b3f0f6a44a2bce55e60be0186da0e07bbe68be'
ref=read(prior/'inventory.json')
for file in ('infiltration.json','hud.json','recent/strict.tsv','recent/history.tsv','DISCLOSURE.txt'):
 assert sha(prior/file)==ref[file]
assert read(prior/'infiltration.json')['checks']==new['checks']
assert read(prior/'hud.json')['checks']==j('hud.json')['checks']
assert sha(prior/'recent/history.tsv')==sha(recent/'history.tsv')
assert sha(prior/'DISCLOSURE.txt')==sha(run/'DISCLOSURE.txt')
assert new['driverSha256'].lower()==sha(base/'infiltration.ps1')
assert new['assemblies']==j('hud.json')['assemblies']
assert [case['Seed'] for case in new['checks']]==[1,2,3,4,9,14,19,816]
recipes={'poison.crippler','poison.bloodleech','poison.venombite'}
assert {case['Recipe'] for case in new['checks']}==recipes
for case in new['checks']:
 assert case['Profile'].startswith('TEST_ONLY.campfire-finish-v1-d2-')
 assert case['OpeningRevision']==1 and case['OpeningTime']==case['WatchAttempts']==0
 assert case['OpeningAction']=='BeginCampfireApproach' and set(case['OfferRecipes'])==recipes
 assert case['HideRevision']>case['CoatingRevision']>1
 assert all(case[key] for key in ['Issued','PaidBonusAction','PaidHide','Restored','AttemptedHide','ContinuedIdentically'])
 assert set(case['StrictSha256'])=={'genesis','approach','coatingPending','coated','hidePending','hideAttempted'}
 assert len(set(case['StrictSha256'].values()))==6 and len(case['Trace'])==case['HideRevision']
 assert all(re.fullmatch('[0-9A-F]{64}',h) for h in case['StrictSha256'].values())
assert sum('Watch 28800 verified' in c['restored'] for c in j('hud.json')['checks'])==3
check=read(recent/'summary.json')
assert check['status']=='PASS' and check['mode']=='Player' and check['scope']=='Final'
assert check['saves']==31 and check['bastionSupported'] and check['receipts']==8343 and check['rowsChecked']==5099
assert check['exeSha256'].lower()==summary['exeSha256']
assert check['unityLaboratorySha256'].lower()==actual['Decennium.Foundation.UnityLaboratory.dll']
assert check['managedSha256']==j('hud.json')['assemblies']
assert all(v.lower()==actual[k] for k,v in check['managedSha256'].items())
assert all(z['identical'] for z in j('hud.json')['checks']) and len(j('hud.json')['checks'])==4
assert sha(base/'replay.ps1')==check['driverSha256'].lower()
assert check['strictSha256'].lower()==sha(recent/'strict.tsv')==sha(prior/'recent/strict.tsv')=='0ea827cb0c52526e42307523eb973fede16e15bf5e5d3302c922546a31f4eabe'
with (recent/'strict.tsv').open() as f:rows=list(csv.DictReader(f,delimiter='\t'))
assert len(rows)==31 and {int(r['Seed']) for r in rows}=={1,2,3,4,9,14,19,816}
assert all(r['BeforeSha256']==r['StrictSha256'] and r['SourceProfile']==r['ReplayedProfile'] and r['SourceProfile'].startswith('TEST_ONLY.campfire-finish-v1-c2-') for r in rows)
assert sum(r['Folder'].startswith('FreshCombat/Hold/c2-14') for r in rows)==3
assert sum(r['Folder'].startswith('FreshCombat/Stall/c2-14') for r in rows)==4
(evidence/'drivers').mkdir(parents=True)
(evidence/'recent').mkdir()
for src in ('shortcut.ps1','manifest.py','results.py','run.ps1','edit.ps1','focus.ps1','controls.list','freeze.py','verify.py','build.cs.txt','build.ps1','hud-replay.ps1','infiltration.ps1','smoke.ps1','replay.ps1','qualify.ps1','pack.py'):
 shutil.copy2(base/src,evidence/'drivers'/src)
assert j('shortcut.json')['status']=='PASS'
assert j('shortcut.json')['sha256'].lower()==sha(run/j('shortcut.json')['file'])
for src in ('shortcut.json','smoke.json','smoke-1.json','BUILD_RESULT.json','hud.json','infiltration.json','UNITY_COMPILATION.json','DISCLOSURE.txt','compiled-source.json','build-launch.json','frozen.json'):
 shutil.copy2(run/src,evidence/src)
assert check['historySha256'].lower()==sha(recent/'history.tsv')
with (recent/'history.tsv').open() as f:history=list(csv.DictReader(f,delimiter='\t'))
assert len(history)==len(rows)==check['journalCount'] and check['beyond256Starts']==2 and check['beyond1024Receipts']==0
assert all(x['Header']=='DDJ1' and all(x[k]==y[k] for k in ['Folder','Save','Revision','Receipts','Bytes','StrictSha256']) for x,y in zip(history,rows))
assert [(int(x['Revision']),int(x['Starts']),x['Sparse']) for x in history if int(x['Starts'])>256]==[(764,271,'False'),(852,330,'False')]
for src in ('strict.tsv','summary.json','dlls.json','history.tsv'):
 shutil.copy2(recent/src,evidence/'recent'/src)
summary.update(journalHistory='31 DDJ1 strict round-trips. Two exceed 256 turn starts. None exceed 1024 receipts. Seed 14 continues from r764 (271 starts) to r852 (330 starts) and matches the terminal bytes.',strictSaves=31,strictReceipts=8343,rowsChecked=5099,referenceRowsMatched=31,referenceCommit='27ed7de5d',referenceInventory=sha(prior/'inventory.json'),identicalToBaseline=['31 Bastion strict and history TSVs','4 Shade strict HUD saves and descriptions','8 Infiltration traces and 48 stage checksums','9 disclosure checks'],strictSha256=sha(recent/'strict.tsv'),hudSaves=4,legacyWatchSaves=3,infiltrationSeeds=8,infiltrationStrictReplayStages=48,infiltrationOpening='Native Thief BeginCampfireApproach at t=0, 3 issued doses. Separate Windows DLL checks apply poison and attempt Hide from the fresh session. Six strict replay and player-load checkpoints per seed, with identical continuation through the first five.',playerStartup='PASS',sceneStartup='Seeds 14 and 1 in hidden D3D11 batch, dedicated timing storage, no restore. One Infiltration Thief opening marker per startup. Startup only.',strictReplays='Bastion c2 compatibility replay using the Windows player DLLs in fresh pwsh outside the player process. Includes seed 14 held and stalled controls. No 277-save historical replay requested or claimed.',frozenSha256=sha(run/'frozen.json'))
(evidence/'windows.json').write_text(json.dumps(summary,indent=2)+'\n')
files={k.relative_to(evidence).as_posix():sha(k) for k in sorted(evidence.rglob('*')) if k.is_file()}
for k in files:
 text=(evidence/k).read_text(encoding='utf-8-sig')
 assert not re.search(r'(?i)[a-z]:[\\/]+users[\\/]+[^\\/]+',text),k
(evidence/'inventory.json').write_text(json.dumps(files,indent=2)+'\n')
print('Windows verified',len(files),'portable files',len(rows),'strict replays',check['rowsChecked'],'combat rows')
print('Inventory',sha(evidence/'inventory.json'))
