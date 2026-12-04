import pathlib,json,hashlib,subprocess
root=pathlib.Path.cwd();core='engine/com.decennium.foundation/Runtime/Core/';per='engine/com.decennium.foundation/Runtime/Persistence/'
names=[core+n for n in ['SourceSmiteRecords.cs','SourceSmiteRecords.cs.meta','CampfireSmiteProfile.cs','CampfireSmiteProfile.cs.meta','Simulation.cs','CommandHistory.cs','CampfireLayOnHandsProfile.cs','CampfireInvocationProfile.cs','CampfireHealingProfile.cs','SourceMercyRecords.cs','TypedDamageRecords.cs','ClubAttackRecords.cs','SourceMeleeRecords.cs']]+[per+n for n in ['SourceSmiteCodec.cs','SourceSmiteCodec.cs.meta','ClubAttackCodec.cs','SnapshotCodec.cs']]
rows=[{'path':n,'bytes':len((root/n).read_bytes()),'sha256':hashlib.sha256((root/n).read_bytes()).hexdigest()} for n in names]
report={'reviewer':'root','scope':'Independent static inspection of agent-authored Core/Persistence Smite123 changes. Root authored Laboratory integration, explicitly excluded here.',
'verdict':'NO_CONFIRMED_BLOCKER_IN_REVIEWED_SCOPE','candidateBase':'32f7b616f8bbaa53c9f6fa89ca935f6f581885d2',
'sourceCompletion':'c0238e2e-a8f1-580f-a6c8-5274090da19c','files':rows,'testsRunByThisReview':False,
'inspected':['Immutable DTO copies and bounded distinct full-allocation structure; canonical eight-field receipt payloads have no nine-field advancement fallthrough.',
'Original hit source/critical/custody/calendar/turn/checkpoint and actual election receipt/payment join; source paladin-oaths grant and finite RP4.',
'Current actor/inventory and selected healing-recipient authority before receipt retry; hostile attack target control is not borrowed from healing.',
'Once actual round; separate pending hit and genuine pending KO; allocation remains at completed-hit boundary; no-legal marker requires actual completion cause.',
'Composite damage retains weapon provenance plus separately rolled radiant with contiguous RNG and one total; actual settled TemporaryAbsorbed/NormalHpLost counters, no speculative overkill healing.',
'Generic/type DR formula and ordered actual credit per explicit GPT completion. Native selected profile disallows invented positive type DR; mechanical DTO math remains distinguishable.',
'Embedded type defenses source/condition prefix checks plus selected-policy canonical replay preserve event-time authenticity; legacy global radiant history explicitly rejected.',
'Paid healing joins exact allocation/recipients and typed positive Mercy. Existing shared allowance stays in owning healing validator.',
'Wire123 preserves older layouts, appends gated compound damage and Smite envelope, strict count/flag/marker/checksum/EOF and full profile revalidation; no repair/migration.',
'Append-only command/producer enums, old source factories and predecessor fingerprint chain retained.'],
'limits':['Static inspection is not independent fresh compilation, gameplay, semantic restoration or exhaustive transitive audit. Coordinated execution remains required.',
'First candidate runtime assemblies compiled but test compilation failed on a test-only CombatAttackRoll.Natural reference; corrected to Selected and fresh candidate compilation is running. This review neither validates nor weakens those tests.',
'No production, whole-engine, full-fight or Unity acceptance is implied.'],'confirmedBlockers':[]}
p=root/'engine/artifacts/campfire-smite/INDEPENDENT_CORE_PERSISTENCE_REVIEW.json';p.write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
print(json.dumps({'path':str(p),'files':len(rows),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}))
