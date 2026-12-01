from pathlib import Path
import struct,json,hashlib
root=Path.cwd();local=root/'engine/artifacts/admitted-command-surface/work-resource-results'
def offsets(b):
 u16=lambda p:struct.unpack_from('<H',b,p)[0]
 u32=lambda p:struct.unpack_from('<I',b,p)[0]
 pe=u32(0x3c);assert b[pe:pe+4]==b'PE\0\0'
 opt=pe+24;sections=opt+u16(pe+20);count=u16(pe+6)
 def file(rva):
  for i in range(count):
   o=sections+40*i;size=u32(o+8);va=u32(o+12);raw=u32(o+16);ptr=u32(o+20)
   if va<=rva<va+max(size,raw):return ptr+rva-va
  raise AssertionError(rva)
 cli=file(u32(opt+(96 if u16(opt)==0x10b else 112)+14*8));meta=file(u32(cli+8));assert b[meta:meta+4]==b'BSJB'
 at=(meta+16+u32(meta+12)+3)&~3;streams=u16(at+2);at+=4;found={}
 for i in range(streams):
  start=u32(at);end=b.index(0,at+8);name=b[at+8:end].decode();found[name]=meta+start;at=(end+4)&~3
 t=found['#~'];flags=b[t+6];valid=struct.unpack_from('<Q',b,t+8)[0];assert valid&1
 table=t+24+4*valid.bit_count();stringSize=4 if flags&1 else 2;guidSize=4 if flags&2 else 2
 index=(u32 if guidSize==4 else u16)(table+2+stringSize);assert index>0
 return [(pe+8,4,'COFF TimeDateStamp'),(found['#GUID']+(index-1)*16,16,'Module.Mvid')]
rows=[]
for part in ['Core','Persistence','LabModel']:
 a=next((local/'candidate04').glob('run-*/Decennium.Foundation.'+part+'.dll'));b=next((local/'candidate05').glob('run-*/Decennium.Foundation.'+part+'.dll'))
 x=a.read_bytes();y=b.read_bytes();assert len(x)==len(y);aa=offsets(x);bb=offsets(y);assert aa==bb
 left=bytearray(x);right=bytearray(y)
 for offset,length,label in aa:left[offset:offset+length]=b'\0'*length;right[offset:offset+length]=b'\0'*length
 assert left==right,part
 rows.append({'assembly':part,'candidate04':{'path':a.relative_to(root).as_posix(),'sha256':hashlib.sha256(x).hexdigest()},'candidate05':{'path':b.relative_to(root).as_posix(),'sha256':hashlib.sha256(y).hexdigest()},'ignoredMetadata':[{'offset':o,'length':n,'name':label} for o,n,label in aa],'allOtherBytesIdentical':True,'normalizedSha256':hashlib.sha256(left).hexdigest()})
(local/'RUNTIME_BINARY_EQUIVALENCE.json').write_text(json.dumps({'scope':'Exact compiled runtime comparison; only parsed COFF timestamps and Module.Mvid GUID bytes excluded. No source, instructions or other metadata excluded. Separate raw identities retained. Test assemblies intentionally differ by the exact test-only correction.','assemblies':rows},indent=2)+'\n');print('PASS: three runtime DLLs differ only in parsed timestamp and MVID fields')
