import re,json,hashlib,shutil,difflib,sys
from pathlib import Path
r=Path(__file__).resolve().parent
arm=sys.argv[1]
package='com.decennium.foundation'
dest=r/(arm+'Source');dest.mkdir(exist_ok=True)
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
paths={};changes={}
for n in ['r0','r3','q3','s1']+sys.argv[2:]:
 p=r/(n+'Source')
 entries=json.loads((p/'source.json').read_text())
 paths.update({k:p/k for k in entries})
 if n not in ('r0','r3','q3','s1'):
  for k,v in entries.items():
   assert h(p/k)==v
   changes[k]=v
   out=dest/k;out.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(p/k,out)
stack={};methods={};patch=[]
names=['Copy','ValidateSnapshot','Execute','AssessCommandAndAuthorityV1','ValidateCandidateShape','VerifyNext','VerifyCanonicalTransition','Decode','Encode','EncodeWithCapacityHint','ValidateState','ReplayReceipt','ResolveNextFailureV1','Choose','StepEnemy','Options','ActionCards','SubmitPlayer','Resolve','WarmChoices','RefreshPublished','RecordChanges','RebuildAbilityBar','UpdateTurnControls','RefreshTargeting','RefreshApproachControls','RefreshMovementReadout','RefreshPoisonTray','RefreshFieldJournal','RefreshPortraitFocus','RefreshSoldierReadiness','RefreshPaladinDefense','RefreshSoldierDefense','RefreshThiefPlan','RefreshCampfireTrim','RefreshInterpose','RefreshOpeningHandoff','RefreshPreparationWindow','BuildMercyPicker','PresentCommit','CanDisplayActor','RefreshPoisonState','Log','RebuildInitiative','RefreshInitiative','RefreshTimeline','CommandLabel','AbilityTitle']
assert len(names)<=48
for k,f in paths.items():
 stem=f.stem
 model=stem in ('Simulation','VerifiedSharedWorldCheckpoint','SnapshotCodec','TestOnlySharedWorldPolicy','CampfireSourceSession')
 if not model and not ('/Laboratory/Unity/'in k and stem.startswith('Campfire')):continue
 body=before=f.read_text(encoding='utf-8')
 if stem=='Simulation':
  mark='public Snapshot Copy() => new Snapshot {'
  i=body.index(mark); j=body.index('};',i)+2
  body=body[:i]+body[i:j].replace(mark,'public Snapshot Copy(){ using var __trialCost0=global::LateTrialMeter09.M(0);return new Snapshot {')+' }'+body[j:]+(r/'LateClock9.txt').read_text()
  methods[0]=[k]
 if stem=='CampfireAmbushView':
  for i,sig in enumerate(('CommandResult ResolveAndPrepare()', 'void Publish(Func<CommandResult> read)')):
   assert body.count(sig)==1
   k1=body.index('{',body.index(sig))+1
   body=body[:k1]+' using var __trialStart=global::LateTrialMeter09.Begin('+str(i)+',before.Revision+1);'+body[k1:]
 for idx,label in enumerate(names[1:],1):
  if model and idx>17 or not model and idx<=17:continue
  name='Snapshot'if label=='ValidateSnapshot'else label
  if name=='Snapshot'and stem!='Simulation':continue
  if name=='Resolve'and stem!='CampfireAmbushView':continue
  pattern=r'(?m)^([ \t]+)(?:(?:public|private|static|internal|protected|sealed|override|virtual|async)\s+)*[a-zA-Z0-9_<>\[\]]+\s+'+name+r'\([^;{}]*?\)\s*{'
  body,count=re.subn(pattern,lambda m:m.group()+' using var __trialCost'+str(idx)+'=global::LateTrialMeter09.M('+str(idx)+');',body)
  if count:methods.setdefault(idx,[]).append(k)
 if before==body:continue
 patch.extend(difflib.unified_diff(before.splitlines(keepends=True),body.splitlines(keepends=True),fromfile='a/'+k,tofile='b/'+k))
 out=dest/k;out.parent.mkdir(exist_ok=True,parents=True);out.write_text(body,encoding='utf-8');changes[k]=h(out)
(dest/'source.json').write_text(json.dumps(changes,indent=2))
(dest/'late.patch.txt').write_text(''.join(patch))
(dest/'markers.json').write_text(json.dumps({str(k):dict(label=names[k],paths=v) for k,v in sorted(methods.items())},indent=2))
print('instrumented',len(methods),'methods',len(changes),'scripts','omitted', [n for i,n in enumerate(names)if i not in methods])
s=(r/'p3/ProfileProbe.cs.txt').read_text()
s=s[:s.index('TraceClock.Open(Folder,gameObject);')]+'TraceClock.Open(Folder,gameObject);\n'+s[s.index('        var game=v.RelayGame;Formation(game,Arg("-trialInput"));'):]
s=s.replace('"r3fight","commits.tsv"','"s1fight","commits.tsv"')
s=s.replace('Revision<211','Revision<430').replace('r211','r430').replace('latest=211','latest=430').replace('Revision<253','Revision<500').replace('latest==253&&matched==129','latest==500&&matched==376').replace('125-253','125-500')
s=s.replace('TraceClock.BeginPhase("combat");','TraceClock.BeginPhase("combat");global::LateTrialMeter09.Active=true;').replace('TraceClock.Close();','TraceClock.Close();global::LateTrialMeter09.Save(Folder);')
assert 'latest==500&&matched==376'in s and s.count('TraceClock.BeginPhase(')==1
(r/'LateProbe.cs.txt').write_text(s)
(r/'runLate.ps1').write_text((r/'runProfile.ps1').read_text().replace('ProfileProbe.cs.txt','LateProbe.cs.txt'))
