using System;
using System.Linq;

namespace Decennium.Foundation
{
    public static class CampfireSmiteProfile
    {
        public const string Prefix="TEST_ONLY.campfire-smite-v1-";
        public const byte Marker=0xCD;
        public const int MaxOffers=128;
        public const string FeatureId="paladin.supplement.oath-of-mercy.merciful-smite";
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireBlessingProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool Owns(Snapshot s,string actor)=>IsSelected(s)&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
            &&x.FeatureId==FeatureId&&x.ClassName=="Paladin"&&x.ClassLevel==3&&CampfireGenesisProfile.ValidGrant(s,x));
        public static SourceSmiteOfferRecord Offer(Snapshot s,string attackId)=>s?.SourceSmite?.Offers.SingleOrDefault(x=>x.AttackId==attackId);
        public static int RpPaidBefore(Snapshot s,string actor,long revision)=>IsSelected(s)&&s.SourceSmite?.OwnerId==actor
            ?s.SourceSmite.Elections.Where(x=>x.Revision<revision).Sum(x=>x.RpPaid):0;
        public static bool PaidInRound(Snapshot s,string actor,string calendar,long round)=>IsSelected(s)&&s.SourceSmite?.OwnerId==actor
            &&s.SourceSmite.Elections.Any(x=>!x.Declined&&s.SourceSmite.Offers.Any(o=>o.AttackId==x.AttackId&&o.CalendarId==calendar&&o.Round==round));
        public static SourceSmiteElectionRecord PendingAllocation(Snapshot s)
            =>!IsSelected(s)||s.SourceSmite==null?null:s.SourceSmite.Elections.SingleOrDefault(x=>!x.Declined
                &&!s.SourceSmite.Healing.Any(h=>h.AttackId==x.AttackId)&&s.MeleeAttacks.Any(a=>a.Id==x.AttackId&&!a.Pending
                    &&a.Damage.Smite?.Settled==true&&a.Damage.Smite.HealingBudget>0));
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            const string site="engine/com.decennium.foundation/Runtime/Core/CampfireSmiteProfile.cs";
            bool election=c.Kind==CommandKind.ResolveMercifulSmite,healing=c.Kind==CommandKind.AllocateMercifulSmiteHealing;
            if(c.MercifulSmite==null&&c.SmiteHealing==null)return election||healing?new NativeCommandConstraintV1("SmiteSelectionRequired",site,29):null;
            if(!IsSelected(s)||!election&&!healing)return new NativeCommandConstraintV1("SmiteUnsupported",site,30);
            if(election!=(c.MercifulSmite!=null)||healing!=(c.SmiteHealing!=null)||!Validation.ValidId(c.Target)||c.X!=0||c.Y!=0
                ||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.OverwatchRider!=OverwatchRider.None
                ||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null||c.HarvestSelection!=null
                ||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null||c.IntimidatingPresence!=null
                ||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null||c.DivineInvocation!=null
                ||c.GetConsecrateRequest()!=null||c.MercySelection!=null||c.LayOnHands!=null)
                return new NativeCommandConstraintV1("UnexpectedSmitePayload",site,37);
            return null;
        }
        internal static void ValidateMercy(Snapshot s,SourceMercyHealingRecord heal)
        {
            var use=s.SourceSmite?.Healing.SingleOrDefault(x=>x.CommandId==heal.ProducerCommandId);
            var recipient=use?.Recipients.SingleOrDefault(x=>x.TargetId==heal.ProducerTargetId);
            if(!IsSelected(s)||heal.ProducerKind!=SourceHealingProducerKind.MercifulSmite||use==null||use.NoLegalRecipients
                ||recipient==null||use.Revision!=heal.Revision||use.At!=heal.At||recipient.ActualGain<=0
                ||recipient.ActualGain!=heal.BaseGain||recipient.HpAfter!=heal.HpBefore)
                throw new ArgumentException("Smite Mercy lost its actual paid primary allocation.");
        }
        private static void ValidateComponent(Snapshot s,TypedDamageRecord damage)
        {
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==damage.TargetId);
            string resistance=creature!=null&&creature.DamageResistances.Contains(damage.DamageType)?creature.SourceId:"";
            string immunity=creature!=null&&creature.DamageImmunities.Contains(damage.DamageType)?creature.SourceId:"";
            var journal=s.Conditions.SingleOrDefault(x=>x.Target==damage.TargetId);
            if(damage.InnateResistanceSource!=resistance||damage.ImmunitySource!=immunity||journal==null
                ||damage.ConditionOperationCount<0||damage.ConditionOperationCount>journal.Operations.Count
                ||damage.ConditionPolicyId!=journal.PolicyId||!damage.ConditionOrigin.Equals(journal.Origin)
                ||journal.Operations.Take(damage.ConditionOperationCount).Any(x=>x.At.CompareTo(damage.ConditionEvaluation)>0)
                ||damage.PetrifiedApplicationIds.Any(id=>!journal.Operations.Take(damage.ConditionOperationCount)
                    .Any(x=>x.Kind==ConditionOperationKind.Apply&&x.Application.Id==id&&x.Application.Kind=="Petrified")))
                throw new ArgumentException("Smite typed defense lost its source or condition prefix.");
        }
        private static Command Receipt(Snapshot s,string id,long revision)
        {var receipt=s.Receipts.SingleOrDefault(x=>x.Id==id&&x.Revision==revision);return receipt==null?null:CommandHistory.Read(receipt);}
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            if((s.SourceSmite!=null)!=selected||SelectedFingerprint(s.ContentFingerprint)&&!selected
                ||!selected&&s.MeleeAttacks.Any(x=>x.Damage.Smite!=null))throw new ArgumentException("Source Smite envelope mismatch.");
            if(!selected)return;
            var record=s.SourceSmite;var calendar=s.WorldSchedule;var source=s.CampfireGenesis.Sources.SingleOrDefault(x=>x.Id==record.SourceBindingId);
            var build=CampfireGenesisProfile.Character(s,record.OwnerId);var character=s.Characters.SingleOrDefault(x=>x.ActorId==record.OwnerId);
            var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==record.OwnerId);
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema||calendar==null||calendar.Order.Count!=10
                ||record.Offers.Count>CampfireContinuationProfile.Limit(s,MaxOffers)
                ||record.SourceBindingId!="paladin-oaths"||source==null||source.Revision!=record.SourceRevision||build==null
                ||!build.SourceBindingIds.Contains(record.SourceBindingId)||!Owns(s,record.OwnerId)||character==null
                ||character.Levels.Count(x=>x.ClassName=="Paladin")!=4||pool==null||pool.InitialFunding.Amount!=4
                ||s.MeleeAttacks.Length+(record.PendingHit==null?0:1)>CombatHistoryCapacity.For(s).MeleeAttacks)
                throw new ArgumentException("Smite requires its actual source Paladin4 and finite RP4 funding.");
            foreach(var offer in record.Offers) {
                var command=Receipt(s,offer.CommandId,offer.Revision);var encounter=EncounterHistory.AtRevision(s,offer.Revision);
                int turn=encounter==null?-1:encounter.ObservedOrdinals.Where((x,i)=>encounter.StartRevisions[i]<=offer.Revision).DefaultIfEmpty(-1).Last();
                var item=s.PortableEquipment.SingleOrDefault(x=>x.Id==offer.WeaponSource.PhysicalWeaponId);
                if(offer.Revision>s.Revision||command?.Kind!=CommandKind.AttackMeleeWeapon||command.Actor!=record.OwnerId
                    ||command.Target!=offer.TargetId||command.Combat==null||command.Combat.Fingerprint!=offer.Request.Fingerprint
                    ||offer.AttackId!="attack."+offer.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    ||offer.CalendarId!=calendar.Id||encounter==null||turn!=offer.TurnOrdinal||encounter.RoundAt(turn)!=offer.Round
                    ||!EncounterHistory.MatchesTurn(encounter,turn,record.OwnerId)||!encounter.OrderAt(turn).SequenceEqual(calendar.Order)
                    ||calendar.LatestStart(record.OwnerId,turn)!=turn||offer.At<calendar.Start(turn)||offer.At>=calendar.Start(checked(turn+1))||offer.At>s.RuleClock
                    ||offer.Attack.Modifier!=offer.WeaponSource.AttackModifier||item==null||item.ProfileId!=offer.WeaponSource.WeaponProfileId
                    ||!s.CampfireGenesis.Allocations.Any(x=>x.Kind=="PhysicalItem"&&x.ActorId==record.OwnerId&&x.ParentId==item.Id&&x.ProfileId==item.ProfileId)
                    ||!s.CampfireGenesis.Sources.Any(x=>x.Id==offer.WeaponSource.SourceBindingId)||!s.Lives.Any(x=>x.ActorId==offer.TargetId)
                    ||offer.TargetBefore.MaximumHp!=s.Lives.Single(x=>x.ActorId==offer.TargetId).MaximumHp)
                    throw new ArgumentException("Smite hit lost its actual command, own turn, source weapon or target.");
                var election=record.Elections.SingleOrDefault(x=>x.AttackId==offer.AttackId);
                var attack=s.MeleeAttacks.SingleOrDefault(x=>x.Id==offer.AttackId);
                if(election==null) {
                    if(offer.Revision!=s.Revision||attack!=null||s.RandomState!=offer.RandomState||s.RuleClock!=offer.At
                        ||!offer.TargetBefore.SameAs(s.Lives.Single(x=>x.ActorId==offer.TargetId))
                        ||item.OwnerId!=offer.WeaponOwnerId||item.CustodianId!=offer.WeaponCustodianId
                        ||!s.MeleeWeaponReadiness.Any(x=>x.ItemId==item.Id&&x.Kind==WeaponReadinessKind.Held&&x.GripHands==offer.WeaponSource.GripHands))
                        throw new ArgumentException("Pending Smite hit changed before its election.");
                    continue;
                }
                var choice=Receipt(s,election.CommandId,election.Revision);
                if(election.Revision>s.Revision||choice?.Kind!=CommandKind.ResolveMercifulSmite||choice.Actor!=record.OwnerId||choice.Target!=offer.AttackId
                    ||choice.MercifulSmite?.RpPaid!=election.RpPaid||PayloadConstraintV1(s,choice)!=null
                    ||election.RpBefore!=pool.InitialFunding.Amount-RpPaidBefore(s,record.OwnerId,election.Revision)-CampfireBlessingProfile.RpPaidBefore(s,record.OwnerId,election.Revision)
                    ||attack==null||attack.Revision!=offer.Revision||attack.AttackerId!=record.OwnerId||attack.TargetId!=offer.TargetId
                    ||attack.TurnOrdinal!=offer.TurnOrdinal||attack.At!=offer.At||attack.Opportunity||!attack.Attack.SameAs(offer.Attack)
                    ||!attack.Damage.Provenance.Source.SameAs(offer.WeaponSource)||attack.Instruction!=offer.Request.Knockout
                    ||attack.PressInstruction!=offer.Request.PressInstruction||election.Declined!=(attack.Damage.Smite==null)
                    ||!attack.Pending&&attack.ResolvedRevision<election.Revision)
                    throw new ArgumentException("Smite election differs from its original hit or actual RP payment.");
                if(!election.Declined) {
                    var damage=attack.Damage.Smite;
                    if(damage.RpPaid!=election.RpPaid||damage.Critical!=offer.Attack.Critical||damage.WeaponDefense.EventId!=offer.AttackId
                        ||damage.WeaponDefense.Revision!=election.Revision||damage.WeaponDefense.At!=offer.At||damage.WeaponDefense.TargetId!=offer.TargetId
                        ||damage.WeaponDefense.Raw!=attack.Damage.Provenance.RawDamage||damage.WeaponDefense.DamageType!=offer.WeaponSource.DamageType
                        ||damage.HpBefore!=offer.TargetBefore.Hp||damage.TemporaryHpBefore!=offer.TargetBefore.TemporaryHp||damage.Settled==attack.Pending
                        ||damage.WeaponTypeFlatReduction!=0||damage.RadiantTypeFlatReduction!=0)
                        throw new ArgumentException("Smite damage lost its paid source, component or life checkpoint.");
                    ValidateComponent(s,damage.WeaponDefense);ValidateComponent(s,damage.RadiantDefense);
                }
            }
            if(record.Elections.Where(x=>!x.Declined).GroupBy(x=>{var offer=record.Offers.Single(o=>o.AttackId==x.AttackId);return offer.CalendarId+"|"+offer.Round;}).Any(x=>x.Count()>1)
                ||s.Receipts.Count(x=>reader.Read(x).Kind==CommandKind.ResolveMercifulSmite)!=record.Elections.Count
                ||s.MeleeAttacks.Any(x=>x.Damage.Smite!=null&&!record.Elections.Any(e=>e.AttackId==x.Id&&!e.Declined)))
                throw new ArgumentException("Smite violates once-per-round or actual receipt coverage.");
            foreach(var healing in record.Healing) {
                var offer=record.Offers.Single(x=>x.AttackId==healing.AttackId);var attack=s.MeleeAttacks.Single(x=>x.Id==healing.AttackId);
                var election=record.Elections.Single(x=>x.AttackId==healing.AttackId);var command=Receipt(s,healing.CommandId,healing.Revision);
                if(healing.Revision>s.Revision||command==null||command.Actor!=record.OwnerId||command.Target!=offer.AttackId
                    ||attack.Pending||attack.Damage.Smite?.Settled!=true||attack.Damage.Smite.HealingBudget<=0
                    ||healing.Revision<attack.ResolvedRevision||healing.At!=offer.At)
                    throw new ArgumentException("Smite healing lacks its completed actual damage.");
                if(healing.NoLegalRecipients) {
                    if(healing.Revision!=attack.ResolvedRevision||command.Kind!=(attack.ResolvedRevision==election.Revision?CommandKind.ResolveMercifulSmite:CommandKind.ResolveKnockout))
                        throw new ArgumentException("Empty Smite eligibility lacks its actual completion cause.");
                } else if(command.Kind!=CommandKind.AllocateMercifulSmiteHealing||command.SmiteHealing?.Fingerprint!=healing.Choice.Fingerprint
                    ||PayloadConstraintV1(s,command)!=null||healing.Choice.TotalAllocated!=attack.Damage.Smite.HealingBudget)
                    throw new ArgumentException("Smite allocation does not spend its full actual pool.");
                foreach(var recipient in healing.Recipients)
                    if(!s.Lives.Any(x=>x.ActorId==recipient.TargetId&&recipient.HpAfter<=x.MaximumHp))
                        throw new ArgumentException("Smite recipient recovery exceeds its life bound.");
            }
            if(s.Receipts.Count(x=>reader.Read(x).Kind==CommandKind.AllocateMercifulSmiteHealing)!=record.Healing.Count(x=>!x.NoLegalRecipients))
                throw new ArgumentException("Smite healing receipt coverage differs.");
            var pendingAllocations=record.Elections.Where(x=>!x.Declined&&!record.Healing.Any(h=>h.AttackId==x.AttackId)
                &&s.MeleeAttacks.Any(a=>a.Id==x.AttackId&&!a.Pending&&a.Damage.Smite?.HealingBudget>0)).ToArray();
            if(pendingAllocations.Length>1||pendingAllocations.Length!=0&&record.PendingHit!=null)
                throw new ArgumentException("Overlapping source Smite continuations.");
            if(pendingAllocations.Length==1) {
                var pending=record.Offers.Single(x=>x.AttackId==pendingAllocations[0].AttackId);
                var attack=s.MeleeAttacks.Single(x=>x.Id==pending.AttackId);
                if(attack.ResolvedRevision!=s.Revision||s.RuleClock!=pending.At||s.Encounter?.CurrentActor!=pending.ActorId
                    ||s.Encounter.TurnOrdinal!=pending.TurnOrdinal)
                    throw new ArgumentException("Smite allocation escaped its actual completed hit boundary.");
            }
            // Full selected-policy replay proves historical principal grants, hit roll, custody,
            // eligibility, defenses and actual life counters, including the no-legal-recipient branch.
        }
    }
}
