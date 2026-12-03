"""Select exact existing review material; does not run tests or grant acceptance."""
import hashlib,json,os,zipfile
from pathlib import Path
ROOT=Path.cwd().resolve()
OUT=ROOT/'engine/artifacts/admitted-command-surface/final09-retained'
FINAL=ROOT/'engine/artifacts/admitted-command-surface/final09'
DOC=ROOT/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface'
def disk(p):return Path('\\\\?\\'+str(p.resolve())) if os.name=='nt' else p
def read(p):return json.loads(disk(p).read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(disk(p).read_bytes()).hexdigest()
members={};references={}
def add(p):
 p=p.resolve();rel=p.relative_to(ROOT).as_posix()
 if disk(p).is_file():members[rel]=p
def pins(v):
 if isinstance(v,dict):
  if isinstance(v.get('path'),str) and isinstance(v.get('sha256'),str):
   path=v['path'];p=Path(path)
   if not p.is_absolute():p=ROOT/p
   try:rel=p.resolve().relative_to(ROOT).as_posix()
   except ValueError:return
   references[(rel,v['sha256'])]=True
  for x in v.values():pins(x)
 elif isinstance(v,list):
  for x in v:pins(x)
report=read(FINAL/'FINAL_QUALIFICATION_AND_AXES_TIMESTAMP01.json')
assert report['status']=='PASS'
assert len(report['axes'])==204 and all(x['allocatedEvidenceStatus']=='PASS' for x in report['axes'])
assert len(report['components'])==210 and all(x['status']=='PASS' for x in report['components'].values())
pins(report)
for p in FINAL.glob('*'):
 if p.is_file() and p.suffix in ('.json','.txt'):add(p)
for folder in ['freeze','support','static-review','reconciliation-correction','midpoint-support','retention-planning']:
 for p in (FINAL/folder).glob('*'):
  if p.is_file():add(p)
add(FINAL/'review-preparation/CANDIDATE_E04E161E.patch')
add(FINAL/'review-preparation/REVIEW_PACKET_PLAN.json')
for p in DOC.glob('*'):
 if p.is_file() and p.suffix in ('.json','.md','.txt'):add(p)
for p in (DOC/'final-read-corrections').glob('*'):add(p)
build=ROOT/report['sourceBuild']
for p in build.glob('*'):
 if p.is_file() and p.suffix in ('.dll','.json','.txt','.log','.rsp'):add(p)
mapping=read(FINAL/'retention-planning/HISTORICAL_FIXED_PIN_RESOLUTIONS.json')['rows']
overrides={(x['originalLogicalPath'],x['expectedSha256']):x['retainedHistoricalPath'] for x in mapping}
not_attached=[]
for rel,expected in sorted(references):
 p=ROOT/rel
 if p.suffix not in ('.json','.md','.py','.ps1','.cs','.txt'):
  not_attached.append({'path':rel,'sha256':expected,'reason':'Supporting input/binary/archive retained separately'});continue
 if not disk(p).is_file() or sha(p)!=expected:
  alt=overrides.get((rel,expected))
  if alt:p=ROOT/alt
  if not disk(p).is_file() or sha(p)!=expected:
   not_attached.append({'path':rel,'sha256':expected,'reason':'Historical logical path; full retention mapping supplies reproduction context'});continue
 add(p)
rows=[{'path':rel,'sha256':sha(p),'bytes':disk(p).stat().st_size} for rel,p in sorted(members.items())]
manifest={'scope':'Selected source and closed report review packet, not the complete retention archive. Raw output streams remain local only. No acceptance inferred.','candidate':'e04e161eaf47f543294329ddd89cc134f33ff895','qualification':{'path':(FINAL/'FINAL_QUALIFICATION_AND_AXES_TIMESTAMP01.json').relative_to(ROOT).as_posix(),'sha256':sha(FINAL/'FINAL_QUALIFICATION_AND_AXES_TIMESTAMP01.json'),'axesPass':204,'componentsPass':210},'members':rows,'supportingReferencesNotAttached':not_attached}
target=OUT/'INT05_FINAL_REVIEW.zip'
with zipfile.ZipFile(disk(target),'x',zipfile.ZIP_DEFLATED) as z:
 for row in rows:z.write(disk(ROOT/row['path']),row['path'])
 z.writestr('REVIEW_PACKET_MANIFEST.json',json.dumps(manifest,indent=2)+'\n')
with zipfile.ZipFile(disk(target)) as z:
 for row in rows:
  assert hashlib.sha256(z.read(row['path'])).hexdigest()==row['sha256'],row['path']
manifest['archive']={'path':target.relative_to(ROOT).as_posix(),'sha256':sha(target),'bytes':disk(target).stat().st_size}
with (OUT/'REVIEW_PACKET_MANIFEST.json').open('x',encoding='utf-8') as f:json.dump(manifest,f,indent=2);f.write('\n')
print(json.dumps({'members':len(rows),'uncompressedBytes':sum(x['bytes'] for x in rows),'supportingReferencesNotAttached':len(not_attached),'archive':manifest['archive']}))
