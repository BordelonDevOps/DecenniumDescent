using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    /// <summary>Explicit successor envelope. No legacy class fixture or genesis acquisition history is implied.</summary>
    public static class CampfireHealingProfile
    {
        public const string Prefix="TEST_ONLY.campfire-healing-v1-";
        public const byte Marker=0xC9;
        public const int MaxHealing=128,MaxMercySelections=256,MaxMercyUses=2048;
        public const string MercyFeature="paladin.supplement.oath-of-mercy.aura-of-mercy";
        public static bool SelectedFingerprint(string value)=>value!=null&&value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireConsecrationProfile.SelectedFingerprint(value);
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool Owns(Snapshot s,string actor,string feature)=>IsSelected(s)&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
            &&x.FeatureId==feature&&CampfireGenesisProfile.ValidGrant(s,x));
        public static bool QualifiesCure(Snapshot s,string target,ConditionOperation operation)=>CampfireLayOnHandsProfile.QualifiesCure(s,target,operation)||CampfireInvocationProfile.QualifiesCure(s,target,operation)||IsSelected(s)&&operation.Kind==ConditionOperationKind.Cure
            &&s.SourceRadianceUses.Any(x=>x.TargetId==target&&x.CureOperationId==operation.Id&&x.At.Equals(operation.At)
                &&x.CurePreference!=RadianceCurePreference.None&&operation.Subject==x.CurePreference.ToString()&&x.EndedApplicationIds.Count>0);
        internal static bool CuredBefore(Snapshot s,FrightenedTimingRecord timing,ConditionStamp deadline)=>CampfireInvocationProfile.CuredBefore(s,timing,deadline)||IsSelected(s)
            &&s.SourceRadianceUses.Any(x=>x.TargetId==timing.TargetId&&x.CurePreference==RadianceCurePreference.Frightened
                &&x.At.CompareTo(deadline)<0&&x.EndedApplicationIds.Contains(timing.ApplicationId)
                &&s.Conditions.Single(j=>j.Target==timing.TargetId).Operations.Any(o=>o.Id==x.CureOperationId&&QualifiesCure(s,timing.TargetId,o)));
        private static string Key(SourceMercyQualification q)=>q.OwnerId+"|"+q.TargetId+"|"+q.CalendarId+"|"+q.Round;
        private static void Rows<T>(IReadOnlyList<T> rows,int max,Func<T,string> identity,Func<T,long> revision) where T:class
        {
            if(rows==null||rows.Count>max||rows.Any(x=>x==null)||rows.Select(identity).Distinct(StringComparer.Ordinal).Count()!=rows.Count
                ||!rows.Select(revision).SequenceEqual(rows.Select(revision).OrderBy(x=>x)))throw new ArgumentException("Invalid source healing history collection.");
        }
        private static Command Receipt(Snapshot s,string id,long revision)
        {
            var receipt=s.Receipts.SingleOrDefault(x=>x.Id==id&&x.Revision==revision);
            if(receipt==null||revision<1||revision>s.Revision)throw new ArgumentException("Source healing event lacks its actual receipt.");
            return CommandHistory.Read(receipt);
        }
        private static FixedEncounterRecord Turn(Snapshot s,long revision,int ordinal,string actor,RuleTime at,string calendar=null)
        {
            var e=EncounterHistory.AtRevision(s,revision);
            if(e==null||!EncounterHistory.MatchesTurn(e,ordinal,actor)||at<e.StartAt(ordinal)||at>=e.StartAt(checked(ordinal+1))
                ||e.ObservedOrdinals.Where((x,i)=>e.StartRevisions[i]<=revision).DefaultIfEmpty(-1).Last()!=ordinal
                ||s.WorldSchedule==null||calendar!=null&&calendar!=s.WorldSchedule.Id
                ||!s.WorldSchedule.Order.Contains(actor)||s.WorldSchedule.Start(ordinal)!=e.StartAt(ordinal))
                throw new ArgumentException("Source healing event lost its actual owning turn.");
            return e;
        }
        private static void Source(Snapshot s,string owner,string target,string binding,string feature)
        {
            var build=CampfireGenesisProfile.Character(s,owner);
            if(build==null||!build.SourceBindingIds.Contains(binding)||!s.CampfireGenesis.Sources.Any(x=>x.Id==binding)
                ||!Owns(s,owner,feature)||!s.Actors.Any(x=>x.Id==target)
                ||binding!=(feature==MercyFeature?"paladin-oaths":"cleric"))throw new ArgumentException("Source healing qualification lacks its actual grant.");
        }
        private static void Offer(Snapshot s,MercyStartOfferRecord offer)
        {
            Source(s,offer.SourceActorId,offer.SourceActorId,"paladin-oaths",MercyFeature);
            var c=Receipt(s,offer.StartCommandId,offer.StartRevision);
            var e=Turn(s,offer.StartRevision,offer.TurnOrdinal,offer.SourceActorId,offer.At,offer.CalendarId);
            int index=e.ObservedOrdinals.ToList().IndexOf(offer.TurnOrdinal);
            // The scouted encounter may start on the Paladin. Its opening or tie
            // receipt owns that first Start, rather than a separate encounter command.
            var entry=CampfireScoutedProfile.IsSelected(s)?s.SourceApproach?.Entry:null;
            bool scoutedStart=entry!=null&&offer.TurnOrdinal==0&&entry.Order[0]==offer.SourceActorId
                &&entry.CommandId==offer.StartCommandId&&entry.Revision==offer.StartRevision&&entry.At==offer.At
                &&entry.EncounterCalendarId==offer.CalendarId
                &&(c.Kind==CommandKind.DeclareCampfireOpening||c.Kind==CommandKind.ResolveCampfireInitiativeTie);
            if(index<0||e.StartRevisions[index]!=offer.StartRevision||e.StartAt(offer.TurnOrdinal)!=offer.At||e.RoundAt(offer.TurnOrdinal)!=offer.Round
                ||!scoutedStart&&c.Kind!=CommandKind.BeginFixedEncounter&&!CampfireApproachProfile.IsRegularEnd(s,c))
                throw new ArgumentException("Mercy offer was not produced by its actual regular start.");
        }
        private static void Mercy(Snapshot s,SourceMercyQualification q,long revision,RuleTime at)
        {
            Source(s,q.OwnerId,q.TargetId,q.SourceBindingId,MercyFeature);
            var selection=s.MercySelections.SingleOrDefault(x=>x.CommandId==q.SelectionCommandId);
            var e=EncounterHistory.AtRevision(s,revision);
            int turn=e==null?-1:e.ObservedOrdinals.Where((x,i)=>e.StartRevisions[i]<=revision).DefaultIfEmpty(-1).Last();
            if(!q.Eligible||selection==null||selection.Revision>=revision||!selection.BeneficiaryIds.Contains(q.TargetId)
                ||selection.Offer.SourceActorId!=q.OwnerId||selection.Offer.CalendarId!=q.CalendarId
                ||s.MercySelections.Any(x=>x.Offer.SourceActorId==q.OwnerId&&x.Revision>selection.Revision&&x.Revision<revision)
                ||e==null||turn<0||e.RoundAt(turn)!=q.Round||q.CalendarId!=s.WorldSchedule?.Id
                ||at<e.StartAt(turn)||at>=e.StartAt(checked(turn+1)))
                throw new ArgumentException("Mercy consumption lost its actual selection or ordinary round.");
        }
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            Rows(s.SourceRadianceUses,MaxHealing,x=>x.RiteCommandId,x=>x.Revision);
            Rows(s.SourceAuraHealing,MaxHealing,x=>x.RiteCommandId,x=>x.Revision);
            Rows(s.MercySelections,CampfireContinuationProfile.Limit(s,MaxMercySelections),x=>x.CommandId,x=>x.Revision);
            Rows(s.MercyHealing,MaxMercyUses,x=>CampfireInvocationProfile.IsSelected(s)
                ?x.ProducerKind+"|"+x.ProducerCommandId+"|"+x.ProducerTargetId+"|"+x.Qualification.OwnerId
                :x.RiteCommandId+"|"+x.Qualification.OwnerId,x=>x.Revision);
            if(!CampfireInvocationProfile.IsSelected(s)&&s.MercyHealing.Any(x=>x.ProducerKind!=SourceHealingProducerKind.HealingRite))
                throw new ArgumentException("Invocation Mercy requires its explicit successor envelope.");
            if(!CampfireLayOnHandsProfile.IsSelected(s)&&s.MercyHealing.Any(x=>x.ProducerKind==SourceHealingProducerKind.LayOnHands))
                throw new ArgumentException("Lay on Hands Mercy requires its explicit successor envelope.");
            if(!CampfireSmiteProfile.IsSelected(s)&&s.MercyHealing.Any(x=>x.ProducerKind==SourceHealingProducerKind.MercifulSmite))
                throw new ArgumentException("Smite Mercy requires its explicit successor envelope.");
            if(!CampfireBlessingProfile.IsSelected(s)&&s.MercyHealing.Any(x=>x.ProducerKind==SourceHealingProducerKind.Blessing))
                throw new ArgumentException("Blessing Mercy requires its explicit successor envelope.");
            Rows(s.MercyNecrotic,MaxMercyUses,x=>x.CauseId+"|"+x.Qualification.OwnerId,x=>x.Revision);
            if(!IsSelected(s)) {
                if(SelectedFingerprint(s.ContentFingerprint)||s.MercyPending!=null||s.SourceRadianceUses.Length!=0||s.SourceAuraHealing.Length!=0
                    ||s.MercySelections.Length!=0||s.MercyHealing.Length!=0||s.MercyNecrotic.Length!=0)
                    throw new ArgumentException("Source healing requires its selected envelope.");
                return;
            }
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema||s.ConnectedClericRp||s.ConnectedClericSettlement
                ||s.ConnectedClericCasting||s.BishopEntry!=null||s.RadianceUses.Length!=0||s.Consecration!=null)
                throw new ArgumentException("Source healing cannot import legacy class or zone history.");
            Rows(s.HealingRites,MaxHealing,x=>x.CommandId,x=>x.Revision);
            foreach(var rite in s.HealingRites) {
                Source(s,rite.ActorId,rite.TargetId,"cleric",ClericRpProfile.HealingRite);
                var character=s.Characters.Single(x=>x.ActorId==rite.ActorId);
                var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==rite.ActorId);
                var c=Receipt(s,rite.CommandId,rite.Revision);Turn(s,rite.Revision,rite.TurnOrdinal,rite.ActorId,rite.At);
                var draw=DiceStream.Draw(rite.RandomBefore,8);
                if(pool==null||character.Levels.Count(x=>x.ClassName=="Cleric")!=4||rite.Modifier!=Math.Max(1,(character.Abilities[(int)CharacterAbility.Wisdom]-10)/2)
                    ||rite.SourceId!=ClericRpProfile.HealingRite||rite.SourceRevision!=s.CampfireGenesis.Sources.Single(x=>x.Id=="cleric").Revision
                    ||rite.RpPaid!=2||rite.RpBefore!=pool.InitialFunding.Amount-s.HealingRites.Where(x=>x.ActorId==rite.ActorId&&x.Revision<rite.Revision).Sum(x=>x.RpPaid)
                        -CampfireConsecrationProfile.RpPaidBefore(s,rite.ActorId,rite.Revision)-CampfireInvocationProfile.RpPaidBefore(s,rite.ActorId,rite.Revision)-CampfireSmiteProfile.RpPaidBefore(s,rite.ActorId,rite.Revision)-CampfireBlessingProfile.RpPaidBefore(s,rite.ActorId,rite.Revision)
                        -CampfireChantProfile.RpPaidBefore(s,rite.ActorId,rite.Revision)-CampfireWardProfile.PaidBefore(s,rite.ActorId,rite.Revision)
                    ||rite.At>s.RuleClock||rite.HpAfter>s.Lives.Single(x=>x.ActorId==rite.TargetId).MaximumHp
                    ||CampfireGenesisProfile.Character(s,rite.TargetId)==null||c.Kind!=CommandKind.UseHealingRite||c.Actor!=rite.ActorId||c.Target!=rite.TargetId
                    ||draw.Value+1!=rite.Die||draw.NextState!=rite.RandomAfter||draw.WordsConsumed!=rite.WordsConsumed)
                    throw new ArgumentException("Invalid source Rite payment, target, RNG or calendar history.");
            }
            foreach(var pool in s.ResonancePools)
                if(pool.Current!=pool.InitialFunding.Amount-s.HealingRites.Where(x=>x.ActorId==pool.ActorId).Sum(x=>x.RpPaid)
                    -CampfireConsecrationProfile.RpPaidBefore(s,pool.ActorId,long.MaxValue)-CampfireInvocationProfile.RpPaidBefore(s,pool.ActorId,long.MaxValue)-CampfireSmiteProfile.RpPaidBefore(s,pool.ActorId,long.MaxValue)-CampfireBlessingProfile.RpPaidBefore(s,pool.ActorId,long.MaxValue)
                    -CampfireChantProfile.RpPaidBefore(s,pool.ActorId,long.MaxValue)-CampfireWardProfile.PaidBefore(s,pool.ActorId,long.MaxValue))
                    throw new ArgumentException("Source RP balance differs from its paid Rite history.");
            if(s.Receipts.Count(x=>reader.Read(x).Kind==CommandKind.UseHealingRite)!=s.HealingRites.Length)
                throw new ArgumentException("Source Rite receipt coverage mismatch.");
            foreach(var use in s.SourceRadianceUses) {
                Source(s,use.ActorId,use.TargetId,use.SourceBindingId,ClericSettlementProfile.Radiance);
                var rite=s.HealingRites.SingleOrDefault(x=>x.CommandId==use.RiteCommandId);
                var c=Receipt(s,use.RiteCommandId,use.Revision);Turn(s,use.Revision,use.TurnOrdinal,use.ActorId,use.At.Time,use.CalendarId);
                if(rite==null||rite.Revision!=use.Revision||rite.ActorId!=use.ActorId||rite.TargetId!=use.TargetId||rite.ActualGain<=0
                    ||rite.At!=use.At.Time||rite.TurnOrdinal!=use.TurnOrdinal||rite.HpAfter!=use.BaseHpAfter||use.HpBefore!=ConsecrationProfile.AfterGround(s,rite)
                    ||use.SourceRevision!=rite.SourceRevision||use.HpAfter>s.Lives.Single(x=>x.ActorId==use.TargetId).MaximumHp
                    ||(c.HealingRite?.CurePreference??RadianceCurePreference.None)!=use.CurePreference
                    ||s.SourceRadianceUses.Any(x=>x!=use&&x.ActorId==use.ActorId&&x.CalendarId==use.CalendarId&&x.TurnOrdinal==use.TurnOrdinal))
                    throw new ArgumentException("Invalid source Radiance trigger or once-per-turn use.");
                var journal=s.Conditions.Single(x=>x.Target==use.TargetId);
                var cure=journal.Operations.SingleOrDefault(x=>x.Id==use.CureOperationId);
                if(use.EndedApplicationIds.Count==0?cure!=null:cure==null||!QualifiesCure(s,use.TargetId,cure)
                    ||use.CureOperationId!=use.RiteCommandId+".radiance.cure"
                    ||use.EndedApplicationIds.Any(id=>!journal.Operations.Any(x=>x.Kind==ConditionOperationKind.Apply&&x.Application.Id==id
                        &&x.Application.Kind==use.CurePreference.ToString()&&x.Application.GenericCureAllowed&&x.At.CompareTo(use.At)<=0
                        &&(!x.Application.Expires.HasValue||x.Application.Expires.Value.CompareTo(use.At)>0))))
                    throw new ArgumentException("Invalid source Radiance condition cure provenance.");
            }
            foreach(var rite in s.HealingRites.Where(x=>x.ActualGain>0)) {
                bool first=!s.HealingRites.Any(x=>x.ActorId==rite.ActorId&&x.TurnOrdinal==rite.TurnOrdinal&&x.Revision<rite.Revision&&x.ActualGain>0);
                if(first!=s.SourceRadianceUses.Any(x=>x.RiteCommandId==rite.CommandId)||!s.SourceAuraHealing.Any(x=>x.RiteCommandId==rite.CommandId))
                    throw new ArgumentException("Positive source Rite lost its selected healing consumers.");
            }
            foreach(var heal in s.SourceAuraHealing) {
                var q=heal.Qualification;Source(s,q.OwnerId,q.TargetId,q.SourceBindingId,BishopProfile.Aura);
                var rite=s.HealingRites.SingleOrDefault(x=>x.CommandId==heal.RiteCommandId);
                if(rite==null||rite.Revision!=heal.Revision||rite.At!=heal.At||rite.TargetId!=q.TargetId||rite.ActorId!=q.OwnerId
                    ||rite.ActualGain!=heal.BaseGain||heal.HpAfter>s.Lives.Single(x=>x.ActorId==q.TargetId).MaximumHp
                    ||heal.HpBefore!=(s.SourceRadianceUses.SingleOrDefault(x=>x.RiteCommandId==rite.CommandId)?.HpAfter??ConsecrationProfile.AfterGround(s,rite)))
                    throw new ArgumentException("Source Faith healing lost its paid Rite predecessor.");
            }
            foreach(var selection in s.MercySelections) {
                Offer(s,selection.Offer);var c=Receipt(s,selection.CommandId,selection.Revision);
                Turn(s,selection.Revision,selection.Offer.TurnOrdinal,selection.Offer.SourceActorId,selection.At,selection.Offer.CalendarId);
                if(c.Kind!=CommandKind.SelectMercyBeneficiaries||c.Actor!=selection.Offer.SourceActorId||c.Target!=selection.Offer.OfferId
                    ||c.MercySelection==null||!c.MercySelection.BeneficiaryIds.SequenceEqual(selection.BeneficiaryIds)
                    ||s.MercySelections.Any(x=>x!=selection&&x.Offer.OfferId==selection.Offer.OfferId))
                    throw new ArgumentException("Mercy selection lost its actual choice receipt.");
                foreach(var q in selection.Qualifications)Source(s,q.OwnerId,q.TargetId,q.SourceBindingId,MercyFeature);
            }
            if(s.Receipts.Count(x=>reader.Read(x).Kind==CommandKind.SelectMercyBeneficiaries)!=s.MercySelections.Length)
                throw new ArgumentException("Mercy selection receipt coverage mismatch.");
            if(s.MercyPending!=null) {
                var offer=s.MercyPending;Offer(s,offer);
                if(s.Encounter==null||s.Encounter.TurnOrdinal!=offer.TurnOrdinal||s.Encounter.CurrentActor!=offer.SourceActorId||s.RuleClock!=offer.At
                    ||s.MercySelections.Any(x=>x.Offer.OfferId==offer.OfferId))throw new ArgumentException("Stale or already resolved Mercy start offer.");
            }
            if(s.MercyHealing.Select(x=>Key(x.Qualification)).Distinct(StringComparer.Ordinal).Count()!=s.MercyHealing.Length
                ||s.MercyNecrotic.Select(x=>Key(x.Qualification)).Distinct(StringComparer.Ordinal).Count()!=s.MercyNecrotic.Length)
                throw new ArgumentException("Mercy allowance was consumed more than once in its ordinary round.");
            foreach(var heal in s.MercyHealing) {
                var q=heal.Qualification;Mercy(s,q,heal.Revision,heal.At);
                if(heal.HpAfter>s.Lives.Single(x=>x.ActorId==q.TargetId).MaximumHp)throw new ArgumentException("Mercy recovery exceeds actual maximum HP.");
                if(heal.ProducerKind==SourceHealingProducerKind.DivineInvocation) {CampfireInvocationProfile.ValidateMercy(s,heal);continue;}
                if(heal.ProducerKind==SourceHealingProducerKind.LayOnHands) {CampfireLayOnHandsProfile.ValidateMercy(s,heal);continue;}
                if(heal.ProducerKind==SourceHealingProducerKind.MercifulSmite) {CampfireSmiteProfile.ValidateMercy(s,heal);continue;}
                if(heal.ProducerKind==SourceHealingProducerKind.Blessing) {CampfireBlessingProfile.ValidateMercy(s,heal);continue;}
                if(heal.ProducerKind==SourceHealingProducerKind.Bloodleech) {CampfirePoisonProfile.ValidateMercy(s,heal);continue;}
                var rite=s.HealingRites.SingleOrDefault(x=>x.CommandId==heal.RiteCommandId);
                if(rite==null||rite.Revision!=heal.Revision||rite.At!=heal.At||rite.TargetId!=q.TargetId||rite.ActualGain!=heal.BaseGain
                    ||heal.HpAfter>s.Lives.Single(x=>x.ActorId==q.TargetId).MaximumHp
                    ||heal.HpBefore!=(s.SourceAuraHealing.SingleOrDefault(x=>x.RiteCommandId==rite.CommandId)?.HpAfter
                        ??s.SourceRadianceUses.SingleOrDefault(x=>x.RiteCommandId==rite.CommandId)?.HpAfter??ConsecrationProfile.AfterGround(s,rite)))
                    throw new ArgumentException("Mercy healing lost its original positive Rite or immediate predecessor.");
            }
            foreach(var damage in s.MercyNecrotic) {
                Mercy(s,damage.Qualification,damage.Revision,damage.At);
                // No current Campfire attack produces necrotic damage. Mechanical controls cannot masquerade as native gameplay history.
                var attack=s.MeleeAttacks.SingleOrDefault(x=>x.Id==damage.CauseId&&x.Revision==damage.Revision&&x.TargetId==damage.Qualification.TargetId);
                if(attack?.Damage.Provenance?.Source.DamageType!="necrotic")throw new ArgumentException("Mercy necrotic consumption lacks an actual native necrotic cause.");
            }
            foreach(var journal in s.Conditions)
                if(journal.Operations.Any(x=>x.Kind==ConditionOperationKind.Cure&&(x.Subject=="Frightened"||x.Subject=="Poisoned")
                    &&!QualifiesCure(s,journal.Target,x)))throw new ArgumentException("Unqualified source condition cure.");
        }
    }
}
