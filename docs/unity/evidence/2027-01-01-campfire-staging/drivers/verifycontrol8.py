import hashlib,subprocess,json
from pathlib import Path
r=Path(__file__).resolve().parent
control='d80d87bd099ffa7041f06c92431c18be963e8e49'
sha=lambda b:hashlib.sha256(b).hexdigest()
sources={}
for arm in ('r0','r3','q3'):
 for name,expected in json.loads((r/(arm+'Source')/'source.json').read_text()).items():
  f=r/(arm+'Source')/name
  assert sha(f.read_bytes())==expected
  sources[name]=expected
ls=subprocess.check_output(['git','ls-tree','-rz',control,'--','com.decennium.foundation'],cwd=r.parent.parent)
obj={}
for line in ls.split(b'\0'):
 if not line.endswith(b'.cs'):continue
 metadata,path=line.split(b'\t',1)
 obj[path.decode()]=metadata.split()[-1].decode()
print('Control scripts',len(obj),'Staged',len(sources))
untracked=sorted(set(sources)-set(obj));missing=sorted(set(obj)-set(sources))
print('Missing',missing[:4],'extraneous',untracked[:4])
p=subprocess.Popen(['git','cat-file','--batch'],cwd=r.parent.parent,stdin=subprocess.PIPE,stdout=subprocess.PIPE)
exact=lf=0;diff=[]
for k,v in obj.items():
 p.stdin.write(v.encode()+b'\n');p.stdin.flush()
 head=p.stdout.readline().split()
 assert head[0].decode()==v and head[1]==b'blob'
 blob=p.stdout.read(int(head[2]));assert p.stdout.read(1)==b'\n'
 if sha(blob)==sources.get(k):exact+=1
 elif sha(blob.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n'))==sources.get(k) or sha(blob.replace(b'\r\n',b'\n'))==sources.get(k):lf+=1
 else:diff.append(k)
p.stdin.close();assert p.wait()==0
out=dict(commit=control,gitCSharp=len(obj),frozenCSharp=len(sources),exactBlobSha256=exact,lineEndingOnly=lf,missing=missing,extra=untracked,different=diff,composedDigest=sha(''.join(f'{k}\t{v}\n'for k,v in sorted(sources.items())).encode()))
print(out)
(r/'b08-source-control.json').write_text(json.dumps(out,indent=2)+'\n')
assert not (diff or missing or untracked) and exact+lf==927