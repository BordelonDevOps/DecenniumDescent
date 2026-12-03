#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    /// <summary>Owner amendment SOLDIER_SNIPER_SHOT_V1; no historical source is reinterpreted.</summary>
    public static class SoldierSniperShotRules
    {
        public const string FeatureId="soldier.base.sniper-shot";
        public const string Standard="ammunition.bolt.standard.v1";
        public const string Bleed="ammunition.bolt.bleed.v1";
        public const string Crush="ammunition.bolt.crush.v1";

        public static long Bonus(long initial)
        {
            if(initial<0)throw new ArgumentOutOfRangeException(nameof(initial));
            return checked(initial/20*3+initial%20*3/20);
        }
        public static IReadOnlyDictionary<string,long> ApplyConcealment(IEnumerable<KeyValuePair<string,long>> components)
        {
            if(components==null)throw new ArgumentNullException(nameof(components));
            var amounts=new SortedDictionary<string,long>(StringComparer.Ordinal);
            foreach(var x in components) {
                if(!Validation.ValidId(x.Key)||x.Value<0)throw new ArgumentException("Invalid initial typed damage.");
                amounts.TryGetValue(x.Key,out long prior);amounts[x.Key]=checked(prior+x.Value);
            }
            long total=0,allocated=0;
            foreach(var value in amounts.Values){total=checked(total+value);allocated=checked(allocated+Bonus(value));}
            long remainder=checked(Bonus(total)-allocated);
            var priority=amounts.OrderByDescending(x=>x.Value%20*3%20).ThenBy(x=>x.Key,StringComparer.Ordinal).Select(x=>x.Key).ToArray();
            var result=new SortedDictionary<string,long>(StringComparer.Ordinal);
            foreach(var x in amounts)result[x.Key]=checked(x.Value+Bonus(x.Value));
            for(long i=0;i<remainder;i++)result[priority[i]]=checked(result[priority[i]]+1);
            // Also reject a representable collection whose aggregate attack is unrepresentable.
            checked { _=total+Bonus(total); }
            return new System.Collections.ObjectModel.ReadOnlyDictionary<string,long>(result);
        }
        public static int AmmunitionModifier(string profile,bool actualPlate)
            =>profile==Standard?2:profile==Bleed?3:profile==Crush?(actualPlate?5:0)
                :profile=="ammunition.crossbow-bolts-20"?0:throw new ArgumentException("Unsupported projectile profile.");
        internal static bool Owns(Snapshot s,string actor)=>SoldierSniperContent.IsEnabled(s)
            &&s.Characters.Any(x=>x.ActorId==actor&&x.Levels.Any(l=>l.ClassName=="Soldier"))
            &&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor&&x.FeatureId==FeatureId&&x.ClassName=="Soldier"
                &&x.ClassLevel==1&&(x.Origin==CharacterFeatureGrantOrigin.AutomaticClassFeature
                    ||x.Origin==CharacterFeatureGrantOrigin.SourceBuildAutomatic&&CampfireGenesisProfile.ValidGrant(s,x)));
        internal static bool WearsPlate(Snapshot s,string actor)=>s.PortableEquipment.Any(x=>x.CustodianId==actor
            &&x.Placement==PortablePlacement.Worn&&x.ParentId==""&&x.ProfileId=="armor-and-shields.plate");
    }

    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool soldierSniperShotEnabled;
        private string sniperInitialAmmunition;
        private int sniperInitialQuantity;

        /// <summary>New authored content version. Quantities are explicit genesis inventory, not purchase receipts.
        /// The normal Soldier package remains twenty; Campfire's separately authorized allocation is thirty.</summary>
        public TestOnlySharedWorldPolicy EnableSoldierSniperShotV1(string ammunitionProfile=SoldierSniperShotRules.Standard,int quantity=20)
        {
            if(initializationStarted||soldierSniperShotEnabled||soldierCharacterBuild==null||rangedCombat==null
                ||characterAdvancement==null||overwatchFoundation==null)
                throw new InvalidOperationException("Sniper Shot requires a fresh source-built Soldier content profile.");
            if(!AmmunitionLotRecord.IsVersionedBoltProfile(ammunitionProfile)||quantity<1||quantity>1000)
                throw new ArgumentException("Invalid authored projectile allocation.");
            soldierSniperShotEnabled=true;ammunitionBleedEnabled=true;
            sniperInitialAmmunition=ammunitionProfile;sniperInitialQuantity=quantity;
            ContentFingerprint=SoldierSniperContent.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|SOLDIER_SNIPER_SHOT_V1|"+ammunitionProfile+"|"+quantity.ToString(CultureInfo.InvariantCulture));
            return this;
        }
        private void InitializeSoldierSniperShot(Snapshot s)
        {
            if(!soldierSniperShotEnabled)return;
            foreach(var character in s.Characters.Where(x=>x.Levels.Any(l=>l.ClassName=="Soldier")))
                s.CharacterFeatureGrants=s.CharacterFeatureGrants.Concat(new[]{new CharacterFeatureGrantRecord(character.ActorId,
                    SoldierSniperShotRules.FeatureId,"Soldier",1,"",0,CharacterFeatureGrantOrigin.AutomaticClassFeature)}).ToArray();
            s.AmmunitionLots=s.AmmunitionLots.Select(x=>x.Id==RepeatingCrossbowFixture.AmmunitionId
                ?new AmmunitionLotRecord(x.Id,sniperInitialAmmunition,x.OwnerId,x.CustodianId,sniperInitialQuantity,sniperInitialQuantity,x.Accessible):x).ToArray();
        }
        private NativeCommandConstraintV1 SniperConstraint(Snapshot s,Command c)
        {
            if(c.Kind!=CommandKind.SniperShot)return null;
            if(!soldierSniperShotEnabled||!SoldierSniperShotRules.Owns(s,c.Actor))
                return new NativeCommandConstraintV1("SniperShotNotOwned","engine/com.decennium.foundation/Laboratory/Model/SoldierSniperShot.cs",87);
            if(!CharacterAdvancementRules.BonusActionAvailable(s,c.Actor))
                return new NativeCommandConstraintV1("BonusActionAlreadySpent","engine/com.decennium.foundation/Laboratory/Model/SoldierSniperShot.cs",89);
            if(!Permissions(s,c.Actor).BonusAction)
                return new NativeCommandConstraintV1("ConditionPreventsBonusAction","engine/com.decennium.foundation/Laboratory/Model/SoldierSniperShot.cs",91);
            return null;
        }
        private int ProjectileModifier(Snapshot s,string lot,string target)
            =>SoldierSniperContent.IsEnabled(s)?SoldierSniperShotRules.AmmunitionModifier(
                s.AmmunitionLots.Single(x=>x.Id==lot).ProfileId,SoldierSniperShotRules.WearsPlate(s,target)):0;
        private string ProjectileHitCapacity(Snapshot s,string lot,string target)
            =>SoldierSniperContent.IsEnabled(s)&&s.AmmunitionLots.Single(x=>x.Id==lot).ProfileId==SoldierSniperShotRules.Bleed
                ?AssessAmmunitionBleedApplication(s,target):null;
        private static void RecordProjectileFiringEvidence(Snapshot s,Command c)
        {
            if(!SoldierSniperContent.IsEnabled(s)||!ObservationRules.Enabled(s))return;
            // This is the firing-time candidate, before damage or condition changes. Keep
            // disclosure adjacent to the exact sight check: DiscloseLocation reads the
            // current position and Invisible episode, so neither may change in between.
            var shooterPosition=ObservationGeometry.Position(s,c.Actor);
            var firedAt=s.RuleClock;long revision=checked(s.Revision+1);
            var observers=s.Actors.Where(x=>x.Id!=c.Actor).OrderBy(x=>x.Id,StringComparer.Ordinal)
                .Select(x=>new { x.Id, Position=ObservationGeometry.Position(s,x.Id) })
                .Where(x=>ObservationRules.DirectSightAt(s,x.Id,c.Actor,x.Position,shooterPosition)).ToArray();
            foreach(var observer in observers)
                ObservationRules.DiscloseLocation(s,observer.Id,c.Actor,ObservationEvidenceKind.AttackEvidence,firedAt,revision);
            // DirectSightAt deliberately ignores Hidden. This bounded visual evidence
            // path supplies no hearing/projectile-trail or genuine hidden-attacker producer.
        }
        private void SettleProjectileHit(Snapshot s,Command c,string lot,string target,string attackId,bool hit)
        {
            if(!SoldierSniperContent.IsEnabled(s))return;
            if(hit&&!s.Lives.Single(x=>x.ActorId==target).Dead
                &&s.AmmunitionLots.Single(x=>x.Id==lot).ProfileId==SoldierSniperShotRules.Bleed)
                ApplyAmmunitionBleedAfterHit(s,c,target,attackId);
        }
    }
}
#endif
