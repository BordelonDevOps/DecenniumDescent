from pathlib import Path
import json,sys,shutil
base=Path('engine/artifacts/admitted-command-surface/special-catalog')/sys.argv[1]
paths=[base/'focused-claw/results.json',base/'focused-other/results.json']
reports=[json.loads(p.read_text(encoding='utf-8-sig')) for p in paths]
a,b=reports
assert a['sourceRun']==b['sourceRun'] and a['sourceHashes']==b['sourceHashes']
assert sorted(a['assemblyHashes'],key=lambda x:x['name'])==sorted(b['assemblyHashes'],key=lambda x:x['name'])
cases=a['cases']+b['cases'];assert len(cases)==5 and len({x['Name'] for x in cases})==5
assert a['completed']==a['assigned']==1 and b['completed']==b['assigned']==4
report=dict(a);report.update(status='PASS' if all(x['Passed'] for x in cases) else 'FAIL',runner='Aggregate of two retained disjoint same-DLL focused workers',filter='^int05_special_catalog_genuine_',assigned=5,completed=5,passed=sum(x['Passed'] for x in cases),failed=sum(not x['Passed'] for x in cases),cases=sorted(cases,key=lambda x:x['Name']),workerReports=[str(p) for p in paths])
dest=base/'focused';dest.mkdir(exist_ok=True)
(dest/'results.json').write_bytes((json.dumps(report,indent=2)+'\n').encode())
shutil.copyfile(base/'focused-claw/Run-SelectedCases.ps1',dest/'Run-SelectedCases.ps1')
print(report['status'],report['passed'],'passed',report['failed'],'failed')
