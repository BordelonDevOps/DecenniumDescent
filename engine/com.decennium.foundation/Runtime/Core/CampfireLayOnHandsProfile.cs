using System;
using System.Linq;

namespace Decennium.Foundation
{
    public static class CampfireLayOnHandsProfile
    {
        public const string Prefix="TEST_ONLY.campfire-hands-v1-";
        public const byte Marker=0xCC;
        public const int MaxUses=128;
        public const string FeatureId="paladin.base.lay-on-hands",PoolId="paladin.lay-on-hands";
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireSmiteProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool Owns(Snapshot s,string actor)=>IsSelected(s)&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
            &&x.FeatureId==FeatureId&&x.ClassName=="Paladin"&&x.ClassLevel==1&&x.Origin==CharacterFeatureGrantOrigin.SourceBuildAutomatic
            &&CampfireGenesisProfile.ValidGrant(s,x));
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            const string site="engine/com.decennium.foundation/Runtime/Core/CampfireLayOnHandsProfile.cs";
            if(c.LayOnHands==null)return c.Kind==CommandKind.UseLayOnHands?new NativeCommandConstraintV1("LayOnHandsSelectionRequired",site,20):null;
            if(!IsSelected(s)||c.Kind!=CommandKind.UseLayOnHands)return new NativeCommandConstraintV1("LayOnHandsUnsupported",site,21);
            return !Validation.ValidId(c.Target)||c.X!=0||c.Y!=0||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null
                ||c.OverwatchRider!=OverwatchRider.None||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null
                ||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null
                ||c.IntimidatingPresence!=null||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null
                ||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.MercifulSmite!=null||c.SmiteHealing!=null
                ?new NativeCommandConstraintV1("UnexpectedLayOnHandsPayload",site,27):null;
        }
        public static bool QualifiesCure(Snapshot s,string target,ConditionOperation operation)=>IsSelected(s)&&s.SourceLayOnHands!=null
            &&operation.Kind==ConditionOperationKind.Cure&&operation.Subject=="Poisoned"&&s.SourceLayOnHands.Uses.Any(x=>
                x.Mode==LayOnHandsMode.CurePoisoned&&x.TargetId==target&&x.CureOperationId==operation.Id
                &&x.CureAt.Equals(operation.At)&&x.EndedApplicationIds.Count!=0);
        internal static void ValidateMercy(Snapshot s,SourceMercyHealingRecord heal)
        {
            var use=s.SourceLayOnHands?.Uses.SingleOrDefault(x=>x.CommandId==heal.ProducerCommandId);
            if(!IsSelected(s)||heal.ProducerKind!=SourceHealingProducerKind.LayOnHands||use==null||use.Mode!=LayOnHandsMode.Heal
                ||use.TargetId!=heal.ProducerTargetId||use.Revision!=heal.Revision||use.At!=heal.At
                ||use.ActualGain!=heal.BaseGain||use.ActualGain<=0||heal.HpBefore!=use.HpAfter)
                throw new ArgumentException("Lay on Hands Mercy lost its actual paid positive recovery.");
        }
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            if((s.SourceLayOnHands!=null)!=selected||SelectedFingerprint(s.ContentFingerprint)&&!selected)
                throw new ArgumentException("Source Lay on Hands envelope mismatch.");
            if(!selected)return;
            var record=s.SourceLayOnHands;var calendar=s.WorldSchedule;
            var source=s.CampfireGenesis.Sources.SingleOrDefault(x=>x.Id==record.SourceBindingId);
            var build=CampfireGenesisProfile.Character(s,record.OwnerId);
            var character=s.Characters.SingleOrDefault(x=>x.ActorId==record.OwnerId);
            var pool=s.CampfireResources.SingleOrDefault(x=>x.ActorId==record.OwnerId&&x.ResourceId==PoolId);
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema||calendar==null||calendar.Order.Count!=10
                ||record.SourceBindingId!="paladin"||source==null||source.Revision!=record.SourceRevision||build==null
                ||!build.SourceBindingIds.Contains(record.SourceBindingId)||!Owns(s,record.OwnerId)||character==null
                ||character.Levels.Count(x=>x.ClassName=="Paladin")!=4||pool==null||pool.Maximum!=20||pool.InitialAmount!=20
                ||pool.FundingId!=record.OwnerId+".initial-lay-on-hands"
                ||!s.CampfireGenesis.Allocations.Any(x=>x.ActorId==record.OwnerId&&x.Kind=="InitialResource"&&x.ProfileId==PoolId&&x.Quantity==new RuleQuantity(20)))
                throw new ArgumentException("Lay on Hands requires the actual Paladin4 grant and finite authored pool.");
            foreach(var use in record.Uses) {
                var receipt=s.Receipts.SingleOrDefault(x=>x.Id==use.CommandId&&x.Revision==use.Revision);
                var c=receipt==null?null:CommandHistory.Read(receipt);
                var encounter=EncounterHistory.AtRevision(s,use.Revision);
                int turn=encounter==null?-1:encounter.ObservedOrdinals.Where((x,i)=>encounter.StartRevisions[i]<=use.Revision).DefaultIfEmpty(-1).Last();
                var target=s.Lives.SingleOrDefault(x=>x.ActorId==use.TargetId);
                bool livingOrigin=CampfireGenesisProfile.Character(s,use.TargetId)!=null
                    ||s.Creatures.Any(x=>x.ActorId==use.TargetId&&x.LivingRecipient==LivingRecipientQualification.Living);
                if(use.Revision>s.Revision||c?.Kind!=CommandKind.UseLayOnHands||c.Actor!=use.ActorId||c.Target!=use.TargetId
                    ||c.LayOnHands?.Fingerprint!=use.Choice.Fingerprint||PayloadConstraintV1(s,c)!=null
                    ||use.CalendarId!=calendar.Id||encounter==null||turn!=use.TurnOrdinal||!EncounterHistory.MatchesTurn(encounter,turn,use.ActorId)
                    ||!encounter.OrderAt(turn).SequenceEqual(calendar.Order)||calendar.LatestStart(use.ActorId,turn)!=turn
                    ||use.At<calendar.Start(turn)||use.At>=calendar.Start(checked(turn+1))||use.At>s.RuleClock
                    ||target==null||!livingOrigin||use.HpBefore>target.MaximumHp||use.HpAfter>target.MaximumHp
                    ||use.PoolBefore!=pool.InitialAmount-record.Uses.Where(x=>x.Revision<use.Revision).Sum(x=>x.PointsPaid)
                    ||record.Uses.Any(x=>x!=use&&x.CalendarId==use.CalendarId&&x.TurnOrdinal==use.TurnOrdinal))
                    throw new ArgumentException("Invalid source Lay on Hands receipt, owner turn, target or pool chronology.");
                if(use.EndedApplicationIds.Count!=0) {
                    var journal=s.Conditions.Single(x=>x.Target==use.TargetId);var operation=journal.Operations.SingleOrDefault(x=>x.Id==use.CureOperationId);
                    if(operation==null||!QualifiesCure(s,use.TargetId,operation)
                        ||use.EndedApplicationIds.Any(id=>!journal.Operations.Any(x=>x.Kind==ConditionOperationKind.Apply&&x.Application.Id==id
                            &&x.Application.Kind=="Poisoned"&&x.Application.GenericCureAllowed&&x.At.CompareTo(use.CureAt)<=0
                            &&(!x.Application.Expires.HasValue||x.Application.Expires.Value.CompareTo(use.CureAt)>0))))
                        throw new ArgumentException("Unattributed source Lay on Hands Poisoned cure.");
                }
            }
            if(pool.Current!=pool.InitialAmount-record.Uses.Sum(x=>x.PointsPaid)
                ||s.Receipts.Count(x=>reader.Read(x).Kind==CommandKind.UseLayOnHands)!=record.Uses.Count)
                throw new ArgumentException("Lay on Hands receipt coverage or finite pool balance differs.");
            // Strict selected-policy replay owns historical touch, visibility, life and current authority; the codec supplies no authority.
        }
    }
}
