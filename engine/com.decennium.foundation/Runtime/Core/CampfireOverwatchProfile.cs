using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation
{
    /// <summary>Source-built movement Overwatch. The existing domain records remain authoritative;
    /// wire126 adds a profile marker, not a second copy of their histories.</summary>
    public static class CampfireOverwatchProfile
    {
        public const string Prefix="TEST_ONLY.campfire-watch-v1-";
        public const byte Marker=0xD0;
        public const string FeatureId="soldier.engine.overwatch";
        public const string OwnerId="camp.party.soldier",WeaponId="camp.party.soldier.crossbow",AmmoLotId="camp.party.soldier.standard-bolts";
        public const string BleedProfileId="soldier.overwatch.bleed",BleedSourceId="soldier.overwatch";
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireTechniquesProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool Owns(Snapshot s,string actor)=>IsSelected(s)&&actor==OwnerId&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
            &&x.FeatureId==FeatureId&&x.ClassName=="Soldier"&&x.ClassLevel==1
            &&x.Origin==CharacterFeatureGrantOrigin.SourceBuildAutomatic&&CampfireGenesisProfile.ValidGrant(s,x));
        public static bool IsTarget(Snapshot s,string target)=>IsSelected(s)&&s.CampfireGenesis.Creatures.Any(x=>x.ActorId==target)
            &&s.Creatures.Any(x=>x.ActorId==target)&&s.Actors.Any(x=>x.Id==target);
        public static bool IsCommand(CommandKind kind)=>kind==CommandKind.DesignateOverwatch||kind==CommandKind.RespondOverwatch||kind==CommandKind.ResolveOverwatchRider;
        private static Command Receipt(Snapshot s,long revision)=>s.Receipts.Where(x=>x.Revision==revision).Select(CommandHistory.Read).SingleOrDefault();
        private static void Check(bool valid,string message){if(!valid)throw new ArgumentException(message);}
        private static string ChoiceId(string offer,string attack)
        {
            using(var sha=SHA256.Create())return "overwatch."+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes("choice|"+offer+"|"+attack)).Take(16)
                .Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
        }
        // Older interval records are compacted. The actual shot and response receipts remain,
        // so an old rider response can still be joined without inventing a replacement offer.
        private static RangedAttackRecord RiderAttack(Snapshot s,string choiceId)
            =>s.RangedAttacks.Where(x=>x.Damage.Amendment?.AttackKind=="overwatch"&&x.Attack.Hit).SingleOrDefault(x=>{
                var response=Receipt(s,x.Revision);
                return response?.Kind==CommandKind.RespondOverwatch&&response.Combat?.Choice==true&&ChoiceId(response.Target,x.Id)==choiceId;
            });
        public static IEnumerable<string> InventoryOwners(Snapshot s,Command c)
        {
            if(!IsSelected(s)||!IsCommand(c.Kind))return Array.Empty<string>();
            // Source126 has exactly one issued weapon and one admitted ammunition lot. These
            // are current physical owners, including when the original offer was compacted.
            var weapon=s.RepeatingCrossbows.SingleOrDefault(x=>x.Id==WeaponId);
            var physical=s.PortableEquipment.SingleOrDefault(x=>x.Id==WeaponId);
            var ammunition=s.AmmunitionLots.SingleOrDefault(x=>x.Id==AmmoLotId);
            return new[]{OwnerId,weapon?.OwnerId,physical?.OwnerId,ammunition?.OwnerId}.Where(x=>x!=null).Distinct(StringComparer.Ordinal).ToArray();
        }
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            if(!IsSelected(s)||!IsCommand(c.Kind))return null;
            bool response=c.Kind==CommandKind.RespondOverwatch,rider=c.Kind==CommandKind.ResolveOverwatchRider;
            if(c.Actor!=OwnerId||!Validation.ValidId(c.Target)||response!=(c.Combat!=null)||rider!=(c.OverwatchRider!=OverwatchRider.None)
                ||(response||rider)&&(c.X!=0||c.Y!=0)||c.Inventory!=null||c.Advancement!=null||c.Ranged!=null
                ||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null||c.HarvestSelection!=null
                ||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null||c.IntimidatingPresence!=null
                ||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null||c.DivineInvocation!=null
                ||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.LayOnHands!=null||c.MercifulSmite!=null||c.SmiteHealing!=null||c.PoisonApply!=null)
                return new NativeCommandConstraintV1("UnexpectedSourceOverwatchPayload","engine/com.decennium.foundation/Runtime/Core/CampfireOverwatchProfile.cs",49);
            return null;
        }
        public static bool ValidAuraCause(Snapshot s,SourceAuraOfFaithSaveRecord save)
        {
            if(!IsSelected(s)||save==null)return false;
            if(save.Consumer==AuraSaveConsumer.Push) {
                var command=Receipt(s,save.Revision);
                var attack=command==null?null:RiderAttack(s,command.Target);
                if(command?.Id!=save.CauseId||command.Kind!=CommandKind.ResolveOverwatchRider||command.Actor!=OwnerId
                    ||command.OverwatchRider!=OverwatchRider.Push||attack==null||attack.TargetId!=save.Qualification.TargetId)return false;
                var choice=s.OverwatchRiderChoices.SingleOrDefault(x=>x.Id==command.Target);
                return choice==null||choice.Choice==OverwatchRider.Push&&choice.ResolvedRevision==save.Revision&&choice.TargetId==save.Qualification.TargetId
                    &&choice.SaveNatural==save.Natural&&choice.SaveModifier==save.Modifier&&choice.SaveDc==save.Dc&&choice.SaveTotal==save.Total
                    &&choice.SaveSucceeded==save.Success&&choice.RandomBefore==save.RandomBefore&&choice.RandomAfter==save.RandomAfter
                    &&choice.RandomWordsConsumed==save.WordsConsumed;
            }
            if(save.Consumer!=AuraSaveConsumer.Wound)return false;
            var tick=s.PeriodicRiderEvents.SingleOrDefault(x=>x.EventId==save.CauseId&&x.Kind==PeriodicRiderEventKind.Tick
                &&x.Outcome==PeriodicRiderOutcome.Damage&&x.Revision==save.Revision&&x.At==save.At&&x.TargetId==save.Qualification.TargetId);
            return tick!=null&&tick.SourceId==BleedSourceId&&s.PeriodicRiders.Any(x=>x.Id==tick.RiderId&&x.ProfileId==BleedProfileId
                &&x.SourceId==BleedSourceId&&x.OwnerId==OwnerId&&x.TargetId==tick.TargetId);
        }
        // The existing MoveId wire field identifies the source occurrence.
        // Movement keeps the exact native move ID. The coordinated profile
        // also admits a unique attack completion or enemy disclosure.
        public static string EventReference(bool attack,long revision)
            =>(attack?"watch.attack.":"watch.reveal.")+revision.ToString(CultureInfo.InvariantCulture);

        internal static bool ValidCoordinatedSource(Snapshot s,OverwatchOfferRecord offer)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||offer.OwnerId!=OwnerId
                ||offer.CreatedRevision<=offer.SourceAppliedRevision||!IsTarget(s,offer.TargetId))return false;
            long revision=offer.CreatedRevision;
            if(offer.MoveId==EventReference(true,revision))
                return s.MeleeAttacks.Any(x=>x.ResolvedRevision==revision&&x.AttackerId==offer.TargetId
                        &&CampfireApproachProfile.Party.Contains(x.TargetId))
                    ||s.RangedAttacks.Any(x=>x.Revision==revision&&x.AttackerId==offer.TargetId
                        &&CampfireApproachProfile.Party.Contains(x.TargetId));
            if(offer.MoveId!=EventReference(false,revision))return false;
            var cause=Receipt(s,revision);
            // Strict replay recomputes the transition using the pre-event
            // observer state, independent of any later position or sight.
            return cause?.Actor==offer.TargetId&&cause.Kind!=CommandKind.EndRegularTurn
                &&cause.Kind!=CommandKind.SelectCombatStance;
        }

        internal static bool PaidFirstInterval(Snapshot s,string actor,int start)
        {
            if(!CampfireCoordinatedProfile.IsSelected(s)||actor!=OwnerId||s.SourceApproach?.Entry==null)return false;
            var entry=s.SourceApproach.Entry;
            return entry.Actors.Any(x=>x.ActorId==actor&&x.FirstTurnOrdinal==start&&!x.BonusActionAvailable)
                &&s.OverwatchDesignations.Any(z=>z.OwnerId==actor&&z.LastRegularStart==start&&z.CreatedRevision==entry.Revision);
        }

        private static bool PreparedZone(Snapshot s,OverwatchDesignationRecord zone)
        {
            if(!PaidFirstInterval(s,zone.OwnerId,zone.LastRegularStart)||zone.CreatedRevision!=s.SourceApproach.Entry.Revision)
                return false;
            var row=s.Receipts.LastOrDefault(x=>x.Revision<zone.CreatedRevision
                &&CampfireCoordinatedProfile.Watch(CampfireCoordinatedProfile.ReceiptKind(x)));
            if(row==null)return false;
            var plan=CommandHistory.Read(row);
            return plan.Kind==CommandKind.PrepareOverwatch&&plan.Actor==OwnerId
                &&plan.X==zone.X0&&plan.Y==zone.Y0&&zone.Id=="overwatch.prepared."+row.Revision.ToString(CultureInfo.InvariantCulture)
                &&!s.Receipts.Any(x=>x.Revision>row.Revision&&x.Revision<zone.CreatedRevision
                    &&CampfireCoordinatedProfile.ReceiptKind(x)==CommandKind.BeginWorldStep&&CommandHistory.Read(x).Actor==OwnerId);
        }

        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            Check(!SelectedFingerprint(s.ContentFingerprint)||selected,"Source Overwatch requires source genesis.");
            if(!selected)return;
            Check(s.TestOnly&&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema&&Owns(s,OwnerId)&&s.SourcePoison!=null
                &&s.CampfireGenesis.Sources.Any(x=>x.Id=="soldier"&&x.Revision=="46a4d52728ee6956f0bebcb5d2103ffd5bc67ba4"
                    &&x.Sha256=="d9790b1d7a60afd9aca16dad0408b73e7e053a7f40492a73b5c314ef0d1fa91d"),"Source Overwatch lost actual Soldier grant or source.");
            string profile=CampfireTenShotProfile.IsSelected(s)?CampfireTenShotProfile.WeaponProfileId:"new.repeating-heavy-crossbow";
            Check(s.RepeatingCrossbows.Count(x=>x.Id==WeaponId&&x.ProfileId==profile)==1
                &&s.AmmunitionLots.Count(x=>x.Id==AmmoLotId&&x.ProfileId=="ammunition.bolt.standard.v1"&&x.OriginalQuantity==30)==1
                &&s.OverwatchIntervals.All(x=>x.ActorId==OwnerId),"Source Overwatch lost actual weapon, stock or interval owner.");
            foreach(var zone in s.OverwatchDesignations) {
                if(PreparedZone(s,zone))continue;
                var command=Receipt(s,zone.CreatedRevision);
                Check(zone.OwnerId==OwnerId&&command?.Kind==CommandKind.DesignateOverwatch&&command.Actor==OwnerId
                    &&command.X==zone.X0&&command.Y==zone.Y0,"Source Overwatch zone lost actual paid designation.");
            }
            foreach(var offer in s.OverwatchOffers) {
                Check(offer.OwnerId==OwnerId&&IsTarget(s,offer.TargetId),"Source Overwatch offer lost actual owner or target.");
                if(offer.Status==OverwatchOfferStatus.Accepted||offer.Status==OverwatchOfferStatus.Declined) {
                    var command=Receipt(s,offer.ResolvedRevision);
                    Check(command?.Kind==CommandKind.RespondOverwatch&&command.Actor==OwnerId&&command.Target==offer.Id
                        &&command.Combat?.Choice==(offer.Status==OverwatchOfferStatus.Accepted),"Source Overwatch occurrence lost its response receipt.");
                }
                if(offer.Status==OverwatchOfferStatus.Accepted)Check(s.RangedAttacks.Any(x=>x.Id==offer.AttackId&&x.Revision==offer.ResolvedRevision
                    &&x.AttackerId==OwnerId&&x.TargetId==offer.TargetId&&x.Damage.Amendment?.AttackKind=="overwatch"),"Source Overwatch offer lost its actual shot.");
            }
            foreach(var interval in s.OverwatchIntervals) {
                var zones=s.OverwatchDesignations.Where(x=>x.LastRegularStart==interval.LastRegularStart).Select(x=>x.Id).ToArray();
                var uses=s.OverwatchOffers.Where(x=>zones.Contains(x.DesignationId)&&(x.Status==OverwatchOfferStatus.Accepted||x.Status==OverwatchOfferStatus.Declined)).ToArray();
                Check(uses.Length<=1&&(interval.ShotStatus==OverwatchShotStatus.Available?uses.Length==0:uses.Length==1
                    &&(interval.ShotStatus==OverwatchShotStatus.Spent)==(uses[0].Status==OverwatchOfferStatus.Accepted)),"Source Overwatch interval expenditure differs from its actual response.");
            }
            foreach(var attack in s.RangedAttacks.Where(x=>x.Damage.Amendment?.AttackKind=="overwatch")) {
                var command=Receipt(s,attack.Revision);
                Check(command?.Kind==CommandKind.RespondOverwatch&&command.Actor==OwnerId&&command.Combat?.Choice==true
                    &&attack.AttackerId==OwnerId&&IsTarget(s,attack.TargetId)&&attack.WeaponId==WeaponId&&attack.AmmunitionLotId==AmmoLotId
                    &&attack.Damage.Dice.Count==(attack.Attack.Hit?(attack.Attack.Critical?2:1):0)&&attack.Damage.Dice.All(x=>x>=1&&x<=8),
                    "Source Overwatch shot lost its actual paid response, weapon, target or d8 dice.");
            }
            foreach(var choice in s.OverwatchRiderChoices) {
                Check(choice.OwnerId==OwnerId&&IsTarget(s,choice.TargetId)&&s.RangedAttacks.Any(x=>x.Id==choice.AttackId&&x.Attack.Hit
                    &&x.TargetId==choice.TargetId&&x.Damage.Amendment?.AttackKind=="overwatch"),"Source Overwatch rider lost its actual hit.");
                if(choice.Status!=OverwatchRiderChoiceStatus.Pending) {
                    var election=s.Receipts.Select(x=>new { Row=x,Command=reader.Read(x) }).SingleOrDefault(x=>x.Command.Kind==CommandKind.ResolveOverwatchRider&&x.Command.Target==choice.Id);
                    Check(election!=null&&election.Command.Actor==OwnerId&&election.Command.OverwatchRider==choice.Choice
                        &&(choice.Status==OverwatchRiderChoiceStatus.Expired?election.Row.Revision<=choice.ResolvedRevision:election.Row.Revision==choice.ResolvedRevision),
                        "Source Overwatch rider lost its actual election.");
                }
            }
            foreach(var row in s.Receipts) {
                var command=reader.Read(row);
                if(!IsCommand(command.Kind))continue;
                Check(PayloadConstraintV1(s,command)==null,"Source Overwatch history has an invalid payload.");
                if(command.Kind==CommandKind.ResolveOverwatchRider) {
                    var attack=RiderAttack(s,command.Target);
                    Check(attack!=null&&attack.Revision<row.Revision,"Source Overwatch rider receipt lost its preceding actual hit.");
                    if(command.OverwatchRider==OverwatchRider.Push)Check(s.SourceAuraSaves.Count(x=>x.Consumer==AuraSaveConsumer.Push
                        &&x.CauseId==command.Id&&x.Revision==row.Revision&&ValidAuraCause(s,x))==1,"Source Overwatch Push lost actual source save qualification.");
                }
            }
            foreach(var rider in s.PeriodicRiders.Where(x=>x.ProfileId==BleedProfileId)) {
                var origin=s.PeriodicRiderEvents.SingleOrDefault(x=>x.EventId==rider.OriginEventId&&x.Kind==PeriodicRiderEventKind.Applied);
                var command=origin==null?null:Receipt(s,origin.Revision);
                var attack=command==null?null:RiderAttack(s,command.Target);
                Check(rider.OwnerId==OwnerId&&IsTarget(s,rider.TargetId)&&rider.SourceId==BleedSourceId&&rider.FamilyId=="family.bleeding"
                    &&rider.DamageType=="piercing"&&rider.RemainingTicks<=1&&origin?.RiderId==rider.Id&&origin.TargetId==rider.TargetId
                    &&command?.Kind==CommandKind.ResolveOverwatchRider&&command.OverwatchRider==OverwatchRider.Bleed
                    &&attack?.TargetId==rider.TargetId,"Source Overwatch Bleed lost actual rider election and hit.");
            }
            Check(s.SourceAuraSaves.Where(x=>x.Consumer==AuraSaveConsumer.Push).All(x=>ValidAuraCause(s,x)),"Source Overwatch Push has an unrelated save cause.");
        }
    }
}
