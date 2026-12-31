# Run from engine/artifacts/relayWin with python timing.py Build01, after smoke.ps1.
from pathlib import Path as P
import hashlib, json, re, math, statistics, sys
root=P(__file__).resolve().parent
prior=root.parent.parent.parent/'docs/unity/evidence/2026-12-30-campfire-bastion/windows'
def digest(file): return hashlib.sha256(file.read_bytes()).hexdigest()
def load(file): return json.loads(file.read_text(encoding='utf-8-sig'))
warmup=120
sample=600
def statistics_ms(vector):
    ss=sorted(vector)
    percentile=lambda p: ss[math.ceil(len(ss)*p/100)-1]/1000
    return dict(mean=round(statistics.mean(ss)/1000,3),p50=percentile(50),p95=percentile(95),p99=percentile(99),max=max(ss)/1000,over33ms=sum(x>33000 for x in vector))
def read_seed(path,seed,record):
    info=load(path.with_suffix('.json'))
    assert info['seed']==seed and info['status']=='PASS' and info['restoreMarkers']==0 and info['graphicsApi']=='Direct3D 11'
    assert info['exeSha256'].lower()==record['exeSha256']
    log=path.with_suffix('.log')
    text=log.read_text(encoding='utf-8-sig',errors='replace')
    assert 'CampfireLoad ' not in text and 'Campfire 3D presentation initialized' in text
    renderer=re.search(r'Renderer: (.+)',text).group(1).strip()
    graphics=re.search(r'^CampfireGraphics (.+)',text,re.M).group(1).strip()
    assert 'resolution=1280x720' in graphics
    values=[]
    for start,line in re.findall(r'^CampfireFrames first=(\d+) us=([\d,]+)',text,re.M):
        if len(values)>=sample+warmup:break
        batch=[int(v) for v in line.split(',')]
        assert int(start)==2+len(values) and len(batch)==120 and min(batch)>0
        values.extend(batch)
    assert len(values)==sample+warmup and info['frameBatches']>=6
    result=statistics_ms(values[warmup:])
    print(path.name,seed,result)
    return dict(seed=seed,logSha256=digest(log),renderer=renderer,graphics=graphics,intervalsUs=values,frameMs=result)
def check_build(player,recordfile,logs):
    record=load(recordfile)
    assert digest(player/'CampfireAmbush.exe')==record['exeSha256']
    dlls={f.name:digest(f) for f in (player/'CampfireAmbush_Data/Managed').glob('Decennium*.dll')}
    assert dlls==record['allGameAssemblies']
    return dict(path=record['result']['executable'],exeSha256=record['exeSha256'],allGameAssemblies=dlls,sceneSha256=record['sceneSha256'],unity=record['unityVersion'],runs=[read_seed(path,seed,record) for seed,path in logs.items()])
baseline=check_build(root.parent/'bastionWin/Build01/player',prior/'windows.json',{n:root/f'baseline-{n}' for n in [1,14]})
if len(sys.argv)==1: sys.exit()
run=root/sys.argv[1]
candidate=check_build(run/'player',run/'windows.json',{1:run/'smoke-1',14:run/'smoke'})
assert baseline['sceneSha256']==candidate['sceneSha256'] and baseline['unity']==candidate['unity']
assert len({(v['renderer'],v['graphics']) for group in [baseline,candidate] for v in group['runs']})==1
result=dict(scope='D3D11 Windows Development Player, fresh idle preparation in hidden batch mode. Runtime frame intervals only. No displayed FPS, combat input response or automated combat latency inferred. Background load varied.',method='Time.realtimeSinceStartupAsDouble differences from CampfirePlaybackMetrics, microseconds. First 6 consecutive batches per seed retained. Omit first batch for warm-up. Nearest-rank percentiles.',firstFrame=2,samplesIncludedPerSeed=sample,warmupDropped=warmup,baseline=baseline,candidate=candidate)
(run/'timing.json').write_text(json.dumps(result,separators=(',',':'))+'\n')
