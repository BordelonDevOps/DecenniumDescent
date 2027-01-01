"""Require exact trace parity across independent baseline and overlay processes before reporting timing."""
from pathlib import Path
import json,statistics,hashlib,sys
root=Path(sys.argv[1])
runs=['baseline1','optimized1','optimized2','baseline2']
def parse(name):return json.loads(name.read_text(encoding='utf-8-sig'))
def sha(b):return hashlib.sha256(b).hexdigest()
traces=[(root/r/'cases.json').read_bytes() for r in runs]
assert len(set(traces))==1
cases=json.loads(traces[0])
saves=[r for r in cases if r['test']=='save']
assemblies=[parse(root/r/'assemblies.json') for r in runs]
for key in ['Core','LabModel']:assert len({x[key] for x in assemblies})==1
assert assemblies[0]==assemblies[3] and assemblies[1]==assemblies[2] and assemblies[0]['Persistence']!=assemblies[1]['Persistence']
src=parse(root/'q3'/'sources.json')
diff=[p for p,v in src['candidate'].items() if v!=src['original'][p]]
assert sorted(diff)==['SnapshotCodec.cs'],diff
records=[parse(root/r/'metrics.json') for r in runs]
def summarize(data):
    return dict(n=len(data),medianAllocatedBytes=round(statistics.median(s['allocated'] for s in data)),medianUs=round(statistics.median(s['us'] for s in data),1),maxUs=max(s['us'] for s in data),**{f:round(sum(s[f] for s in data),2) for f in ['gen0','gen1','gen2','pauseUs']})
measure=[]
for variants in zip(*records,strict=True):
    a,b,c,d=variants
    assert all((r['fixture'],r['operation'])==(a['fixture'],a['operation']) for r in variants)
    left=summarize(a['samples']+d['samples']);right=summarize(b['samples']+c['samples'])
    measure.append(dict(fixture=a['fixture'],operation=a['operation'],baseline=left,optimized=right,
        allocatedBytesSaved=left['medianAllocatedBytes']-right['medianAllocatedBytes'],
        medianTimeReductionPercent=round(100*(1-right['medianUs']/left['medianUs']),1)))
allSamples=lambda indices,op:[s for index in indices for r in records[index] if r['operation']==op and next(k['framed'] for k in saves if k['name']==r['fixture']) for s in r['samples']]
report=dict(result='PASS',sourceManifest=src['manifest'],compiledSourceChanges={k:[src['original'][k],src['candidate'][k]] for k in diff},
            assemblies=dict(baseline=assemblies[0],optimized=assemblies[1]),runs=runs,caseSha256=sha(traces[0]),
            malformedRejected=sum(c['test']=='reject' for c in cases),frameSizes=[c['length'] for c in cases if c['test']=='framing'],spareCapacity=[0,1,65553],invalidUsedLengths=[-1,10,2147483647],utf8=cases[0],identicalSaveBytes=saves,
            utf8Reads=cases[1],framedAggregates={op:dict(baseline=summarize(allSamples([0,3],op)),optimized=summarize(allSamples([1,2],op))) for op in ["Encode","Decode","MatchesValidatedPredecessor"]},operations=measure)
(root/'summary.json').write_text(json.dumps(report,indent=2)+'\n')
print('PASS',len(saves),'saves',report['malformedRejected'],'malformed inputs',report['caseSha256'])
print('aggregate',report['framedAggregates'])
for m in measure:
    a=m['baseline'];b=m['optimized']
    print(m['fixture'],m['operation'],a['medianAllocatedBytes'],b['medianAllocatedBytes'],a['medianUs'],b['medianUs'],m['medianTimeReductionPercent'])

