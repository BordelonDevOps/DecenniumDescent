exec(open('/tmp/int05-method-audit.py').read().split('out=[]')[0])
ref='50dbab36';review=js(ref,base+'rest-facts/review.json');out=[];norm=lambda s:re.sub(r'\s+','',s)
for row in review['comparisons'][3:25]:
 p=row['id'].replace('Unchanged dependency ','');a=blob(ref+'^',p);b=blob(ref,p);out.append({'claim':row['id'],'equal':a==b,'byteExact':True})
for row in review['comparisons'][25:]:
 name=row['id'].replace('Native execution body ','');paths=git('grep','-l',name,ref,'--','engine/com.decennium.foundation/Laboratory/Model').decode().splitlines();p=None
 for item in paths:
  candidate=item.split(':',1)[1];s=blob(ref,candidate).decode()
  if method(s,name):p=candidate;break
 assert p,name
 a=method(blob(ref+'^',p).decode(),name);b=method(blob(ref,p).decode(),name);out.append({'claim':row['id'],'equal':a is not None and a==b,'path':p,'baseline':ref+'^'})
p='engine/com.decennium.foundation/Laboratory/Model/ExpeditionFactsV1.cs';a=norm(blob(ref+'^',p).decode());raw=blob(ref,p).decode();b=norm(raw);factories=['ShortRestOutcome','ShortRestBenefit','ShortRestInterruption','ClericLongRestOutcome','ClericLongRestBenefit','ClericLongRestInterruption','ExpeditionRecoveryKind'];enumchecks=[]
for n in factories:
 m=method(raw,'Of'+n);b=b.replace(m,'');enumchecks.append({'factory':'Of'+n,'closedEnumCheck':('Enum.IsDefined(typeof('+n+'),value)') in m,'familyIsBareName':('family:nameof('+n+')') in m})
b=b.replace(',NativeStrainRecoveryChoice','');out.append({'claim':review['comparisons'][0]['id'],'equal':a==b})
p='engine/com.decennium.foundation/Laboratory/Model/ConnectedTacticalFactsV1.cs';a=norm(blob(ref+'^',p).decode());b=norm(blob(ref,p).decode());changes=[('||RestFactsKindV1(kind)',''),('=>RestFactsKindV1(kind)?RestFactKeysV1(kind):kind==CommandKind.UseIntimidatingPresence','=>kind==CommandKind.UseIntimidatingPresence'),('AssessmentFactDefinitionV1(key)','TacticalFactDefinitionsV1[key]'),('if(RestFactsKindV1(command.Kind))obligations=RestObligationsV1(current,command,observationGrant,result.Admissible);elseif(command.Kind==CommandKind.UseIntimidatingPresence)','if(command.Kind==CommandKind.UseIntimidatingPresence)'),('if(ProjectRestFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;','')]
for before,after in changes:assert before in b,before;b=b.replace(before,after)
out.append({'claim':review['comparisons'][1]['id'],'equal':a==b})
p='engine/com.decennium.foundation/Tests/EditMode/AdmittedPublicAssessmentCases.cs';a=norm(blob(ref+'^',p).decode());b=norm(blob(ref,p).decode()).replace('AddAdmittedRestFactCases(cases,directory);','');out.append({'claim':review['comparisons'][2]['id'],'equal':a==b})
pathlib.Path('/tmp/int05-rest-comparisons.json').write_text(json.dumps({'comparisons':out,'enumFactories':enumchecks},indent=2));print('comparisons',len(out),'failures',[x for x in out if not x['equal']]);print(enumchecks)
