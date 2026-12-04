from pathlib import Path
import difflib,uuid
root=Path.cwd()
base=root/'engine/com.decennium.foundation/Laboratory/Model'
def edit(name,pairs):
 p=base/name;old=p.read_bytes();text=old.decode().replace('\r\n','\n')
 for before,after in pairs:
  assert text.count(before)==1,(name,before,text.count(before))
  text=text.replace(before,after)
 original=old.splitlines(keepends=True);new=text.encode().splitlines(keepends=True)
 matcher=difflib.SequenceMatcher(a=[x.rstrip(b'\r\n') for x in original],b=[x.rstrip(b'\r\n') for x in new],autojunk=False)
 out=[]
 for kind,a,b,c,d in matcher.get_opcodes():out.extend(original[a:b] if kind=='equal' else new[c:d])
 p.write_bytes(b''.join(out))
edit('CampfireSourceScenario.cs',[
 ('        public static Authority PlayerAuthority()', '        public static TestOnlySharedWorldPolicy CreateBlessingPolicy(uint seed=1)\n            =>CreateSmitePolicy(seed).EnableSourceCampfireBlessing();\n        public static Authority PlayerAuthority()'),
 ('            return s;\n        }\n\n        private bool SourceCampfireCommand','            if(sourceCampfireBlessing)s.SourceBlessing=new SourceBlessingRecord(CampfireSourceRosterContent.Paladin,\n                "paladin-oaths",s.CampfireGenesis.Sources.Single(x=>x.Id=="paladin-oaths").Revision);\n            return s;\n        }\n\n        private bool SourceCampfireCommand'),
 ('            ||sourceCampfireMelee&&(kind==CommandKind.AttackMeleeWeapon','            ||sourceCampfireBlessing&&kind==CommandKind.CastKnownSpell\n            ||sourceCampfireMelee&&(kind==CommandKind.AttackMeleeWeapon'),
 ('            if(sourceCampfireMelee) {\n                foreach(var command in DiscoverSourceMelee', '            if(sourceCampfireBlessing)\n                foreach(var command in DiscoverSourceBlessing(s,authority,actor))yield return command;\n            if(sourceCampfireMelee) {\n                foreach(var command in DiscoverSourceMelee')
])
edit('SharedCommandAssessmentV1.cs',[
 ('                case CommandKind.CastKnownSpell: return current.ConnectedClericCasting','                case CommandKind.CastKnownSpell: return CampfireBlessingProfile.IsSelected(current)\n                    ? SourceBlessingConstraintV1(current,command) : current.ConnectedClericCasting'),
 ('            if(c.Kind==CommandKind.CastKnownSpell&&PersistentSpell(c.SpellCast.SpellId)) {','            if(CampfireBlessingProfile.IsSelected(s)&&c.Kind==CommandKind.CastKnownSpell)\n                return Calculate(false,()=>{_=s.WorldSchedule.Start(checked(s.Encounter.TurnOrdinal+(long)s.WorldSchedule.Order.Count));});\n            if(c.Kind==CommandKind.CastKnownSpell&&PersistentSpell(c.SpellCast.SpellId)) {')
])
edit('SharedWorldCommandQueries.cs',[
 ('            if(s.ConnectedClericCasting&&c.Kind==CommandKind.CastKnownSpell)return QuerySpellCast(s,c);','            if(CampfireBlessingProfile.IsSelected(s)&&c.Kind==CommandKind.CastKnownSpell)return QuerySourceBlessing(s,c);\n            if(s.ConnectedClericCasting&&c.Kind==CommandKind.CastKnownSpell)return QuerySpellCast(s,c);')
])
edit('SharedWorldRangedCombat.cs',[
 ('                    if(CampfireSmiteProfile.IsSelected(s)&&c.Kind==CommandKind.ResolveMercifulSmite&&c.MercifulSmite.RpPaid>0)','                    if(CampfireBlessingProfile.IsSelected(s)&&c.Kind==CommandKind.CastKnownSpell)\n                        sourceCosts.AddRange(SourceBlessingCosts(s,c));\n                    if(CampfireSmiteProfile.IsSelected(s)&&c.Kind==CommandKind.ResolveMercifulSmite&&c.MercifulSmite.RpPaid>0)')
])
edit('TestOnlySharedWorldPolicy.cs',[
 ('                SettleCastingTime(s,segmentStart,next,initiating);','                SettleCastingTime(s,segmentStart,next,initiating);\n                SettleSourceBlessingTime(s,segmentStart,next,initiating);'),
 ('                SettleCastingTime(s,before,s.RuleClock,c);','                SettleCastingTime(s,before,s.RuleClock,c);\n                SettleSourceBlessingTime(s,before,s.RuleClock,c);'),
 ('            if (s.ConnectedClericCasting && c.Kind==CommandKind.CastKnownSpell)','            if (CampfireBlessingProfile.IsSelected(s) && c.Kind==CommandKind.CastKnownSpell)\n                return assessTactical?SourceBlessingConstraintV1(s,c):ResolveSourceBlessingFailureV1(s,c);\n            if (s.ConnectedClericCasting && c.Kind==CommandKind.CastKnownSpell)')
])
edit('SourceCampfireLayOnHands.cs',[
 ('            SourceLayOnHandsRules.SettleAfterBaseEffect(s,c,use);','            RecordSourceBlessingActivity(s,c,new SpellTurnIdentity(c.Actor,s.WorldSchedule.Id,s.Encounter.TurnOrdinal,s.Encounter.TurnOrdinal),\n                CastingActivityKind.MagicalClassAbility);\n            SourceLayOnHandsRules.SettleAfterBaseEffect(s,c,use);')
])
edit('SourceCampfireSmite.cs',[
 ('            s.SourceSmite=s.SourceSmite.WithElections(s.SourceSmite.Elections.Append(election));','            s.SourceSmite=s.SourceSmite.WithElections(s.SourceSmite.Elections.Append(election));\n            if(election.RpPaid>0)RecordSourceBlessingActivity(s,c,new SpellTurnIdentity(offer.ActorId,offer.CalendarId,offer.TurnOrdinal,offer.TurnOrdinal),\n                CastingActivityKind.MagicalClassAbility);')
])
meta=base/'SourceCampfireBlessing.cs.meta';assert not meta.exists()
meta.write_bytes(('fileFormatVersion: 2\r\nguid: '+uuid.uuid4().hex+'\r\n').encode())
print('Integrated seven exact root-owned files and new Blessing meta; preserved unchanged line bytes.')
