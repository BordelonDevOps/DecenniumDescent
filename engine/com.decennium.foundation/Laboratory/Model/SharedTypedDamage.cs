#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Resolve defenses once before life/temporary HP/concentration settlement.
    /// Pending knockout consumes the retained effective amount and never calls this again.</summary>
    public static class SharedTypedDamage
    {
        public static TypedDamageRecord Resolve(Snapshot s,string eventId,string target,string type,long raw,bool successfulSaveHalf=false,int ignoredFlatReduction=0)
        {
            if(s==null||type=="radiant"||!TypedDamageRecord.SupportedType(type)||!s.Lives.Any(x=>x.ActorId==target))
                throw new ArgumentException("Unsupported damage source or target.");
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==target);
            string resistance=creature!=null&&creature.DamageResistances.Contains(type)?creature.SourceId:"";
            string immunity=creature!=null&&creature.DamageImmunities.Contains(type)?creature.SourceId:"";
            var ledger=s.SchemaVersion>=Snapshot.ConditionSchema?TestOnlyClubAttackPolicy.ConditionsFor(s,target):null;
            var view=ledger?.View();
            bool petrified=view?.Has(ConditionKind.Petrified)==true;
            var journal=s.Conditions.SingleOrDefault(x=>x.Target==target);
            bool retainConditions=s.FerryWraith!=null||CampfirePoisonProfile.IsSelected(s);
            // The additive Ferry path supplies condition poison immunity. Supported95-113
            // profiles retain their historical behavior and wire representation.
            if(s.FerryWraith!=null&&petrified&&type=="poison"&&immunity=="")immunity=TypedDamageRecord.PetrifiedPoisonSource;
            var record=new TypedDamageRecord(s,eventId,s.Revision+1,s.RuleClock,target,type,raw,
                CharacterAdvancementRules.ReduceIncomingDamage(s,target,successfulSaveHalf?raw/2:raw,ignoredFlatReduction),successfulSaveHalf,resistance,immunity,petrified,
                !retainConditions?-1:journal.Operations.Count,!retainConditions?null:view.Sources(ConditionKind.Petrified)
                    .Distinct(StringComparer.Ordinal).OrderBy(x=>x,StringComparer.Ordinal),
                !retainConditions?"":journal.PolicyId,!retainConditions?default:journal.Origin,
                !retainConditions?default:ConditionHistory.Stamp(ledger.Now));
            if(CampfireHealingProfile.IsSelected(s))record=SourceMercyRules.SettleNecrotic(s,record);
            if(s.FerryWraith!=null) {
                if(s.TypedDamage.Length>=TypedDamageRecord.MaxRecords||s.TypedDamage.Any(x=>x.EventId==eventId&&x.TargetId==target))
                    throw new InvalidOperationException("Typed damage history unavailable.");
                s.TypedDamage=s.TypedDamage.Append(record).ToArray();
            }
            return record;
        }
        // Only the selected compound Smite producer supplies an already allocated flat
        // reduction. Its two facts live inside that one hit, not as independent events.
        internal static TypedDamageRecord ResolveSmiteComponentAfterFlat(Snapshot s,string attackId,string target,
            string type,long raw,long afterFlat)
        {
            if(!CampfireSmiteProfile.IsSelected(s)||s.SourceSmite==null
                ||!s.SourceSmite.Offers.Any(x=>x.AttackId==attackId&&x.TargetId==target)
                ||!new[]{"bludgeoning","piercing","slashing","radiant"}.Contains(type)
                ||raw<0||afterFlat<0||afterFlat>raw||!s.Lives.Any(x=>x.ActorId==target))
                throw new ArgumentException("Smite component requires its actual hit and allocated reduction.");
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==target);
            string resistance=creature!=null&&creature.DamageResistances.Contains(type)?creature.SourceId:"";
            string immunity=creature!=null&&creature.DamageImmunities.Contains(type)?creature.SourceId:"";
            var ledger=TestOnlyClubAttackPolicy.ConditionsFor(s,target);
            var view=ledger.View();var journal=s.Conditions.Single(x=>x.Target==target);
            return new TypedDamageRecord(s,attackId,s.Revision+1,s.RuleClock,target,type,raw,afterFlat,false,
                resistance,immunity,view.Has(ConditionKind.Petrified),journal.Operations.Count,
                view.Sources(ConditionKind.Petrified).Distinct(StringComparer.Ordinal).OrderBy(x=>x,StringComparer.Ordinal),
                journal.PolicyId,journal.Origin,ConditionHistory.Stamp(ledger.Now));
        }
        // Radiant remains unavailable through Resolve. Only this selected, paid
        // nonweapon producer can create its one embedded radiant defense record.
        internal static TypedDamageRecord ResolveDivineSmite(Snapshot s,Command command,string attackId,string target,long raw)
        {
            if(!CampfireDivineSmiteProfile.IsSelected(s)||command.Kind!=CommandKind.UseDivineSmite
                ||!CampfireDivineSmiteProfile.Owns(s,command.Actor)||command.Target!=target||raw<0
                ||!s.WorldIntervals.Any(x=>x.ActorId==command.Actor&&x.ActionSpent)
                ||!s.Lives.Any(x=>x.ActorId==target))
                throw new ArgumentException("Divine Smite requires its selected paid source.");
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==target);
            string resistance=creature!=null&&creature.DamageResistances.Contains("radiant")?creature.SourceId:"";
            string immunity=creature!=null&&creature.DamageImmunities.Contains("radiant")?creature.SourceId:"";
            var ledger=TestOnlyClubAttackPolicy.ConditionsFor(s,target);var view=ledger.View();
            var journal=s.Conditions.Single(x=>x.Target==target);
            return new TypedDamageRecord(s,attackId,s.Revision+1,s.RuleClock,target,"radiant",raw,
                CharacterAdvancementRules.ReduceIncomingDamage(s,target,raw),false,resistance,immunity,
                view.Has(ConditionKind.Petrified),journal.Operations.Count,
                view.Sources(ConditionKind.Petrified).Distinct(StringComparer.Ordinal).OrderBy(x=>x,StringComparer.Ordinal),
                journal.PolicyId,journal.Origin,ConditionHistory.Stamp(ledger.Now));
        }
        public static void ValidateConditionHistory(Snapshot s)
        {
            foreach(var damage in s.TypedDamage) {
                var journal=s.Conditions.Single(x=>x.Target==damage.TargetId);
                if(damage.ConditionOperationCount<0||damage.ConditionOperationCount>journal.Operations.Count
                    ||damage.ConditionPolicyId!=journal.PolicyId||!damage.ConditionOrigin.Equals(journal.Origin))
                    throw new ArgumentException("Typed damage lacks its event-time condition prefix.");
                var prefix=new ConditionJournal(s,journal.PolicyId,journal.Target,journal.Origin,journal.Operations.Take(damage.ConditionOperationCount));
                var ledger=ConditionHistory.Restore(prefix).Ledger;
                var at=new EffectClockMarker(damage.ConditionEvaluation.Time,damage.ConditionEvaluation.Phase);
                if(ledger.Now.CompareTo(at)>0)throw new ArgumentException("Damage evaluation predates its retained condition prefix.");
                if(ledger.Now.CompareTo(at)<0)ledger=ledger.AdvanceTo(at).State;
                var view=ledger.View();
                if(view.Has(ConditionKind.Petrified)!=damage.Petrified
                    ||!view.Sources(ConditionKind.Petrified).Distinct(StringComparer.Ordinal).OrderBy(x=>x,StringComparer.Ordinal)
                        .SequenceEqual(damage.PetrifiedApplicationIds))
                    throw new ArgumentException("Typed damage condition protection differs from its event-time journal prefix.");
            }
        }
    }
}
#endif
