import hashlib,json,pathlib
from datetime import datetime,timezone
root=pathlib.Path.cwd()
names=['SourcePoisonApplications','SourcePoisonHealing','SourcePoisonRules','SharedPeriodicRider','SharedWorldRangedCombat','SourceMeleeClassRules','SourceMeleeWeaponRules','TestOnlyClubAttackPolicy','SourceMercyRules','SourceSmiteHealingRules','SourceHealingClassRules','SharedResonance','AmmunitionBleedRules','SharedTypedDamage']
rows=[]
for name in names:
 p=root/'engine/com.decennium.foundation/Laboratory/Model'/(name+'.cs')
 raw=p.read_bytes()
 rows.append(dict(path=p.relative_to(root).as_posix(),bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest()))
report=dict(status='NO_CONFIRMED_BLOCKER_IN_REVIEWED_SCOPE',reviewer='Codex root',recordedUtc=datetime.now(timezone.utc).isoformat(),reviewKind='Source inspection and changed-seam review',authorship='Root authored preparation and outer routing; effects author is a separate agent. SharedWorldRangedCombat query-cost addition is root-authored and excluded from independent-implementation claim.',files=rows,findings=[
'Committed melee attempt captures coating before hit continuation; only completed native attack settles save after damage/Wound/KO. Saved reconstruction uses actual cause and prior modifier consumption.',
'Poison save includes qualified ancestry advantage, source CON/training/Wounds/strain/Aura and prior Venombite penalty; recipe and independent critical component install after the creating save.',
'Normal versus critical identities remain separate; normal refresh does not erase prior critical-only records, recipe occupancy includes present components, and technical history capacity denies atomically rather than inventing recipe prevention.',
'Bloodleech critical recovery records the original dose once, including capped zero; only actual positive recovery qualifies separate Mercy. Raw positive magic cure is distinct from actual-gain Radiance Poisoned cure.',
'Periodic ticks retain the owning condition prefix for selected125; the corrective gate does not globally enable Ferry condition rules or typed ledger. Older profile false branch remains unchanged.',
'Crippler attack penalty is consumed only by committed attacks; Venombite save consumption is absent from ordinary death-save flow. Physical Bloodleech arbitration remains distinct from ammunition Bleed.'
],limitations=[
'Bounded inspection, not exhaustive transitive purity or every unreachable effect combination.',
'Root coordinates compilation and tests; actual execution results are retained separately, not represented as independent reviewer execution.',
'No new runtime edits from this review. Mechanical immunity/Corrupted/capped controls remain explicitly unearned; no full-fight, Unity, production or whole-engine acceptance.'
])
p=root/'docs/unity/evidence/2026-12-04-campfire-poison/INDEPENDENT_EFFECTS_REVIEW.json'
p.write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(path=str(p),files=len(rows),sha256=hashlib.sha256(p.read_bytes()).hexdigest())))
