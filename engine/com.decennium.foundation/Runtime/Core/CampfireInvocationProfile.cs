using System;
using System.Linq;

namespace Decennium.Foundation
{
    public static class CampfireInvocationProfile
    {
        public const string Prefix="TEST_ONLY.campfire-invoke-v1-";
        public const byte Marker=0xCB;
        public const int MaxUses=128;
        public static bool SelectedFingerprint(string value)=>value!=null&&value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireLayOnHandsProfile.SelectedFingerprint(value);
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool Owns(Snapshot s,string actor)=>IsSelected(s)
            &&new[]{BishopProfile.Invocation,ClericSettlementProfile.Attunement,ClericSettlementProfile.Radiance}.All(feature=>
                s.CharacterFeatureGrants.Any(x=>x.ActorId==actor&&x.FeatureId==feature&&x.ClassName=="Cleric"&&CampfireGenesisProfile.ValidGrant(s,x)));
        public static int RpPaidBefore(Snapshot s,string actor,long revision)=>!IsSelected(s)||s.SourceInvocation==null?0
            :checked(3*s.SourceInvocation.Uses.Count(x=>x.ActorId==actor&&x.Revision<revision));
        public static bool ValidRechargeOwner(Snapshot s,CharacterAbilityRechargeRecord row)=>row!=null&&IsSelected(s)
            &&row.AbilityId==BishopProfile.Invocation&&Owns(s,row.ActorId);
        public static NativeCommandConstraintV1 InvocationPayloadConstraintV1(Snapshot s,Command c)
        {
            const string site="engine/com.decennium.foundation/Runtime/Core/CampfireInvocationProfile.cs";
            if(c.DivineInvocation==null)return c.Kind==CommandKind.UseDivineInvocation
                ?new NativeCommandConstraintV1("InvocationSelectionRequired",site,22):null;
            if(!IsSelected(s)||c.Kind!=CommandKind.UseDivineInvocation)
                return new NativeCommandConstraintV1("InvocationUnsupported",site,24);
            return c.Target!=""||c.X!=0||c.Y!=0||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null
                ||c.OverwatchRider!=OverwatchRider.None||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null
                ||c.HarvestSelection!=null||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null
                ||c.IntimidatingPresence!=null||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null
                ||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.LayOnHands!=null||c.MercifulSmite!=null||c.SmiteHealing!=null
                ?new NativeCommandConstraintV1("UnexpectedInvocationPayload",site,29):null;
        }
        public static bool QualifiesCure(Snapshot s,string target,ConditionOperation operation)=>IsSelected(s)&&s.SourceInvocation!=null
            &&operation.Kind==ConditionOperationKind.Cure&&s.SourceInvocation.Uses.Any(x=>x.Choice.CureTargetId==target
                &&x.CureOperationId==operation.Id&&x.CureAt.Equals(operation.At)&&operation.Subject==x.Choice.CurePreference.ToString()
                &&x.EndedApplicationIds.Count!=0);
        internal static bool CuredBefore(Snapshot s,FrightenedTimingRecord timing,ConditionStamp deadline)=>IsSelected(s)&&s.SourceInvocation!=null
            &&s.SourceInvocation.Uses.Any(x=>x.Choice.CureTargetId==timing.TargetId&&x.Choice.CurePreference==RadianceCurePreference.Frightened
                &&x.CureAt.CompareTo(deadline)<0&&x.EndedApplicationIds.Contains(timing.ApplicationId)
                &&s.Conditions.Single(j=>j.Target==timing.TargetId).Operations.Any(o=>o.Id==x.CureOperationId&&QualifiesCure(s,timing.TargetId,o)));
        internal static void ValidateMercy(Snapshot s,SourceMercyHealingRecord heal)
        {
            var use=s.SourceInvocation?.Uses.SingleOrDefault(x=>x.CommandId==heal.ProducerCommandId);
            var recipient=use?.Recipients.SingleOrDefault(x=>x.TargetId==heal.ProducerTargetId);
            if(!IsSelected(s)||heal.ProducerKind!=SourceHealingProducerKind.DivineInvocation||use==null||recipient==null
                ||use.Revision!=heal.Revision||use.At!=heal.At||recipient.ActualGain!=heal.BaseGain||recipient.ActualGain<=0
                ||heal.HpBefore!=recipient.HpAfter)
                throw new ArgumentException("Invocation Mercy lost its actual paid recipient and base recovery.");
        }
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            if((s.SourceInvocation!=null)!=selected||SelectedFingerprint(s.ContentFingerprint)&&!selected)
                throw new ArgumentException("Source Invocation envelope mismatch.");
            if(!selected)return;
            var record=s.SourceInvocation;var calendar=s.WorldSchedule;
            var source=s.CampfireGenesis.Sources.SingleOrDefault(x=>x.Id==record.SourceBindingId);
            var build=CampfireGenesisProfile.Character(s,record.OwnerId);
            var character=s.Characters.SingleOrDefault(x=>x.ActorId==record.OwnerId);
            var rp=s.ResonancePools.SingleOrDefault(x=>x.ActorId==record.OwnerId);
            var conviction=s.CampfireResources.SingleOrDefault(x=>x.ActorId==record.OwnerId&&x.ResourceId=="cleric.conviction");
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema||s.BishopEntry!=null||s.ConnectedClericCasting
                ||s.CastingStrain.Length!=0||s.CastingActivities.Length!=0||calendar==null||calendar.Order.Count!=10
                ||record.SourceBindingId!="cleric"||source==null||source.Revision!=record.SourceRevision
                ||build==null||!build.SourceBindingIds.Contains(record.SourceBindingId)||!Owns(s,record.OwnerId)
                ||character==null||character.Levels.Count(x=>x.ClassName=="Cleric")!=4||rp==null
                ||conviction==null||conviction.Maximum!=5||conviction.InitialAmount!=5
                ||conviction.FundingId!=record.OwnerId+".initial-conviction"
                ||!s.CampfireGenesis.Allocations.Any(x=>x.ActorId==record.OwnerId&&x.Kind=="InitialResource"
                    &&x.ProfileId=="cleric.conviction"&&x.Quantity==new RuleQuantity(5)))
                throw new ArgumentException("Source Invocation requires actual Cleric4 grants, source and finite genesis funding.");
            int dissonance=record.InitialDissonance;SourceDivineInvocationUse previous=null;
            foreach(var use in record.Uses) {
                var receipt=s.Receipts.SingleOrDefault(x=>x.Id==use.CommandId&&x.Revision==use.Revision);
                var c=receipt==null?null:CommandHistory.Read(receipt);
                var encounter=EncounterHistory.AtRevision(s,use.Revision);
                int turn=encounter==null?-1:encounter.ObservedOrdinals.Where((x,i)=>encounter.StartRevisions[i]<=use.Revision).DefaultIfEmpty(-1).Last();
                if(use.Revision>s.Revision||c?.Kind!=CommandKind.UseDivineInvocation||c.Actor!=use.ActorId
                    ||c.DivineInvocation?.Fingerprint!=use.Choice.Fingerprint||InvocationPayloadConstraintV1(s,c)!=null
                    ||use.CalendarId!=calendar.Id||encounter==null||turn!=use.TurnOrdinal
                    ||!EncounterHistory.MatchesTurn(encounter,turn,use.ActorId)||!encounter.OrderAt(turn).SequenceEqual(calendar.Order)
                    ||calendar.LatestStart(use.ActorId,turn)!=turn||use.At<calendar.Start(turn)||use.At>=calendar.Start(checked(turn+1))||use.At>s.RuleClock
                    ||use.Modifier!=(character.Abilities[(int)CharacterAbility.Wisdom]-10)/2||use.Modifier!=4
                    ||use.RpBefore!=rp.InitialFunding.Amount-RpPaidBefore(s,use.ActorId,use.Revision)
                        -CampfireConsecrationProfile.RpPaidBefore(s,use.ActorId,use.Revision)
                        -CampfireChantProfile.RpPaidBefore(s,use.ActorId,use.Revision)-CampfireWardProfile.PaidBefore(s,use.ActorId,use.Revision)
                        -s.HealingRites.Where(x=>x.ActorId==use.ActorId&&x.Revision<use.Revision).Sum(x=>x.RpPaid)
                    // Chant profiles validate all before/after balances together
                    // with capped Sermon grants in ValidateConviction.
                    ||!CampfireChantProfile.IsSelected(s)&&use.ConvictionBefore!=conviction.InitialAmount-(CampfireDivineSmiteProfile.IsSelected(s)?CampfireDivineSmiteProfile.ConvictionPaidBefore(s,use.ActorId,use.Revision):2*record.Uses.Count(x=>x.Revision<use.Revision))
                    ||s.SourceWard==null&&use.DissonanceBefore!=dissonance
                    ||previous!=null&&(previous.CalendarId!=use.CalendarId||use.TurnOrdinal<checked(previous.TurnOrdinal+3L*calendar.Order.Count)))
                    throw new ArgumentException("Invalid source Invocation payment, shared draw, vent or actual owner turn.");
                foreach(var recipient in use.Recipients)
                    if(CampfireGenesisProfile.Character(s,recipient.TargetId)==null
                        ||recipient.HpAfter>s.Lives.Single(x=>x.ActorId==recipient.TargetId).MaximumHp)
                        throw new ArgumentException("Invalid source Invocation recipient origin or recovery cap.");
                if(use.EndedApplicationIds.Count!=0) {
                    var journal=s.Conditions.Single(x=>x.Target==use.Choice.CureTargetId);
                    var operation=journal.Operations.SingleOrDefault(x=>x.Id==use.CureOperationId);
                    if(operation==null||!QualifiesCure(s,journal.Target,operation)
                        ||use.EndedApplicationIds.Any(id=>!journal.Operations.Any(x=>x.Kind==ConditionOperationKind.Apply
                            &&x.Application.Id==id&&x.Application.Kind==use.Choice.CurePreference.ToString()&&x.Application.GenericCureAllowed
                            &&x.At.CompareTo(use.CureAt)<=0&&(!x.Application.Expires.HasValue||x.Application.Expires.Value.CompareTo(use.CureAt)>0))))
                        throw new ArgumentException("Unattributed independent source Invocation cure.");
                }
                dissonance=use.DissonanceAfter;previous=use;
            }
            if(!CampfireChantProfile.IsSelected(s)&&conviction.Current!=conviction.InitialAmount-(CampfireDivineSmiteProfile.IsSelected(s)?CampfireDivineSmiteProfile.ConvictionPaidBefore(s,record.OwnerId,long.MaxValue):2*record.Uses.Count)
                ||s.Receipts.Count(x=>reader.Read(x).Kind==CommandKind.UseDivineInvocation)!=record.Uses.Count)
                throw new ArgumentException("Source Invocation receipt or finite Conviction balance mismatch.");
            var recharges=s.AbilityRecharges.Where(x=>x.AbilityId==BishopProfile.Invocation).ToArray();
            if(recharges.Length!=(record.Uses.Count==0?0:1))throw new ArgumentException("Invocation recharge lacks its actual paid cause.");
            if(recharges.Length!=0) {
                var recharge=recharges[0];var last=record.Uses.Last();long latest=calendar.LatestStart(last.ActorId,calendar.ProcessedSlot);
                if(!ValidRechargeOwner(s,recharge)||latest<last.TurnOrdinal||recharge.EpochId!=last.CalendarId||recharge.LastLocalStart!=latest
                    ||recharge.LastStartAt!=calendar.Start(latest)||recharge.LastStartAt>s.RuleClock
                    ||recharge.Remaining!=Math.Max(0L,3L-(latest-last.TurnOrdinal)/calendar.Order.Count))
                    throw new ArgumentException("Source Invocation recharge differs from actual owner Starts.");
            }
            // Geometry, conditions, exact recipients and every event are independently reconstructed by the selected policy.
        }
    }
}
