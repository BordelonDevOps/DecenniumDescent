exec(open('/tmp/int05-method-audit.py').read().split('out=[]')[0])
ref='60ddf4adb';review=js(ref,base+'observation-facts/review.json');tree=git('ls-tree','-r','--name-only',ref,'engine').decode().splitlines();out=[]
def path(fn):return next(p for p in tree if p.endswith('/'+fn))
def norm(s):return re.sub(r'\s+','',s)
def versions(fn):return [blob(r,path(fn)).decode() for r in [ref+'^',ref]]
for row in review['comparisons'][:55]:
 label=row['id'];baseline=review['nativeOriginAuthority'] if label.startswith('native-origin') else ref+'^'
 if label.split(':')[-1].endswith('.cs') or '-file:' in label:
  fn=label.split(':')[-1];fn=fn if fn.endswith('.cs') else fn+'.cs';p=path(fn);equal=norm(blob(baseline,p).decode())==norm(blob(ref,p).decode())
 else:
  fn,name=('Simulation.cs',label.split(':')[-1]) if label.startswith('owning-view-unchanged:') else label.split(':')[-2:];p=path(fn);a=method(blob(baseline,p).decode(),name);b=method(blob(ref,p).decode(),name);equal=a is not None and a==b
 out.append({'claim':label,'baseline':baseline,'source':p,'equal':equal})
a,b=versions('ConnectedTacticalFactsV1.cs')
old=method(a,'AttachTacticalFactsV1');new=method(b,'AttachTacticalFactsV1').replace('if(ObservationFactsKindV1(command.Kind))obligations=ObservationObligationsV1(current,command,observationGrant,receipt);elseif(TravelFactsKindV1(command.Kind))','if(TravelFactsKindV1(command.Kind))')
out.append({'claim':'attachment-other-kinds-unchanged','equal':old==new})
out.append({'claim':'shared-renderer-other-kinds-unchanged','equal':method(a,'ProjectTacticalAssessmentFactsV1')==method(b,'ProjectTacticalAssessmentFactsV1').replace('if(ProjectObservationFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;','')})
out.append({'claim':'registered-kinds-only-additions','equal':method(a,'TacticalFactsKindV1')==method(b,'TacticalFactsKindV1').replace('||ObservationFactsKindV1(kind)','')})
new=method(b,'TacticalFactKeysV1');new=new.replace('=>kind==CommandKind.Hide?HideFactKeysV1:kind==CommandKind.Search?SearchFactKeysV1:kind==CommandKind.CancelExplorationHide?CancelExplorationHideFactKeysV1:kind==CommandKind.CancelExplorationSearch?CancelExplorationSearchFactKeysV1:','=>')
out.append({'claim':'registered-key-routes-only-additions','equal':new==method(a,'TacticalFactKeysV1')})
a,b=versions('ExpeditionFactsV1.cs');new=norm(b)
for fn in ['OfExplorationHideStatus','OfExplorationSearchStatus','OfObservationKind','OfObservationEvidence','OfSearchOutcome']:new=new.replace(method(b,fn),'')
for text in [',KnownLocation',',NativeOrdinaryObservationAttempt',',MayReachDueCheckOrEndBeforeIt']:new=new.replace(text,'')
out.append({'claim':'closed-dto-only-enum-factories-and-appended-values','equal':norm(a)==new})
a,b=versions('ConnectedTacticalFactsV1.cs');out.append({'claim':'fallback-only-fixed-Hide-Guidance-correction','equal':method(a,'UnavailableTacticalFactsV1')==method(b,'UnavailableTacticalFactsV1').replace('kind==CommandKind.Hide&&key=="guidance.consumed.actual"||','')})
a,b=versions('AdmittedPublicAssessmentCases.cs');out.append({'claim':'existing-test-registration-only-addition','equal':norm(a)==norm(b).replace('AddAdmittedObservationFactCases(cases,directory);','')})
pathlib.Path('/tmp/int05-observation-comparisons.json').write_text(json.dumps(out,indent=2));print('comparisons:',len(out),'failures:',[x for x in out if not x['equal']])
