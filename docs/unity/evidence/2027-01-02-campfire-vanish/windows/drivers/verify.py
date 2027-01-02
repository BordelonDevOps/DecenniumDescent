from pathlib import Path as P
import json,hashlib,re,sys,struct
base=P(__file__).resolve().parent
cache=base.parent/'strideWin'
p=cache/'P'
out=base/sys.argv[1]
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
j=lambda f:json.loads((out/f).read_text(encoding='utf-8-sig'))
build=j('player/BUILD_RESULT.json')
assert build['result']=='Succeeded' and build['errors']==0 and build['development'] and build['scene']=='Assets/DecenniumTestOnly/CampfireAmbush3D.unity'
assert build['unity']=='6000.3.28f1'
exe=out/'player/CampfireAmbush.exe'
assert exe.resolve()==P(build['executable']).resolve()
binary=exe.read_bytes(); pe=struct.unpack('<L',binary[60:64])[0]
assert binary[pe:pe+6]==b'PE\0\0\x64\x86'
data=exe.parent/'CampfireAmbush_Data'
managed=data/'Managed'
assert (exe.parent/'UnityPlayer.dll').is_file() and (data/'globalgamemanagers').exists()
dlls={f.name:sha(f) for f in managed.glob('Decennium*.dll')}
required=['Decennium.Foundation.'+name+'.dll' for name in ['Persistence','Core','LabModel','UnityLaboratory']]
assert all(k in dlls for k in required) and not any('Builder' in k for k in dlls)
original=j('project-original.json')
package=j('source-package.json')
compilation=j('UNITY_COMPILATION.json')
assert not compilation['playing'] and not compilation['compiling'] and not compilation['compilationFailed'] and compilation['unity']==build['unity']
covered={}
for asm in compilation['assemblies']:
 assert 'DECENNIUM_TEST_ONLY' in asm['defines']
 for row in asm['sources']:
  k=row['path'];h=row['sha256']
  if k.startswith('Packages/com.decennium.foundation/'):
   f=k.removeprefix('Packages/com.decennium.foundation/')
   if f=='Editor/Builder/SimpleBuildLocal.cs':
    assert sha(out/'build.cs.txt')==h
    continue
   assert h==package[f]==sha(cache/'com.decennium.foundation'/f),f
  else:assert original[k]==h,k
  covered[k.removeprefix('Packages/')]=h
manifestFile=out/'frozen.json' if (out/'frozen.json').is_file() else base/'stride-source.json'
if manifestFile.is_file():
 approved=json.loads(manifestFile.read_text(encoding='utf-8-sig'))
 assert all(package[k.removeprefix('com.decennium.foundation/')]==v.lower() for k,v in approved.items() if k.startswith('com.decennium.foundation/'))
 strideFiles={k:covered[k] for k in approved if k in covered}
 assert all(strideFiles[k]==v.lower() for k,v in approved.items() if k.endswith('.cs') and '/Tests/' not in k and k.startswith('com.decennium.foundation/'))
else:
 raise FileNotFoundError('Missing frozen sources')
assert 'com.decennium.foundation/Runtime/Core/CampfireBastionProfile.cs' in covered
assert 'com.decennium.foundation/Runtime/Core/CampfireInfiltrationProfile.cs' in covered
assert original[build['scene']]==sha(p/build['scene'])
prior=base.parent.parent.parent/'docs/unity/evidence/2027-01-01-campfire-contact/windows'
assert sha(prior/'compiled-source.json')=='69150a8fa305c1ceb27337fa33448d771de51914d4362d97e374f3ed840c0e5c'
previous=json.loads((prior/'compiled-source.json').read_text(encoding='utf-8-sig'))
changed=sorted(k for k in set(covered)|set(previous) if covered.get(k)!=previous.get(k))
expected=sorted(k for k in approved if k.endswith('.cs') and '/Tests/' not in k)
assert expected and changed==expected,('Compiled changes outside approved paths',changed,expected)
layers=sorted({'/'.join(k.split('/')[:3])+'/' for k in expected})
layerCounts={layer:sum(k.startswith(layer) for k in changed) for layer in layers}
baseline=json.loads((prior/'windows.json').read_text(encoding='utf-8-sig'))
assemblyChanges=sorted(name for name in set(dlls)|set(baseline['allGameAssemblies']) if dlls.get(name)!=baseline['allGameAssemblies'].get(name))
projected={k:covered.get(k) for k in changed}
assert projected=={k:v.lower() for k,v in approved.items() if k.endswith('.cs') and '/Tests/' not in k},'Compiled changes differ from freeze'
unapproved=[k for k in changed if k not in approved]
print('Changed since 27ed7de5d',len(projected),'compiled, outside designated list',unapproved)
styles={}
for k,h in approved.items():
 assert sha(cache/k if k.startswith('com.decennium.foundation/') else p/k)==h,k
 if k.endswith('.uss'):
  assert k=='com.decennium.foundation/Laboratory/Unity/CampfireAmbush.uss'
  meta=cache/(k+'.meta')
  guid=re.search(r'^guid: ([a-f0-9]{32})$',meta.read_text(),re.M)[1]
  assert 'guid: '+guid in (p/build['scene']).read_text()
  styles[k]=dict(sha256=h,guid=guid,scene=build['scene'])
diagnostics=(out/'build.log').read_text(errors='replace').splitlines()
messages=[l[:180] for l in diagnostics if re.search('Exception:|error CS|warning CS|Curl error|Aborting batchmode|FAIL:|Build Finished',l)]
assert not any('error CS' in x for x in messages)
assert len([l for l in (out/'DISCLOSURE.txt').read_text(encoding='utf-8-sig').splitlines() if l.endswith(' PASS')])==9
build['executable']='engine/artifacts/veil/'+out.name+'/player/CampfireAmbush.exe'
record=dict(result=build,launch=j('build-launch.json'),unityVersion=compilation['unity'],timestampUtc=compilation['at'],platform='Windows x86-64',backend='Mono',allGameAssemblies=dlls,exeSha256=sha(exe),sceneSha256=original[build['scene']],sourceCount=len(covered),assemblyCount=len(compilation['assemblies']),changedLayers=layerCounts,changedDlls=assemblyChanges,verifiedSources=strideFiles,changedSince27ed7de5d=projected,unlistedChangedSources=unapproved,compileSha256=sha(out/'UNITY_COMPILATION.json'),diagnostics=messages,stagedStyles=styles)
for f,z in [('windows.json',record),('BUILD_RESULT.json',build),('compiled-source.json',covered)]: (out/f).write_text(json.dumps(z,indent=2)+'\n')
print('Verified assemblies',len(dlls),'sources',len(covered),'exe',sha(exe),'diagnostics',messages)
