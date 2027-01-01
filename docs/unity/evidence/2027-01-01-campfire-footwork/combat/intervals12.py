"""Summarize Unity frame and dispatch timings. Run in a directory next to
k2fight and the requested candidate fight. Extraction from frames.tsv can be skipped when intervals
have already been retained as intervals.tsv.
"""
from pathlib import Path as P
import sys,csv,statistics,math,json,hashlib

def table(path):
    with path.open(encoding='utf-8-sig') as source:
        return list(csv.DictReader(source,delimiter='\t'))

def summary(times):
    v=sorted(float(i) for i in times)
    return dict(n=len(v),median=round(statistics.median(v),3),p95=v[math.ceil(.95*len(v))-1],worst=v[-1])

def summarize(root):
    data={}
    for run in sys.argv[1:]:
        path=root/run
        if not (path/'timeline.tsv').is_file(): continue
        timings=table(path/'timeline.tsv')
        assert len(timings)>0;offset=int(timings[0]['revision'])-125
        raw=path/'frames.tsv'
        file=path/'intervals.tsv'
        if raw.exists() and run!='k2fight' and not (file.exists() and run!=sys.argv[-1]):
            data_hash=json.loads((path/'summary.json').read_text())['hashes']['frames.tsv']
            assert hashlib.sha256(raw.read_bytes()).hexdigest()==data_hash
            with raw.open() as src, file.open('w',newline='',encoding='utf-8') as dst:
                writer=csv.writer(dst,delimiter='\t',lineterminator='\n')
                writer.writerow(['frame','rev','dt','busy','active'])
                last=None
                for line in csv.DictReader(src,delimiter='\t'):
                    if last==line['frame']: continue
                    last=line['frame']
                    writer.writerow([last,line['revision'],line['dt'],line['busy'],line['active'].replace('camp.deep-dwarf.','D').replace('camp.party.','')])
        frames=table(file)
        assert len(frames)==json.loads((path/'summary.json').read_text())['frames']['n']
        sampled={int(j['frame']):j for j in frames}
        def frameset(rows):
            t=[float(i['dt']) for i in rows]
            return dict(**summary(t),over33=sum(i>33 for i in t),over50=sum(i>50 for i in t),over100=sum(i>100 for i in t),over250=sum(i>250 for i in t))
        info={'all':frameset(frames),'enemyActive':frameset([i for i in frames if i['active'].startswith('D')])}
        for group,prefix in [('enemy','camp.deep-dwarf.'),('party','camp.party.'),('combined','')]:
            rows=[i for i in timings if i['actor'].startswith(prefix)]
            published=[sampled[int(x['frame'])+1] for x in rows]
            assert all(p['rev']==i['revision'] for p,i in zip(published,rows))
            info[group]={j:summary(i[j] for i in rows)for j in ('commandMs','optionsMs','uiMs','hostWaitMs','totalMs')}
            info[group]['publicationFrame']=frameset(published)
        committed={int(v['frame'])+1 for v in timings}
        unpublished=[x for x in frames if int(x['frame']) not in committed]
        info['nonPublishing']=frameset(unpublished)
        info['nonPublishingBusy']=frameset([x for x in unpublished if int(x['busy'])])
        info['nonPublishingIdle']=frameset([x for x in unpublished if not int(x['busy'])])
        info['priorSpikes']={rev:frameset([x for x in unpublished if int(x['rev'])==rev+offset]) for rev in (135,157,176)}
        info['worstNonPublishing']=sorted(unpublished,key=lambda x: -float(x['dt']))[:10]
        data[run]=info
    return data

if __name__=='__main__':
    root=P(__file__).resolve().parent
    result=summarize(root)
    if len(sys.argv)>1:(root/('intervals-'+sys.argv[-1]+'.json')).write_text(json.dumps(result,indent=2)+'\n')
    for k,v in result.items():print(k,v['nonPublishing'],v['priorSpikes'])
