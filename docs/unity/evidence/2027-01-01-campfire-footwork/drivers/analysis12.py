from pathlib import Path
r=Path(__file__).resolve().parent
def edit(stem,changes):
 s=(r/(stem+'10.py')).read_text()
 for old,new in changes:
  assert old in s,old
  s=s.replace(old,new)
 (r/(stem+'12.py')).write_text(s)
edit('preflight',[("'s1','j1',arm","'s1','j1','k2',arm"),("work=r/(arm+'Preflight')","work=r/(arm+'Preflight12')")])
edit('routes',[
 ("probe=h(q/('ApproachProbe.cs.txt'if(q/'ApproachProbe.cs.txt').exists()else'PaidProbe.cs.txt'))","probe=h(next(q.glob('*Probe.cs.txt')))"),
 ('The Build10 derivative retains the same route, timing, presentation, cancellation, synthetic reversal and photo code, with a native d2 starting loadout, zero-clock initial approach, current IDs, checkpoints and normalized revision offsets. Saves differ by design across profiles.','Both runs have the same starting profile and formation. The newer driver adds corner pictures after tactical data collection. K2 is the retained Build11 control.'),
 (' print(\'save identity\',eq)',""" eq['opening']=(base/a/'opening.ddsave').read_bytes()==(base/b/'opening.ddsave').read_bytes()
 print('save identity',eq)"""),
 (" (base/('comparison-'+b+'.json')).write_text(json.dumps(out,indent=2)+'\\n')",""" out['sameFormation']=(base/a/'formation.tsv').read_bytes()==(base/b/'formation.tsv').read_bytes()
 (base/('comparison-'+b+'.json')).write_text(json.dumps(out,indent=2)+'\\n')
 assert out['sameFormation'] and all(eq.values()) and all(all(x.values())for x in comparable.values())
 for row in reports.values():
  assert row['complete'] and not row['failed'] and row['passCount']==30
  for k,trial in row['samples'].items():
   assert trial['payment']['noTranslationBeforeCommittedCell'] and trial['payment']['maximumPrecommitDrift']==0 and not trial['payment']['staleGaps'],(k,trial['payment'])""")
])
edit('angles',[
 ('Matched J1 to K1 settings with fresh seed 1, six ordinary routes plus unpooled warm-up, interrupt and tactical cases. The Build10 profile differs, including the initial inventory and clock. A low-priority CPU validation was permitted on this host. These are descriptive single runs.','Both runs start fresh on the same infiltration profile and seed 1. Six ordinary routes and separate warm-up, interrupt and tactical cases. K2 is the retained Build11 control. These are descriptive single runs.'),
 ("  totals[k]=pct([vals[t][k] for t in ordinary])","""  totals[k]=pct([vals[t][k] for t in ordinary])
 for k in ('fastLowMs','lowTravel','lowMax','noLowMs'):
  items=[vals[t]['ankles'][k]for t in ordinary]
  totals[k]=dict(**pct(items),sum=round(sum(items),5))
  totals['turns_'+k]=pct([a[k]for t in ordinary for a in vals[t]['anklesAtTurns']])
 for k in ('firstCommittedCellObservationMs','firstTranslationAt0001Ms','posePriorToHudMs'):
  totals[k]=pct([vals[t]['payment'][k]for t in ordinary])""")
])
edit('battle',[
 ('battle10.py','battle12.py'),('The new profile and receipts differ. Independent replay checks the exact new opening.','Same profile and receipts as retained K2. Independent replay checks the opening and prepared seed 1 strike against D03.')
])
edit('intervals',[('j1fight','k2fight')])
edit('compare',[
 (' if not summary[\'complete\']:',""" assert summary['terminalObserved'] and summary['strictReplay'] and summary['receiptReplay']
 if not summary['complete']:
  assert p.name=='k2fight'"""),
 ('Different content profiles and setup receipts. Compares chronological combat rows, exact fields except for elapsed time, frame, revision and command ID. Changed values are retained.','Identical setup and content profile. All columns except frame number and elapsed time compared across 508 published combat commands.'),
 ('within the K2 runtime','within and across both builds'),
 ("if k not in ('frame','ms','revision','id')","if k not in ('frame','ms')"),
 ("data['sameChronologicalCombatOutcomesExcludingTargetAndIds']=len(x)==len(y) and all(v for k,v in match.items()if k!='target')","""data['sameFormation']=digest(a/'formation.tsv')==digest(b/'formation.tsv')
data['sameBytes']={name:(a/name).read_bytes()==(b/name).read_bytes()for name in ('opening.ddsave','terminal.ddsave','replay.ddsave')}
def command_hash(rows):
 serial=''.join('\\t'.join(z[k]for k in fields)+'\\n'for z in rows).encode('utf8')
 return hashlib.sha256(serial).hexdigest()
data['commandFields']=fields
data['commandDigests']={a.name:command_hash(x),b.name:command_hash(y)}
data['preparedStrikeTest']=all(v in (b/'play.txt').read_text()for v in ('PASS Seed 1 did not resolve a successful first-round','PASS Seed 1 r124 Thief attack matches prepared','PASS Seed 1 r124 D03 missed'))"""),
 ('The full driver expected a hit in addition to a committed Backstab attempt. Seed 1 missed. The failed assertion and nonzero exit are retained. This diagnostic records separately verified complete fight, strict replay and independent replay bytes. The pointer trial adds scoped attack checks without altering the full driver.','The retained K2 baseline completed both replays but incorrectly required a hit. The new driver validates the known seed 1 miss, including a matching prepared Backstab weapon and target, exact RNG states and a Bloodleech attempt. No changes to the timed loop or gameplay. Command digests use the listed field order, TAB delimiters, LF endings and no header.'),
 ("(r/('comparison-'+b.name+'.json')).write_text(json.dumps(data,indent=2)+'\\n')","""(r/('comparison-'+b.name+'.json')).write_text(json.dumps(data,indent=2)+'\\n')
assert len(y)==508 and data['sameCount'] and data['exactSelectedFieldsMatch'] and len(set(data['commandDigests'].values()))==1
assert data['sameFormation'] and all(data['sameBytes'].values()) and data['preparedStrikeTest'] and trial['driverCompleted']""")
])

