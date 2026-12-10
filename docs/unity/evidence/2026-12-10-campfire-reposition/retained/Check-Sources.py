"""Read exact historical Git blobs; report compiled and supplemental authorities separately."""
import hashlib,io,json,pathlib,re,subprocess
artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
source=root/'engine/com.decennium.foundation/Laboratory/Model/CampfireSourceRosterContent.cs'
raw=source.read_bytes()
bindings=re.findall(r'new CampfireSourceBinding\("([^"]+)","([a-f0-9]{40})","([^"]+)","([a-f0-9]{64})"\)',raw.decode('utf-8'))
if len(bindings)!=34:raise ValueError('Expected34 existing compiled source bindings; any source-count change needs explicit reconciliation.')
def inspect(entries):
    specifications=[r['revision']+':'+r['path'] for r in entries]
    output=subprocess.check_output(['git','cat-file','--batch'],input=('\n'.join(specifications)+'\n').encode(),cwd=root)
    stream=io.BytesIO(output);rows=[]
    for row in entries:
        header=stream.readline().split()
        if len(header)!=3 or header[1]!=b'blob':raise ValueError('Missing source blob: '+row['path'])
        content=stream.read(int(header[2]));assert stream.read(1)==b'\n'
        actual=hashlib.sha256(content).hexdigest()
        rows.append(dict(row,actualGitFileSha256=actual,actualBytes=len(content),gitBlob=header[0].decode(),matches=actual==row['expectedSha256']))
    assert stream.read()==b''
    return rows
rows=inspect([{'id':identity,'revision':revision,'path':path,'expectedSha256':expected} for identity,revision,path,expected in bindings])
report={'status':'PASS' if all(r['matches'] for r in rows) else 'FAIL',
    'scope':'Exact raw Git hashes for34 compiled source bindings; supplemental references are not counted as compiled bindings.',
    'projectionSha256':hashlib.sha256(raw).hexdigest(),'bindings':rows}
(artifact/'SOURCE_BINDING_VERIFICATION.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
supplement=json.loads((artifact/'SUPPLEMENTAL_AUTHORITIES.json').read_text(encoding='utf-8-sig'))
compiled={(r['revision'],r['path']) for r in rows}
extra=[r for r in supplement['authorities'] if (r['revision'],r['path']) not in compiled]
extra_rows=inspect(extra)
extra_report={'status':'PASS' if all(r['matches'] for r in extra_rows) else 'FAIL',
    'scope':'Separately pinned source support for selected techniques and inherited Overwatch, poison, rest, conditions, timing, healing and class resources. No extra compiled binding is implied.',
    'authorities':extra_rows,'alreadyCompiled':[r for r in supplement['authorities'] if (r['revision'],r['path']) in compiled]}
(artifact/'SUPPLEMENTAL_AUTHORITY_VERIFICATION.json').write_text(json.dumps(extra_report,indent=2)+'\n',encoding='utf-8')
passed=report['status']==extra_report['status']=='PASS'
print(json.dumps({'status':'PASS' if passed else 'FAIL','compiledBindings':len(rows),'supplementalAuthorities':len(extra_rows),
    'mismatches':[r for r in rows+extra_rows if not r['matches']]}))
raise SystemExit(0 if passed else 1)
