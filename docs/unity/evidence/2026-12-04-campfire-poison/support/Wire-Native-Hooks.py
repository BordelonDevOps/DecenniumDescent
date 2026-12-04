from pathlib import Path
import uuid

root=Path(__file__).resolve().parents[3]
base=root/'engine/com.decennium.foundation/Laboratory/Model'
def edit(name, changes):
    p=base/name
    raw=p.read_bytes()
    for old,new in changes:
        old=old.encode();new=new.encode()
        # Preserve all existing newline bytes and use the matching local line style.
        if old not in raw and b'\n' in old:
            old=old.replace(b'\n',b'\r\n');new=new.replace(b'\n',b'\r\n')
        if raw.count(old)!=1: raise RuntimeError(f'{name}: expected one anchor: {old[:100]!r}, got {raw.count(old)}')
        raw=raw.replace(old,new,1)
    p.write_bytes(raw)

edit('SourceCampfirePoison.cs',[
 ('s.Work.Lots.SingleOrDefault(x=>x.Id==id&&x.OwnerId==CampfirePoisonProfile.OwnerId)','s.Work.Lots.SingleOrDefault(x=>x.Id==id&&x.CustodianId==CampfirePoisonProfile.OwnerId)'),
 ('s.WaterVessels.SingleOrDefault','s.Vessels.SingleOrDefault'),
 ('s.Conditions.All(x=>!x.View().ActiveApplications.Any())','s.Lives.All(x=>TestOnlyClubAttackPolicy.ConditionsFor(s,x.ActorId).Applications.Count==0)')])
edit('CampfireSourceScenario.cs',[
 ('        public static Authority PlayerAuthority()', '        public static TestOnlySharedWorldPolicy CreatePoisonPolicy(uint seed=1)\n            =>CreateBlessingPolicy(seed).EnableSourceCampfirePoison();\n        public static Authority PreparationClockAuthority()=>new Authority("camp.preparation-clock",new[]{CampfirePoisonProfile.OwnerId},true);\n        public static Authority PlayerAuthority()'),
 ('            return s;\n        }','            if(sourceCampfirePoison)s.SourcePoison=new SourcePoisonRecord(CampfireSourceRosterContent.Thief,\n                "thief",s.CampfireGenesis.Sources.Single(x=>x.Id=="thief").Revision);\n            return s;\n        }'),
 ('            ||sourceCampfireBlessing&&kind==CommandKind.CastKnownSpell','            ||sourceCampfireBlessing&&kind==CommandKind.CastKnownSpell\n            ||sourceCampfirePoison&&(SourcePoisonCommand(kind)||kind==CommandKind.AdvanceClock||kind==CommandKind.CurePeriodicRider)'),
 ('            if(CampfireMeleeProfile.IsSelected(s)) {\n                outer=ActiveLongRestInterruptionV1(s,c);','            if(CampfirePoisonProfile.IsSelected(s)) {\n                if(SourcePoisonCommand(c.Kind))return SourcePoisonCommandConstraintV1(s,c);\n                if(c.Kind==CommandKind.AdvanceClock)return SourcePoisonClockConstraintV1(s,c);\n            }\n            if(CampfireMeleeProfile.IsSelected(s)) {\n                outer=ActiveLongRestInterruptionV1(s,c);'),
 ('            if(sourceCampfireSmite) {\n                foreach(var command in DiscoverSourceSmite', '            if(sourceCampfirePoison) {\n                if(!CampfirePoisonProfile.IsLocal(s,actor))yield break;\n                foreach(var command in DiscoverSourcePoison(s,authority,actor))yield return command;\n                if(!s.SourcePoison.EnemiesLocal) {\n                    if(s.SourcePoison.Active==null&&authority.CanModifyWorld)yield return new Command("poison.option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".entry",actor,s.Revision,CommandKind.BeginFixedEncounter);\n                    yield break;\n                }\n                foreach(var rider in s.PeriodicRiders.Where(x=>x.Present&&x.ProfileId=="thief.bloodleech.bleed")) {\n                    var medicine=new Command("poison.option."+s.Revision.ToString(CultureInfo.InvariantCulture)+".medicine."+rider.Id,actor,s.Revision,CommandKind.CurePeriodicRider,rider.Id);\n                    if(AssessPeriodicMedicineConstraintV1(s,medicine,out _,out _,out _,out _)==null)yield return medicine;\n                }\n            }\n            if(sourceCampfireSmite) {\n                foreach(var command in DiscoverSourceSmite'),
 (':receipt.Principal=="camp.enemies"?CampfireSourceScenario.EnemyAuthority():null;',':receipt.Principal=="camp.enemies"?CampfireSourceScenario.EnemyAuthority()\n                    :sourceCampfirePoison&&receipt.Principal=="camp.preparation-clock"&&c.Kind==CommandKind.AdvanceClock?CampfireSourceScenario.PreparationClockAuthority():null;')])
edit('SharedCommandAssessmentV1.cs',[
 ('            => kind == CommandKind.CastKnownSpell || kind == CommandKind.AcquireEarnedSpell','            => sourceCampfirePoison&&SourcePoisonCommand(kind) || kind == CommandKind.CastKnownSpell || kind == CommandKind.AcquireEarnedSpell'),
 ('                case CommandKind.BeginFixedEncounter:\n                    return BeforeWorkBranchConstraintV1(current,command)??CalendarEntryConstraintV1(current,command);','                case CommandKind.BeginPoisonPreparation:\n                case CommandKind.InterruptPoisonPreparation:\n                case CommandKind.ApplyPreparedPoison: return SourcePoisonCommandConstraintV1(current,command);\n                case CommandKind.BeginFixedEncounter:\n                    return BeforeWorkBranchConstraintV1(current,command)??CalendarEntryConstraintV1(current,command);'),
 ('                case CommandKind.AdvanceClock:\n                    return BeforeWorkBranchConstraintV1(current,command)','                case CommandKind.AdvanceClock:\n                    if(CampfirePoisonProfile.IsSelected(current))return SourcePoisonClockConstraintV1(current,command);\n                    return BeforeWorkBranchConstraintV1(current,command)'),
 ('            var smite=SourceSmiteOpeningConstraint(s,c);','            var poisonPhase=SourcePoisonPhaseConstraint(s,c);if(poisonPhase!=null)return poisonPhase;\n            var smite=SourceSmiteOpeningConstraint(s,c);')])
edit('TestOnlySharedWorldPolicy.cs',[
 ('                RuleTime segmentStart = s.RuleClock; RuleTime next = target;','                RuleTime segmentStart = s.RuleClock; RuleTime next = target;\n                var poisonDue=SourcePoisonRules.NextBoundary(s);if(poisonDue.HasValue&&poisonDue.Value<next)next=poisonDue.Value;\n                var preparationDue=s.SourcePoison?.Active?.ScheduledEnd;if(preparationDue.HasValue&&preparationDue.Value<next)next=preparationDue.Value;'),
 ('                ReconcileShortRest(s, initiating);\n                NativeResolutionFailureV1 longRestFailure=', '                SourcePoisonRules.Expire(s,initiating);\n                SettleSourcePoisonRest(s,initiating);\n                ReconcileShortRest(s, initiating);\n                NativeResolutionFailureV1 longRestFailure='),
 ('            if (CampfireBlessingProfile.IsSelected(s) && c.Kind==CommandKind.CastKnownSpell)','            if(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonCommand(c.Kind))\n                return assessTactical?SourcePoisonCommandConstraintV1(s,c):ResolveSourcePoisonFailureV1(s,c);\n            if (CampfireBlessingProfile.IsSelected(s) && c.Kind==CommandKind.CastKnownSpell)'),
 ('            if (c.Kind == CommandKind.AdvanceClock) {\n                NativeResolutionFailureV1 clockPayloadFailure', '            if (c.Kind == CommandKind.AdvanceClock) {\n                if(CampfirePoisonProfile.IsSelected(s)) {var poisonClock=SourcePoisonClockConstraintV1(s,c);if(poisonClock!=null)return poisonClock;}\n                NativeResolutionFailureV1 clockPayloadFailure')])
edit('SharedWorldCombatPolicy.cs',[
 ('        private NativeCommandConstraintV1 CalendarEntryConstraintV1(Snapshot s,Command c)\n        {','        private NativeCommandConstraintV1 CalendarEntryConstraintV1(Snapshot s,Command c)\n        {\n            if(CampfirePoisonProfile.IsSelected(s)) {var phase=SourcePoisonPhaseConstraint(s,c);if(phase!=null)return phase;}'),
 ('            if(s.Encounter==null)s.Encounter=new FixedEncounterRecord("world.fixed-conflict"', '            if(CampfirePoisonProfile.IsSelected(s))s.SourcePoison=s.SourcePoison.WithEntry(c.Id,s.Revision+1,s.RuleClock);\n            if(s.Encounter==null)s.Encounter=new FixedEncounterRecord("world.fixed-conflict"')])
edit('SharedWorldRangedCombat.cs',[
 ('                    if(CampfireBlessingProfile.IsSelected(s)&&c.Kind==CommandKind.CastKnownSpell)','                    if(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonCommand(c.Kind))sourceCosts.AddRange(SourcePoisonCosts(c));\n                    if(CampfireBlessingProfile.IsSelected(s)&&c.Kind==CommandKind.CastKnownSpell)')])
edit('PortableEquipment.cs',[
 ('            var ids=Descendants(s,item.Id).Select(x=>x.Id).Append(item.Id).ToHashSet(StringComparer.Ordinal);','            var ids=Descendants(s,item.Id).Select(x=>x.Id).Append(item.Id).ToHashSet(StringComparer.Ordinal);\n            if(ids.Any(id=>CampfirePoisonProfile.ClaimsItem(s,id)))return true;')])
edit('ConditionCombatPolicy.cs',[
 ('            if (ObservationRules.Enabled(s)) return ObservationRules.CanSee(s, observer, target);','            if(!CampfirePoisonProfile.IsLocal(s,observer)||!CampfirePoisonProfile.IsLocal(s,target))return false;\n            if (ObservationRules.Enabled(s)) return ObservationRules.CanSee(s, observer, target);')])
edit('ObservationRules.cs',[
 ('                var point = ObservationGeometry.Position(s, target.Id);','                if(!CampfirePoisonProfile.IsLocal(s,observerId)||!CampfirePoisonProfile.IsLocal(s,target.Id))continue;\n                var point = ObservationGeometry.Position(s, target.Id);'),
 ('            if (!Enabled(s) || observerId == targetId) return false;\n            if (!DirectSightAt', '            if(!CampfirePoisonProfile.IsLocal(s,observerId)||!CampfirePoisonProfile.IsLocal(s,targetId))return false;\n            if (!Enabled(s) || observerId == targetId) return false;\n            if (!DirectSightAt'),
 ('            if (CanSee(s, observerId, targetId)) return true;','            if(!CampfirePoisonProfile.IsLocal(s,observerId)||!CampfirePoisonProfile.IsLocal(s,targetId))return false;\n            if (CanSee(s, observerId, targetId)) return true;')])
edit('ObservationGeometry.cs',[
 ('            => CanSeeAt(fixture, Profile(fixture, observerId), Point.From(Position(s, observerId)), Point.From(Position(s, targetId)));','            => CampfirePoisonProfile.IsLocal(s,observerId)&&CampfirePoisonProfile.IsLocal(s,targetId)\n                &&CanSeeAt(fixture, Profile(fixture, observerId), Point.From(Position(s, observerId)), Point.From(Position(s, targetId)));'),
 ('            if (s == null || s.ObservationMapWidth < 1) return false;','            if (s == null || s.ObservationMapWidth < 1||!CampfirePoisonProfile.IsLocal(s,observerId)||!CampfirePoisonProfile.IsLocal(s,targetId)) return false;'),
 ('            => ClearLine(fixture, Point.From(Position(s, sourceId)), Point.From(Position(s, targetId)), ObservationChannel.Effect);','            => CampfirePoisonProfile.IsLocal(s,sourceId)&&CampfirePoisonProfile.IsLocal(s,targetId)\n                &&ClearLine(fixture, Point.From(Position(s, sourceId)), Point.From(Position(s, targetId)), ObservationChannel.Effect);'),
 ('            => s != null && s.ObservationMapWidth > 0\n                && ClearLine(s, Point.From(Position(s, sourceId)), Point.From(Position(s, targetId)), ObservationChannel.Effect);','            => s != null && s.ObservationMapWidth > 0&&CampfirePoisonProfile.IsLocal(s,sourceId)&&CampfirePoisonProfile.IsLocal(s,targetId)\n                && ClearLine(s, Point.From(Position(s, sourceId)), Point.From(Position(s, targetId)), ObservationChannel.Effect);')])
new=base/'SourceCampfirePoison.cs.meta'
if not new.exists():new.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n',encoding='utf-8')
print('Applied exact native poison hooks; existing bytes outside anchors preserved.')
