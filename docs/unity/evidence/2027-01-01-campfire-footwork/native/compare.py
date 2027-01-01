import sys,csv,hashlib,json
from pathlib import Path
from statistics import median
data=Path(__file__).parent
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def rows(f):
    items=list(csv.DictReader(f.open(),delimiter='\t'))
    return [r for r in items if int(r['repeat'])>0]
def benchmark(rs):
    return {n:dict(total=sum(int(r[n]) for r in rs),median=median(int(r[n]) for r in rs)) for n in ['submitUs','submitBytes','optionsUs','optionsBytes']}
for suffix in sys.argv[3:]:
    dirs=[data/(x+'-'+suffix) for x in sys.argv[1:3]]
    assert sha(dirs[0]/'details.jsonl')==sha(dirs[1]/'details.jsonl'),suffix+' semantic divergence'
    a,b=[rows(x/'times.tsv') for x in dirs]
    assert [(r['repeat'],r['revision'],r['kind']) for r in a]==[(r['repeat'],r['revision'],r['kind']) for r in b]
    def result(x,y):
        d,e=benchmark(x),benchmark(y)
        return {sys.argv[1]:d,sys.argv[2]:e,'reductionPercent':{k:round((1-e[k]['total']/v['total'])*100,2) for k,v in d.items()}}
    obj={'trial':suffix,'scope':'Instrument-free .NET CPU and per-thread allocation. Excludes first repetition. Equality includes all repetitions.','matchedSamples':len(a),
    'first':a[0]['revision'],'last':a[-1]['revision'],'orderedOptionsCardsSavesSHA256':sha(dirs[0]/'details.jsonl'),'prefixSHA256':sha(dirs[0]/'start.ddsave'),
    'combined':result(a,b),'perRevision':{n:result([x for x in a if x['revision']==n],[x for x in b if x['revision']==n]) for n in dict.fromkeys(x['revision'] for x in a)}}
    (data/f'{sys.argv[2]}-{suffix}.json').write_text(json.dumps(obj,indent=2))
    print(suffix,obj['matchedSamples'],obj['combined']['reductionPercent'])

