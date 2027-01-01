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
summary=dict(notes=['Matched Play Mode views use the identical Build08 HUD driver on both builds.','Both trials use conditional aiming at r6, positive legal targeting at r122, and verify the held HP display during playback followed by the actual values at contact. The initiative strip and party portraits have different impact display contracts.','Each corrected probe starts fresh on seed 1. It checks four party selections and expanded/quick bars, legal Backstab cancellation and 44 consecutive matching command publications. It opens All Actions during mandatory responses. These are automated UI Toolkit submissions, not physical mouse tests.'],arms=evidence,correctedViewTraceEqual=all(a==panels[0][1]for b,a in panels),sameCorrectedProbe=len({evidence[b]['hashes']['HudProbe.cs.txt']for b,a in panels})==1)
print({k:(v['completed'],v['assertions'],v['views'],v['published'])for k,v in evidence.items()},summary['correctedViewTraceEqual'],summary['sameCorrectedProbe'])
(r/('comparison-'+sys.argv[-1]+'.json')).write_text(json.dumps(summary,indent=2)+'\n')