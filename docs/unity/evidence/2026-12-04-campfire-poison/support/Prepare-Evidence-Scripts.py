from pathlib import Path
import json

here=Path(__file__).resolve().parent
prior=here.parent/'campfire-blessing'
for name in ('Run-Focused.ps1','Freeze-Inputs.py','Check-Sources.py'):
    raw=(prior/name).read_text(encoding='utf-8-sig')
    raw=raw.replace('^campfire_blessing_','^campfire_poison_').replace('Blessing of the Meek','Campfire poison preparation and cure')
    raw=raw.replace('class resources, healing ceilings and missing card metadata','poison, rest, conditions, timing, healing and class resources')
    (here/name).write_text(raw,encoding='utf-8')
legacy=(prior/'Check-LegacySaves.ps1').read_text(encoding='utf-8-sig')
legacy=legacy.replace('46','51').replace('41','46')
legacy=legacy.replace('2026-12-03-campfire-smite','2026-12-03-campfire-blessing').replace('campfire-smite','campfire-blessing')
legacy=legacy.replace('wire123','wire124').replace('wire=123','wire=124').replace('Smite','Blessing')
legacy=legacy.replace('Acceptedc31870916b2f1aba9b601805fe55840346edb688','Accepted4fff0699c3826b78ee124cefe38765091a9d7a89')
# The broad count replacement above must not alter historical implementation hashes.
old=[line for line in (prior/'Check-LegacySaves.ps1').read_text(encoding='utf-8-sig').splitlines() if 'priorImplementations=' in line][0]
new=[line for line in legacy.splitlines() if 'priorImplementations=' in line][0]
legacy=legacy.replace(new,old.replace("');","','4fff0699c3826b78ee124cefe38765091a9d7a89');"))
(here/'Check-LegacySaves.ps1').write_text(legacy,encoding='utf-8')
supplement=json.loads((prior/'SUPPLEMENTAL_AUTHORITIES.json').read_text(encoding='utf-8-sig'))
for identity,name,digest in [
 ('custom-condition-bindings','CUSTOM_CONDITION_BINDINGS.md','745cbd788c454e4a9a77ce30eb7ba62f27b2a84dc20b2a870ff4ca2482356830'),
 ('class-playtest-rules','CLASS_PLAYTEST_RULES.md','adb2f4752b45dc70ce792a675bb30dda362aab5056588061bcde3ba31c4c8a81'),
 ('combat-action-playtest','COMBAT_ACTION_PLAYTEST.md','f90d039142145fbd31c37992ebece70d7926dc4b6081e340f9a2fd9dc7237bc6'),
 ('core-resolution-playtest','CORE_RESOLUTION_PLAYTEST.md','69d0e64394de58c4d86a3ec57cf282978d131a1a9c1eaa21632bb7d3b72562da'),
 ('ancestry-background','ANCESTRY_BACKGROUND_SOURCE_BINDINGS.md','6ddd6127c67ff3b4e98dfefbb54858ddacd2c49be78d1b50e36e444e93684bc0')]:
    supplement['authorities'].append({'id':identity,'revision':'46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4',
        'path':'DescentReviewChanges/ReviewBible/docs/mechanics/'+name,'expectedSha256':digest})
(here/'SUPPLEMENTAL_AUTHORITIES.json').write_text(json.dumps(supplement,indent=2)+'\n',encoding='utf-8')
print('Prepared runners and explicit source/older-save selections; no tests executed.')
