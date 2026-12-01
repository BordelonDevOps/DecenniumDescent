"""Retain incremental console evidence without rebuilding unchanged C# inputs."""
from pathlib import Path
import hashlib, json, subprocess, zipfile
root = Path(__file__).resolve().parents[5]
out = Path(__file__).resolve().parent
local = root / 'engine/artifacts/admitted-command-surface/console'
previous = out.parent / 'physical-results'
sha = lambda data: hashlib.sha256(data).hexdigest()
write = lambda path, value: path.write_text(json.dumps(value, indent=2)+'\n', encoding='utf-8')
sources = json.loads((previous/'FINAL_SOURCES.json').read_text())
for entry in sources:
    assert sha((root/entry['path']).read_bytes()) == entry['sha256'], entry['path']
scripts = ['Open-ConnectedExpedition.ps1','ConnectedExpeditionV1.ps1','Test-ConnectedExpeditionV1.ps1']
versions = {}
for path in [root/'engine/tools'/name for name in scripts] + list(local.glob('candidate*/*.ps1')):
    data = path.read_bytes(); versions[sha(data)] = data
# Exact earlier test revision: the only later addition is the JSONL launcher case.
data = (root/'engine/tools/Test-ConnectedExpeditionV1.ps1').read_bytes()
start = data.index(b"Case 'jsonl_launcher_matches_typed_commands_and_legacy_save'")
end = data.index(b"Case 'transport_rejects_coercion_and_authority_without_mutation'", start)
earlier = data[:start] + data[end:]
versions[sha(earlier)] = earlier
reports = []
for name in ['candidate01','candidate02','candidate03','candidate04','candidate05']:
    report = json.loads((local/name/'results.json').read_text(encoding='utf-8-sig'))
    for binding in report['scripts']:
        assert binding['sha256'] in versions, binding
        (local/name/Path(binding['path']).name).write_bytes(versions[binding['sha256']])
    assert report['binaries'] == json.loads((local/'candidate05/results.json').read_text(encoding='utf-8-sig'))['binaries']
    reports.append(report)
checks = []
for name, index in [('catalog_and_read_api_console_parity',1),
                    ('submission_retry_restore_operator_and_automatic_parity',3),
                    ('all_payloads_preserve_exact_native_receipt_identity',3),
                    ('formatting_fault_preserves_commit_without_second_dispatch',3),
                    ('transport_rejects_coercion_and_authority_without_mutation',3),
                    ('jsonl_launcher_matches_typed_commands_and_legacy_save',4)]:
    case = next(c for c in reports[index]['cases'] if c['name'] == name)
    assert case['status'] == 'PASS', case
    checks.append(dict(case, report=f'candidate{index+1:02}/results.json'))
members = []
with zipfile.ZipFile(out/'RAW_EVIDENCE.zip','w',zipfile.ZIP_DEFLATED) as archive:
    for path in sorted(local.rglob('*')):
        if not path.is_file(): continue
        data=path.read_bytes(); name=path.relative_to(local).as_posix()
        archive.writestr(name,data); members.append({'path':name,'sha256':sha(data),'bytes':len(data)})
write(out/'RAW_EVIDENCE.MEMBERS.json',members)
write(out/'MANIFEST.json',{
    'module':'INT-05','status':'INCREMENT_VERIFIED_MODULE_OPEN',
    'nativeRuntimeCommit':subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip(),
    'compiledSourceInventory':'../physical-results/FINAL_SOURCES.json','unchangedCompiledSources':len(sources),
    'binaries':reports[-1]['binaries'],
    'scripts':[{'path':'engine/tools/'+name,'sha256':sha((root/'engine/tools'/name).read_bytes())} for name in scripts],
    'evidenceMode':'INCREMENTAL_SAME_NATIVE_BINARIES_WITH_RETAINED_SCRIPT_REVISIONS',
    'checks':checks,'fullFinalQualification':False,
    'failuresRetained':['candidate01: scalar collapse of one-element native choice array; production formatter corrected',
                        'candidate02: test setup used nonexistent HandlingKind.Portion; corrected to Handover'],
    'observedExits':{'candidate01':1,'candidate02':1,'candidate03':0,'candidate04':0,'candidate05':0,'package':0},
    'review':'INDEPENDENT_REVIEW.json',
    'archive':{'path':'RAW_EVIDENCE.zip','sha256':sha((out/'RAW_EVIDENCE.zip').read_bytes()),'members':len(members)}
})
print(json.dumps({'compiledSources':len(sources),'uniquePassingCases':len(checks),'assertions':sum(x['assertions'] for x in checks),'archiveMembers':len(members)}))
