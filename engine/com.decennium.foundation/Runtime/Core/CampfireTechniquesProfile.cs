using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>Source-built Warning Shot and Covering Fire. Wire127 appends only an identity
    /// marker; the existing paid ranged attacks, separate recharges and tactical histories own state.</summary>
    public static class CampfireTechniquesProfile
    {
        public const string Prefix="TEST_ONLY.campfire-tactics-v1-";
        public const byte Marker=0xD1;
        public const string OwnerId=CampfireOverwatchProfile.OwnerId;
        public const string WeaponId=CampfireOverwatchProfile.WeaponId;
        public const string AmmoLotId=CampfireOverwatchProfile.AmmoLotId;
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)
            ||CampfireRepositionProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool IsCommand(CommandKind kind)=>kind==CommandKind.WarningShot||kind==CommandKind.CoveringFire;
        private static string Feature(CommandKind kind)=>kind==CommandKind.WarningShot?CharacterFeatureIds.WarningShot:
            kind==CommandKind.CoveringFire?CharacterFeatureIds.CoveringFire:"";
        public static bool Owns(Snapshot s,string actor,CommandKind kind)=>IsSelected(s)&&IsCommand(kind)&&actor==OwnerId
            &&s.CharacterFeatureGrants.Any(g=>g.ActorId==actor&&g.FeatureId==Feature(kind)&&g.ClassName=="Soldier"&&g.ClassLevel==1
                &&g.Origin==CharacterFeatureGrantOrigin.SourceBuildSelection&&CampfireGenesisProfile.ValidGrant(s,g));
        public static IEnumerable<string> InventoryOwners(Snapshot s,Command c)
        {
            bool volley=CampfireCommanderProfile.IsSelected(s)&&c.Kind==CommandKind.SuppressionFire;
            if(!IsSelected(s)||!IsCommand(c.Kind)&&!volley)return Array.Empty<string>();
            var owners=new HashSet<string>(StringComparer.Ordinal){OwnerId};
            var weapon=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==WeaponId);
            if(weapon!=null)owners.Add(weapon.OwnerId);
            // Retried shots can outlive their loaded bolt. Keep the actual finite stock claim,
            // and inspect the current first loaded lot and linked physical carriers as well.
            var lots=new HashSet<string>(StringComparer.Ordinal){AmmoLotId};
            if(weapon!=null)foreach(string loaded in weapon.LoadedBoltLots.Take(volley?3:1))lots.Add(loaded);
            foreach(var lot in s.AmmunitionLots.Where(x=>lots.Contains(x.Id)))owners.Add(lot.OwnerId);
            foreach(var item in s.PortableEquipment.Where(x=>x.Id==WeaponId||lots.Contains(x.Id)||lots.Contains(x.LinkedId))) {
                var current=item;var seen=new HashSet<string>(StringComparer.Ordinal);
                while(current!=null&&seen.Add(current.Id)) {
                    owners.Add(current.OwnerId);
                    current=current.ParentId==""?null:s.PortableEquipment.SingleOrDefault(x=>x.Id==current.ParentId);
                }
            }
            return owners.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        }
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            if(!IsSelected(s)||!IsCommand(c.Kind))return null;
            if(c.Actor!=OwnerId||!Validation.ValidId(c.Target)||c.Ranged==null||c.Ranged.WeaponId!=WeaponId
                ||c.Ranged.AmmoLotId!=""||c.Ranged.Amount!=0||c.X!=0||c.Y!=0||c.Inventory!=null||c.Combat!=null||c.Advancement!=null
                ||c.OverwatchRider!=OverwatchRider.None||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null
                ||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null
                ||c.IntimidatingPresence!=null||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null
                ||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.LayOnHands!=null
                ||c.MercifulSmite!=null||c.SmiteHealing!=null||c.PoisonApply!=null)
                return new NativeCommandConstraintV1("UnexpectedSourceTechniquePayload","engine/com.decennium.foundation/Runtime/Core/CampfireTechniquesProfile.cs",45);
            return null;
        }
        private static void Check(bool valid,string message){if(!valid)throw new ArgumentException(message);}
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            Check(!SelectedFingerprint(s.ContentFingerprint)||selected,"Source techniques require source genesis.");
            if(!selected)return;
            Check(s.TestOnly&&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema&&s.WorldSchedule!=null
                &&Owns(s,OwnerId,CommandKind.WarningShot)&&Owns(s,OwnerId,CommandKind.CoveringFire),"Source techniques lost actual selected grants.");
            var commands=s.Receipts.Select(x=>new {Row=x,Command=reader.Read(x)}).ToArray();
            var uses=commands.Where(x=>IsCommand(x.Command.Kind)).OrderBy(x=>x.Row.Revision).ToArray();
            var attacks=new List<RangedAttackRecord>();
            foreach(var use in uses) {
                var c=use.Command;var attack=s.RangedAttacks.SingleOrDefault(x=>x.Revision==use.Row.Revision);
                Check(PayloadConstraintV1(s,c)==null&&Owns(s,c.Actor,c.Kind)&&attack!=null,"Source technique receipt lost its actual shot.");
                Check(attack.AttackerId==OwnerId&&attack.TargetId==c.Target&&CampfireOverwatchProfile.IsTarget(s,attack.TargetId)
                    &&attack.WeaponId==WeaponId&&attack.AmmunitionLotId==AmmoLotId&&s.Encounter!=null
                    &&c.Ranged.TurnId==s.Encounter.Id+".turn."+attack.TurnOrdinal.ToString(CultureInfo.InvariantCulture)
                    &&s.WorldSchedule.SlotAt(attack.At)==attack.TurnOrdinal
                    &&s.WorldSchedule.Order[attack.TurnOrdinal%s.WorldSchedule.Order.Count]==OwnerId,
                    "Source technique lost its actual owner turn, weapon, ammunition or enemy.");
                var audit=s.TacticalAttackAudits.SingleOrDefault(x=>x.AttackId==attack.Id);
                var damage=attack.Damage.Amendment;bool warning=c.Kind==CommandKind.WarningShot;
                Check(audit!=null&&audit.TechniqueFeatureId==Feature(c.Kind)&&damage!=null&&damage.AttackKind==(warning?"warning":"covering")
                    &&damage.BaseDieSides==10&&!damage.Concealed&&damage.ConcealmentBonus==0,
                    "Source technique lost its actual selected attack identity.");
                if(attack.Attack.Hit) {
                    int dex=s.Characters.Single(x=>x.ActorId==OwnerId).Abilities[1]/2-5;
                    Check(damage.DexterityModifier==(warning?0:dex)&&damage.AmmunitionModifier==2
                        &&(warning?damage.OtherModifier==0:damage.OtherModifier==0||damage.OtherModifier==2),
                        "Source technique damage differs from its actual weapon and Standard projectile.");
                }
                attacks.Add(attack);
            }
            foreach(var audit in s.TacticalAttackAudits.Where(x=>x.TechniqueFeatureId!=""))
                Check(attacks.Any(x=>x.Id==audit.AttackId),"Source technique audit has no actual paid command.");
            foreach(var attack in s.RangedAttacks.Where(x=>x.Damage.Amendment?.AttackKind=="warning"||x.Damage.Amendment?.AttackKind=="covering"))
                Check(attacks.Any(x=>x.Id==attack.Id),"Source technique damage has no actual paid command.");
            var runtime=s.CharacterFeatureRuntime.Single(x=>x.ActorId==OwnerId);
            int count=s.WorldSchedule.Order.Count,index=Array.IndexOf(s.WorldSchedule.Order.ToArray(),OwnerId);
            long processed=s.WorldSchedule.ProcessedSlot;
            long expectedStart=processed<index?-1:index+(processed-index)/count*count;
            Check(index>=0&&runtime.LastRegularStart==expectedStart,"Source technique recharge lost actual owner Starts.");
            foreach(var kind in new[]{CommandKind.WarningShot,CommandKind.CoveringFire}) {
                var paid=uses.Where(x=>x.Command.Kind==kind).Select(x=>attacks.Single(a=>a.Revision==x.Row.Revision)).ToArray();
                for(int i=1;i<paid.Length;i++)Check((long)paid[i].TurnOrdinal-paid[i-1].TurnOrdinal>=2L*count,
                    "Source technique was paid before its independent Recharge2 elapsed.");
                int remaining=paid.Length==0?0:(int)Math.Max(0L,2-(runtime.LastRegularStart-(long)paid.Last().TurnOrdinal)/count);
                Check((kind==CommandKind.WarningShot?runtime.WarningShotRechargeRemaining:runtime.CoveringFireRechargeRemaining)==remaining,
                    "Source technique recharge differs from actual paid attacks and owner Starts.");
            }
            // Every native attack captures all eligible active Warning/Covering effects exactly
            // once. Historical deadlines and resolutions decide presence, not current target life.
            bool Ally(string first,string second)=>first==second||s.TacticalAllies.Any(x=>x.Includes(first)&&x.Other(first)==second);
            var allAttacks=s.RangedAttacks.Select(x=>new {x.Id,x.Revision,x.AttackerId,x.TargetId,x.At})
                .Concat(s.MeleeAttacks.Select(x=>new {x.Id,x.Revision,x.AttackerId,x.TargetId,x.At}));
            foreach(var attack in allAttacks) {
                var expected=s.SoldierTacticalEffects.Where(e=>e.TargetActorId==attack.AttackerId&&e.AppliedRevision<attack.Revision
                    &&(e.Status==SoldierTacticalEffectStatus.Active||e.ResolvedRevision>=attack.Revision)
                    &&attack.At<s.WorldSchedule.Start(e.ExpiryPhase==SoldierTacticalEffectPhase.End?checked(e.ExpirySlot+1):e.ExpirySlot)
                    &&(e.Kind==SoldierTacticalEffectKind.WarningShot||attack.TargetId!=e.SourceActorId&&Ally(e.SourceActorId,attack.TargetId)))
                    .Select(e=>e.Id).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
                var audit=s.TacticalAttackAudits.Single(x=>x.AttackId==attack.Id);
                var actual=audit.ConsumedEffectIds.Where(id=>s.SoldierTacticalEffects.Any(e=>e.Id==id)).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
                Check(expected.SequenceEqual(actual),"Source technique consumer lost its actual eligible effect capture.");
            }
        }
    }
}
