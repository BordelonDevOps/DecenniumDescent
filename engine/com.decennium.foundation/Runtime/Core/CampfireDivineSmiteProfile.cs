using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public static class CampfireDivineSmiteProfile
    {
        public const string Prefix="TEST_ONLY.campfire-divine-v1-",FeatureId="cleric.base.divine-smite",OwnerId="camp.party.cleric";
        public const byte Marker=0xD6;
        public const int MaxUses=128;
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireApproachProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool IsCommand(CommandKind kind)=>kind==CommandKind.UseDivineSmite;
        public static bool Owns(Snapshot s,string actor)=>IsSelected(s)&&actor==OwnerId&&s.CharacterFeatureGrants.Any(g=>g.ActorId==actor
            &&g.FeatureId==FeatureId&&g.ClassName=="Cleric"&&g.ClassLevel==1&&g.Origin==CharacterFeatureGrantOrigin.SourceBuildSelection&&CampfireGenesisProfile.ValidGrant(s,g));
        public static int ConvictionPaidBefore(Snapshot s,string actor,long revision)=>!IsSelected(s)?0:checked(
            (s.SourceDivineSmite?.Uses.Count(x=>x.ActorId==actor&&x.Revision<revision)??0)
            +2*(s.SourceInvocation?.Uses.Count(x=>x.ActorId==actor&&x.Revision<revision)??0));
        public static bool HasMagicalActivity(Snapshot s,string actor,string calendarId,int turn)=>IsSelected(s)
            &&(s.SourceDivineSmite?.Activities.Any(x=>x.Turn.ActorId==actor&&x.Turn.EpochId==calendarId&&x.Turn.LocalStart==turn)??false);
        public static bool ValidAuraCause(Snapshot s,SourceAuraOfFaithSaveRecord save)=>IsSelected(s)&&save!=null&&save.Consumer==AuraSaveConsumer.Wound
            &&(s.SourceDivineSmite?.Uses.Any(x=>x.AttackId==save.CauseId&&x.Revision==save.Revision&&x.At==save.At&&x.TargetId==save.Qualification.TargetId
                &&x.Damage!=null&&x.Damage.WoundNatural==save.Natural&&x.Damage.EffectsSeed==save.RandomBefore)??false);
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            if(!IsCommand(c.Kind))return null;
            const string site="engine/com.decennium.foundation/Runtime/Core/CampfireDivineSmiteProfile.cs";
            if(!IsSelected(s))return new NativeCommandConstraintV1("DivineSmiteUnsupported",site,29);
            if(c.Actor!=OwnerId||!Validation.ValidId(c.Target)||c.X!=0||c.Y!=0||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null
                ||c.OverwatchRider!=OverwatchRider.None||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null
                ||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null||c.IntimidatingPresence!=null
                ||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null
                ||c.MercySelection!=null||c.LayOnHands!=null||c.MercifulSmite!=null||c.SmiteHealing!=null||c.PoisonApply!=null)
                return new NativeCommandConstraintV1("UnexpectedDivineSmitePayload",site,30);
            return null;
        }
        private static void Check(bool valid,string message){if(!valid)throw new ArgumentException(message);}
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader, long[] sermonRevisions)
        {
            bool selected=IsSelected(s);
            Check((s.SourceDivineSmite!=null)==selected&&(!SelectedFingerprint(s.ContentFingerprint)||selected),"Divine Smite profile/envelope mismatch.");
            if(!selected)return;
            var record=s.SourceDivineSmite;var source=s.CampfireGenesis.Sources.SingleOrDefault(x=>x.Id==record.SourceBindingId);
            var character=s.Characters.SingleOrDefault(x=>x.ActorId==record.OwnerId);var calendar=s.WorldSchedule;
            Check(s.TestOnly&&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema&&calendar!=null&&calendar.Order.Count==10
                &&record.OwnerId==OwnerId&&record.SourceBindingId=="cleric"&&source!=null&&source.Revision==record.SourceRevision&&Owns(s,record.OwnerId)
                &&character!=null&&character.Levels.Count(x=>x.ClassName=="Cleric")==4&&character.Abilities[(int)CharacterAbility.Wisdom]==18,
                "Divine Smite lost its actual source-built Cleric grant.");
            var receipts=s.Receipts.Select(x=>new {Receipt=x,Command=reader.Read(x)}).ToArray();
            Check(receipts.Count(x=>IsCommand(x.Command.Kind))==record.Uses.Count,"Divine Smite receipt/history count differs.");
            foreach(var use in record.Uses) {
                var received=receipts.SingleOrDefault(x=>x.Receipt.Id==use.CommandId&&x.Receipt.Revision==use.Revision);var command=received?.Command;
                var encounter=EncounterHistory.AtRevision(s,use.Revision);
                int turn=encounter==null?-1:encounter.ObservedOrdinals.Where((x,i)=>encounter.StartRevisions[i]<=use.Revision).DefaultIfEmpty(-1).Last();
                Check(use.Revision<=s.Revision&&use.At<=s.RuleClock&&command!=null&&IsCommand(command.Kind)&&command.ExpectedRevision==use.Revision-1
                    &&command.Actor==use.ActorId&&command.Target==use.TargetId&&PayloadConstraintV1(s,command)==null
                    &&use.CalendarId==calendar.Id&&turn==use.TurnOrdinal&&encounter!=null&&EncounterHistory.MatchesTurn(encounter,turn,use.ActorId)
                    &&encounter.OrderAt(turn).SequenceEqual(calendar.Order)&&use.At>=calendar.Start(turn)&&use.At<calendar.Start(checked(turn+1))
                    &&use.ProficiencyBonus==2&&use.WisdomModifier==4&&use.Scale==1
                    &&s.Creatures.Any(x=>x.ActorId==use.TargetId)&&s.CampfireGenesis.Allocations.Any(x=>x.ActorId==use.TargetId)
                    &&!s.MeleeAttacks.Any(x=>x.Id==use.AttackId)&&!s.RangedAttacks.Any(x=>x.Id==use.AttackId),
                    "Divine Smite lost its receipt, actual enemy, source facts or owner turn.");
                Check(s.TacticalAttackAudits.Count(x=>x.AttackId==use.AttackId&&x.AttackerId==use.ActorId&&x.TargetId==use.TargetId&&x.TechniqueFeatureId=="")==1,
                    "Divine Smite lacks its single actual attack-consumption audit.");
                if(use.Damage!=null) {
                    var defense=use.Damage.Defense;var creature=s.Creatures.Single(x=>x.ActorId==use.TargetId);var journal=s.Conditions.Single(x=>x.Target==use.TargetId);
                    string resistance=creature.DamageResistances.Contains("radiant")?creature.SourceId:"",immunity=creature.DamageImmunities.Contains("radiant")?creature.SourceId:"";
                    Check(defense.InnateResistanceSource==resistance&&defense.ImmunitySource==immunity&&defense.ConditionPolicyId==journal.PolicyId
                        &&defense.ConditionOperationCount<=journal.Operations.Count&&defense.ConditionOrigin.Equals(journal.Origin)
                        &&!journal.Operations.Take(defense.ConditionOperationCount).Any(x=>x.At.CompareTo(defense.ConditionEvaluation)>0)
                        &&defense.PetrifiedApplicationIds.All(id=>journal.Operations.Take(defense.ConditionOperationCount).Any(x=>x.Kind==ConditionOperationKind.Apply&&x.Application.Id==id&&x.Application.Kind=="Petrified")),
                        "Divine Smite defenses lost their source or condition prefix.");
                    Check(use.Damage.WoundNatural==0?!s.SourceAuraSaves.Any(x=>x.CauseId==use.AttackId)
                        :s.SourceAuraSaves.Count(x=>ValidAuraCause(s,x)&&x.CauseId==use.AttackId)==1,"Divine Smite Wound save lost its actual attack cause.");
                }
            }
            ValidateConviction(s,sermonRevisions);
            // Current perception, range/cover, all condition modifiers and exact historical
            // life consequences are checked by this selected policy's canonical replay.
        }
        private static void ValidateConviction(Snapshot s,long[] sermonRevisions)
        {
            var resource=s.CampfireResources.SingleOrDefault(x=>x.ActorId==OwnerId&&x.ResourceId=="cleric.conviction");
            Check(resource!=null&&resource.InitialAmount==5&&resource.Maximum==5&&resource.FundingId==OwnerId+".initial-conviction"&&s.SourceInvocation?.OwnerId==OwnerId,
                "Divine Smite requires the existing finite Conviction pool.");
            var debits=s.SourceDivineSmite.Uses.Select(x=>new {x.CommandId,x.Revision,x.ActorId,Before=x.ConvictionBefore,After=x.ConvictionAfter,Paid=x.ConvictionPaid,Kind=CommandKind.UseDivineSmite})
                .Concat(s.SourceInvocation.Uses.Select(x=>new {x.CommandId,x.Revision,x.ActorId,Before=x.ConvictionBefore,After=x.ConvictionAfter,Paid=x.ConvictionPaid,Kind=CommandKind.UseDivineInvocation})).OrderBy(x=>x.Revision).ToArray();
            Check(debits.Select(x=>x.Revision).Distinct().Count()==debits.Length&&debits.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()==debits.Length,
                "Duplicated shared Conviction debit.");
            int current=resource.InitialAmount,next=0;
            void CreditBefore(long revision)
            {
                while(next<sermonRevisions.Length&&sermonRevisions[next]<revision) {
                    current=Math.Min(resource.Maximum,current+1);
                    next++;
                }
            }
            foreach(var debit in debits) {
                CreditBefore(debit.Revision);
                var receipt=s.Receipts.SingleOrDefault(x=>x.Id==debit.CommandId&&x.Revision==debit.Revision);var command=receipt==null?null:CommandHistory.Read(receipt);
                Check(command!=null&&command.Kind==debit.Kind&&command.Actor==OwnerId&&debit.ActorId==OwnerId&&debit.Before==current&&current>=debit.Paid
                    &&debit.After==current-debit.Paid,"Shared Conviction debit is missing, reordered or inconsistent.");current=debit.After;
            }
            CreditBefore(long.MaxValue);
            Check(resource.Current==current,"Final shared Conviction balance differs from its actual paid history.");
        }
    }
}
