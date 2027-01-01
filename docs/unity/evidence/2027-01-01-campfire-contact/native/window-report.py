from pathlib import Path
import csv,hashlib,json,statistics,sys
base=Path(sys.argv[1])
result=[]
summaries={}
def check(ok,why):
    if not ok:raise RuntimeError(why)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def aggregate(rows):
    us=[int(r['submitUs']) for r in rows]
    prep=[int(r['warmUs']) for r in rows]
    return {'count':len(rows),'medianSubmitUs':statistics.median(us),'medianWarmUs':statistics.median(prep),
        'medianSumUs':statistics.median(x+y for x,y in zip(us,prep)),
        'totalSubmitUs':sum(us),'totalWarmUs':sum(prep),'totalSumUs':sum(us)+sum(prep),
        'totalSubmitBytes':sum(int(r['submitBytes']) for r in rows),'totalWarmBytes':sum(int(r['warmBytes']) for r in rows),
        'totalGcPauseUs':sum(int(r['gcPauseUs']) for r in rows)}
coverage=[]
for i,arm in enumerate('ABBA',1):
    label=str(i)+'-'+arm
    p=base/label
    raw=(p/'times.tsv').read_text().splitlines()
    if i==1:
        combined=['trial\t'+raw[0]]
        digest=sha(p/'details.jsonl')
    combined.extend(label+'\t'+row for row in raw[1:])
    check(sha(p/'details.jsonl')==digest,'non-identical post-command state or options')
    rows=list(csv.DictReader(raw,delimiter='\t'))
    check([int(row['revision']) for row in rows]==list(range(519,553)),'missing revision')
    check(rows[29]['actor']=='camp.deep-dwarf.06' and rows[29]['kind']=='EndRegularTurn','wrong r548')
    check(rows[30]['actor']=='camp.party.soldier','wrong r549')
    for row in rows:row['trial']=label
    summaries[label]=aggregate(rows)
    coverage+=rows
(base/'abba.tsv').write_bytes(('\n'.join(combined)+'\n').encode())
groups={}
for label,selector in [('all',lambda x:True),('overlap',lambda x:int(x['revision'])<=534),('late',lambda x:int(x['revision'])>=535),
                       ('enemy',lambda x:x['actor'].startswith('camp.deep-dwarf.')),('party',lambda x:x['actor'].startswith('camp.party.'))]:
    data={arm:aggregate([x for x in coverage if x['trial'].endswith(arm) and selector(x)]) for arm in 'AB'}
    data['reductionPct']={k:round((1-data['B'][k]/data['A'][k])*100,2) for k in data['A'] if k not in ('count','totalGcPauseUs') and data['A'][k]>0}
    groups[label]=data
trace=[json.loads(line) for line in (base/'1-A/details.jsonl').read_text().splitlines()]
spot={}
for key in [548,549]:
    rows=[x for x in coverage if int(x['revision'])==key]
    t=trace[key-519]
    spot[key]={'actor':rows[0]['actor'],'kind':rows[0]['kind'],'save':t['save'],'selection':t['selection'],'active':t['active'],'pending':t['pending'],
      'warmed':{v['actor']:len(v['options']) for v in t['warm']},
      'trials':{x['trial']:{k:int(x[k]) for k in ('submitUs','warmUs','optionsUs','submitBytes','warmBytes','gen0','gen1','gen2','gcPauseUs')} for x in rows}}
    print(key,spot[key]['warmed'],[(x['trial'],int(x['submitUs']),int(x['warmUs']),int(x['gcPauseUs'])) for x in rows])
print(groups['all'])
report={'pairedSameTraceSHA256':digest,'first':519,'last':552,'n':len(coverage),'passes':summaries,'groups':groups,'spot':spot}
(base/'abba.json').write_bytes((json.dumps(report,indent=2)+'\n').encode())
