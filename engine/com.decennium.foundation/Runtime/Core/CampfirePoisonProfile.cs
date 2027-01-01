using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public static partial class CampfirePoisonProfile
    {
        public const string Prefix="TEST_ONLY.campfire-poison-v1-";
        public const byte Marker=0xCF;
        public const string OwnerId="camp.party.thief",SiteId="camp.preparation.secured-site",SuppliesFactId="camp.party.thief.ordinary-poison-supplies";
        public const string KitId="camp.party.thief.poisoner-s-kit.1",ClockPrincipal="camp.preparation-clock";
        public const int WatchSeconds=28800,BeneficialCadenceSeconds=86400;
        public const int MaxRestAttempts=8,MaxAttempts=MaxRestAttempts,MaxCoatings=3,MaxAttackAttempts=6,MaxSaves=6,MaxApplications=6,MaxConsumptions=32,MaxCriticalHealing=3,MaxTicks=12;
        public static IReadOnlyList<string> Recipes { get; }=Array.AsReadOnly(new[]{"poison.bloodleech","poison.crippler","poison.venombite"});
        public static IReadOnlyList<string> VialIds { get; }=Array.AsReadOnly(new[]{"camp.party.thief.glass-vial.1","camp.party.thief.glass-vial.2","camp.party.thief.glass-vial.3"});
        public static bool SelectedFingerprint(string value)=>value!=null&&value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireOverwatchProfile.SelectedFingerprint(value);
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool IsPreparedRecipe(string id)=>Recipes.Contains(id,StringComparer.Ordinal);
        public static bool Owns(Snapshot s,string actor)=>IsSelected(s)&&actor==OwnerId&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
            &&x.FeatureId=="thief.engine.poisoncraft"&&x.Origin==CharacterFeatureGrantOrigin.SourceBuildAutomatic&&CampfireGenesisProfile.ValidGrant(s,x))
            &&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor&&x.FeatureId=="thief.base.apply-poison"&&CampfireGenesisProfile.ValidGrant(s,x));
        public static bool ClaimsItem(Snapshot s,string itemId)=>IsSelected(s)&&s.SourcePoison?.Active!=null
            &&(s.SourcePoison.Active.KitId==itemId||s.SourcePoison.Active.VialIds.Contains(itemId,StringComparer.Ordinal));
        public static bool HasPendingClaim(Snapshot s,string itemId)=>ClaimsItem(s,itemId);
        public static RuleQuantity ContentMass(Snapshot s,string vialId)=>IsSelected(s)&&s.SourcePoison!=null
            ?RuleQuantity.Sum(s.SourcePoison.Doses.Where(x=>x.VialId==vialId&&!s.SourcePoison.Coatings.Any(c=>c.DoseId==x.Id)).Select(x=>x.MassPounds)):default;
        public static bool IsLocal(Snapshot s,string actorId)=>CampfireApproachProfile.IsSelected(s)?CampfireApproachProfile.IsLocal(s,actorId):!IsSelected(s)||s.SourcePoison?.EnemiesLocal==true||CampfireGenesisProfile.Character(s,actorId)!=null;
        public static bool RestOccupancy(Snapshot s,WorkerInterval interval)=>IsSelected(s)&&s.SourcePoison!=null
            &&s.SourcePoison.Attempts.Any(x=>x.WorkerIntervalId==interval.Id&&x.Id==interval.JobId&&x.ActorId==interval.WorkerId);
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            bool begin=c.Kind==CommandKind.BeginPoisonPreparation,stop=c.Kind==CommandKind.InterruptPoisonPreparation,apply=c.Kind==CommandKind.ApplyPreparedPoison;
            const string file="engine/com.decennium.foundation/Runtime/Core/CampfirePoisonProfile.cs";
            if(!begin&&!stop&&!apply&&c.PoisonApply==null)return null;
            if(!IsSelected(s)||apply!=(c.PoisonApply!=null)||!begin&&!stop&&!apply||c.Actor!=OwnerId||!Validation.ValidId(c.Target)
                ||begin&&c.Target!=SiteId||c.X!=0||c.Y!=0||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null
                ||c.OverwatchRider!=OverwatchRider.None||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null
                ||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null
                ||c.IntimidatingPresence!=null||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null
                ||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.LayOnHands!=null||c.MercifulSmite!=null||c.SmiteHealing!=null)
                return new NativeCommandConstraintV1("UnexpectedSourcePoisonPayload",file,36);
            return null;
        }
        private static Command Receipt(Snapshot s,string id,long revision)
        {var row=s.Receipts.SingleOrDefault(x=>x.Id==id&&x.Revision==revision);return row==null?null:CommandHistory.Read(row);}
        private static void Check(bool valid,string message){if(!valid)throw new ArgumentException(message);}
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            Check((s.SourcePoison!=null)==selected&&(!SelectedFingerprint(s.ContentFingerprint)||selected),"Source poison envelope mismatch.");
            if(!selected)return;
            bool approach=CampfireApproachProfile.IsSelected(s);
            var record=s.SourcePoison;var source=s.CampfireGenesis.Sources.SingleOrDefault(x=>x.Id==record.SourceBindingId);
            var character=s.Characters.SingleOrDefault(x=>x.ActorId==record.OwnerId);
            Check(s.TestOnly&&s.SchemaVersion==Snapshot.SharedCharacterAdvancementSchema&&Owns(s,record.OwnerId)
                &&record.OwnerId==OwnerId&&record.SourceBindingId=="thief"&&source?.Revision==record.SourceRevision
                &&character!=null&&character.Levels.Count(x=>x.ClassName=="Thief")==4&&character.Abilities[(int)CharacterAbility.Dexterity]==18
                &&s.WorldSchedule!=null&&(s.WorldSchedule.Origin==default(RuleTime)||approach&&s.SourceApproach?.Entry?.PriorEpoch.Origin==default(RuleTime))&&s.WorldSchedule.Order.Count==10,
                "Source poison requires actual Thief4 source genesis and unchanged calendar.");
            Check(Recipes.All(recipe=>s.CampfireGenesis.Allocations.Any(x=>x.ActorId==OwnerId&&x.Kind=="KnownPoisonFormula"&&x.ProfileId==recipe&&x.Quantity==new RuleQuantity(1)))
                &&s.CampfireGenesis.Allocations.Any(x=>x.ActorId==OwnerId&&x.Kind=="PreparationCapacity"&&x.ProfileId=="prepared-poison-doses"&&x.Quantity==new RuleQuantity(3)),
                "Poison stock lost actual known formulas or capacity.");
            long previousEnd=0;bool closed=false;
            foreach(var attempt in record.Attempts) {
                var begin=Receipt(s,attempt.Id,attempt.Revision);var occupancy=s.Work.WorkerIntervals.SingleOrDefault(x=>x.Id==attempt.WorkerIntervalId);
                Check(!closed&&(!approach||s.SourceApproach.BeginRevision==0||attempt.Revision<s.SourceApproach.BeginRevision)&&attempt.Revision>previousEnd&&attempt.Revision<=s.Revision&&attempt.ActorId==OwnerId&&attempt.SiteId==SiteId&&attempt.KitId==KitId
                    &&attempt.VialIds.SequenceEqual(VialIds)&&attempt.SuppliesFactId==SuppliesFactId&&attempt.FoodLotId==OwnerId+".rations-1-day.1.food"
                    &&attempt.WaterLotId==OwnerId+".waterskin.1.water"&&attempt.FoodAvailable==new RuleQuantity(10)&&attempt.WaterAvailable==new RuleQuantity(4)
                    &&begin?.Kind==CommandKind.BeginPoisonPreparation&&begin.Actor==OwnerId&&begin.Target==SiteId&&PayloadConstraintV1(s,begin)==null,
                    "Rest preparation lost its actual initial Watch, assets or request.");
                if(attempt.Status==RestIntervalStatus.Active) {
                    Check(s.RuleClock<attempt.ScheduledEnd&&record.EntryCommandId==""&&(!approach||s.SourceApproach.Phase==CampfireApproachPhase.SecuredPreparation)&&occupancy!=null&&occupancy.Start==default(RuleTime)&&occupancy.End==attempt.ScheduledEnd,
                        "Active preparation lost actual full worker occupation.");closed=true;
                } else {
                    var end=Receipt(s,attempt.EndCommandId,attempt.EndRevision);
                    Check(attempt.EndRevision<=s.Revision&&attempt.EndedAt<=s.RuleClock&&end!=null
                        &&(end.Kind==CommandKind.AdvanceClock||end.Kind==CommandKind.InterruptPoisonPreparation&&end.Target==attempt.Id),"Rest completion/interruption lost its actual command.");
                    if(attempt.EndedAt==default(RuleTime))Check(occupancy==null,"Zero-elapsed cancellation retained a worker claim.");
                    else Check(occupancy!=null&&occupancy.Start==default(RuleTime)&&occupancy.End==attempt.EndedAt,"Interrupted rest lost actual elapsed occupation.");
                    if(attempt.Status==RestIntervalStatus.Completed)Check(end.Kind==CommandKind.AdvanceClock,"Preparation completion needs actual clock advancement.");
                    closed=attempt.Status==RestIntervalStatus.Completed||attempt.EndedAt>default(RuleTime);previousEnd=attempt.EndRevision;
                }
                if(occupancy!=null)Check(occupancy.JobId==attempt.Id&&occupancy.WorkerId==OwnerId,"Rest worker identity differs.");
                Check(new[]{attempt.KitId}.Concat(attempt.VialIds).All(id=>s.PortableEquipment.Any(x=>x.Id==id)
                    &&s.CampfireGenesis.Allocations.Any(x=>x.Kind=="PhysicalItem"&&x.ActorId==OwnerId&&x.ParentId==id)),"Preparation physical claim has no actual issued asset.");
            }
            if(CampfireInfiltrationProfile.IsSelected(s)) {
                CampfireInfiltrationProfile.ValidateIssuedStock(s);
            } else {
                var completed=record.Attempts.SingleOrDefault(x=>x.Status==RestIntervalStatus.Completed);
                Check(record.Doses.Count==(completed==null?0:3),"Prepared stock requires exactly one completed rest and three contents.");
                Check(record.Doses.Select(x=>x.RecipeId).Distinct(StringComparer.Ordinal).Count()==record.Doses.Count
                    &&record.Doses.Select(x=>x.VialId).Distinct(StringComparer.Ordinal).Count()==record.Doses.Count,"Duplicate selected recipe or filled vial.");
                foreach(var dose in record.Doses)Check(!dose.IsIssued&&dose.ActorId==OwnerId&&dose.AttemptId==completed.Id&&dose.KitId==KitId&&dose.SuppliesFactId==SuppliesFactId
                    &&dose.CreatedCommandId==completed.EndCommandId&&dose.Revision==completed.EndRevision&&dose.At==completed.EndedAt
                    &&dose.VialId==VialIds[Recipes.ToList().IndexOf(dose.RecipeId)],"Poison contents lost actual completed-rest provenance.");
            }
            if(record.EnemiesLocal) {
                var entry=Receipt(s,record.EntryCommandId,record.EntryRevision);
                Check((approach?entry!=null&&s.SourceApproach.Entry!=null&&record.EntryCommandId==s.SourceApproach.Entry.CommandId&&record.EntryRevision==s.SourceApproach.Entry.Revision&&record.EntryAt==s.SourceApproach.Entry.At:entry?.Kind==CommandKind.BeginFixedEncounter)&&record.EntryRevision<=s.Revision&&record.EntryAt<=s.RuleClock&&record.Active==null
                    &&s.Encounter!=null&&s.Encounter.StartRevisions[0]==record.EntryRevision&&s.WorldSchedule.Start(s.Encounter.ObservedOrdinals[0])==record.EntryAt,
                    "Encounter presence lost its authored transition.");
            } else Check(s.Encounter==null&&!s.InventoryCombat&&(approach||record.Coatings.Count==0&&s.RuleClock<=new RuleTime(WatchSeconds)),"Preparation phase escaped bounded clock or local presence.");
            foreach(var coating in record.Coatings) {
                var ordinary=approach?s.SourceApproach.Activities.SingleOrDefault(x=>x.Command.Id==coating.CommandId):null;
                if(ordinary!=null){ValidateOrdinaryCoating(s,coating,ordinary);continue;}
                var request=Receipt(s,coating.CommandId,coating.Revision);var dose=record.Doses.SingleOrDefault(x=>x.Id==coating.DoseId);
                var encounter=EncounterHistory.AtRevision(s,coating.Revision);
                Check(record.EnemiesLocal&&coating.Revision>record.EntryRevision&&coating.Revision<=s.Revision&&dose!=null&&dose.Revision<coating.Revision
                    &&request?.Kind==CommandKind.ApplyPreparedPoison&&request.Actor==coating.ActorId&&request.Target==coating.WeaponId
                    &&request.PoisonApply?.DoseId==dose.Id&&PayloadConstraintV1(s,request)==null&&coating.CalendarId==s.WorldSchedule.Id
                    &&encounter!=null&&EncounterHistory.MatchesTurn(encounter,coating.TurnOrdinal,coating.ActorId)
                    &&encounter.ObservedOrdinals.Where((x,i)=>encounter.StartRevisions[i]<=coating.Revision).Last()==coating.TurnOrdinal
                    &&coating.At>=s.WorldSchedule.Start(coating.TurnOrdinal)&&coating.At<s.WorldSchedule.Start(checked(coating.TurnOrdinal+1))&&coating.At<=s.RuleClock
                    &&s.CampfireGenesis.Allocations.Any(x=>x.Kind=="PhysicalItem"&&x.ActorId==OwnerId&&x.ParentId==coating.WeaponId
                        &&(x.ProfileId=="simple-melee-weapons.dagger"||x.ProfileId=="martial-melee-weapons.shortsword")),
                    "Coating lost genuine paid turn, actual dose or issued weapon.");
                Check(coating.Present?s.RuleClock<coating.ExpiresAt:coating.EndRevision<=s.Revision&&coating.EndedAt<=s.RuleClock
                    &&Receipt(s,coating.EndCauseId,coating.EndRevision)!=null,"Coating expiry lost its actual cause.");
            }
            foreach(var receipt in s.Receipts) {
                var command=reader.Read(receipt);
                if(command.Kind==CommandKind.BeginPoisonPreparation)Check(record.Attempts.Any(x=>x.Id==command.Id&&x.Revision==receipt.Revision),"Unaccounted preparation receipt.");
                if(command.Kind==CommandKind.InterruptPoisonPreparation)Check(record.Attempts.Any(x=>x.EndCommandId==command.Id&&x.EndRevision==receipt.Revision&&x.Status==RestIntervalStatus.Interrupted),"Unaccounted interruption receipt.");
                if(command.Kind==CommandKind.ApplyPreparedPoison)Check(record.Coatings.Any(x=>x.CommandId==command.Id&&x.Revision==receipt.Revision)
                    ||approach&&s.SourceApproach.Activities.Any(x=>x.Command.Id==command.Id&&x.Revision==receipt.Revision
                        &&(x.Status!=SourceApproachActivityStatus.Completed||record.Coatings.Any(c=>c.CommandId==command.Id&&c.Revision==x.EndRevision))),"Unaccounted coating receipt.");
                if(command.Kind==CommandKind.AdvanceClock)Check(approach&&receipt.Principal==CampfireApproachProfile.ClockPrincipal
                    &&CampfireApproachProfile.Party.Contains(command.Actor)&&(!record.EnemiesLocal||receipt.Revision<=record.EntryRevision)
                    ||receipt.Principal==ClockPrincipal&&command.Actor==OwnerId&&(!record.EnemiesLocal||receipt.Revision<record.EntryRevision),"Preparation clock lost actual narrow authority.");
            }
            ValidateEffects(s);
        }
        private static void ValidateOrdinaryCoating(Snapshot s,SourcePoisonCoatingRecord coating,SourceApproachActivityRecord activity)
        {
            var request=Receipt(s,activity.Command.Id,activity.Revision);
            var completion=Receipt(s,activity.EndCommandId,activity.EndRevision);
            var dose=s.SourcePoison.Doses.SingleOrDefault(x=>x.Id==coating.DoseId);
            var epoch=WorldTiming.FindEpoch(s,coating.CalendarId);
            Check(activity.Status==SourceApproachActivityStatus.Completed&&activity.Command.Kind==CommandKind.ApplyPreparedPoison
                &&activity.BonusActionPaid&&!activity.ActionPaid&&activity.EndRevision==coating.Revision&&activity.EndedAt==coating.At
                &&activity.DueAt==coating.At&&coating.Revision<=s.Revision&&coating.At<=s.RuleClock
                &&request!=null&&request.Fingerprint==activity.Command.Fingerprint&&request.Actor==coating.ActorId&&request.Target==coating.WeaponId
                &&request.PoisonApply?.DoseId==coating.DoseId&&PayloadConstraintV1(s,request)==null
                &&completion?.Kind==CommandKind.AdvanceClock&&dose!=null&&dose.Revision<activity.Revision
                &&epoch!=null&&epoch.Id==activity.CalendarId&&epoch.LatestStart(coating.ActorId,epoch.SlotAt(coating.At))==coating.TurnOrdinal
                &&s.CampfireGenesis.Allocations.Any(x=>x.Kind=="PhysicalItem"&&x.ActorId==OwnerId&&x.ParentId==coating.WeaponId
                    &&(x.ProfileId=="simple-melee-weapons.dagger"||x.ProfileId=="martial-melee-weapons.shortsword")),
                "Ordinary coating lost its paid pending activity, actual completion, dose or physical weapon.");
            Check(coating.Present?s.RuleClock<coating.ExpiresAt:coating.EndRevision<=s.Revision&&coating.EndedAt<=s.RuleClock
                &&Receipt(s,coating.EndCauseId,coating.EndRevision)!=null,"Ordinary coating expiry lost its actual cause.");
        }
    }
}
