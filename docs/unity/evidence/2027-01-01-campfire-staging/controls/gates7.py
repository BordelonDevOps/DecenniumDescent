import csv,json,hashlib,re,sys
from pathlib import Path
base=Path(__file__).resolve().parent
def hashfile(q):return hashlib.sha256(q.read_bytes()).hexdigest()
def process(arm):
 q=base/arm
 code=next(q.glob('*Probe.cs.txt'))
 patch=next((base/(arm+'Source')).glob('*.patch.txt'))
 raw=(q/'play.txt').read_text()
 log=(q/'editor.log').read_text(errors='ignore')
 v=dict(completed='END OF PROBE'in raw,assertions=raw.count('Z PASS '),issues=[x for x in raw.splitlines()if any(k in x for k in (' FAIL ',' ERROR '))],sha256={p.name:hashfile(p)for p in [code,patch,q/'play.txt',q/'editor.log',base/(arm+'Source')/'source.json']},editorSearchInitializationDiagnostic='UnityEditor.Search.SearchDatabase' in log)
 if (q/'events.tsv').is_file():
  v['sha256']['events.tsv']=hashfile(q/'events.tsv')
  v['trace']=list(csv.DictReader((q/'events.tsv').open(),delimiter='\t'))
  v['expectedInjectedErrors']=[line[:160] for line in log.splitlines() if 'EXPECTED_EDGE_FAILURE' in line]
  v['notes']=['Stopwatch in milliseconds from the movement request. Worker time is from immediately before Resolve to its result. Accepted is marked immediately after Resolve reports Outcome.Committed. The worker is deliberately gated both before Resolve and before WarmChoices. During those gates the game continues drawing. These timings test event order and must not be used for performance estimates.','A negative time means the event did not occur. observedSlotMs and firstTranslationMs are the first sampled world revision and root shift above .0001 world units. publishedMs is StateCommitted. hudMs is the first observed presented revision. Bearing changes before acceptance are not translation.','Sight masks follow CampfireSourceScenario.Enemies order and use party-wide CanDisplayActor compared with active, non-scouted rigs. A briefing marker does not count as visibility. Movement trials all start at seed 1 from native setup commands. No loaded state.','Injected failure ahead of Resolve intentionally leaves the prior paid BeginWorldStep and no clock command. A post-commit projection failure intentionally raises a warning while the native clock must still be published.']
 else:
  v['notes']=['Three scenarios cancel before or after revealing the paid snapshot and perform one normal step. The gate straddles Volatile.Write. Before and during the second hold, the HUD is still on the previous revision. The earlier-delegate check on the first scenario has no predecessor and is vacuous. The second and third scenarios have real previous workers. Each includes a same-current-worker duplicate check.']
 if (q/'tactical-events.tsv').exists():
  v['sha256']['tactical-events.tsv']=hashfile(q/'tactical-events.tsv')
  v['tactical']=list(csv.DictReader((q/'tactical-events.tsv').open(),delimiter='\t'))
  v['notes'].append('Additional separate tactical cases use a fresh r142 entry and a real response, then three ordinary steps including reaction. Negative times indicate events not observed. The paid slot can be legitimately suppressed by queued Auto Party. Holds are deliberately long and are excluded from performance comparisons.')
 print(arm,v['completed'],v['assertions'],v['issues'],v.get('expectedInjectedErrors',[]))
 (q/'summary.json').write_text(json.dumps(v,indent=2)+'\n')
for a in sys.argv[1:]:process(a)
