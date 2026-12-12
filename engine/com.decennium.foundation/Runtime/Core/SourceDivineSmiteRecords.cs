using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>One nonweapon radiant packet and its ordinary life-resolution draw boundary.</summary>
    public sealed class SourceDivineSmiteDamageRecord
    {
        public IReadOnlyList<int> Dice { get; }
        public int Modifier { get; }
        public TypedDamageRecord Defense { get; }
        public long Raw=>Defense.Raw;
        public long Total=>Defense.Effective;
        public long DiceWords { get; }
        public uint EffectsSeed { get; }
        public uint FinalRandom { get; }
        public long EffectsWords { get; }
        public int WoundNatural { get; }
        public int InjuryD6 { get; }
        public int StableD4 { get; }
        public long TemporaryAbsorbed { get; }
        public long NormalHpLost { get; }
        public SourceDivineSmiteDamageRecord(IEnumerable<int> dice,int modifier,TypedDamageRecord defense,
            long diceWords,uint effectsSeed,uint finalRandom,long effectsWords,int woundNatural,int injuryD6,int stableD4,
            long temporaryAbsorbed,long normalHpLost)
        {
            var values=dice?.ToArray();
            if(values==null||values.Length<1||values.Length>8||values.Any(x=>x<1||x>8)||modifier<1||modifier>30
                ||defense==null||defense.DamageType!="radiant"||defense.SuccessfulSaveHalf||defense.ConditionOperationCount<0
                ||defense.Raw!=values.Sum(x=>(long)x)+modifier||diceWords<values.Length||effectsSeed==0||finalRandom==0
                ||effectsWords<0||woundNatural<0||woundNatural>20||injuryD6<0||injuryD6>6||stableD4<0||stableD4>4
                ||temporaryAbsorbed<0||normalHpLost<0||temporaryAbsorbed>defense.Effective||normalHpLost>defense.Effective-temporaryAbsorbed)
                throw new ArgumentException("Invalid Divine Smite damage provenance.");
            uint random=effectsSeed;long words=0;
            void Draw(int sides,int natural){if(natural==0)return;var d=DiceStream.Draw(random,sides);if(d.Value+1!=natural)throw new ArgumentException("Divine Smite life draw differs.");random=d.NextState;words=checked(words+d.WordsConsumed);}
            Draw(20,woundNatural);Draw(6,injuryD6);Draw(4,stableD4);
            if(random!=finalRandom||words!=effectsWords)throw new ArgumentException("Divine Smite life RNG boundary differs.");
            Dice=Array.AsReadOnly(values);Modifier=modifier;Defense=defense;DiceWords=diceWords;EffectsSeed=effectsSeed;
            FinalRandom=finalRandom;EffectsWords=effectsWords;WoundNatural=woundNatural;InjuryD6=injuryD6;StableD4=stableD4;
            TemporaryAbsorbed=temporaryAbsorbed;NormalHpLost=normalHpLost;
        }
    }

    /// <summary>A paid ranged divine technique, including misses. No weapon, ammunition or spell surrogate.</summary>
    public sealed class SourceDivineSmiteUse
    {
        public string CommandId { get; }
        public string AttackId { get; }
        public long Revision { get; }
        public string ActorId { get; }
        public string TargetId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public string SourceId=>CampfireDivineSmiteProfile.FeatureId;
        public string CalendarId { get; }
        public int TurnOrdinal { get; }
        public RuleTime At { get; }
        public int ConvictionBefore { get; }
        public int ConvictionPaid=>1;
        public int ConvictionAfter=>ConvictionBefore-1;
        public int ActionPaid=>1;
        public int RpPaid=>0;
        public bool MagicalActivity=>true;
        public int ProficiencyBonus { get; }
        public int WisdomModifier { get; }
        public int Scale { get; }
        public CombatAttackRoll Attack { get; }
        public SourceDivineSmiteDamageRecord Damage { get; }
        public ActorLifeRecord Before { get; }
        public ActorLifeRecord After { get; }
        public CastingActivityRecord Activity { get; }
        public long TemporaryAbsorbed=>Damage?.TemporaryAbsorbed??0;
        public long NormalHpLost=>Damage?.NormalHpLost??0;
        public long ActualHpLost=>Before.Hp-After.Hp;
        public SourceDivineSmiteUse(string commandId,string attackId,long revision,string actorId,string targetId,
            string sourceBindingId,string sourceRevision,string calendarId,int turnOrdinal,RuleTime at,int convictionBefore,
            int proficiencyBonus,int wisdomModifier,int scale,CombatAttackRoll attack,SourceDivineSmiteDamageRecord damage,
            ActorLifeRecord before,ActorLifeRecord after,CastingActivityRecord activity)
        {
            if(new[]{commandId,attackId,actorId,targetId,sourceBindingId,calendarId}.Any(x=>!Validation.ValidId(x))
                ||!CreatureActorRecord.Hex(sourceRevision,40)||revision<1||turnOrdinal<0||at<default(RuleTime)
                ||convictionBefore<1||convictionBefore>5||proficiencyBonus<0||proficiencyBonus>10||wisdomModifier< -5||wisdomModifier>30
                ||scale<1||scale>4||attack==null||before==null||after==null||before.ActorId!=targetId||after.ActorId!=targetId
                ||before.Dead||before.MaximumHp!=after.MaximumHp||after.Hp>before.Hp||after.TemporaryHp>before.TemporaryHp
                ||attack.Hit!=(attack.Selected==20||attack.Selected!=1&&(long)attack.Selected+attack.Modifier>=attack.ArmorClass)
                ||attack.Selected==20&&!attack.Critical||attack.Hit!=(damage!=null)||activity==null
                ||activity.Kind!=CastingActivityKind.MagicalClassAbility||activity.CommandId!=commandId||activity.Revision!=revision||activity.At!=at
                ||activity.Turn.ActorId!=actorId||activity.Turn.EpochId!=calendarId||activity.Turn.LocalStart!=turnOrdinal||activity.Turn.GlobalStart!=turnOrdinal||activity.Turn.IsCarried)
                throw new ArgumentException("Invalid paid Divine Smite use.");
            var first=DiceStream.Draw(attack.RandomBefore,20);uint random=first.NextState;long words=first.WordsConsumed;
            if(first.Value+1!=attack.First)throw new ArgumentException("Divine Smite attack first draw differs.");
            if(attack.Second!=0){var second=DiceStream.Draw(random,20);if(second.Value+1!=attack.Second)throw new ArgumentException("Divine Smite attack second draw differs.");random=second.NextState;words=checked(words+second.WordsConsumed);}
            if(attack.Selected!=attack.First&&attack.Selected!=attack.Second||random!=attack.RandomAfter||words!=attack.Words
                ||attack.Second==0&&attack.Selected!=attack.First)throw new ArgumentException("Divine Smite selected roll or RNG differs.");
            if(damage==null){if(!before.SameAs(after))throw new ArgumentException("A missed Divine Smite changed life state.");}
            else {
                if(damage.Dice.Count!=scale*(attack.Critical?2:1)||damage.Modifier!=Math.Max(1,wisdomModifier)
                    ||damage.Defense.EventId!=attackId||damage.Defense.Revision!=revision||damage.Defense.At!=at||damage.Defense.TargetId!=targetId
                    ||damage.TemporaryAbsorbed!=Math.Min(before.TemporaryHp,damage.Total)
                    ||damage.NormalHpLost!=Math.Min(before.Hp,damage.Total-damage.TemporaryAbsorbed)
                    ||after.TemporaryHp!=before.TemporaryHp-damage.TemporaryAbsorbed||after.Hp>before.Hp-damage.NormalHpLost)
                    throw new ArgumentException("Divine Smite damage lost its attack, source or actual life counters.");
                words=0;
                foreach(int die in damage.Dice){var d=DiceStream.Draw(random,8);if(d.Value+1!=die)throw new ArgumentException("Divine Smite d8 differs.");random=d.NextState;words=checked(words+d.WordsConsumed);}
                if(random!=damage.EffectsSeed||words!=damage.DiceWords)throw new ArgumentException("Divine Smite damage RNG differs.");
            }
            CommandId=commandId;AttackId=attackId;Revision=revision;ActorId=actorId;TargetId=targetId;SourceBindingId=sourceBindingId;
            SourceRevision=sourceRevision;CalendarId=calendarId;TurnOrdinal=turnOrdinal;At=at;ConvictionBefore=convictionBefore;
            ProficiencyBonus=proficiencyBonus;WisdomModifier=wisdomModifier;Scale=scale;Attack=attack;Damage=damage;Before=before;After=after;Activity=activity;
        }
    }

    public sealed class SourceDivineSmiteRecord
    {
        public string OwnerId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public IReadOnlyList<SourceDivineSmiteUse> Uses { get; }
        public IReadOnlyList<CastingActivityRecord> Activities { get; }
        public SourceDivineSmiteRecord(string ownerId,string sourceBindingId,string sourceRevision,IEnumerable<SourceDivineSmiteUse> uses=null)
        {
            var rows=(uses??Array.Empty<SourceDivineSmiteUse>()).ToArray();
            if(!Validation.ValidId(ownerId)||!Validation.ValidId(sourceBindingId)||!CreatureActorRecord.Hex(sourceRevision,40)
                ||rows.Length>CampfireDivineSmiteProfile.MaxUses||rows.Any(x=>x==null||x.ActorId!=ownerId||x.SourceBindingId!=sourceBindingId||x.SourceRevision!=sourceRevision)
                ||rows.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()!=rows.Length||rows.Select(x=>x.AttackId).Distinct(StringComparer.Ordinal).Count()!=rows.Length
                ||rows.Skip(1).Where((x,i)=>x.Revision<=rows[i].Revision).Any())throw new ArgumentException("Invalid Divine Smite envelope.");
            OwnerId=ownerId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;Uses=Array.AsReadOnly(rows);Activities=Array.AsReadOnly(rows.Select(x=>x.Activity).ToArray());
        }
        public SourceDivineSmiteRecord WithUses(IEnumerable<SourceDivineSmiteUse> uses)=>new SourceDivineSmiteRecord(OwnerId,SourceBindingId,SourceRevision,uses);
    }
}
