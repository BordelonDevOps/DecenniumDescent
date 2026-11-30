exec(open('/tmp/int05-audit.py').read().split('results=[]')[0])
prefix='engine/com.decennium.foundation/Laboratory/Model/'
def versions(name):return [blob(r,prefix+name).decode().replace('\r\n','\n') for r in ['127a8972^','127a8972']]
def norm(s):return re.sub(r'\s+','',s)
a,b=versions('ConnectedAttackFactsV1.cs');anchor='            if(key=="attack.pending.current")';out=[]
out.append({'claim':'attack-renderer-suffix-extracted-unchanged','equal':norm(a[a.index(anchor):])==norm(b[b.index(anchor):])})
end=b.index('            return ProjectRetainedAttackFactV1(');out.append({'claim':'direct-attack-prefix-unchanged','equal':norm(a[:a.index(anchor)])==norm(b[:end])})
a,b=versions('ConnectedMovementFactsV1.cs');anchor='            if(pressField) {'
old=a[:a.index(anchor)];old=re.sub(r'            ExpeditionFactV1 Present\([^\n]+\n[^\n]+\n','',old)
out.append({'claim':'movement-prefix-only-unused-local-removed','equal':norm(old)==norm(b[:b.index('            return ProjectRetainedMovementFactV1(')])})
out.append({'claim':'movement-renderer-suffix-null-input-guard-only','equal':norm(a[a.index(anchor):])==norm(b[b.index(anchor):].replace('x=>move!=null&&x.MoveId==move.Id','x=>x.MoveId==move.Id'))})
a,b=versions('ConnectedBoundaryFactsV1.cs');old='''                bool attackSubject=DirectAttackFactsKindV1(c.Kind);
                string subject=attackSubject?c.Target:c.Actor;''';new='''                bool attackSubject=DirectAttackFactsKindV1(c.Kind)||c.Kind==CommandKind.ResolveKnockout;
                string subject=c.Kind==CommandKind.ResolveKnockout?KnockoutLifeSubjectV1(s,c,observation,authority,receipt)
                    :attackSubject?c.Target:c.Actor;'''
out.append({'claim':'boundary-non-knockout-paths-unchanged','equal':old in a and new in b and a.replace(old,new)==b})
pathlib.Path('/tmp/int05-ko-extractions.json').write_text(json.dumps(out,indent=2));print(json.dumps(out,indent=2))
