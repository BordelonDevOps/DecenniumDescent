"""Write a compact summary from verified retained evidence; never invent execution results."""
import importlib.util, pathlib
spec = importlib.util.spec_from_file_location('poison_evidence', pathlib.Path(__file__).with_name('Evidence-Common.py'))
c = importlib.util.module_from_spec(spec); spec.loader.exec_module(c)
s = c.read(c.EVIDENCE / 'QUALIFICATION_SUMMARY.json')
assert s['status'] == 'PASS_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING'
p = s['completePaths'][0]
compatibility = '\n'.join('- `' + x['path'] + '`: ' + str(x['passed']) + ' passing executions; ' + str(len(x['sourceDifferencesFromFinal'])) + ' source differences from final.' for x in s['compatibility']['reports'])
failures = '\n'.join('- `' + x['build'] + '`: report ' + x['reportStatus'] + ', actual exit ' + str(x['observedExitCode']) + '; compilation ' + x['compilation'] + '.' for x in s['candidates'])
text = f'''# Campfire Thief preparation, poison and Cleric cure — review pending

The bounded TEST_ONLY wire125 candidate follows accepted published Blessing `{s['baseCommit']}`. Exact source/API concurrence is retained in support/REST_CONCURRENCE.json and support/EFFECT_CONCURRENCE.json; MODULE_DEFINITION.md and OPERATIONAL_DECISIONS.md define the scope. No full-fight, Unity, production or whole-engine completion is claimed.

The real Thief completes the initial secured 8-hour Watch using the shared clock, actual worker occupancy, kit and three issued vials. A finite actor-bound supplies fact yields exactly one Bloodleech, Crippler and Venombite dose only on completion. The same ten-actor state enters the encounter at the elapsed shared cursor. No unrelated recovery, refill, quantified reagent, nutrition proration or safe-site inference was invented. The preparation phase keeps the retained enemies nonlocal until authored entry.

Actual coating requires a held issued melee weapon, accessible physical dose/vial, one free hand and Bonus Action. Coatings last60seconds/two actual attack attempts; legal misses consume, rejected commands and exact retries do not. Weapon damage/life/knockout completes before the source-bound poison save. Each recipe retains its normal versus critical effects, source/target capacity, expiry/refresh, shared save/defense facts and independent cure behavior. Bloodleech uses the existing periodic family, actual Medicine and distinct magical-potential healing cure; Venombite's Poisoned cure does not erase its independent critical penalty. Mechanical controls retain their labels.

Final four-assembly compilation binds **{s['compilerInputs']} raw inputs** and the explicit **{len(s['exactEngineFiles'])} changed engine files**. The final direct case plus focused run establish **{s['focused']['passed']}/9 distinct focused cases**, counted once. Compatibility establishes **{s['compatibility']['passed']} distinct affected cases**, with overlapping executions retained separately:

{compatibility}

**{len(s['legacySavedBytes'])} actual older save paths** remain byte-identical through the codec. They are codec checks, not new earned gameplay. Actual package/source checks and **{s['sourceBindingCount']} compiled bindings plus {s['supplementalAuthorityCount']} additional pinned references** are retained, along with their timing. Static reviews disclose their own authorship boundaries and execution limits.

The five complete preparation → Venombite → real Cleric cure execution modes each finish **{p['commands']} commands**, with identical **{p['bytes']}-byte** saves, SHA256 `{p['saves'][0]['sha256']}`. Restore/retry evidence remains bound to each actual case and checkpoint; saved artifact counts are not distinct campaign counts.

Every candidate remains explicit:

{failures}

The first test-assembly compilation failed; its zero-byte Headless DLL is retained as unsuccessful. Subsequent corrections resolved the missing real-rest worker attribution, source periodic-damage condition-prefix provenance and mistaken test setup assumptions. Earlier failed reports were not relabeled. QUALIFICATION_SUMMARY.json records each build/archive/DLL/report identity and exact source differences; support/TERMINAL_EVIDENCE.json retains actual process results. Raw input archives, actual DLLs, diagnostic scripts/reports, saves and metadata are preserved in the external retention archive `{s['retentionArchive']['path']}`, SHA256 `{s['retentionArchive']['sha256']}`. Large generated payloads are not added as ordinary game assets.

Actual GPT final review and Codex concurrence remain pending. Encounter awareness/initiative/Prepared Ground, lawful outcome/withdrawal/history bounds and complete-fight qualification remain separate dependencies before models, camera, UI and observed standalone Unity. Projectile poison and general rest/preparation remain unsupported. No full regression restart, storage/Support work or main merge is included.
'''
c.write(c.EVIDENCE / 'README.md', text.encode())
print('Wrote evidence-derived review summary; GPT acceptance remains pending.')
