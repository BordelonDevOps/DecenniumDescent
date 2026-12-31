import hashlib,json,re,statistics,math,sys
from pathlib import Path
root=Path(__file__).resolve().parent
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def stats(vals):
    seq=sorted(vals)
    return dict(count=len(seq),medianMs=round(statistics.median(seq),4),p95Ms=seq[math.ceil(.95*len(seq))-1],minMs=seq[0],maxMs=seq[-1])
def series(run,source):
    d=root/run
    if not (d/'play.txt').exists():return None
    played=(d/'play.txt').read_text(encoding='utf8')
    if 'END OF PROBE' not in played:return None
    assert 'cbord' not in played and 'C:/' not in played and 'C:\\' not in played
    notes=[]
    editor=(d/'editor.log').read_text(encoding='utf8',errors='replace')
    for m in re.finditer(r'^([\w.]*Exception|error CS).*$',editor,re.MULTILINE):
        frame=editor[m.end():m.end()+1400]
        where='UnityEditor.Search.SearchDatabase' if 'UnityEditor.Search.SearchDatabase' in frame else 'review editor log'
        notes.append(dict(kind=m[1],site=where))
    names=['aim-frames','first-preview','repeat-preview','confirm-to-commit','stance-to-commit','execute-to-commit']
    n=[300,10,300,1,1,1]
    lines=(d/'timing.tsv').read_text(encoding='utf8').splitlines()
    assert len(lines)==15
    group={key:[] for key in names}
    samples=[]
    for index in range(5):
        timed=index!=0
        events=played.split('Z SAMPLE '+str(index)+' ',1)[1].split('Z SAMPLE COMPLETE '+str(index),1)[0]
        statsByName={}
        for metric,expected in zip(names,n):
            if expected>1:
                row=lines[index*3+names.index(metric)].split('\t')
                assert row[0]==metric
                vals=[float(v) for v in row[1:]]
            else:
                vals=[float(x) for x in re.findall('TIMING '+metric+r' ms=([0-9.]+)',events)]
            assert len(vals)==expected,(run,index,metric,len(vals))
            statsByName[metric]=stats(vals) if len(vals)>1 else vals[0]
            if timed:group[metric].extend(vals)
        samples.append(dict(sample=index,timed=timed,passed=events.count('Z PASS '),failed=events.count('Z FAIL '),metrics=statsByName))
    details=[row.split('Z FAIL ',1)[1] for row in played.splitlines() if 'Z FAIL ' in row]
    summary=dict(run=run,source=source,unityVersion=played.split()[2],scene='Assets/DecenniumTestOnly/CampfireAmbush3D.unity',
        seed=1,dimensions=[1600,900],checksPassed=played.count('Z PASS '),checksFailed=len(details),probeErrors=played.count('Z ERROR '),
        failedChecks=list(dict.fromkeys(details)),editorDiagnostics=notes,
        hashes={n:sha(d/n) for n in ['play.txt','timing.tsv','RelayProbe.cs.txt']},coldStageSha256=sha(root/'cold-stage.tsv'),
        sampleDurationUnit='ms',samples=samples,pooledTimedMetrics={k:stats(v) for k,v in group.items()})
    (d/'report.json').write_text(json.dumps(summary,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
    return summary
a=series('seriesBase','874ee9fb1764d706aa0918b2923c074a647efa8e')
b=series('seriesC3',sha(root/'c3Source/source.json')) if (root/'c3Source/source.json').exists() else None
for s in (a,b):
    if s:print(s['run'],s['checksPassed'],s['checksFailed'],s['pooledTimedMetrics'])
if not a or not b:sys.exit()
assert a['coldStageSha256']==b['coldStageSha256']
before=(root/'seriesBase/RelayProbe.cs.txt').read_text()
after=(root/'seriesC3/RelayProbe.cs.txt').read_text()
extension=after[after.index('        // Candidate-only smoke'):after.index('    }\n    static void Partial(')]
assert after.replace(extension,'').strip().replace('\n\n    }\n    static void Partial(', '\n    }\n    static void Partial(')==before.strip().replace('\n\n    }\n    static void Partial(', '\n    }\n    static void Partial(')
common=before[:before.index('        Write("TIMED SAMPLES DONE");')]
assert after.startswith(common)

method=[
'In each build the same Unity Editor batch project and identical timing code in the Editor-only probe run in one process with a separate empty product directory. The baseline uses the package archived from the parent commit. The candidate overlays the files hashed by source.json. No encounter is restored. Only the candidate has extra post-timing checks for the on-demand All actions menu, target and actor switches, and loss of sight. For one synchronous confirmation the probe temporarily replaces the presentation reference with the unseen genesis of an independent fresh instance. This deliberately injected stale-aim boundary is distinct from a natural loss of visibility. The actual game, saved state and command choices are untouched. The pointer is restored before the next frame.',
'Each process runs one warm-up followed by four fresh starts. All use the same native inputs from the first 108 rows of cold-stage.tsv and the prior formation. The probe refreshes the presentation at staging boundaries. A byte hash checks the retained revision 124 opening. The lead-in to revision 140 uses native command submissions.',
'For each start the probe arms Backstab against Deep Dwarf 3 ten times. Each arm is followed by 30 frames, one preview request per frame, then mouse Cancel, Escape or secondary click, with a byte equality check. There are 40 timed initial target previews and 1,200 timed aim frames per build.',
'The probe uses UI Toolkit navigation-submit events on live buttons. Mouse Cancel is hit-tested. Escape and secondary click are Unity Input System events routed to the off-screen Game View. The actor cell is passed to PreviewAbilityTarget, excluding world-space hit picking and human reaction.',
'First-preview covers button dispatch and the initial preview. Repeat-preview covers the preview method alone. Aim frames measure yielded Editor frames and include graphics and concurrent host load. Command response times run from action submission to published revision. Times use Unity realtime, not simulation time.',
'Reported medians average the two central samples for even counts. P95 uses nearest rank. With four command samples per build this is the maximum. Results are descriptive and cannot establish player performance or isolate host contention.',
'Untargeted opening, mandatory response, cancellation and Watch Skip checks are retained. For the worker tests a probe hook issues a true Hide via ExecuteFromHud with an observer. One case waits for the worker before publishing. The other substitutes an incomplete task until after the input tick, testing that cancellation is respected before publication even if the native command already completed. No result is rewritten.'
]
pair=dict(scene=a['scene'],unityVersion=a['unityVersion'],seed=1,scope='TEST_ONLY Campfire UI. Sequential Play Mode processes with D3D11, two job workers and 1600 x 900 off-screen HUD and camera on a shared workstation. The control overlapped portions of an incremental Windows build. Candidate sampling began after Windows startup smokes. Host workload was not controlled.',method=method,sourceBefore=a['source'],sourceAfterManifestSha256=b['source'],probeBeforeSha256=a['hashes']['RelayProbe.cs.txt'],probeAfterSha256=b['hashes']['RelayProbe.cs.txt'],commonTimedPrefixLfSha256=hashlib.sha256(common.encode()).hexdigest(),coldStageSha256=a['coldStageSha256'],control=a['pooledTimedMetrics'],candidate=b['pooledTimedMetrics'])
(root/'seriesComparison.json').write_text(json.dumps(pair,indent=2)+'\n',encoding='utf8')
