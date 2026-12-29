from pathlib import Path as P
import shutil,sys
p=P('com.decennium.foundation')
r=P('artifacts/sentinel')
folder=r/'PositionBuild'
folder.mkdir()
for pattern in ['Runtime/Core/*.cs','Runtime/Persistence/*.cs','Laboratory/Model/*.cs','Tests/EditMode/*Cases.cs','Tests/EditMode/CampfireApproachTests.cs']:
 for f in p.glob(pattern):
  dest=folder/f
  dest.parent.mkdir(parents=True,exist_ok=True)
  shutil.copyfile(f,dest)
for name in ['Test-Foundation.ps1','Invoke-NamedCSharp.ps1']:
 (folder/'tools').mkdir(exist_ok=True);shutil.copyfile(P('tools')/name,folder/'tools'/name)
target=folder/p/'Laboratory/Model/CampfirePartyGuide.cs'
s=target.read_bytes()
for old,new in [(b'var order=SentinelSupport(s,choices,seen)??MartialAction',b'var order=MartialAction'),(b'var shift=SentinelStepResponse(s,actor,answers,seen);',b'Command shift=null;')]:
 assert s.count(old)==1
 s=s.replace(old,new)
target.write_bytes(s)
