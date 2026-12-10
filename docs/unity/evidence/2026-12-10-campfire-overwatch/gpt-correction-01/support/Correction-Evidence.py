"""Bounded Overwatch correction evidence. Dry-run unless --write; no tests, commit or push."""
import argparse, datetime, hashlib, io, json, os, pathlib, re, subprocess, zipfile

ART=pathlib.Path(__file__).resolve().parent
ROOT=ART.parents[2]
BASE='eadfabe2db11f4158a3b19ea2fa76e4bed817d72'
MODULE='docs/unity/evidence/2026-12-10-campfire-overwatch/'
DEST=MODULE+'gpt-correction-01/'
CORRECTION_DOCS={MODULE+'README.md',MODULE+'OPERATIONAL_DECISIONS.md'}|{'docs/unity/'+n for n in ['IMPLEMENTATION_MAP.md','IMPLEMENTATION_STATUS.json','DEVELOPMENT_BRIEF.md','DEVELOPMENT_HANDOFF.md']}
DELTA={'engine/com.decennium.foundation/Laboratory/Model/SourceOverwatchEffects.cs',
       'engine/com.decennium.foundation/Tests/EditMode/CampfireOverwatchEffectsCases.cs'}
PRIOR_PACKET={'name':'Campfire_Overwatch_Review_eadfabe2d.zip','bytes':43169697,
 'sha256':'56f2e0eac965b47d496df7233376160d57716aa1e5cbd77bbab512b79ac0be64'}
parser=argparse.ArgumentParser(description=__doc__)
subs=parser.add_subparsers(dest='mode',required=True)
r=subs.add_parser('retain',help='Validate new actual qualification and prepare isolated correction retention')
for name in ['run','inputs','five-path-report','terminals','rejection-response','rejection-id','rejection-disposition']:
 r.add_argument('--'+name,required=True)
r.add_argument('--focused',action='append',required=True)
r.add_argument('--driver',action='append',default=[])
r.add_argument('--static',help='Actual new static results.json, if run; omission is explicitly retained')
r.add_argument('--rejection-archive',type=pathlib.Path,required=True)
r.add_argument('--rejection-sha256',required=True)
r.add_argument('--control-report',help='Separately executed mechanical harness JSON; not an additional focused group')
r.add_argument('--reuse-prior-compatibility-and-legacy',action='store_true')
r.add_argument('--write',action='store_true')
p=subs.add_parser('packet',help='Package an already committed correction, prerequisite exact original candidate')
p.add_argument('--commit',required=True)
p.add_argument('--write',action='store_true')
args=parser.parse_args()

def need(ok,why):
 if not ok:raise ValueError(why)
def sha(b):return hashlib.sha256(b).hexdigest()
def decode(b):return json.loads(b.decode('utf-8-sig'))
def encoded(o):return (json.dumps(o,indent=2)+'\n').encode()
def git(*args):return subprocess.check_output(['git','-c','core.autocrlf=false','-c','core.longpaths=true',*args],cwd=ROOT)
def blob(commit,path):return git('show',commit+':'+path)
def names(*args):return set(filter(None,git(*args).decode().split('\0')))
def safe(name):
 need(isinstance(name,str) and name and '\\' not in name and ':' not in name,'Unsafe relative path')
 p=pathlib.PurePosixPath(name);need(not p.is_absolute() and str(p)==name and all(x not in ('','.','..') for x in p.parts),'Unsafe relative path')
 return name
def under(base,value):
 p=(base/safe(value)).resolve();need(p.is_relative_to(base.resolve()) and p!=base.resolve(),'Path escapes retained root');return p
def extended(p):
 p=pathlib.Path(os.path.abspath(str(p)))
 if os.name!='nt':return p
 name=str(p)
 if name.startswith('\\\\?\\'):return p
 return pathlib.Path('\\\\?\\UNC\\'+name[2:] if name.startswith('\\\\') else '\\\\?\\'+name)
def raw(p):return extended(p).read_bytes()
def files(directory,pattern='*',recursive=True):
 expanded=extended(directory)
 iterator=expanded.rglob(pattern) if recursive else expanded.glob(pattern)
 for path in iterator:
  if path.is_file():yield directory/path.relative_to(expanded)
def read(p):return decode(raw(p))
def record(p):return {'path':p.relative_to(ART).as_posix(),'bytes':extended(p).stat().st_size,'sha256':sha(raw(p))}
def inventory(r):
 rows=r['sourceHashes'];result={x['path'].replace('\\','/'):x['sha256'] for x in rows}
 need(len(rows)==len(result)==740,'Expected exact740 compiler inputs');return result
def archive_bytes(payload):
 need('MANIFEST.json' not in payload,'Reserved manifest name')
 manifest={'schemaVersion':1,'members':[{'path':safe(n),'bytes':len(b),'sha256':sha(b)} for n,b in sorted(payload.items())]}
 out=io.BytesIO()
 with zipfile.ZipFile(out,'w',compression=zipfile.ZIP_DEFLATED) as z:
  for n,b in sorted(payload.items()):z.writestr(safe(n),b)
  z.writestr('MANIFEST.json',encoded(manifest))
 result=out.getvalue()
 with zipfile.ZipFile(io.BytesIO(result)) as z:need(z.testzip() is None,'New archive CRC failure')
 return result,manifest
def new_outputs(outputs):
 for p in outputs:need(not extended(p).exists(),'Immutable output already exists: '+str(p))
 if args.write:
  for p,b in outputs.items():
   expanded=extended(p);expanded.parent.mkdir(parents=True,exist_ok=True)
   with expanded.open('xb') as f:f.write(b)
   need(raw(p)==b,'Written bytes differ: '+str(p))

if args.mode=='retain':
 need(git('rev-parse','HEAD').decode().strip()==BASE,'Retain before committing correction; HEAD must equal original candidate')
 need(git('branch','--show-current').decode().strip()=='Engine','Expected Engine branch')
 changed=names('diff','--name-only','-z',BASE,'--','engine/com.decennium.foundation')
 need(changed==DELTA,'Correction engine delta must be exactly the two authorized C# files')
 need(not git('ls-files','--others','--exclude-standard','--','engine/com.decennium.foundation'),'Unexpected untracked package files')
 runtime=raw(ROOT/'engine/com.decennium.foundation/Laboratory/Model/SourceOverwatchEffects.cs')
 need(b'if(!CampfireOverwatchProfile.IsSelected(s)||rawPotential<=0' in runtime,
      'Expected selected126 raw-positive healing gate; inspect actual source before retention')
 run=under(ART,args.run);inputs=under(ART,args.inputs)
 need(run.parent==ART and run.name.startswith('run-') and inputs.parent==ART and inputs.name.startswith('inputs-'),'Expected explicit run/input directories')
 build=read(run/'results.json');need(build.get('status')==build.get('coreCompilation')=='PASS','New build/direct case must pass')
 inv=inventory(build);frozen=read(inputs/'source-inventory.json')
 frozen_inv={x['path'].replace('\\','/'):x['sha256'] for x in frozen['sources']}
 need(len(frozen_inv)==len(frozen['sources'])==740 and frozen_inv==inv,'Frozen/report input mismatch')
 sourcezip=inputs/'compiler-inputs.zip';source_raw=raw(sourcezip)
 need(sha(source_raw)==frozen['archiveSha256'],'Frozen archive hash mismatch')
 with zipfile.ZipFile(io.BytesIO(source_raw)) as z:
  need(z.testzip() is None and len(z.namelist())==len(set(z.namelist()))==740 and set(z.namelist())==set(inv),'Frozen archive inventory mismatch')
  for name,digest in inv.items():
   safe(name);need(sha(z.read(name))==digest and sha(raw(ROOT/'engine'/name))==digest,'Source byte mismatch: '+name)
 prior_summary_raw=blob(BASE,MODULE+'QUALIFICATION_SUMMARY.json');prior=decode(prior_summary_raw)
 prior_inputs_path=MODULE+'inputs/'+prior['finalCompilerArchive']+'/source-inventory.json'
 prior_inputs_raw=blob(BASE,prior_inputs_path);prior_inputs=decode(prior_inputs_raw)
 prior_inv={x['path'].replace('\\','/'):x['sha256'] for x in prior_inputs['sources']}
 need(len(prior_inv)==740 and set(prior_inv)==set(inv),'Compiler inventory additions/removals are outside correction')
 differences=[{'path':p,'priorSha256':prior_inv[p],'correctionSha256':inv[p]} for p in sorted(inv) if prior_inv[p]!=inv[p]]
 need({'engine/'+r['path'] for r in differences}==DELTA,'Compiler delta is not exactly the authorized two files')
 need(all(prior_inv[p]==inv[p] for p in inv if '/Runtime/Core/' in p or '/Runtime/Persistence/' in p),'Core/Persistence changed; reuse refused')
 need(args.reuse_prior_compatibility_and_legacy,'Explicit prior compatibility/legacy identity reuse decision required')
 terminals_path=under(ART,args.terminals);terminals=read(terminals_path)
 def terminal(role,path):
  relative=path.relative_to(ART).as_posix();rows=[x for x in terminals['executions'] if x['role']==role and x['artifact'].replace('\\','/')==relative]
  need(len(rows)==1 and rows[0].get('chunk_id') and rows[0].get('exit_code')==0,'Missing actual successful terminal: '+role+' '+relative)
  return rows[0]
 build_terminal=terminal('build',run/'results.json');terminal('freeze',inputs)
 need(build_terminal.get('inputs')==inputs.name,'Build terminal does not bind frozen inputs')
 direct=[x['Name'] for x in build['cases'] if x['Passed']]
 need(len(direct)==build['testsDiscovered']==build['passed']>0 and len(set(direct))==len(direct),'Invalid direct-case results')
 selected=[];union=set(direct);focused_seen=set()
 dlls={p.name:raw(p) for p in files(run,'*.dll',False)};need(len(dlls)==4 and all(dlls.values()),'Expected four nonempty new assemblies')
 for role,values in [('focused',args.focused),('driver',args.driver)]:
  for value in values:
   path=under(ART,value);need(path.is_relative_to(run),'Selected report must use new correction run')
   result=read(path);need(result.get('status')=='PASS' and result['passed']==result['testsDiscovered']>0,'Selected report not passing')
   case_names=[x['Name'] for x in result['cases'] if x['Passed']]
   need(len(case_names)==len(set(case_names))==result['testsDiscovered'],'Incomplete/duplicate selected cases')
   need(inventory(result)==inv,'Selected report source identity differs')
   binaries=result['binaryHashes'];need(len(binaries)==4,'Selected report lacks four assembly hashes')
   for b in binaries:
    binary=under(run,b['path']);need(binary.name in dlls and sha(raw(binary))==b['sha256'],'Selected binary hash differs')
   terminal(role,path)
   if role=='focused':need(not focused_seen.intersection(case_names),'Duplicate focused execution count');focused_seen.update(case_names)
   union.update(case_names);selected.append(dict(record(path),role=role,cases=case_names))
 need(union==set(prior['focused']['distinctCases']) and len(union)==8,'Correction must cover exactly the same eight focused groups')
 five=under(ART,args.five_path_report);need(five.is_relative_to(run),'Five paths must use new correction run')
 match=re.findall(r'^Commands=(\d+); bytes=(\d+); five equal final saves\.$','\n'.join(raw(five).decode('utf-8-sig').splitlines()),re.M)
 need(len(match)==1,'Unrecognized actual five-path report')
 commands,length=map(int,match[0]);need(commands>0 and length>0,'Empty paths')
 saves=[five.parent/('campfire-overwatch-path-'+str(i)+'.ddsave') for i in range(5)]
 need(all(extended(p).is_file() and len(raw(p))==length for p in saves) and len({sha(raw(p)) for p in saves})==1,'Five actual saves differ')
 need('campfire_overwatch_actual_two_targets_and_five_paths' in union,'Five-path driver not among actual passing cases')
 static_path=under(ART,args.static) if args.static else None
 if static_path:need(read(static_path).get('status')=='PASS','Selected current static did not pass');terminal('static',static_path)
 response_path=pathlib.Path(args.rejection_response).resolve();response_raw=raw(response_path);response=decode(response_raw)
 if 'turns' in response:
  need(response.get('thread',{}).get('id')=='6afc835f-7e18-83e9-abab-c586b2dcc107','Wrong rejection chat')
  messages=[i for t in response['turns'] if t.get('status')=='completed' and t.get('id')=='4c153c96-bf15-4900-a945-e8d4d8153d9f' for i in t.get('items',[]) if i.get('type')=='agentMessage' and i.get('id')==args.rejection_id]
  requests=[i for t in response['turns'] if t.get('id')=='4c153c96-bf15-4900-a945-e8d4d8153d9f' for i in t.get('items',[]) if i.get('type')=='userMessage' and i.get('id')=='4c153c96-bf15-4900-a945-e8d4d8153d9f']
  need(len(requests)==1 and BASE in json.dumps(requests[0]),'Actual request turn does not bind full original candidate')
  need(len(messages)==1,'Actual completed rejection reply not unique');reply=messages[0]['text']
 else:
  need(response.get('threadId')=='6afc835f-7e18-83e9-abab-c586b2dcc107' and response.get('requestId')=='4c153c96-bf15-4900-a945-e8d4d8153d9f'
      and response.get('responseId')==args.rejection_id and response.get('completed') is True and response.get('observedInBrowser') is True,'Missing exact observed rejection identity')
  reply=response.get('response','')
 need(args.rejection_disposition and 'ACCEPT' not in args.rejection_disposition.upper()
      and args.rejection_disposition in reply and (BASE in reply or BASE[:9] in reply),'Actual rejected disposition/candidate not bound')
 need(bool(args.rejection_archive)==bool(args.rejection_sha256),'Returned rejection archive and actual hash must be paired')
 rejection_archive=None
 if args.rejection_archive:
  rejection_archive=raw(args.rejection_archive);need(sha(rejection_archive)==args.rejection_sha256.lower(),'Rejection archive hash mismatch')
  need(args.rejection_sha256.lower() in reply.lower() or args.rejection_archive.name in reply,'Exact reply does not identify returned rejection archive')
  with zipfile.ZipFile(io.BytesIO(rejection_archive)) as z:
   need(z.testzip() is None,'Rejection archive CRC failure')
   need(len(z.namelist())==len(set(z.namelist()))==17,'Expected actual flat17-file rejected review')
   need(all(safe(n)==pathlib.PurePosixPath(n).name for n in z.namelist()),'Actual rejected review must be flat ordinary paths')
   rejected_members={n:z.read(n) for n in z.namelist()}
  rejected_manifest=decode(rejected_members['MANIFEST.json']);returned_verdict=decode(rejected_members['VERDICT.json'])
  need(rejected_manifest.get('candidate')==BASE and returned_verdict.get('candidate')==BASE
      and returned_verdict.get('verdict')==args.rejection_disposition and returned_verdict.get('accepted') is False,
      'Returned rejected verdict must bind the full candidate; short response filename alone is insufficient')
  manifest_rows=rejected_manifest['payloads'];need(len(manifest_rows)==16 and {r['path'] for r in manifest_rows}==set(rejected_members)-{'MANIFEST.json'},'Rejected review manifest coverage differs')
  for row in manifest_rows:
   value=rejected_members[row['path']];need(len(value)==row['bytes'] and sha(value)==row['sha256'],'Rejected review manifest hash mismatch')
  actual_request=read(ART/'GPT_FINAL_REVIEW_REQUEST.json')
  need(actual_request.get('requestId')=='4c153c96-bf15-4900-a945-e8d4d8153d9f' and actual_request.get('candidateCommit')==BASE,'Retained submitted request differs')
 control_path=under(ART,args.control_report) if args.control_report else None
 control=None;control_files={}
 if control_path:
  control=read(control_path);need(control.get('status')=='PASS' and control.get('build')==run.name,'Separate control did not pass on the correction build')
  need(control.get('classification')=='DETACHED_MECHANICAL_CONTROL','Control must retain its noncampaign classification')
  need(control.get('controls') and all(x.get('passed') is True for x in control['controls']),'Unpassed mechanical control')
  script=under(ART,control['script']['path']);need(sha(raw(script))==control['script']['sha256'],'Control script changed')
  need(len(control.get('binaryHashes',[]))==4,'Control must bind four correction assemblies')
  for b in control['binaryHashes']:
   binary=under(run,b['path']);need(binary.name in dlls and sha(raw(binary))==b['sha256'],'Control used a different assembly')
  terminal('control',control_path)
  control_files={'control/report.json':raw(control_path),'control/'+script.name:raw(script)}
  for extra in control.get('artifacts',[]):
   path=under(ART,extra['path']);need(sha(raw(path))==extra['sha256'],'Control output changed')
   key='control/artifacts/'+safe(extra['path']);need(key not in control_files,'Duplicate control output');control_files[key]=raw(path)
 payload={'prior/QUALIFICATION_SUMMARY.json':prior_summary_raw,'prior/source-inventory.json':prior_inputs_raw,
          'inputs/source-inventory.json':raw(inputs/'source-inventory.json'),'inputs/compiler-inputs.zip':source_raw,
          'TERMINAL_EVIDENCE.json':raw(terminals_path),'rejected-candidate/GPT_RESPONSE.json':response_raw}
 payload.update(control_files)
 support={'support/Correction-Evidence.py':raw(pathlib.Path(__file__)),
          'support/CORRECTION_HELPER_USAGE.md':raw(ART/'CORRECTION_HELPER_USAGE.md'),
          'support/Record-Correction-Status.py':raw(ART/'Record-Correction-Status.py'),
          'OW_CURE_01_INDEPENDENT_REVIEW.json':raw(ART/'OW_CURE_01_INDEPENDENT_REVIEW.json'),
          'rejected-candidate/GPT_REQUEST.json':raw(ART/'GPT_FINAL_REVIEW_REQUEST.json')}
 payload.update(support)
 for path in sorted(CORRECTION_DOCS):payload['current-module-documents/'+pathlib.PurePosixPath(path).name]=raw(ROOT/path)
 for name,value in rejected_members.items():payload['rejected-candidate/gpt-final-review/'+name]=value
 for path in files(run):
  if path.suffix.lower() in {'.json','.jsonl','.txt','.log','.dll','.ddsave'}:payload['run/'+path.relative_to(run).as_posix()]=raw(path)
 if static_path:
  for path in files(static_path.parent):
   if path.suffix.lower() in {'.json','.jsonl','.txt','.log'}:payload['static/'+path.relative_to(static_path.parent).as_posix()]=raw(path)
 if rejection_archive is not None:payload['rejected-candidate/'+safe(args.rejection_archive.name)]=rejection_archive
 for path in sorted(DELTA):payload['changed-source/'+path]=raw(ROOT/path);payload['prior-source/'+path]=blob(BASE,path)
 retention_name='retained-correction-01-'+run.name+'.zip'
 retained,manifest=archive_bytes(payload)
 rejection={'status':'RETAINED_REJECTION_NOT_ACCEPTANCE','originalCandidate':BASE,'responseId':args.rejection_id,
  'actualDisposition':args.rejection_disposition,'responseSha256':sha(response_raw),'archive':None if rejection_archive is None else
  {'name':args.rejection_archive.name,'bytes':len(rejection_archive),'sha256':sha(rejection_archive),'crc':'PASS','scriptsExecuted':False},
  'originalQualificationPreserved':True,'acceptanceDeclared':False,'returnedVerdict':returned_verdict,
  'manifestSha256':sha(rejected_members['MANIFEST.json']),'requestSha256':sha(raw(ART/'GPT_FINAL_REVIEW_REQUEST.json'))}
 summary={'schemaVersion':1,'status':'CORRECTION_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','baseCandidate':BASE,
  'capturedUtc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'originalPacket':PRIOR_PACKET,
  'authoredContextDocuments':[{'path':p,'sha256':sha(raw(ROOT/p))} for p in sorted(CORRECTION_DOCS)],
  'supportEvidence':[{'path':n,'bytes':len(b),'sha256':sha(b)} for n,b in sorted(support.items())],
  'originalPacketRehashed':False,'originalQualificationSha256':sha(prior_summary_raw),'newRun':run.name,'frozenInputs':inputs.name,
  'compilerInputs':740,'sourceDifferences':differences,'corePersistenceInputsIdenticalToOriginalCandidate':True,
  'directCases':direct,'focused':{'distinctPassed':8,'cases':sorted(union),'reports':selected},
  'completePaths':{'commands':commands,'bytes':length,'sha256':sha(raw(saves[0])),'reports':record(five),'saves':[record(x) for x in saves]},
  'static':dict(record(static_path),status='PASS',executionIdentity='NEW_CORRECTION_RUN') if static_path else
      {'status':'NOT_RUN_FOR_CORRECTION','priorReportOnly':prior['staticValidation']},
  'priorCompatibilityAndLegacyReuse':{'basis':'Only selected126 raw-positive cure helper and its focused test changed; exact Core/Persistence input identity verified. Prior profile compatibility and codec results retain their actual old build/source identity.',
      'newExecutionsClaimed':False,'compatibility':prior['compatibility'],'legacySavedBytes':prior['legacySavedBytes'],'legacyReport':prior['legacyReport']},
  'standaloneMechanicalControl':dict(record(control_path),classification='DETACHED_MECHANICAL_CONTROL',countedAsFocusedGroup=False) if control_path else None,
  'binaryHashes':[{'path':name,'bytes':len(b),'sha256':sha(b)} for name,b in sorted(dlls.items())],
  'retentionArchive':{'path':retention_name,'bytes':len(retained),'sha256':sha(retained),'payloadMembers':len(manifest['members'])},
  'rejection':rejection,'acceptanceDeclared':False,'published':False,'previousReportsOverwritten':False}
 text=('Correction01 to original candidate '+BASE+'.\n\nActual GPT rejected the source126 Overwatch healing cure gate. The correction uses original positive magical-healing potential even when Corrupted makes adjusted recovery zero. The exact two-file delta and new eight-group qualification are retained separately; no old profile is changed.\n\n'
       +'New run '+run.name+';740 compiler inputs; eight distinct focused groups; five identical '+str(commands)+'-command/'+str(length)+'-byte paths. This is local correction qualification, not actual GPT acceptance.\n\n'
       +'The original candidate5 qualification, earlier20 compatibility and56 older-save identities remain bound by the original committed summary. They are not reruns of this correction. The original submitted packet is bound by its recorded SHA256; its1003 payloads were not rehashed by this helper.\n\n'
       +'The actual rejection reply and any returned archive are retained under rejected-candidate, never as acceptance. No supplied review script was executed. See CORRECTION_QUALIFICATION.json for exact build/source/static/reuse identities and the immutable retention archive.\n')
 outputs={ART/retention_name:retained,ROOT/DEST/'CORRECTION_QUALIFICATION.json':encoded(summary),ROOT/DEST/'README.md':text.encode(),
          ROOT/DEST/'rejected-candidate/GPT_RESPONSE.json':response_raw,ROOT/DEST/'rejected-candidate/RETENTION.json':encoded(rejection),
          ROOT/DEST/'source-inventory.json':raw(inputs/'source-inventory.json'),ROOT/DEST/'TERMINAL_EVIDENCE.json':raw(terminals_path),
          ROOT/DEST/'reports/build.json':raw(run/'results.json'),ROOT/DEST/'support/Correction-Evidence.py':raw(pathlib.Path(__file__))}
 for name,value in support.items():outputs[ROOT/DEST/name]=value
 for name,value in rejected_members.items():outputs[ROOT/DEST/'rejected-candidate/gpt-final-review'/name]=value
 for name,value in control_files.items():outputs[ROOT/DEST/name]=value
 for i,row in enumerate(selected):outputs[ROOT/DEST/('reports/'+row['role']+'-'+str(i)+'.json')]=raw(under(ART,row['path']))
 outputs[ROOT/DEST/'reports/five-paths.txt']=raw(five)
 if static_path:outputs[ROOT/DEST/'reports/static.json']=raw(static_path)
 new_outputs(outputs)
 print(json.dumps({'mode':'retain','written':args.write,'files':len(outputs),'destination':DEST,'retentionArchive':summary['retentionArchive'],'acceptance':False}))
else:
 commit=args.commit.lower();need(re.fullmatch('[0-9a-f]{40}',commit) is not None,'Use full committed correction SHA')
 need(git('rev-parse','HEAD').decode().strip()==commit,'Packet must bind current committed correction')
 need(subprocess.run(['git','merge-base','--is-ancestor',BASE,commit],cwd=ROOT).returncode==0,'Original candidate is not prerequisite')
 delta=names('diff','--name-only','-z',BASE,commit)
 need({x for x in delta if x.startswith('engine/')}==DELTA and all(x in DELTA or x in CORRECTION_DOCS or x.startswith(DEST) for x in delta),'Committed correction has unrelated paths')
 need(not git('diff','--no-ext-diff','--no-textconv',commit,'--',*sorted(DELTA|CORRECTION_DOCS),DEST),'Correction source/evidence has uncommitted changes')
 summary_raw=blob(commit,DEST+'CORRECTION_QUALIFICATION.json');summary=decode(summary_raw)
 need(summary['baseCandidate']==BASE and summary['status']=='CORRECTION_LOCAL_QUALIFICATION_GPT_REVIEW_PENDING','Wrong correction evidence')
 retention=under(ART,summary['retentionArchive']['path']);retained=raw(retention)
 need(sha(retained)==summary['retentionArchive']['sha256'] and len(retained)==summary['retentionArchive']['bytes'],'Immutable correction retention changed')
 for row in summary['sourceDifferences']:need(sha(blob(commit,'engine/'+row['path']))==row['correctionSha256'],'Committed correction differs from tested inputs')
 for row in summary['authoredContextDocuments']:need(sha(blob(commit,row['path']))==row['sha256'],'Committed module status differs from retained correction context')
 evidence_paths=names('ls-tree','-r','--name-only','-z',commit,'--',DEST)
 payload={'retained/'+retention.name:retained,'correction.patch':git('diff','--binary','--no-ext-diff','--no-textconv',BASE,commit,'--',*sorted(DELTA))}
 for path in sorted(evidence_paths):payload['evidence/'+path.removeprefix(DEST)]=blob(commit,path)
 for path in sorted(DELTA):payload['changed-source/'+path]=blob(commit,path)
 for path in sorted(CORRECTION_DOCS):payload['current-module-documents/'+pathlib.PurePosixPath(path).name]=blob(commit,path)
 payload['README_FOR_GPT.md']=('Review only correction01 at '+commit+' against original candidate '+BASE+'.\n\nOriginal packet SHA256 '+PRIOR_PACKET['sha256']+' remains the source for unchanged qualification and authorities. This delta packet contains the committed two-file correction, actual rejection, new frozen inputs/reports/four assemblies/saves and exact earlier-result reuse metadata. No acceptance or publication is claimed.\n\nThe Git bundle prerequisite is the original candidate '+BASE+'. No prior1003-payload packet rehash was performed. Retained review archives are data, not scripts to execute.\n').encode()
 bundle=ART/('campfire-overwatch-correction-01-'+commit[:9]+'.bundle')
 packet=ART/('Campfire_Overwatch_Correction_01_'+commit[:9]+'.zip')
 metadata=ART/('CORRECTION_PACKET_'+commit[:9]+'.json')
 for path in [bundle,packet,metadata]:need(not extended(path).exists(),'Immutable packet output already exists')
 if args.write:
  subprocess.run(['git','bundle','create',str(bundle),BASE+'..HEAD'],cwd=ROOT,check=True)
  subprocess.run(['git','bundle','verify',str(bundle)],cwd=ROOT,check=True)
  payload['correction.bundle']=raw(bundle)
  data,manifest=archive_bytes(payload)
  result={'status':'COMMITTED_CORRECTION_PACKET_GPT_REVIEW_PENDING','commit':commit,'prerequisite':BASE,'originalPacket':PRIOR_PACKET,
          'packet':str(packet),'bytes':len(data),'sha256':sha(data),'payloadMembers':len(manifest['members']),
          'originalPacketRehashed':False,'accepted':False,'published':False}
  new_outputs({packet:data,metadata:encoded(result)})
  print(json.dumps(result))
 else:print(json.dumps({'mode':'packet','written':False,'commit':commit,'prerequisite':BASE,'newPayloadsBeforeBundleAndManifest':len(payload),'originalPacketRehashed':False,'accepted':False}))
