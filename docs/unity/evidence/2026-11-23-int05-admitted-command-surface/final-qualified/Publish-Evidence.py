"""Copy verified closed retention outputs to the module's exact publication directory."""
import gzip,hashlib,json,shutil
from pathlib import Path
ROOT=Path.cwd();SRC=ROOT/'engine/artifacts/admitted-command-surface/final09-retained'
DST=ROOT/'docs/unity/evidence/2026-11-23-int05-admitted-command-surface/final-qualified'
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as f:
  for b in iter(lambda:f.read(1048576),b''):h.update(b)
 return h.hexdigest()
index=json.loads((SRC/'archives/ARCHIVE_INDEX.json').read_text())
seal=json.loads((SRC/'SEALED_INVENTORY.json').read_text())
assert seal['summary']['missingInputs']==0 and seal['mode']=='SEALED_BYTE_INVENTORY'
assert index['sourceInventorySha256']==sha(SRC/'SEALED_INVENTORY.json')
DST.mkdir(exist_ok=False)
published=[]
for x in index['archives']:
 p=SRC/'archives'/x['file'];assert sha(p)==x['sha256']
 q=DST/p.name;shutil.copyfile(p,q);assert sha(q)==x['sha256']
 published.append({'file':q.name,'sha256':x['sha256'],'bytes':q.stat().st_size,'memberCount':x['memberCount']})
for p in [SRC/'SEALED_INVENTORY.json',SRC/'archives/ARCHIVE_INDEX.json',SRC/'REVIEW_PACKET_MANIFEST.json']:
 q=DST/(p.name+'.gz')
 with p.open('rb') as f,q.open('xb') as out:
  with gzip.GzipFile(filename='',mode='wb',fileobj=out,mtime=0) as z:shutil.copyfileobj(f,z)
 h=hashlib.sha256()
 with gzip.open(q,'rb') as f:
  for b in iter(lambda:f.read(1048576),b''):h.update(b)
 assert h.hexdigest()==sha(p)
 published.append({'file':q.name,'sha256':sha(q),'bytes':q.stat().st_size,'uncompressedSha256':h.hexdigest(),'uncompressedBytes':p.stat().st_size})
for name in ['FINAL_REVIEW_REQUEST.txt','REVIEW_PACKET_EXECUTION.json','QUALIFICATION_SUMMARY.json','SEAL_EXECUTION.json','ARCHIVE_EXECUTION.json','GPT_REVIEW_SUBMISSION.json','GPT_FINAL_REVIEW.json','FINAL_ACCEPTANCE.json','Prepare-ReviewPacket.py','Publish-Evidence.py']:
 p=SRC/name;q=DST/name;shutil.copyfile(p,q);assert sha(q)==sha(p)
 published.append({'file':name,'sha256':sha(q),'bytes':q.stat().st_size})
record={'status':'ACCEPTED_BOUNDED_RETAINED_EVIDENCE','candidateCommit':'e04e161eaf47f543294329ddd89cc134f33ff895','summary':seal['summary'],'rawCapturesPublished':False,'archiveCount':len(index['archives']),'files':published,'reviewUploadArchive':json.loads((SRC/'REVIEW_PACKET_MANIFEST.json').read_text())['archive'],'reviewUploadDuplicatedInGit':False,'scope':'All selected source/reproduction/report/history members are in the retained archives. Review upload is a convenience subset and is not duplicated in Git. Raw output/progress streams remain local, hash-bound only. No whole-engine or Unity readiness claim.'}
with (DST/'PUBLICATION_MANIFEST.json').open('x',encoding='utf-8') as f:json.dump(record,f,indent=2);f.write('\n')
readme='''# INT-05 final accepted delivery

The bounded admitted command and choice module is accepted at `e04e161eaf47f543294329ddd89cc134f33ff895`. Actual GPT response `f9eb5dc6-615e-5129-a2a5-3740d7d3eb99` in the existing Part3 chat and Codex concurrence are retained in [FINAL_ACCEPTANCE.json](FINAL_ACCEPTANCE.json) and [GPT_FINAL_REVIEW.json](GPT_FINAL_REVIEW.json).

The module supplies authorized command assessment, descriptions, discovery, parameter domains, pending choices, detailed results and historical explanations through the shared native simulation and console. Its fixed scope covers80 operation kinds/145 variants; it does not change the underlying gameplay rules or promote TEST_ONLY content.

## Qualified evidence

- Frozen09:633 C# sources, four exact assemblies, source/host/compiler bindings and exact committed-byte verification.
- 1,784/1,784 unique regression cases PASS, including all1,601 predecessor names and183 new cases; four actual terminal exits0.
- 116 complete five-path plans:244-command/28-checkpoint principal,114 fixed branches and separate351-command/11-checkpoint genuine fear route. Typed/console, uninterrupted/restored and receipt replay comparisons PASS.
- 13,608 baseline surface reads plus180 separately counted midpoint reads; canonical stability and nine prohibited-operation counters checked.
- 24 factory declarations,22 authentic supported95–116 save inputs, original-profile continuation, negative/backup checks and six console cases/532 assertions PASS.
- All204 allocated evidence axes and210 components PASS. Model-only allocations and accepted genuine-producer gaps retain their exact classifications.

[QUALIFICATION_SUMMARY.json](QUALIFICATION_SUMMARY.json) gives the criterion mapping. Within the archives, the current report is `engine/artifacts/admitted-command-surface/final09/FINAL_QUALIFICATION_AND_AXES_TIMESTAMP01.json` (SHA256 `f116576231da48049db189e2c32fabbecc426726d37bc207737a01c3561534d1`). The similarly named original report is an intentionally preserved FAIL: a PowerShell UTC timestamp trailing-zero serialization difference. The separately reviewed pure processing correction preserves timestamp precision and every other identity field. No gameplay/test/DLL/input changed and no native rerun was required.

## Retention and reproduction

[PUBLICATION_MANIFEST.json](PUBLICATION_MANIFEST.json) identifies every published archive and compressed index by SHA256. `SEALED_INVENTORY.json.gz` is an exact compressed copy of the complete byte inventory; `ARCHIVE_INDEX.json.gz` maps each selected member to its archive and SHA256. Their uncompressed hashes are retained. Each ZIP part contains at most64 MiB of uncompressed selected members; every member was reopened and verified after packaging.

Extract the selected ZIP parts preserving their repository-relative member paths into an appropriate checkout of the accepted candidate. They retain current and historical source/build bindings, original saved inputs/checkpoints, command plans, comparator/running scripts, reports, actual exit ledgers, failures and interruptions. The original source ZIP, exact e04 Git patch and candidate-to-Git-byte proof are under `final09/freeze`, `final09/review-preparation` and `final09/CANDIDATE_COMMIT_BINDING.json`. Reproduction arguments and exact inputs are in the retained support bindings and execution reports. Preserve original saved bytes and historical path mappings.

Raw `outputs.jsonl`, `outputs.jsonl.gz` and progress captures remain local only and hash-bound in the inventory. They are not published or claimed to have been reviewed by GPT. The110MB convenience review ZIP is not duplicated in Git; its exact manifest/hash is retained, and its source/report members are supplied through the retention archives or existing repository files.

Compilation occurred before the e04 commit, so compile-time HEAD labels remain083b61f0. The committed-byte proof establishes that the tested633 C# files and81 selected changes match e04 (671 unique Git blobs). A reused read report retains historical Candidate07 scope prose; actual source/build/DLL bindings identify frozen09. Neither label was rewritten to hide provenance.

GPT independently checked the review packet manifest, source/DLL bindings, individual regression reports and five-path report identities, and compared124,380 included legacy-view JSON pairs. GPT did not rerun gameplay, independently observe terminal sessions, exhaustively audit all source, compare absent raw canonical saves or verify these separately assembled archives/remote publication. Codex owns the actual terminal, archive and delivery verification. See the verbatim review for exact limits.

## Remaining scope and stop boundary

The three genuine AwaitingCheck producers, four model-only allocations, OMA carried-use intersection, multiple-reactor early-stop, bounded cap/cure, Invocation and long-rest damage limits, and six source-reference limitations remain explicit. No whole-workstream, full-engine, production, broad performance or Unity readiness claim follows from this acceptance.

Finish the accepted Engine publication, verify/report its remote SHA in the existing Part3 review chat, then STOP. No successor, Unity/Campfire Ambush implementation, storage cleanup or GitHub Support action is authorized by this delivery.
'''
(DST/'README.md').write_text(readme,encoding='utf-8',newline='\n')
print(json.dumps({'directory':str(DST),'archiveCount':record['archiveCount'],'publishedBytes':sum(x['bytes'] for x in published),'files':len(published)+2}))
