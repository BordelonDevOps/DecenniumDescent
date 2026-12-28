using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public enum WeaponReadinessKind { BodyStowed, Held, Ground }
    public sealed class SourceWeaponReadinessRecord
    {
        public string ItemId { get; }
        public WeaponReadinessKind Kind { get; }
        public int GripHands { get; }
        public SourceWeaponReadinessRecord(string itemId,WeaponReadinessKind kind,int gripHands)
        {
            if(!Validation.ValidId(itemId)||!Enum.IsDefined(typeof(WeaponReadinessKind),kind)
                ||(kind==WeaponReadinessKind.Held?(gripHands<1||gripHands>2):gripHands!=0))
                throw new ArgumentException("Invalid source weapon readiness.");
            ItemId=itemId;Kind=kind;GripHands=gripHands;
        }
    }
    /// <summary>Resolved event-time source facts, not client-selected statistics or an authority grant.</summary>
    public sealed class MeleeSourceRecord
    {
        public string PhysicalWeaponId { get; }
        public string WeaponProfileId { get; }
        public string FeatureId { get; }
        public string SourceBindingId { get; }
        public CharacterAbility? AttackAbility { get; }
        public int BaseAttackModifier { get; }
        public int ProficiencyModifier { get; }
        public int OtherAttackModifier { get; }
        public int BaseDamageModifier { get; }
        public int OtherDamageModifier { get; }
        public string DamageType { get; }
        public int ReachFeet { get; }
        public int GripHands { get; }
        public int AttackModifier=>checked(BaseAttackModifier+ProficiencyModifier+OtherAttackModifier);
        public int DamageModifier=>checked(BaseDamageModifier+OtherDamageModifier);
        public MeleeSourceRecord(string physicalWeaponId,string weaponProfileId,string featureId,string sourceBindingId,
            CharacterAbility? attackAbility,int baseAttackModifier,int proficiencyModifier,int otherAttackModifier,
            int baseDamageModifier,int otherDamageModifier,string damageType,int reachFeet,int gripHands)
        {
            if(new[]{physicalWeaponId,weaponProfileId,sourceBindingId}.Any(x=>!Validation.ValidId(x))||featureId==null
                ||featureId!=""&&!Validation.ValidId(featureId)||!TypedDamageRecord.SupportedType(damageType)
                ||attackAbility.HasValue&&attackAbility!=CharacterAbility.Strength&&attackAbility!=CharacterAbility.Dexterity
                ||(featureId=="")!=attackAbility.HasValue||proficiencyModifier<0||proficiencyModifier>6
                ||!attackAbility.HasValue&&proficiencyModifier!=0||reachFeet<1||reachFeet>100||gripHands<1||gripHands>2)
                throw new ArgumentException("Invalid resolved melee source.");
            PhysicalWeaponId=physicalWeaponId;WeaponProfileId=weaponProfileId;FeatureId=featureId;SourceBindingId=sourceBindingId;
            AttackAbility=attackAbility;BaseAttackModifier=baseAttackModifier;ProficiencyModifier=proficiencyModifier;
            OtherAttackModifier=otherAttackModifier;BaseDamageModifier=baseDamageModifier;OtherDamageModifier=otherDamageModifier;
            DamageType=damageType;ReachFeet=reachFeet;GripHands=gripHands;
            _=AttackModifier;_=DamageModifier;
        }
        public bool SameAs(MeleeSourceRecord x)=>x!=null&&PhysicalWeaponId==x.PhysicalWeaponId&&WeaponProfileId==x.WeaponProfileId
            &&FeatureId==x.FeatureId&&SourceBindingId==x.SourceBindingId&&AttackAbility==x.AttackAbility&&BaseAttackModifier==x.BaseAttackModifier
            &&ProficiencyModifier==x.ProficiencyModifier&&OtherAttackModifier==x.OtherAttackModifier&&BaseDamageModifier==x.BaseDamageModifier
            &&OtherDamageModifier==x.OtherDamageModifier&&DamageType==x.DamageType&&ReachFeet==x.ReachFeet&&GripHands==x.GripHands;
    }
    public sealed class MeleeDamageDiceGroup
    {
        public string SourceId { get; }
        public int DieSides { get; }
        public int BaseDiceCount { get; }
        public IReadOnlyList<int> RolledDice { get; }
        public bool CriticalEligible { get; }
        public MeleeDamageDiceGroup(string sourceId,int dieSides,int baseDiceCount,IEnumerable<int> rolledDice,bool criticalEligible)
        {
            var dice=rolledDice?.ToArray();
            if(!Validation.ValidId(sourceId)||!new[]{4,6,8,10,12}.Contains(dieSides)||baseDiceCount<1||baseDiceCount>16
                ||dice==null||dice.Length<1||dice.Length>32||dice.Any(x=>x<1||x>dieSides)
                ||dice.Length!=baseDiceCount&&(!criticalEligible||dice.Length!=baseDiceCount*2))
                throw new ArgumentException("Invalid sourced melee dice.");
            SourceId=sourceId;DieSides=dieSides;BaseDiceCount=baseDiceCount;RolledDice=Array.AsReadOnly(dice);CriticalEligible=criticalEligible;
        }
        public bool SameAs(MeleeDamageDiceGroup x)=>x!=null&&SourceId==x.SourceId&&DieSides==x.DieSides&&BaseDiceCount==x.BaseDiceCount
            &&CriticalEligible==x.CriticalEligible&&RolledDice.SequenceEqual(x.RolledDice);
    }
    public sealed class MeleeDamageProvenance
    {
        public MeleeSourceRecord Source { get; }
        public IReadOnlyList<MeleeDamageDiceGroup> Groups { get; }
        public long RawDamage { get; }
        public int IgnoredFlatReduction { get; }
        public IReadOnlyList<string> AppliedFeatureIds { get; }
        public MeleeDamageProvenance(MeleeSourceRecord source,IEnumerable<MeleeDamageDiceGroup> groups,long rawDamage,
            int ignoredFlatReduction,IEnumerable<string> appliedFeatureIds)
        {
            var rows=groups?.ToArray();
            if(source==null||rows==null||rows.Length>8||rows.Any(x=>x==null)||rows.Sum(x=>x.RolledDice.Count)>32
                ||rows.Select(x=>x.SourceId).Distinct(StringComparer.Ordinal).Count()!=rows.Length||rawDamage<0
                ||ignoredFlatReduction<0||ignoredFlatReduction>1)throw new ArgumentException("Invalid melee damage provenance.");
            Source=source;Groups=Array.AsReadOnly(rows);RawDamage=rawDamage;IgnoredFlatReduction=ignoredFlatReduction;
            AppliedFeatureIds=CampfireGenesisProfile.Ids(appliedFeatureIds,16);
            if(rows.Length==0&&(rawDamage!=0||ignoredFlatReduction!=0||AppliedFeatureIds.Count!=0)
                ||rows.Length>0&&rawDamage!=Math.Max(0L,checked(rows.Sum(x=>x.RolledDice.Sum(n=>(long)n))+(long)source.DamageModifier)))
                throw new ArgumentException("Melee raw damage differs from its sourced dice and modifiers.");
        }
        public bool SameAs(MeleeDamageProvenance x)=>x!=null&&Source.SameAs(x.Source)&&RawDamage==x.RawDamage
            &&IgnoredFlatReduction==x.IgnoredFlatReduction&&AppliedFeatureIds.SequenceEqual(x.AppliedFeatureIds)
            &&Groups.Count==x.Groups.Count&&Groups.Zip(x.Groups,(a,b)=>a.SameAs(b)).All(same=>same);
    }
    public static class CampfireMeleeProfile
    {
        public const string Prefix="TEST_ONLY.campfire-melee-v1-";
        public const string HeavyBlowFeature="deep-dwarf.heavy-blow";
        public const byte Marker=0xC8;
        public const int MaxAuraSaves=2048;
        public static bool SelectedFingerprint(string fingerprint)=>fingerprint!=null&&(fingerprint.StartsWith(Prefix,StringComparison.Ordinal)||CampfireHealingProfile.SelectedFingerprint(fingerprint));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool IsOrdinaryMeleeProfile(string profile)=>profile!=null&&(profile.StartsWith("simple-melee-weapons.",StringComparison.Ordinal)
            ||profile.StartsWith("martial-melee-weapons.",StringComparison.Ordinal));
        /// <summary>Resolve the immutable issue identity even after custody changes, for current authority checks.</summary>
        public static string HeavyBlowWeaponId(Snapshot s,string actor,string feature)
        {
            if(!IsSelected(s)||feature!=HeavyBlowFeature||!s.Creatures.Any(x=>x.ActorId==actor&&x.SourceId=="deep-dwarf"))return null;
            var rows=s.CampfireGenesis.Allocations.Where(x=>x.ActorId==actor&&x.Kind=="PhysicalItem"
                &&x.ProfileId=="martial-melee-weapons.warhammer"&&x.ParentId!=""&&x.Quantity.Equals(new RuleQuantity(1))).ToArray();
            return rows.Length==1?rows[0].ParentId:null;
        }
        /// <summary>The second committed ordinary interaction paid this turn's Action. A free
        /// first interaction does not become paid when a later command spends that Action.</summary>
        public static bool PaidHandlingReceipt(Snapshot s,CommandReceipt receipt,long ownStart)
        {
            if(!IsSelected(s)||receipt==null||ownStart<1||receipt.Revision<ownStart)return false;
            try {
                var requested=CommandHistory.Read(receipt);
                if(requested.Kind!=CommandKind.HandleMeleeWeapon&&requested.Kind!=CommandKind.HandlePortableEquipment)return false;
                int interactions=0;
                foreach(var prior in s.Receipts.Where(x=>x.Revision>=ownStart&&x.Revision<=receipt.Revision)) {
                    var command=CommandHistory.Read(prior);
                    if(command.Actor==requested.Actor&&(command.Kind==CommandKind.HandleMeleeWeapon
                        ||command.Kind==CommandKind.HandlePortableEquipment))interactions++;
                }
                return interactions==2;
            } catch(ArgumentException) {return false;}
        }
        public static bool ValidAttackSource(Snapshot s,MeleeAttackRecord attack)
        {
            if(!IsSelected(s)||attack?.Damage.Provenance==null)return false;
            var source=attack.Damage.Provenance.Source;
            return s.CampfireGenesis.Sources.Any(x=>x.Id==source.SourceBindingId)
                &&s.CampfireGenesis.Allocations.Any(x=>x.Kind=="PhysicalItem"&&x.ActorId==attack.AttackerId
                    &&x.ParentId==source.PhysicalWeaponId&&x.ProfileId==source.WeaponProfileId)
                &&s.PortableEquipment.Any(x=>x.Id==source.PhysicalWeaponId&&x.ProfileId==source.WeaponProfileId)
                &&(source.FeatureId==""?attack.WeaponId==source.PhysicalWeaponId&&s.Characters.Any(x=>x.ActorId==attack.AttackerId)
                    :attack.WeaponId==source.FeatureId&&source.PhysicalWeaponId==HeavyBlowWeaponId(s,attack.AttackerId,source.FeatureId));
        }
        internal static void Validate(Snapshot s)
        {
            if(s.MeleeWeaponReadiness==null||s.SourceAuraSaves==null||s.MeleeWeaponReadiness.Length>128||s.SourceAuraSaves.Length>CampfireContinuationProfile.Limit(s,MaxAuraSaves)
                ||s.MeleeWeaponReadiness.Any(x=>x==null)||s.SourceAuraSaves.Any(x=>x==null))throw new ArgumentException("Invalid source melee collections.");
            bool selected=IsSelected(s);
            if(!selected) {
                if(SelectedFingerprint(s.ContentFingerprint)||s.MeleeWeaponReadiness.Length!=0||s.SourceAuraSaves.Length!=0
                    ||s.MeleeAttacks.Any(x=>x.Damage.Provenance!=null))throw new ArgumentException("Source melee requires its selected version.");
                return;
            }
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema
                ||s.MeleeWeaponReadiness.Select(x=>x.ItemId).Distinct(StringComparer.Ordinal).Count()!=s.MeleeWeaponReadiness.Length)
                throw new ArgumentException("Invalid source melee envelope or readiness identities.");
            var expectedWeapons=s.CampfireGenesis.Allocations.Where(x=>x.Kind=="PhysicalItem"&&IsOrdinaryMeleeProfile(x.ProfileId))
                .Select(x=>x.ParentId).OrderBy(x=>x,StringComparer.Ordinal);
            if(!expectedWeapons.SequenceEqual(s.MeleeWeaponReadiness.Select(x=>x.ItemId).OrderBy(x=>x,StringComparer.Ordinal)))
                throw new ArgumentException("Source melee readiness must cover its issued physical weapons exactly.");
            foreach(var ready in s.MeleeWeaponReadiness) {
                var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==ready.ItemId);
                if(item==null||!IsOrdinaryMeleeProfile(item.ProfileId)||item.HeldHands!=0||item.ParentId!=""
                    ||!s.CampfireGenesis.Allocations.Any(x=>x.Kind=="PhysicalItem"&&x.ParentId==item.Id&&x.ProfileId==item.ProfileId)
                    ||!s.Lives.Any(x=>x.ActorId==item.CustodianId)
                    ||(ready.Kind==WeaponReadinessKind.Ground)!=(item.Placement==PortablePlacement.Ground)
                    ||ready.Kind!=WeaponReadinessKind.Ground&&item.Placement!=PortablePlacement.Carried
                    ||(ready.Kind==WeaponReadinessKind.Held)!=s.Lives.Single(x=>x.ActorId==item.CustodianId).HeldItems.Contains(item.Id)
                    ||s.Lives.Any(x=>x.ActorId!=item.CustodianId&&x.HeldItems.Contains(item.Id)))
                    throw new ArgumentException("Source weapon readiness differs from its physical item.");
            }
            foreach(var attack in s.MeleeAttacks) {
                if(!ValidAttackSource(s,attack))throw new ArgumentException("Invalid source melee attack identity.");
                var p=attack.Damage.Provenance;
                if(attack.Attack.Modifier!=p.Source.AttackModifier||(attack.Damage.Smite==null?attack.Damage.Total>p.RawDamage
                    :!CampfireSmiteProfile.IsSelected(s)||attack.Damage.Total!=attack.Damage.Smite.CombinedEffective)
                    ||!attack.Damage.Dice.SequenceEqual(p.Groups.SelectMany(x=>x.RolledDice))
                    ||attack.Attack.Hit!=(p.Groups.Count>0)
                    ||p.Groups.Any(x=>x.RolledDice.Count!=x.BaseDiceCount*(attack.Attack.Critical&&x.CriticalEligible?2:1)))
                    throw new ArgumentException("Source melee result differs from its retained damage facts.");
                uint random=attack.Attack.RandomAfter;long words=0;
                foreach(var group in p.Groups)foreach(int natural in group.RolledDice) {
                    var draw=DiceStream.Draw(random,group.DieSides);
                    if(draw.Value+1!=natural)throw new ArgumentException("Source melee dice differ from their RNG stream.");
                    random=draw.NextState;words=checked(words+draw.WordsConsumed);
                }
                if(attack.Damage.Smite!=null) {
                    var smite=attack.Damage.Smite;
                    if(smite.RandomBefore!=random)throw new ArgumentException("Smite dice do not follow the original weapon stream.");
                    random=smite.RandomAfter;words=checked(words+smite.WordsConsumed);
                }
                if(random!=attack.Damage.EffectsSeed||words!=attack.Damage.DiceWords)
                    throw new ArgumentException("Source melee damage RNG boundary mismatch.");
            }
            if(s.SourceAuraSaves.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=s.SourceAuraSaves.Length)
                throw new ArgumentException("Duplicate source Aura result.");
            foreach(var save in s.SourceAuraSaves) {
                var q=save.Qualification;
                if(save.Consumer==AuraSaveConsumer.Poison&&!CampfirePoisonProfile.ValidAuraCause(s,save))throw new ArgumentException("Poison Aura lost its actual source save.");
                if(save.Revision>s.Revision||save.At>s.RuleClock||!s.Actors.Any(x=>x.Id==q.TargetId)
                    ||!s.CampfireGenesis.Sources.Any(x=>x.Id==q.SourceBindingId)
                    ||!s.CharacterFeatureGrants.Any(x=>x.ActorId==q.OwnerId&&x.FeatureId==BishopProfile.Aura&&CampfireGenesisProfile.ValidGrant(s,x))
                    ||!s.MeleeAttacks.Any(x=>x.Id==save.CauseId&&x.Revision<=save.Revision&&x.TargetId==q.TargetId)
                        &&!s.RangedAttacks.Any(x=>x.Id==save.CauseId&&x.Revision<=save.Revision&&x.TargetId==q.TargetId)&&!CampfirePoisonProfile.ValidAuraCause(s,save)&&!CampfireOverwatchProfile.ValidAuraCause(s,save)&&!CampfireHazardProfile.ValidAuraCause(s,save)&&!CampfireDivineSmiteProfile.ValidAuraCause(s,save)
                        &&!CampfireCommanderProfile.ValidVolleyWound(s,save))
                    throw new ArgumentException("Source Aura result lacks its owned attack cause.");
            }
        }
    }
}
