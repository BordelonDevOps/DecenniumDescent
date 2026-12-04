from pathlib import Path
import hashlib,json,re,subprocess
root=Path.cwd();old=root/'engine/artifacts/campfire-smite';new=root/'engine/artifacts/campfire-blessing'
for name in ['Freeze-Inputs.py','Run-Focused.ps1','Check-Sources.py']:
 data=(old/name).read_bytes().replace(b'Merciful Smite',b'Blessing of the Meek').replace(b'^campfire_smite_',b'^campfire_blessing_')
 data=data.replace(b'class resource costs, composite damage and healing/death',b'class resources, healing ceilings and missing card metadata')
 assert not (new/name).exists();(new/name).write_bytes(data)
legacy=(old/'Check-LegacySaves.ps1').read_bytes()
legacy=legacy.replace(b'campfire-lay-on-hands',b'campfire-smite').replace(b'$hands',b'$smite')
legacy=legacy.replace(b'Count -ne 36',b'Count -ne 41').replace(b'Exactly36',b'Exactly41').replace(b'wire122',b'wire123')
legacy=legacy.replace(b'campfire-smite-dying-path-',b'campfire-smite-path-').replace(b'wire=122',b'wire=123')
legacy=legacy.replace(b'wire123 Dying continuation',b'wire123 paid melee/healing continuation')
legacy=legacy.replace(b'56b1207120a2ab95647406ce339bbb467d756b9a actual Dying continuation',b'c31870916b2f1aba9b601805fe55840341edb688 actual Smite continuation')
legacy=legacy.replace(b'$inputs.Count -ne 41',b'$inputs.Count -ne 46').replace(b').Count -ne 41',b').Count -ne 46')
legacy=legacy.replace(b'Expected41',b'Expected46').replace(b'of41 actual',b'of46 actual')
legacy=legacy.replace(b"'56b1207120a2ab95647406ce339bbb467d756b9a');",b"'56b1207120a2ab95647406ce339bbb467d756b9a','c31870916b2f1aba9b601805fe55840341edb688');")
(new/'Check-LegacySaves.ps1').write_bytes(legacy)
pinned='46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4'
supp=json.loads((old/'SUPPLEMENTAL_AUTHORITIES.json').read_bytes())
supp['authorities']=[x for x in supp['authorities'] if x['id']!='core-resolution-playtest']
for identity,path,expected in [
 ('maximum-hp-playtest','DescentReviewChanges/ReviewBible/docs/mechanics/MAXIMUM_HP_PLAYTEST.md','c3771a0b40f8a969b20c152ec66db3789ecdf0c18033a7cae460bea6ccea516a'),
 ('paladin-card-metadata','DescentReviewChanges/ReviewBible/data/public/class_playtests/paladin.json','f028a253a1a08dd17e42a2abbcd3d7f7a484ea9d8255c934339bdf1739ae8e09')
]:
 raw=subprocess.check_output(['git','show',pinned+':'+path]);assert hashlib.sha256(raw).hexdigest()==expected
 supp['authorities'].append(dict(id=identity,revision=pinned,path=path,expectedSha256=expected,bytes=len(raw),pinnedGitBlob=subprocess.check_output(['git','rev-parse',pinned+':'+path],text=True).strip()))
assert len(supp['authorities'])==4
(new/'SUPPLEMENTAL_AUTHORITIES.json').write_text(json.dumps(supp,indent=2)+'\n',encoding='utf-8')
selected=[
 'campfire_melee_ten_actual_attackers_and_five_complete_execution_paths',
 'campfire_melee_paladin_oath_entitlement_uses_next_actual_turn_after_oa',
 'campfire_melee_paladin_shield_costs_actual_two_hand_use_and_free_grip_release',
 'campfire_melee_public_discovery_and_movement_costs_are_pure_and_versioned',
 'campfire_lay_on_hands_genuine_elected_points_caps_and_zero_gain',
 'campfire_lay_on_hands_genuine_shared_mercy_across_actual_actor_turns',
 'campfire_lay_on_hands_genuine_pool_exhaustion_and_touch_authority',
 'campfire_lay_on_hands_genuine_dying_stable_recovery_and_five_paths',
 'campfire_lay_on_hands_strict_pool_recipient_cure_and_mercy_forgeries',
 'campfire_invocation_strict_payment_recipients_mercy_and_source_forgeries',
 'campfire_healing_positive_base_caps_later_riders_but_consumes_mercy',
 'condition_corrupted_halves_healing_once_before_existing_ceiling',
 'condition_zero_corrupted_healing_preserves_dying_or_stable_state',
 'tac08_actual_cast_authority_payload_and_source_denials',
 'tac08_genuine_cadence_grounding_advancement_and_passive_concentration',
 'tac08_genuine_arcane_ward_attack_and_next_start_expiry',
 'tac08_genuine_first_cast_spends_real_action_and_replays',
 'tac08_casting_receipts_preserve_choices_and_reject_aliases',
 'tac08_old_profile_rejects_new_casting_payloads_without_mutation',
 'tac08_cadence_and_effect_history_preserve_source_boundaries'
]
registrations={}
for p in (root/'engine/com.decennium.foundation/Tests/EditMode').glob('*Cases.cs'):
 for case in re.findall(r'cases.Add\("([^"]+)"',p.read_text(encoding='utf-8-sig')):
  if case.startswith('campfire_smite_'):selected.append(case)
  if case in registrations:raise ValueError('Duplicate case '+case)
  registrations[case]=p.relative_to(root).as_posix()
assert len(selected)==len(set(selected))==27
assert all(x in registrations for x in selected)
(new/'COMPATIBILITY_SELECTION.json').write_text(json.dumps(dict(expected=len(selected),reason='Affected source melee/Oath, shared RP/Mercy/LoH/Smite, caster timing and AC, legacy spell payload/cadence/authority/persistence. Disjoint from new Blessing cases; no full-suite restart.',cases=selected,registeredSourceFiles={c:registrations[c] for c in selected}),indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(status='PREPARED_ONLY',compatibility=len(selected),legacyInputs=46,supplementalAuthorities=4)))
