from pathlib import Path
import json,hashlib,sys,re,subprocess
r=Path(__file__).resolve().parent
project=r/'P'
engine=Path('C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data')
bee=project/'Library/Bee/artifacts/1900b0aE.dag'
arm=sys.argv[1]
test=sys.argv[2]if len(sys.argv)>2 else'Late'
work=r/(arm+'Preflight')
work.mkdir(exist_ok=True)
over={}
for src in ('r0','r3','q3','s1','j1',arm):
 path=r/(src+'Source')
 for name,digest in json.loads((path/'source.json').read_text()).items():
  over[name]=path/name
extra=r/(test+'Probe.cs.txt')
assemblies={}
for key in ('Core','Persistence','LabModel','UnityLaboratory'):
 base='Decennium.Foundation.'+key
 out=work/(base+'.dll')
 lines=[]
 for line in (bee/(base+'.rsp')).read_text(encoding='utf-8-sig').splitlines():
  if line.startswith(('-out:','-refout:','-analyzer:','-additionalfile:','/additionalfile:','-generatedfilesout:')):continue
  if line.startswith('"') and 'com.decennium.foundation/' in line:
   name=line.strip('"').replace(r.as_posix()+'/','')
   if name.endswith('/RelayProbe.cs'):line='"'+extra.as_posix()+'"'
   elif name in over:line='"'+over[name].as_posix()+'"'
   else:raise AssertionError(name)
  for dependency,dll in assemblies.items():
   line=line.replace('Library/Bee/artifacts/1900b0aE.dag/'+dependency+'.ref.dll',dll.as_posix())
  lines.append(line)
 if key=='Core' and not any('CampfireInfiltrationProfile.cs' in line for line in lines):lines.append(chr(34)+over['com.decennium.foundation/Runtime/Core/CampfireInfiltrationProfile.cs'].as_posix()+chr(34))
 lines.append('-out:"'+out.as_posix()+'"')
 response=work/(key+'.rsp')
 response.write_text('\n'.join(lines))
 proc=subprocess.run([str(engine/'NetCoreRuntime/dotnet.exe'),str(engine/'DotNetSdkRoslyn/csc.dll'),'-noconfig','@'+str(response)],cwd=project,capture_output=True,text=True)
 (work/(key+'.log')).write_text(proc.stdout+proc.stderr)
 print(key,proc.returncode)
 if proc.returncode:
  print((proc.stdout+proc.stderr)[:1200]);sys.exit(proc.returncode)
 assemblies[base]=out
old=work/'UnityLaboratory.rsp'
for variant in sys.argv[3:]:
 app=old.read_text().replace(extra.as_posix(),(r/(variant+'Probe.cs.txt')).as_posix())
 av='com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs'
 if variant in ('Gate','Edge','Sight'):
  replacement=r/(arm+variant+'Source')/av
  assert replacement.exists()
  assert over[av].as_posix() in app
  app=app.replace(over[av].as_posix(),replacement.as_posix())
 response=work/(variant+'.rsp');response.write_text(app)
 proc=subprocess.run([str(engine/'NetCoreRuntime/dotnet.exe'),str(engine/'DotNetSdkRoslyn/csc.dll'),'-noconfig','@'+str(response)],cwd=project,capture_output=True,text=True)
 (work/(variant+'.log')).write_text(proc.stdout+proc.stderr)
 print(variant,proc.returncode)
 if proc.returncode:
  print((proc.stdout+proc.stderr)[:1200]);sys.exit(proc.returncode)
