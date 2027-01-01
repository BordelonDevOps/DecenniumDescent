from pathlib import Path
import collections,csv,hashlib,json,sys
root=Path(sys.argv[1])
def data(path,warm=False):
    groups=collections.defaultdict(lambda:dict(count=0,us=0,bytes=0))
    for line in path.read_text().splitlines():
        run,rev,kind,key,t,n=line.split('\t')
        if warm and run=='0' and int(rev)<232:continue
        group=groups[key];group['count']+=1;group['us']+=int(t);group['bytes']+=int(n)
    return groups
def total(groups):
    groups=list(groups)
    return {key:sum(g[key] for g in groups) for key in ['count','us','bytes']}
def group(prefix):return total(v for k,v in detail.items() if k.startswith(prefix))
basic=data(root/'a/stages.tsv')
detail=data(root/'c/stages.tsv',True)
times=list(csv.DictReader((root/'a/times.tsv').open(),delimiter='\t'))
select=['core validation','validate policy & match predecessor','decode','encode','match successor','enemy choose']
original=sum(int(r['submitUs']) for r in times)
profile={'type':'Scratch .NET attribution only, timed with instrumentation. No optimized assemblies or Unity runs.',
 'revisions':[int(t['revision']) for t in times], 'baselineSubmitUs':original,
 'baselineSteps':{key:{**basic[key],'percentOfSubmitted':round(100*basic[key]['us']/original,2)} for key in select},
 'details':'Second profile, two repetitions, excluding first two first-pass revisions. A1723 includes RequiredInventoryOwners(state.Copy(),command). W body includes validation of policy before predecessor matching. V values exclude remaining tail after the last named validator. Timings from separate runs must not be added.',
 'preflight':group('A'),'inventoryClaims':detail['A1723'],'validationWindows':group('V'),'firstProfileParsingFullReceipts':detail['V1296 CampfireHealingProfile'],'approach':detail['V1318 CampfireApproachProfile'],'serializationWindows':detail['W body'],'framing':detail['W pack'],
 'receiptsAndCardsTraceSha256':hashlib.sha256((root/'a/details.jsonl').read_bytes()).hexdigest(),
 'baselineStartSha256':hashlib.sha256((root/'a/start.ddsave').read_bytes()).hexdigest(),
 'baselineEndSha256':json.loads((root/'a/details.jsonl').read_text().splitlines()[-1])['save']}
print(json.dumps(profile,indent=2))

