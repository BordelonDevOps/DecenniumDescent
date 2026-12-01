exec(open('/tmp/int05-method-audit.py').read().split('out=[]')[0])
import difflib
ref='b528004b';review=js(ref,base+'care-facts/review.json');out=[];norm=lambda s:re.sub(r'\s+','',s)
for row in review['comparisons'][3:23]:
 p=row['id'].replace('Unchanged dependency ','');a=blob(ref+'^',p);b=blob(ref,p);out.append({'claim':row['id'],'equal':a==b,'byteExact':True})
for row in review['comparisons'][23:]:
 name=row['id'].replace('Native effect body ','');paths=git('grep','-l',name,ref,'--','engine/com.decennium.foundation/Laboratory/Model').decode().splitlines();p=None
 for item in paths:
  candidate=item.split(':',1)[1];s=blob(ref,candidate).decode()
  if method(s,name):p=candidate;break
 assert p,name
 a=method(blob(ref+'^',p).decode(),name);b=method(blob(ref,p).decode(),name);out.append({'claim':row['id'],'equal':a is not None and a==b,'path':p,'baseline':ref+'^'})
p='engine/com.decennium.foundation/Laboratory/Model/ExpeditionFactsV1.cs';a=norm(blob(ref+'^',p).decode());raw=blob(ref,p).decode();b=norm(raw);enumchecks=[]
for n in ['WoundTreatmentOutcome','TemporaryHpEnd']:
 m=method(raw,'Of'+n);b=b.replace(m,'');enumchecks.append({'factory':'Of'+n,'closedEnumCheck':('Enum.IsDefined(typeof('+n+'),value)') in m,'familyIsBareName':('family:nameof('+n+')') in m})
b=b.replace(',NativeWoundTreatmentInterval','');out.append({'claim':review['comparisons'][0]['id'],'equal':a==b})
p='engine/com.decennium.foundation/Laboratory/Model/ConnectedTacticalFactsV1.cs';a=norm(blob(ref+'^',p).decode());b=norm(blob(ref,p).decode());changes=[('||CareFactsKindV1(kind)',''),('=>CareFactsKindV1(kind)?CareFactKeysV1(kind):RestFactsKindV1(kind)','=>RestFactsKindV1(kind)'),('if(CareFactsKindV1(command.Kind))obligations=CareObligationsV1(current,command,observationGrant,receipt);elseif(RestFactsKindV1(command.Kind))','if(RestFactsKindV1(command.Kind))'),('if(ProjectCareFactV1(facts,definition,current,command,observationGrant,commandGrant,receipt,conflict))continue;','')]
for before,after in changes:assert before in b,before;b=b.replace(before,after)
out.append({'claim':review['comparisons'][1]['id'],'equal':a==b})
p='engine/com.decennium.foundation/Laboratory/Model/ConnectedRestFactMetadataV1.cs';a=norm(blob(ref+'^',p).decode());b=norm(blob(ref,p).decode()).replace('=>CareFactDefinitionsV1.TryGetValue(key,outvarcare)?care:RestFactDefinitionsV1.TryGetValue','=>RestFactDefinitionsV1.TryGetValue');out.append({'claim':review['comparisons'][2]['id'],'equal':a==b})
tests=[]
for x in review['existingTestContentPreservation']:
 p=x['path'];a=blob(ref+'^',p);b=blob(ref,p);ops=difflib.SequenceMatcher(None,a.splitlines(keepends=True),b.splitlines(keepends=True),autojunk=False).get_opcodes();changes=[op for op in ops if op[0]!='equal'];tests.append({'path':p,'changeKinds':sorted(set(op[0] for op in changes)),'insertionRegions':len(changes),'allBaselineLinesAndBytesPreserved':all(op[0]=='insert' for op in changes),'baselineSha256':sha(a),'candidateSha256':sha(b)})
code=blob(ref,'engine/com.decennium.foundation/Laboratory/Model/ConnectedCareFactMetadataV1.cs').decode();station=blob(ref,'engine/com.decennium.foundation/Runtime/Core/WoundTreatmentRecord.cs').decode();bindings=js(ref,base+'care-facts/field-bindings.json')['rows'];units=[]
for r in bindings:
 if r['normalized']['kind']!='Quantity':continue
 m=re.search(r'new ExpeditionFactDefinitionV1\("'+re.escape(r['key'])+'"[^\n]+',code);q=r['normalized']['quantityBinding'];units.append({'key':r['key'],'unit':q['unit'],'nativeUnitMetadata':'nativeUnit:true' in m[0],'unitLiteralInSelectedStation':'"'+q['unit']+'"' in station,'claimIndex':q['claimIndex']})
pathlib.Path('/tmp/int05-care-comparisons.json').write_text(json.dumps({'comparisons':out,'enumFactories':enumchecks,'testInsertions':tests,'quantityBindings':units},indent=2));print('comparisons',len(out),'failures',[x for x in out if not x['equal']]);print('test insertions',tests);print('quantity refs',len(units),'allpass',all(x['nativeUnitMetadata'] and x['unitLiteralInSelectedStation'] for x in units))
