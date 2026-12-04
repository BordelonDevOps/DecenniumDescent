import pathlib,json,hashlib
root=pathlib.Path.cwd(); core='engine/com.decennium.foundation/Runtime/Core/'; per='engine/com.decennium.foundation/Runtime/Persistence/'
names=[core+n for n in ['SourceBlessingRecords.cs','SourceBlessingRecords.cs.meta','CampfireBlessingProfile.cs','CampfireBlessingProfile.cs.meta','Simulation.cs','SpellCastingProfile.cs','CampfireSmiteProfile.cs','CampfireHealingProfile.cs','SourceMercyRecords.cs']]+[per+n for n in ['SourceBlessingCodec.cs','SourceBlessingCodec.cs.meta','SnapshotCodec.cs']]
rows=[{'path':n,'bytes':len((root/n).read_bytes()),'sha256':hashlib.sha256((root/n).read_bytes()).hexdigest()} for n in names]
report={'reviewer':'root','scope':'Independent static inspection of agent-authored Blessing Core/Persistence. Root-authored Laboratory producers and integration are excluded.',
 'verdict':'NO_CONFIRMED_BLOCKER_IN_REVIEWED_SCOPE','candidateBase':'8030d44b4786592b2d6a46e73427e61f1b576e54','files':rows,'testsRunByThisReview':False,
 'inspected':['Immutable bounded records preserve actual source, focus, HP, two-die RNG, RP and turn provenance. Healing gain permits native Critical restrictions below ordinary maximum; exact outcome remains canonical replay authority.',
 'Derived casting strain replays paid casts and actual Ends; actual PB2/CHA2 thresholds, new-delta-only Oath discount, Refrain continuity and activity coverage are retained.',
 'Actual successful direct-melee provenance, including opportunity attacks, supplies an unexpired entitlement; preceding Oath cast consumes all preceding priming hits.',
 'Shared Paladin RP4 subtracts both Smite and Blessing payments in historical and current balance checks.',
 'Current actor, recipient and focus-owner authorization occurs before receipt handling. Existing CastKnownSpell shape is separately gated to selected Blessing profile.',
 'Preheal below-half AC is independent of positive gain; actual next-caster-Start expiry uses retained regular-turn identity. Typed Mercy requires positive original gain and existing owning shared allowance.',
 'Explicit wire124 appends nested source casting state with strict marker, count and boolean readers, complete constructor/profile validation and EOF checks. Older layouts remain gated by prior profile selections.',
 'Actual source allocation and automatic grant are required. Legacy Cleric casting envelope remains absent; canonical selected-policy replay authenticates historical eligibility and components.'],
 'resolvedPrebuildFinding':'Effects author identified an overly exact DTO gain equation that excluded the established Critical/three-Wound healing cap. Core author changed it to a structural upper bound; native replay still determines exact gain. Root inspected the corrected form.',
 'limits':['Static inspection only; no compilation or tests executed by this review. Qualification remains required.','No production, complete-fight, whole-engine or Unity acceptance is implied.'], 'confirmedBlockers':[]}
p=root/'engine/artifacts/campfire-blessing/INDEPENDENT_CORE_PERSISTENCE_REVIEW.json'; p.write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
print(json.dumps({'path':str(p),'files':len(rows),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}))
