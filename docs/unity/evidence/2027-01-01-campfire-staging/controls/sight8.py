from pathlib import Path
import json,csv,sys,hashlib,shutil
r=Path(__file__).resolve().parent
trial=sys.argv[1]
f=r/trial
src=r/(trial+'Source')
probe=f/'SightProbe.cs.txt'
shutil.copy2(src/'sight.patch.txt',f/'sight.patch.txt')
rows=list(csv.DictReader((f/'sight.tsv').open(),delimiter='\t'))
log=(f/'play.txt').read_text()
checks=log.count('Z PASS ')
issues=[x for x in log.splitlines()if any(y in x for y in (' FAIL ',' ERROR ','Search failed'))]
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
summary=dict(complete='END OF PROBE' in log,tests=checks,issues=issues,events=rows,sha256={q.name:sha(q)for q in [probe,f/'sight.tsv',f/'sight.patch.txt',f/'play.txt',f/'editor.log',src/'source.json']},notes=['TEST_ONLY fresh seed 1 Play Mode. Gates are identical to q3Edge, including a pre-resolution gate and a post-commit pre-warming gate held for >=1550 milliseconds. Event times are observations under artificial holds and cannot be used for performance estimates.','The sight search on copies uses prospective actor coordinates only to locate a candidate command. All scene actions come from normal legal options and the committed snapshot. Observed rig visibility excludes briefed markers, matching party-wide visibility.','Detached predicate checks explicitly marked SYNTHETIC are not additional gameplay actions. HP-only and temporary-HP-only losses are tested independently. Negative timing fields indicate no observed event.'])
if trial=='q3Sight':
 summary['notes'].append('First fire attempt retained as failed. An opportunity response was pending at r144. The Paladin remained on (7,7) with unchanged HP. This demonstrates a hold, not arrival. The copied predicate in this pending case cannot isolate the fire condition.')
elif trial.endswith('Sight'):
 summary['notes'].append('The fresh fire test discards the pending opening and uses a legal Disengage before attempting fire. The tactical sight case uses the same legal sparse formation approach. Any true fire resolution must be confirmed by endpoint, HP and pending columns.')
(f/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
print(summary['complete'],checks,issues)
for row in rows:print(row)