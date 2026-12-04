using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public sealed class MercySelectionRequest
    {
        public IReadOnlyList<string> BeneficiaryIds { get; }
        public MercySelectionRequest(IEnumerable<string> beneficiaryIds)=>BeneficiaryIds=CampfireGenesisProfile.Ids(beneficiaryIds,3);
    }
    public sealed class MercyStartOfferRecord
    {
        public string OfferId { get; }
        public string StartCommandId { get; }
        public long StartRevision { get; }
        public string SourceActorId { get; }
        public string CalendarId { get; }
        public int TurnOrdinal { get; }
        public long Round { get; }
        public RuleTime At { get; }
        public MercyStartOfferRecord(string offerId,string startCommandId,long startRevision,string sourceActorId,string calendarId,
            int turnOrdinal,long round,RuleTime at)
        {
            if(new[]{offerId,startCommandId,sourceActorId,calendarId}.Any(x=>!Validation.ValidId(x))
                ||startRevision<1||turnOrdinal<0||round<1||at<default(RuleTime))throw new ArgumentException("Invalid actual Mercy start offer.");
            OfferId=offerId;StartCommandId=startCommandId;StartRevision=startRevision;SourceActorId=sourceActorId;
            CalendarId=calendarId;TurnOrdinal=turnOrdinal;Round=round;At=at;
        }
    }
    /// <summary>Event-time source predicates. Perceived is the owner's perception of the recipient, not its inverse.</summary>
    public sealed class SourceMercyQualification
    {
        public string OwnerId { get; }
        public string TargetId { get; }
        public string SourceBindingId { get; }
        public string SourceId=>CampfireHealingProfile.MercyFeature;
        public long AcquiredRevision=>0;
        public string SelectionCommandId { get; }
        public string CalendarId { get; }
        public long Round { get; }
        public bool OwnerConscious { get; }
        public bool Allied { get; }
        public bool RecipientLiving { get; }
        public bool Perceived { get; }
        public bool LineOfEffect { get; }
        public RuleQuantity OwnerX { get; }
        public RuleQuantity OwnerY { get; }
        public RuleQuantity TargetX { get; }
        public RuleQuantity TargetY { get; }
        public RuleQuantity DistanceFeet { get; }
        public bool Eligible=>OwnerConscious&&Allied&&RecipientLiving&&Perceived&&LineOfEffect&&DistanceFeet<=new RuleQuantity(10);
        public SourceMercyQualification(string ownerId,string targetId,string sourceBindingId,string selectionCommandId,string calendarId,
            long round,bool ownerConscious,bool allied,bool recipientLiving,bool perceived,bool lineOfEffect,
            RuleQuantity ownerX,RuleQuantity ownerY,RuleQuantity targetX,RuleQuantity targetY)
        {
            if(new[]{ownerId,targetId,sourceBindingId,selectionCommandId,calendarId}.Any(x=>!Validation.ValidId(x))||round<1)
                throw new ArgumentException("Invalid source Mercy qualification.");
            OwnerId=ownerId;TargetId=targetId;SourceBindingId=sourceBindingId;SelectionCommandId=selectionCommandId;CalendarId=calendarId;
            Round=round;OwnerConscious=ownerConscious;Allied=allied;RecipientLiving=recipientLiving;Perceived=perceived;LineOfEffect=lineOfEffect;
            OwnerX=ownerX;OwnerY=ownerY;TargetX=targetX;TargetY=targetY;
            var dx=ownerX>=targetX?ownerX-targetX:targetX-ownerX;var dy=ownerY>=targetY?ownerY-targetY:targetY-ownerY;
            DistanceFeet=(dx>=dy?dx:dy).Scale(5);
        }
    }
    public sealed class SourceMercySelectionRecord
    {
        public string CommandId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public MercyStartOfferRecord Offer { get; }
        public IReadOnlyList<SourceMercyQualification> Qualifications { get; }
        public IReadOnlyList<string> BeneficiaryIds { get; }
        public SourceMercySelectionRecord(string commandId,long revision,RuleTime at,MercyStartOfferRecord offer,IEnumerable<SourceMercyQualification> beneficiaries)
        {
            var rows=beneficiaries?.OrderBy(x=>x?.TargetId,StringComparer.Ordinal).ToArray();
            if(!Validation.ValidId(commandId)||offer==null||revision<=offer.StartRevision||at!=offer.At||rows==null||rows.Length>3
                ||rows.Any(x=>x==null||!x.Eligible||x.SelectionCommandId!=commandId||x.OwnerId!=offer.SourceActorId
                    ||x.CalendarId!=offer.CalendarId||x.Round!=offer.Round)
                ||rows.Select(x=>x.TargetId).Distinct(StringComparer.Ordinal).Count()!=rows.Length)
                throw new ArgumentException("Invalid source Mercy selection.");
            CommandId=commandId;Revision=revision;At=at;Offer=offer;Qualifications=Array.AsReadOnly(rows);
            BeneficiaryIds=Array.AsReadOnly(rows.Select(x=>x.TargetId).ToArray());
        }
    }
    public enum SourceHealingProducerKind { HealingRite, DivineInvocation, LayOnHands, MercifulSmite, Blessing, Bloodleech }
    public sealed class SourceMercyHealingRecord
    {
        public string ProducerCommandId { get; }
        public SourceHealingProducerKind ProducerKind { get; }
        public string ProducerTargetId=>Qualification.TargetId;
        public string RiteCommandId=>ProducerKind==SourceHealingProducerKind.HealingRite?ProducerCommandId:"";
        public long Revision { get; }
        public RuleTime At { get; }
        public SourceMercyQualification Qualification { get; }
        public long BaseGain { get; }
        public long HpBefore { get; }
        public long Requested=>1;
        public long Potential { get; }
        public long HpAfter { get; }
        public long ActualGain=>HpAfter-HpBefore;
        public bool AllowanceConsumed=>true;
        public SourceMercyHealingRecord(string riteCommandId,long revision,RuleTime at,SourceMercyQualification qualification,
            long baseGain,long hpBefore,long potential,long hpAfter,SourceHealingProducerKind producerKind=SourceHealingProducerKind.HealingRite)
        {
            if(!Enum.IsDefined(typeof(SourceHealingProducerKind),producerKind)||!Validation.ValidId(riteCommandId)||revision<1||at<default(RuleTime)||qualification==null||!qualification.Eligible||baseGain<1
                ||hpBefore<0||potential<0||potential>1||hpAfter<hpBefore||hpAfter-hpBefore>potential)
                throw new ArgumentException("Invalid consumed Mercy healing allowance.");
            ProducerCommandId=riteCommandId;ProducerKind=producerKind;Revision=revision;At=at;Qualification=qualification;BaseGain=baseGain;
            HpBefore=hpBefore;Potential=potential;HpAfter=hpAfter;
        }
    }
    public sealed class SourceMercyNecroticRecord
    {
        public string CauseId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public SourceMercyQualification Qualification { get; }
        // Input to flat DR after any independent successful-save adjustment.
        public long RawDamage { get; }
        public long OtherFlatReduction { get; }
        public bool Resistant { get; }
        public long DamageWithoutMercy { get; }
        public long DamageWithMercy { get; }
        public long DamagePrevented=>DamageWithoutMercy-DamageWithMercy;
        public bool AllowanceConsumed=>true;
        public SourceMercyNecroticRecord(string causeId,long revision,RuleTime at,SourceMercyQualification qualification,
            long rawDamage,long otherFlatReduction,bool resistant,long damageWithoutMercy,long damageWithMercy)
        {
            if(!Validation.ValidId(causeId)||revision<1||at<default(RuleTime)||qualification==null||!qualification.Eligible
                ||rawDamage<0||otherFlatReduction<0||damageWithoutMercy<=0
                ||damageWithoutMercy!=Effective(rawDamage,otherFlatReduction,resistant)
                ||damageWithMercy!=Effective(rawDamage,Math.Max(1,otherFlatReduction),resistant))
                throw new ArgumentException("Invalid consumed Mercy necrotic allowance.");
            CauseId=causeId;Revision=revision;At=at;Qualification=qualification;RawDamage=rawDamage;OtherFlatReduction=otherFlatReduction;
            Resistant=resistant;DamageWithoutMercy=damageWithoutMercy;DamageWithMercy=damageWithMercy;
        }
        private static long Effective(long raw,long reduction,bool resistant)
        {long remaining=raw<=reduction?0:raw-reduction;return resistant?remaining/2:remaining;}
    }
}
