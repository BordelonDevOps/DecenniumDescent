from pathlib import Path
import json,re
here=Path(__file__).resolve().parent
root=here.parents[2]
prior=json.loads((here.parent/'campfire-blessing/run-20261204T055224407Z-2b6ba8ca/compatibility-20261204T055403395Z/results.json').read_text(encoding='utf-8-sig'))
selected={row['Name'] for row in prior['cases'] if not row['Name'].startswith('tac08_')}
tests=root/'engine/com.decennium.foundation/Tests/EditMode'
for p in tests.glob('CampfireBlessing*Cases.cs'):
    selected.update(re.findall(r'cases.Add\("([^"]+)"',p.read_text(encoding='utf-8-sig')))
selected.update([
 'campfire_melee_thief_uses_actual_ally_threat_and_source_sneak_dice',
 'campfire_melee_canceled_disadvantage_still_prevents_sneak',
 'campfire_melee_aura_records_actual_source_owner_wound_save',
 'campfire_healing_mechanical_named_cures_are_explicitly_unearned_component_controls',
 'campfire_healing_actual_injury_pays_source_costs_and_selected_riders',
 'campfire_healing_full_hp_and_actual_rp_exhaustion_do_not_trigger_riders',
 'campfire_invocation_genuine_shared_roll_caps_mercy_recharge_five_paths',
 'campfire_invocation_mechanical_full_hp_cures_and_independent_recovery',
 'soldier_sniper_genuine_bleed_hit_ticks_twice_and_restores_between_target_starts',
 'ammunition_bleed_isolated_d4_arbitration_consumes_loser_tick',
 'ammunition_bleed_isolated_immunity_suppression_and_healing',
 'ammunition_bleed_isolated_medicine_uses_dc10_and_real_action',
 'mgt03_long_rest_genuine_first_funding_and_paid_continuation'])
all_names=set()
for p in tests.glob('*Cases.cs'):
    all_names.update(re.findall(r'cases.Add\("([^"]+)"',p.read_text(encoding='utf-8-sig')))
assert selected<=all_names,sorted(selected-all_names)
report={'status':'PLANNED_NOT_EXECUTED','scope':'Affected older source healing, attack/save, periodic rider and rest seams. Disjoint from new poison cases; no unrelated full-suite restart.',
        'cases':sorted(selected),'casePattern':'^('+'|'.join(re.escape(n) for n in sorted(selected))+')$'}
(here/'COMPATIBILITY_SELECTION.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(f'Prepared {len(selected)} exact affected older cases; no execution.')
