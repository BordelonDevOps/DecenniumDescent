"""Retain a coordinator-supplied final review; never decide acceptance or run ZIP code.

Required arguments: --archive PATH --sha256 HASH --response PATH --response-id ID
The response must retain the exact completed reply, using read_thread JSON or the explicit
browser-retention schema documented in PUBLICATION_HELPER_USAGE.md.
The retained request, exact response and returned verdict must name the candidate; the
response must identify the archive by its filename or SHA256. Schema mismatches fail closed.
This helper does not edit status documents, stage, commit, publish, or start a successor.
"""
import argparse,hashlib,io,json,pathlib,re,stat,unicodedata,zipfile
from urllib.parse import unquote

artifact=pathlib.Path(__file__).resolve().parent
root=artifact.parents[2]
evidence=root/'docs/unity/evidence/2026-12-10-campfire-overwatch'
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--archive',required=True,type=pathlib.Path)
parser.add_argument('--sha256',required=True)
parser.add_argument('--response',required=True,type=pathlib.Path)
parser.add_argument('--response-id',required=True)
parser.add_argument('--manifest-name',choices=['MANIFEST.json','AUDIT_MANIFEST.json'],default='MANIFEST.json')
parser.add_argument('--request',type=pathlib.Path,default=artifact/'GPT_CORRECTION_REVIEW_REQUEST.json',
    help='Retained actual request used to bind thread and exact candidate')
parser.add_argument('--candidate',default='4f006f8a7e17ec1d6d822347a8f5f1bf8c01048e')
args=parser.parse_args()

def require(condition,message):
    if not condition:raise ValueError(message)
def expanded(p):return pathlib.Path('\\\\?\\'+str(p.resolve()))
def raw(p):return expanded(p).read_bytes()
def digest(value):return hashlib.sha256(value).hexdigest()
def decode(value):return json.loads(value.decode('utf-8-sig'))
def member_path(name,directory=False):
    require(isinstance(name,str) and bool(name),'Empty/nontext ZIP member path')
    require('\\' not in name and ':' not in name,'ZIP member must use relative slash paths: '+name)
    if directory:name=name[:-1] if name.endswith('/') else name
    parts=name.split('/')
    require(all(p not in {'','.','..'} for p in parts),'Unsafe ZIP path: '+name)
    for p in parts:
        require(not any(ord(c)<32 or c in '<>"|?*' for c in p),'Unsafe Windows filename: '+name)
        require(not p.endswith((' ','.')),'Ambiguous Windows filename: '+name)
        require(not re.fullmatch(r'(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])',p.split('.')[0],re.I),'Reserved Windows filename: '+name)
    return '/'.join(parts)

require(re.fullmatch(r'[0-9a-fA-F]{64}',args.sha256) is not None,'Expected archive SHA256 must have64hex digits')
require(re.fullmatch(r'[0-9a-fA-F]{40}',args.candidate) is not None,'Expected candidate must be a full40hex commit')
candidate=args.candidate.lower()
archive_path=args.archive.resolve();archive_bytes=raw(archive_path)
require(digest(archive_bytes)==args.sha256.lower(),'Archive SHA256 differs from coordinator-supplied hash')
require(len(archive_bytes)==82345,'Actual returned correction archive byte count differs')
response_path=args.response.resolve();response_bytes=raw(response_path);response=decode(response_bytes)
require(isinstance(response,dict),'Response is not a retained JSON object')
request_path=args.request.resolve();request_bytes=raw(request_path);request=decode(request_bytes)
require(isinstance(request,dict),'Request is not a retained JSON object')
# This module's actual request was retained from the browser, with explicit IDs.
thread_id=request.get('threadId')
require(thread_id=='6afc835f-7e18-83e9-abab-c586b2dcc107','Unexpected review chat')
require(request.get('requestId')=='7dd62c0a-99c9-425d-9e1c-8aeec1bc6932','Unexpected review request')
require(request.get('candidateCommit')==candidate and candidate in request.get('prompt',''),
    'Retained actual request does not name this full candidate')
if 'turns' in response:
    require(response.get('thread',{}).get('id')==thread_id,'Returned response is from a different chat')
    matches=[]
    for turn in response.get('turns',[]):
        for item in turn.get('items',[]):
            if item.get('id')==args.response_id and item.get('type')=='agentMessage':
                require(turn.get('status')=='completed' and turn.get('id')==request['requestId'],'Requested response is not completed in the actual request turn')
                require(isinstance(item.get('text'),str) and bool(item['text'].strip()),'Empty actual reply')
                matches.append(item)
    require(len(matches)==1,'Exact final agent response ID must occur once')
    response_text=unquote(matches[0]['text'])
else:
    # Explicit browser-retention schema; never synthesize a reply or its identity.
    require(response.get('threadId')==thread_id and response.get('requestId')==request['requestId'],
        'Browser reply does not bind the actual chat/request')
    require(response.get('responseId')==args.response_id and response.get('completed') is True
        and response.get('observedInBrowser') is True,'Actual completed browser response identity required')
    require(isinstance(response.get('response'),str) and bool(response['response'].strip()),'Empty actual reply')
    response_text=unquote(response['response'])
require(candidate in response_text.lower(),'Exact returned response does not name the full candidate')
require(args.sha256.lower() in response_text.lower() or archive_path.name.casefold() in response_text.casefold(),
    'Exact returned response does not identify the supplied archive by filename or SHA256')

with zipfile.ZipFile(io.BytesIO(archive_bytes)) as archive:
    infos=archive.infolist()
    require(len(infos)==9,'Actual returned correction review requires nine files')
    require(sum(p.file_size for p in infos)<=250*1024*1024,'Review archive expanded size exceeds250MiB intake')
    names=set();normalized=set();file_infos={}
    for info in infos:
        require(info.filename==info.orig_filename,'ZIP member name was implicitly truncated')
        name=member_path(info.filename,info.is_dir())
        canonical=unicodedata.normalize('NFC',name).casefold()
        require(name not in names and canonical not in normalized,'Duplicate/case-equivalent ZIP member: '+name)
        names.add(name);normalized.add(canonical)
        require(not (info.flag_bits&1),'Encrypted ZIP member is unsupported: '+name)
        kind=stat.S_IFMT(info.external_attr>>16)
        require(kind in (0,stat.S_IFDIR if info.is_dir() else stat.S_IFREG),'Nonordinary/symlink ZIP member: '+name)
        require(info.file_size<=100*1024*1024,'Review member exceeds100MiB: '+name)
        if not info.is_dir():file_infos[name]=info
    file_names={unicodedata.normalize('NFC',name).casefold() for name in file_infos}
    for name in names:
        parts=name.split('/')
        require(not any(unicodedata.normalize('NFC','/'.join(parts[:i])).casefold() in file_names for i in range(1,len(parts))),
            'ZIP member collides with a parent file: '+name)
    require(args.manifest_name in file_infos,'Expected prior-review MANIFEST.json layout is absent')
    require(archive.testzip() is None,'Archive CRC verification failed')
    contents={name:archive.read(info) for name,info in file_infos.items()}
manifest=decode(contents[args.manifest_name])
payloads=manifest.get('members',manifest.get('payloads'))
require(isinstance(payloads,list) and bool(payloads),'Manifest payloads must be a nonempty array')
manifested=set()
for entry in payloads:
    require(isinstance(entry,dict),'Invalid manifest row')
    name=member_path(entry.get('path'))
    require(name not in manifested,'Duplicate manifest path: '+name)
    manifested.add(name)
    require(name in contents and name!=args.manifest_name,'Manifest references absent/self member: '+name)
    require(type(entry.get('bytes')) is int and entry['bytes']==len(contents[name]),'Manifest byte count mismatch: '+name)
    require(entry.get('sha256')==digest(contents[name]),'Manifest SHA256 mismatch: '+name)
require(manifested==set(contents)-{args.manifest_name},'Manifest does not exactly cover all archive payloads')
require({'FINAL_REVIEW.md','VERDICT.json'}.issubset(manifested),'Expected final review/verdict payloads absent')
verdict=decode(contents['VERDICT.json'])
require(verdict.get('candidate')==candidate,'Returned verdict names a different candidate')
require(verdict.get('verdict')=='ACCEPTED_BOUNDED_INCREMENT','Actual returned correction disposition differs')
require(manifest.get('candidate')==candidate and manifest.get('verdict')==verdict['verdict'] and len(payloads)==8,'Correction manifest identity/count differs')

# Every output is validated before any writes. Refuse changed existing evidence.
destination=evidence/'gpt-final-review'
verification={
    'status':'PASS','scope':'Archive/response retention only; no acceptance, concurrence or runtime qualification decision by this helper.',
    'candidate':candidate,'archive':str(archive_path),'bytes':len(archive_bytes),'sha256':digest(archive_bytes),
    'request':{'sourcePath':str(request_path),'bytes':len(request_bytes),'sha256':digest(request_bytes),'threadId':thread_id},
    'responseCandidateAndArchiveBinding':'PASS',
    'crc':'PASS','members':len(infos),'manifest':args.manifest_name,'payloads':payloads,
    'manifestSha256':digest(contents[args.manifest_name]),
    'response':{'sourcePath':str(response_path),'bytes':len(response_bytes),'sha256':digest(response_bytes),
        'id':args.response_id,'threadId':thread_id,
        'retainedAs':'GPT_CORRECTION_REVIEW_RESPONSE.json'},
    'reportedVerdict':verdict['verdict'],'verbatimExtraction':True,'suppliedScriptsExecuted':False,
    'acceptanceDecision':'NOT_MADE_BY_THIS_HELPER','stagingCommitOrPublicationPerformed':False}
outputs={destination/pathlib.PurePosixPath(name):value for name,value in contents.items()}
outputs[evidence/'GPT_CORRECTION_REVIEW_REQUEST.json']=request_bytes
outputs[evidence/'GPT_CORRECTION_REVIEW_RESPONSE.json']=response_bytes
outputs[evidence/'GPT_CORRECTION_RETURNED_ARCHIVE_VERIFICATION.json']=(json.dumps(verification,indent=2)+'\n').encode()
resolved_evidence=evidence.resolve()
for path,value in outputs.items():
    resolved=path.resolve()
    require(resolved.is_relative_to(resolved_evidence),'Output escapes expected evidence directory: '+str(path))
    current=path
    while current!=evidence.parent:
        require(not current.is_symlink(),'Output path includes a symbolic link: '+str(current))
        require(not getattr(current,'is_junction',lambda:False)(),'Output path includes a junction: '+str(current))
        current=current.parent
    if expanded(path).exists():require(expanded(path).is_file() and raw(path)==value,'Existing evidence differs: '+str(path))
if expanded(destination).exists():
    expected={p.resolve() for p in outputs if p.is_relative_to(destination)}
    actual={destination/p.relative_to(expanded(destination)) for p in expanded(destination).rglob('*') if p.is_file()}
    require({p.resolve() for p in actual}.issubset(expected),'Existing review directory contains extra members')
for path,value in outputs.items():
    target=expanded(path)
    if not target.exists():
        target.parent.mkdir(parents=True,exist_ok=True)
        with target.open('xb') as handle:handle.write(value)
    require(raw(path)==value,'Retained bytes failed verification: '+str(path))
print(json.dumps({'status':'PASS_ARCHIVE_AND_RESPONSE_RETAINED','candidate':candidate,'reportedVerdict':verdict['verdict'],
    'responseId':args.response_id,'reviewFiles':len(contents),'outputFiles':len(outputs),
    'destination':str(destination),'acceptanceDecision':'NOT_MADE_BY_THIS_HELPER','executedScripts':False}))
