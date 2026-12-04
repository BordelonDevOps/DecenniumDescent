#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Source weapon facts for the issued Campfire profiles. Custody and readiness
    /// are current native state; immutable allocation labels never substitute for a current grip.</summary>
    internal static class SourceMeleeWeaponRules
    {
        internal const string HeavyBlow = "deep-dwarf.heavy-blow";
        internal sealed class Definition
        {
            internal string Id, DamageType;
            internal int DieSides, VersatileDieSides;
            internal bool Finesse, Simple, Thrown, Sidearm;
            internal Definition(string id,int sides,string type,bool simple,bool finesse=false,
                bool thrown=false,bool sidearm=false,int versatile=0)
            { Id=id;DieSides=sides;DamageType=type;Simple=simple;Finesse=finesse;Thrown=thrown;Sidearm=sidearm;VersatileDieSides=versatile; }
        }
        private static readonly Definition[] Definitions = {
            new Definition("simple-melee-weapons.dagger",4,"piercing",true,true,true,true),
            new Definition("simple-melee-weapons.javelin",6,"piercing",true,thrown:true),
            new Definition("simple-melee-weapons.mace",6,"bludgeoning",true),
            new Definition("martial-melee-weapons.longsword",8,"slashing",false,versatile:10),
            new Definition("martial-melee-weapons.shortsword",6,"piercing",false,true),
            new Definition("martial-melee-weapons.warhammer",8,"bludgeoning",false,versatile:10)
        };
        internal static Definition Profile(string id)=>Definitions.SingleOrDefault(x=>x.Id==id);
        internal static bool IsWeaponProfile(string id)=>Profile(id)!=null;

        internal sealed class Facts
        {
            internal PortableEquipmentRecord Item;
            internal Definition Definition;
            internal string FeatureId, SourceBindingId;
            internal CharacterAbility? Ability;
            internal int Hands, DieSides, AbilityAttack, Proficiency, DamageModifier;
            internal string DamageType;
            internal bool Finesse=>Definition.Finesse;
            internal MeleeSourceRecord Source(int otherAttack,int otherDamage)
                =>new MeleeSourceRecord(Item.Id,Item.ProfileId,FeatureId,SourceBindingId,Ability,
                    AbilityAttack,Proficiency,otherAttack,DamageModifier,otherDamage,DamageType,5,Hands);
        }

        internal static bool Proficient(Snapshot s,string actor,Definition definition)
        {
            var build=CampfireGenesisProfile.Character(s,actor);if(build==null)return false;
            var training=build.TrainingIds;
            return training.Contains(definition.Simple?"weapons.simple":"weapons.martial")
                ||training.Contains("favored-weapon."+definition.Id)
                ||definition.Sidearm&&training.Contains("weapons.actual-sidearm-tagged-equipment")
                ||definition.Thrown&&training.Contains("weapons.actual-thrown-property-weapons")
                ||definition.Id=="simple-melee-weapons.dagger"&&training.Contains("weapons.daggers")
                ||definition.Id=="martial-melee-weapons.shortsword"&&training.Contains("weapons.shortswords")
                ||definition.Id=="martial-melee-weapons.warhammer"
                    &&training.Contains("weapons.ancestry-battleaxe-handaxe-light-hammer-warhammer");
        }

        internal static string Resolve(Snapshot s,string actor,string weapon,string feature,
            CharacterAbility? ability,int hands,out Facts facts)
        {
            facts=null;
            if(!CampfireMeleeProfile.IsSelected(s))return "SourceMeleeProfileUnavailable";
            bool creature=s.Creatures.Any(x=>x.ActorId==actor);
            if(creature) {
                if(feature!=HeavyBlow||weapon!=""||ability.HasValue||hands!=0)
                    return "SourceMeleeCreatureFeatureRequired";
                var issued=s.CampfireGenesis.Allocations.Where(x=>x.ActorId==actor&&x.Kind=="PhysicalItem"
                    &&x.ProfileId=="martial-melee-weapons.warhammer").ToArray();
                if(issued.Length!=1)return "HeavyBlowWeaponOriginUnavailable";
                weapon=issued[0].ParentId;hands=2;
            } else if(feature!=""||!ability.HasValue||hands<1||hands>2)
                return "SourceMeleeWeaponChoiceRequired";
            var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==weapon);
            var definition=item==null?null:Profile(item.ProfileId);
            var ready=s.MeleeWeaponReadiness.SingleOrDefault(x=>x.ItemId==weapon);
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==actor);
            if(item==null||definition==null||item.OwnerId!=actor||item.CustodianId!=actor
                ||item.ParentId!=""||item.Placement!=PortablePlacement.Carried||ready==null
                ||ready.Kind!=WeaponReadinessKind.Held||life==null||!life.HeldItems.Contains(item.Id))
                return "SourceMeleeWeaponNotHeld";
            if(!creature&&(ability!=CharacterAbility.Strength&&ability!=CharacterAbility.Dexterity
                ||ability==CharacterAbility.Dexterity&&!definition.Finesse
                ||hands==2&&definition.VersatileDieSides==0))return "SourceMeleeWeaponPropertyMismatch";
            int extra=Math.Max(0,hands-ready.GripHands);
            if(TestOnlySharedWorldPolicy.SourceMeleeFreeHands(s,actor)<extra)return "SourceMeleeSupportingHandUnavailable";
            var numbers=ActorNumericFacts.ForActor(s,actor);
            facts=new Facts {Item=item,Definition=definition,FeatureId=feature,SourceBindingId=creature?"deep-dwarf":"equipment-catalog",
                Ability=creature?(CharacterAbility?)null:ability,Hands=hands,
                DieSides=creature?10:hands==2?definition.VersatileDieSides:definition.DieSides,
                DamageType=creature?"bludgeoning":definition.DamageType,
                AbilityAttack=creature?5:numbers.AbilityModifier(ability.Value),
                Proficiency=creature?0:Proficient(s,actor,definition)?numbers.ProficiencyContribution(1):0,
                DamageModifier=creature?2:numbers.AbilityModifier(ability.Value)};
            return null;
        }

        internal static bool HasReadySource(Snapshot s,string actor)
        {
            if(!CampfireMeleeProfile.IsSelected(s)||!ActorLifeRules.CanAct(s,actor)
                ||TestOnlyClubAttackPolicy.PhysicalAttackFailure(s,actor)!=null)return false;
            if(s.Creatures.Any(x=>x.ActorId==actor))return Resolve(s,actor,"",HeavyBlow,null,0,out _)==null;
            return s.MeleeWeaponReadiness.Any(x=>x.Kind==WeaponReadinessKind.Held
                &&Resolve(s,actor,x.ItemId,"",CharacterAbility.Strength,1,out _)==null);
        }
        internal static bool CanThreaten(Snapshot s,string actor,string target)
        {
            if(CampfirePoisonProfile.IsSelected(s)&&(!CampfirePoisonProfile.IsLocal(s,actor)||!CampfirePoisonProfile.IsLocal(s,target)))return false;
            if(!HasReadySource(s,actor)||!TestOnlyClubAttackPolicy.CanSee(s,actor,target))return false;
            var a=s.Actors.SingleOrDefault(x=>x.Id==actor);var t=s.Actors.SingleOrDefault(x=>x.Id==target);
            return a!=null&&t!=null&&PlanarCombatGeometry.DistanceFeet(new CombatCell(a.X,a.Y),new CombatCell(t.X,t.Y))<=5;
        }
    }
}
#endif
