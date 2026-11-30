exec(open('/tmp/int05-audit.py').read().split('results=[]')[0])
base='docs/unity/evidence/2026-11-23-int05-admitted-command-surface/'
def maps(o):
 if isinstance(o,dict):
  if any(str(k).startswith('TO-F') for k in o):yield o
  for v in o.values():yield from maps(v)
 elif isinstance(o,list):
  for v in o:yield from maps(v)
out=[]
for ref,d in [('79faa966','tactical-facts'),('33e22ff8','boundary-facts'),('2ffc6619','attack-facts'),('d8662837','movement-facts'),('127a8972','knockout-facts')]:
 b=js(ref,base+d+'/field-bindings.json');code=blob(ref,'engine/com.decennium.foundation/Laboratory/Model/ConnectedTacticalFactsV1.cs').decode();errors=[]
 for op in b.get('operations',[b.get('operation')]):
  keys=re.findall(r'"([^"]+)"',re.search(r'\b'+op['kind']+r'FactKeysV1\s*=\s*\{(.*?)\};',code,re.S)[1])
  if keys!=op['requiredFactKeys']:errors.append(op['kind']+' order mismatch')
 for k,v in b['definitions'].items():
  m=re.search(r'new ExpeditionFactDefinitionV1\("'+re.escape(v['key'])+r'",ExpeditionValueKindV1\.(\w+),ExpeditionTemporalMeaningV1\.(\w+)([^\n]+)',code)
  norm=b.get('normalization',{}).get(k,{});kind=norm.get('kind',v['valueKind']);kind={'CodeList':'Code'}.get(kind,kind)
  if not m or m[1]!=kind or m[2]!=v['temporalMeaning']:errors.append(k+' type/temporal mismatch')
  if norm.get('cardinality')=='List' and 'cardinality:ExpeditionCardinalityV1.List' not in m[3]:errors.append(k+' cardinality')
 authority=next(maps(js(ref,base+'TACTICAL_OPERATOR_FACT_REGISTRY_PROPOSAL.json')))
 for k,v in b['definitions'].items():
  for field in ['key','valueKind','temporalMeaning','currentDisclosurePredicate','causalJoin']:
   if v[field]!=authority[k][field]:errors.append(k+' registry mismatch '+field)
 out.append({'commit':ref,'definitions':len(b['definitions']),'orderedReferences':sum(len(x['requiredFactKeys']) for x in b.get('operations',[b.get('operation')])),'errors':errors})
print(json.dumps(out,indent=1));pathlib.Path('/tmp/int05-field-results.json').write_text(json.dumps(out,indent=2))
