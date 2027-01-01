import csv,hashlib,json,sys
from pathlib import Path
r=Path(__file__).parent
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
evidence={}
panels=[]
for arm in sys.argv[1:]:
 p=r/arm
 raw=(p/'play.txt').read_text()
 labels=[s.split('Z ',1)[-1] for s in raw.splitlines()]
 x=list(csv.DictReader((p/'views.tsv').open(),delimiter='\t'))
 complete='END OF PROBE' in raw
 findings=(p/'issues.txt').read_text().splitlines()
 issues=[s for s in labels if s.startswith('FAIL ') or s.startswith('ERROR ')]
 evidence[arm]=dict(hashes={k:sha(p/k)for k in ('play.txt','issues.txt','views.tsv','HudProbe.cs.txt')},completed=complete,assertions=raw.count('Z PASS '),issues=issues,findings=findings,views=len(x),published=len([a for a in x if a['tag']=='published']),impact=[s for s in labels if s.startswith('Impact')],aim=[s for s in labels if 'Backstab'in s],summary=labels[-5:])
 if arm=='h0':
  assert len(findings)==8
  continue
 assert complete and not findings and not issues
 panels.append((arm,x))
drivers={}
for arm,key in {'h0':'r3','h0b':'r3','h1':'q1','h3':'q3'}.items():
 p=r/arm
 stack=['r0','r3']+([key]if key!='r3' else [])
 rows={};sources={}
 for parent in stack:
  f=r/(parent+'Source')/'source.json'
  for path,checksum in json.loads(f.read_text()).items():
   rows[path]=checksum
   sources[path]=f.parent/path
 digest=hashlib.sha256(''.join(f'{k}\t{v}\n' for k,v in sorted(rows.items())).encode('ascii')).hexdigest()
 env='com.decennium.foundation/Laboratory/Unity/CampfireWaystationPresentation.cs'
 line=next(i+1 for i,s in enumerate(sources[env].read_text().splitlines()) if 'if(approach)BuildWaystation(snapshot);else BuildLegacyEnvironment();' in s)
 log=(p/'editor.log').read_text(errors='ignore')
 drivers[arm]=dict(arm=key,stack=stack,count=len(rows),sourceInventorySha256=sha(r/(key+'Source')/'source.json'),composedDigest=digest,driver=sha(p/'HudProbe.cs.txt'),expectedEnvironmentStackLine=line,lineInLog='CampfireWaystationPresentation.cs:'+str(line)+')' in log)
 assert drivers[arm]['lineInLog']
assert drivers['h0b']['composedDigest']==json.loads((r/'r3-control.json').read_text())['composedDigest']
summary=dict(provenance=drivers,controlCheck=json.loads((r/'r3-control.json').read_text()),notes=['The uncorrected h0 harness required Backstab aiming before any dwarf was visible and compared initiative HP with post-impact values immediately on publication. The related failed assertions and eight mismatch observations are retained.','Corrected trials use conditional aiming at r6, positive legal targeting at r122, and verify the held HP display during playback followed by the actual values at contact. The initiative strip and party portraits have different impact display contracts.','Each corrected probe starts fresh on seed 1. It checks four party selections and expanded/quick bars, legal Backstab cancellation and 44 consecutive matching command publications. It opens All Actions during mandatory responses. These are automated UI Toolkit submissions, not physical mouse tests.'],arms=evidence,correctedViewTraceEqual=all(a==panels[0][1]for b,a in panels),sameCorrectedProbe=len({evidence[b]['hashes']['HudProbe.cs.txt']for b,a in panels})==1)
print({k:(v['completed'],v['assertions'],v['views'],v['published'])for k,v in evidence.items()},summary['correctedViewTraceEqual'],summary['sameCorrectedProbe'])
(r/'comparison-h0b.json').write_text(json.dumps(summary,indent=2)+'\n')