from pathlib import Path as P
import json,hashlib,re,sys,struct
base=P(__file__).resolve().parent
p=base/'P'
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
   assert h==package[f]==sha(base/'com.decennium.foundation'/f),f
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
assert original[build['scene']]==sha(p/build['scene'])
prior=base.parent.parent.parent/'docs/unity/evidence/2027-01-01-campfire-movement-response/windows'
assert sha(prior/'compiled-source.json')=='0c0142b6957d558554d2513bd2cdedc9d64c6cdc3db7194ae165e5a4a0be0e02'
previous=json.loads((prior/'compiled-source.json').read_text(encoding='utf-8-sig'))
changed=sorted(k for k in set(covered)|set(previous) if covered.get(k)!=previous.get(k))
layers=['com.decennium.foundation/Laboratory/'+folder+'/' for folder in ('Model','Unity')]+['com.decennium.foundation/Runtime/Persistence/']
expected=['com.decennium.foundation/Laboratory/Model/CampfireSourceSession.cs', 'com.decennium.foundation/Laboratory/Unity/CampfireAmbushView.cs', 'com.decennium.foundation/Laboratory/Unity/CampfireHudArt.cs', 'com.decennium.foundation/Laboratory/Unity/CampfireHudLayout.cs', 'com.decennium.foundation/Laboratory/Unity/CampfireTacticalWorld.cs', 'com.decennium.foundation/Laboratory/Unity/CampfireTurnControls.cs', 'com.decennium.foundation/Laboratory/Unity/CampfireWardHud.cs', 'com.decennium.foundation/Laboratory/Unity/CampfireWaystationPresentation.cs', 'com.decennium.foundation/Runtime/Persistence/CombatJournalStream.cs', 'com.decennium.foundation/Runtime/Persistence/SnapshotCodec.cs']
assert changed==expected and sorted(approved)==expected,changed
layerCounts={layer:sum(k.startswith(layer) for k in changed) for layer in layers}
baseline=json.loads((prior/'windows.json').read_text(encoding='utf-8-sig'))
assemblyChanges=sorted(name for name in set(dlls)|set(baseline['allGameAssemblies']) if dlls.get(name)!=baseline['allGameAssemblies'].get(name))
projected={k:covered.get(k) for k in changed}
assert projected=={k:v.lower() for k,v in approved.items() if k.endswith('.cs')},'Compiled changes differ from freeze'
unapproved=[k for k in changed if k not in approved]
print('Changed since 9d237f55d',len(projected),'compiled, outside designated list',unapproved)
diagnostics=(out/'build.log').read_text(errors='replace').splitlines()
messages=[l[:180] for l in diagnostics if re.search('Exception:|error CS|warning CS|Curl error|Aborting batchmode|FAIL:|Build Finished',l)]
assert not any('error CS' in x for x in messages)
assert len([l for l in (out/'DISCLOSURE.txt').read_text(encoding='utf-8-sig').splitlines() if l.endswith(' PASS')])==9
build['executable']='engine/artifacts/strideWin/'+out.name+'/player/CampfireAmbush.exe'
record=dict(result=build,launch=j('build-launch.json'),unityVersion=compilation['unity'],timestampUtc=compilation['at'],platform='Windows x86-64',backend='Mono',allGameAssemblies=dlls,exeSha256=sha(exe),sceneSha256=original[build['scene']],sourceCount=len(covered),assemblyCount=len(compilation['assemblies']),changedLayers=layerCounts,changedDlls=assemblyChanges,verifiedSources=strideFiles,changedSince9d237f55d=projected,unlistedChangedSources=unapproved,compileSha256=sha(out/'UNITY_COMPILATION.json'),diagnostics=messages)
for f,z in [('windows.json',record),('BUILD_RESULT.json',build),('compiled-source.json',covered)]: (out/f).write_text(json.dumps(z,indent=2)+'\n')
print('Verified assemblies',len(dlls),'sources',len(covered),'exe',sha(exe),'diagnostics',messages)
