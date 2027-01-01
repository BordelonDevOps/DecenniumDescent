from pathlib import Path as P
import json,hashlib,shutil,re,difflib,sys
r=P(__file__).resolve().parent
u=P('com.decennium.foundation/Laboratory/Unity')
arm=sys.argv[1]
dst=r/(arm+'Source');dst.mkdir(exist_ok=True)
root=r/'r0Source';files={}
for parent in ['r3Source','q3Source']+sys.argv[2:]:
 base=r/parent
 for k,v in json.loads((base/'source.json').read_text()).items():
  assert hashlib.sha256((base/k).read_bytes()).hexdigest()==v
  files[k]=base/k
for n in files:
 (dst/n).parent.mkdir(exist_ok=True,parents=True)
 shutil.copy2(files[n],dst/n)
script=(r/'p3/ProfileProbe.cs.txt').read_text()
fight=(r/'q3fight/FightProbe.cs.txt').read_text()
prompt=fight[fight.index('if(!v.InputBusy&&now>=nextManual){'):fight.index('        var snapshot=game.Capture();')]
prompt=prompt[:prompt.index('            yield return null;')+len('            yield return null;')]
script=script.replace('"r3fight","commits.tsv"','"q3fight","commits.tsv"')
script=script.replace('        while(game.Capture().Revision<211){Submit(game,Pick(game,game.Capture(),out _));Verify(game.Capture());}','')
script=script.replace('from r211','from r124').replace('long latest=211;','long latest=124; double change=Now;')
script=script.replace('Verify(after);latest=after.Revision;', 'Verify(after);latest=after.Revision;change=Now;')
script=script.replace('        while(v.Revision<253&&Now<stopAfter)yield return null;',"""        int manual=0,resumes=0;double nextManual=0;long lastAutoPause=-1;
        var sw=v.RelayPanel.Q<Button>("party-switch");
        while(v.Revision<210&&Now<stopAfter){
            double now=Now;var s=v.Snapshot;
            """+prompt+"""
        }""")
script=script.replace('latest==253&&matched==129','latest==210&&matched==86&&manual==2&&resumes==1').replace('r125-253','r125-210').replace('commits={matched}','commits={matched}, manual={manual}, resumes={resumes}')
script=script.replace('"UIElements.UpdateLayout"};', '"UIElements.UpdateLayout","Semaphore.WaitForSignal","JobHandle.Complete","JobManager.WaitForJobType","WaitForJobGroupID","Gfx.ProcessCommands","EditorLoop","PlayerLoop.ForceRepaint","PlayerLoop.SceneRepaintDirty","EditorApplication.update"};')
assert 'while(v.Revision<210' in script and 'manual==2' in script
(r/'EarlyProbe.cs.txt').write_text(script)
run=(r/'runProfile.ps1').read_text().replace('ProfileProbe.cs.txt','EarlyProbe.cs.txt')
(r/'runEarly.ps1').write_text(run)
diff=[]
for stem,mapping in {'AmbushView':{'Update':0,'RefreshPublished':10,'RunCommand':14,'Resolve':11,'WarmChoices':9,'Publish':12,'ResolveAndPrepare':22},'TacticalWorld':{'Update':1,'Synchronize':7,'HandleInput':20,'TryNavigate':16},'PointAndClick':{'Pump':5,'MoveToCell':16,'Plan':17,'PreviewSteps':19,'FindPath':2},'TacticalGuides':{'LateUpdate':3},'CombatFeedback':{'LateUpdate':4},'AutoParty':{'TickParty':15},'WaystationPresentation':{'CanDisplayActor':6,'TryPresentedPosition':18},'BattleCamera':{'PresentCommit':21,'TickImpact':23},'CharacterMotion':{'PoseCharacters':8},'AbilityTargeting':{'PreviewAbilityTarget':13}}.items():
 n=(u/('Campfire'+stem+'.cs')).as_posix();src=files.get(n,root/n)
 old=src.read_text(encoding='utf-8');s=old
 for name,index in mapping.items():
  rx=r'(?m)^([ \t]+)(?:(?:private|internal|public|static|protected)\s+)*[a-zA-Z0-9_<>]+\s+'+name+r'\([^;{}]*?\)\s*{'
  new,count=re.subn(rx,lambda m:m.group()+' using var __probeScope'+str(index)+'=global::TraceClock.Meter('+str(index)+');',s)
  if count!=1:print(stem,name,'matches',count);continue
  s=new
 if old==s:continue
 diff.extend(difflib.unified_diff(old.splitlines(keepends=True),s.splitlines(keepends=True),fromfile='a/'+n,tofile='b/'+n))
 (dst/n).write_text(s,encoding='utf8');files[n]=dst/n
(dst/'profile.patch.txt').write_text(''.join(diff))
(dst/'source.json').write_text(json.dumps({n:hashlib.sha256((dst/n).read_bytes()).hexdigest() for n in files},indent=2))
