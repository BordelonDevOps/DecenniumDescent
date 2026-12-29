from pathlib import Path
import sys, hashlib, re, json
base = Path(__file__).parent
folder = base/'FreshCombat'/sys.argv[1]/'d1-3'
prior = base/'FreshCombat'/'Sight06'/'d1-3'
sha = lambda file: hashlib.sha256(file.read_bytes()).hexdigest().upper()
load = lambda path: json.loads(path.read_text(encoding='utf-8-sig'))
def seal(root):
    seals = load(root/'sealed.json')
    assert seals['seed']==3 and seals['arm']=='d1'
    for file,digest in seals['sha256'].items():
        assert sha(root/file)==digest,(root.name,file)
    assert seals['pid']==load(root/'finished.json')['pid']==load(root/'genesis.json')['processId']
    return seals
current=seal(folder)
baseline=seal(prior)
bindings=load(folder/'launch.json')['sha256']
assert bindings['ColdPlayTrial.cs']==sha(base/'HudMatrix.cs.txt')
assert bindings['hud-matrix.ps1']==sha(base/'hud-matrix.ps1')
unchanged={}
for suffix in ['genesis.ddsave','opening.ddsave','tsv','terminal.ddsave']:
    name='seed3.'+suffix
    assert baseline['sha256'][name]==current['sha256'][name],name
    unchanged[name]=current['sha256'][name]
play=(folder/'play.txt').read_text(encoding='utf-8-sig')
assert 'CHECKFAIL' not in play and 'HUD final matrix 24 layouts, failures 0' in play and 'PASS finished' in play
rows=[line.split(' ',1)[1].rstrip() for line in play.splitlines() if ' ' in line]
layouts={}
for width in [1024,1280,1600,1920]:
    files={}
    height={1024:640,1280:720,1600:900,1920:1080}[width]
    expected=f"{width}x{height}" if height<=900 else "1600x900"
    scaleRows=[line for line in rows if line.startswith("Scale ") and f" pixels {width}x{height} panel " in line]
    assert len(scaleRows)==6 and all(line.endswith("panel "+expected) for line in scaleRows),scaleRows
    for state in ['soldier','paladin','thief','cleric','reaction','hands']:
        fn=f'hud-{state}-{width}'
        for suffix in ['']+(['-more'] if state!='reaction' else [])+(['-aim'] if state in ['soldier','cleric','hands'] else [])+(['-two'] if state=='hands' else []):
            name=fn+suffix+'.jpg'
            files[name]=current['sha256'][name]
    assert f'Hover hud-soldier-{width} enterHidden True movedVisible True leaveHidden True' in play
    assert f'Cancel hud-hands-{width} UseLayOnHands save unchanged' in play
    panels=[s for s in rows if s.startswith('Bounds ') and ' w'+str(width)+' ' in s]
    assert len(panels)==14 and all('unavailable 0' in b for b in panels)
    hits=sum(int(s.split(' unavailable ')[0].split()[-1]) for s in panels)
    mode=[s for s in rows if s.startswith(f'Hands hud-hands-{width} ')]
    assert len(mode)==5 and {line.split()[2] for line in mode}=={'hands-heal-1','hands-heal-2','hands-heal-3','hands-heal-4','hands-cure'}
    layouts[width]={'viewportChecks':scaleRows,'buttonCenterSamples':hits,'handsModeChecks':mode,'captures':files}
assert play.count(' pickable True decline True')==4
assert play.count(' save unchanged')==12
assert play.count("Result campfire-result "+load(folder/'finished.json')['outcome']+" roster 4 visible ")==1
report={'run':sys.argv[1],'method':'Fresh seed 3 d1 in Unity Editor Play Mode. Render textures. The probe substitutes texture height for physical Screen.height at the end of Update. Each viewport check identifies the actual scale mode used. Every captured viewport and picked control requires the expected logical dimensions. Controls checked by bounds and UI Toolkit panel.Pick at centers. NavigationSubmitEvent drove trays, crossbow, Ward, Lay on Hands, mode changes and cancel. Synthetic pointer enter, move and leave on Shoot. Shield and Auto Party geometry only in this probe. Separate auto run for toggle behavior. No save restore.','candidateRun':load(folder/'finished.json'),'probeBindings':bindings,'prior':'Sight06/d1-3','matchesBaseline':unchanged,'layouts':layouts,'checks':[s for s in rows if s.startswith(('HUD ','Bounds ','Hover ','Cancel ','Shield ','Result '))]}
out=base/(sys.argv[1]+'-summary.json')
out.write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(f'PASS {sys.argv[1]} 24 layouts, {sum(d["buttonCenterSamples"] for d in layouts.values())} center samples (portraits, switch and trays), {sum(len(d["handsModeChecks"]) for d in layouts.values())} mode checks, 4 Shield pairs, 4 tooltip sequences and 12 target cancellations. All 4 baseline hashes matched. Wrote {out.name}')
