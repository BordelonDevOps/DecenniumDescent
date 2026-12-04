using System;

namespace Decennium.Foundation
{
    public sealed class SourceAuraOfFaithQualification
    {
        public string OwnerId { get; }
        public string TargetId { get; }
        public string SourceBindingId { get; }
        public string SourceId=>BishopProfile.Aura;
        public long AcquiredRevision { get; }
        public bool OwnerConscious { get; }
        public bool Allied { get; }
        public bool RecipientConscious { get; }
        public bool Perceived { get; }
        public RuleQuantity OwnerX { get; }
        public RuleQuantity OwnerY { get; }
        public RuleQuantity TargetX { get; }
        public RuleQuantity TargetY { get; }
        public RuleQuantity DistanceFeet { get; }
        public bool Qualified=>OwnerConscious&&Allied&&RecipientConscious&&Perceived&&DistanceFeet<=new RuleQuantity(15);
        public int Bonus=>Qualified?1:0;
        public SourceAuraOfFaithQualification(string ownerId,string targetId,string sourceBindingId,long acquiredRevision,
            bool ownerConscious,bool allied,bool recipientConscious,bool perceived,RuleQuantity ownerX,RuleQuantity ownerY,RuleQuantity targetX,RuleQuantity targetY)
        {
            if(!Validation.ValidId(ownerId)||!Validation.ValidId(targetId)||!Validation.ValidId(sourceBindingId)||acquiredRevision!=0
                ||perceived&&!recipientConscious)throw new ArgumentException("Invalid source Aura qualification.");
            OwnerId=ownerId;TargetId=targetId;SourceBindingId=sourceBindingId;AcquiredRevision=acquiredRevision;
            OwnerConscious=ownerConscious;Allied=allied;RecipientConscious=recipientConscious;Perceived=perceived;
            OwnerX=ownerX;OwnerY=ownerY;TargetX=targetX;TargetY=targetY;
            var dx=ownerX>=targetX?ownerX-targetX:targetX-ownerX;var dy=ownerY>=targetY?ownerY-targetY:targetY-ownerY;
            DistanceFeet=(dx>=dy?dx:dy).Scale(5);
        }
    }
    public sealed class SourceAuraOfFaithSaveRecord
    {
        public string Id { get; }
        public string CauseId { get; }
        public long Revision { get; }
        public RuleTime At { get; }
        public AuraSaveConsumer Consumer { get; }
        public SourceAuraOfFaithQualification Qualification { get; }
        public int BaseModifier { get; }
        public int OtherTemporaryBonus { get; }
        public int EffectiveTemporaryBonus=>Math.Max(OtherTemporaryBonus,Qualification.Bonus);
        public int AuraContribution=>EffectiveTemporaryBonus-OtherTemporaryBonus;
        public int Modifier=>checked(BaseModifier+EffectiveTemporaryBonus);
        public long Dc { get; }
        public int Natural { get; }
        public long Total=>AutomaticFailure?0:(long)Natural+Modifier;
        public bool AutomaticFailure { get; }
        public bool Success { get; }
        public bool OutcomeChangedByAura=>!AutomaticFailure&&Success&&(long)Natural+BaseModifier+OtherTemporaryBonus<Dc;
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public long WordsConsumed { get; }
        public SourceAuraOfFaithSaveRecord(string id,string cause,long revision,RuleTime at,AuraSaveConsumer consumer,
            SourceAuraOfFaithQualification qualification,int basis,int otherTemporary,long dc,int natural,bool automatic,bool success,
            uint randomBefore,uint randomAfter,long words)
        {
            if(!Validation.ValidId(id)||!Validation.ValidId(cause)||revision<1||qualification==null||!Enum.IsDefined(typeof(AuraSaveConsumer),consumer)
                ||otherTemporary<0||dc<0||words<0||randomBefore==0||randomAfter==0
                ||automatic&&(natural!=0||success||words!=0||randomBefore!=randomAfter)
                ||!automatic&&(natural<1||natural>20||words<1||success!=((long)natural+basis+Math.Max(otherTemporary,qualification.Bonus)>=dc)))
                throw new ArgumentException("Invalid source Aura save.");
            Id=id;CauseId=cause;Revision=revision;At=at;Consumer=consumer;Qualification=qualification;BaseModifier=basis;OtherTemporaryBonus=otherTemporary;
            Dc=dc;Natural=natural;AutomaticFailure=automatic;Success=success;RandomBefore=randomBefore;RandomAfter=randomAfter;WordsConsumed=words;
            _=Modifier;
        }
    }
}
