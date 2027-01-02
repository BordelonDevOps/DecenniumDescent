from manifest import *
run=sys.argv[1]
expected=check(run)
seal=directory(run)
out=here/(run+'-Validation')
def report(folder):
 files=list((out/folder).glob('*/results.json'))
 assert len(files)==1,files
 path=files[0]
 d=read(path)
 assert d['status']=='PASS'
 hashes={row['path'].replace('\\','/'):row['sha256'] for row in d['sourceHashes']}
 assert len(hashes)==len(d['sourceHashes']) and hashes
 for k,h in hashes.items():assert sha(engine/k)==h,k
 return d,hashes,path
static,assets,s=report('static')
native,compiled,n=report('tests')
assert all(row['passed'] for row in static['checks']) and len(static['checks'])>=19
assert native['passed']==native['testsDiscovered']==1 and native['failed']==0
assert all(assets[k]==h for k,h in compiled.items())
for k,h in expected.items():
 if k.startswith(prefix):
  assert assets[k]==h,k
  if k.endswith('.cs') and not k.startswith(prefix+'Laboratory/Unity/') and not k.startswith(prefix+'Editor/'):
   assert compiled[k]==h,k
controls=(seal/'controls.list').read_text().splitlines()
cases=out/'controls/cases.json'
results=read(cases)
assert [c['Name'] for c in results]==controls
assert results and all(c['Passed'] and not c['Error'] for c in results)
data=dict(parent=parent,sourceHash=sha(seal/'source.json'),fullIndexPatch=sha(seal/'source.patch'),
 static=dict(digest=sha(s),status='PASS',sourceCount=len(assets),finished=static['finishedUtc'],checks=static['checks']),
 native=dict(digest=sha(n),status='PASS',sourceCount=len(compiled),finished=native['finishedUtc'],cases=native['cases'],
             assemblies={f.name:sha(f) for f in n.parent.glob('Decennium*.dll')},verifiedChanged={k:h for k,h in expected.items() if k in compiled}),
 focused=dict(status='PASS',count=len(results),sha256=sha(cases),cases=results))
assert len(data['native']['assemblies'])==4
(out/'validation.json').write_text(json.dumps(data,indent=2)+'\n')
print('Source hashes verified',len(assets),len(compiled),'tests',len(results))

