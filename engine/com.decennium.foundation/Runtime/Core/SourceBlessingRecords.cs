using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public sealed class SourceOathEntitlementRecord
    {
        public string AttackId { get; }
        public long AttackRevision { get; }
        public RuleTime ExpiresAt { get; }
        public SourceOathEntitlementRecord(string attackId,long attackRevision,RuleTime expiresAt)
        {
            if(!Validation.ValidId(attackId)||attackRevision<1||expiresAt<=default(RuleTime))throw new ArgumentException("Invalid actual Oath priming witness.");
            AttackId=attackId;AttackRevision=attackRevision;ExpiresAt=expiresAt;
        }
    }
    public sealed class SourceBlessingUse
    {
        public string CommandId { get; }
        public long Revision { get; }
        public string ActorId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public string SpellId=>CampfireBlessingProfile.SpellId;
        public string TargetId { get; }
        public SpellTurnIdentity Turn { get; }
        public string CalendarId=>Turn.EpochId;
        public int TurnOrdinal=>checked((int)Turn.LocalStart);
        public RuleTime At { get; }
        public int Rank=>1;
        public int BaseRp=>2;
        public int ActionPaid=>1;
        public int RpBefore { get; }
        public int Surcharge { get; }
        public int RpPaid=>BaseRp+Surcharge;
        public int RpAfter=>RpBefore-RpPaid;
        public int DissonanceBefore { get; }
        public int DissonanceAfter { get; }
        public int AppliedRefrain { get; }
        public string PrimingAttackId { get; }
        public RuleTime? PrimingExpiresAt { get; }
        public int OathDiscount=>PrimingAttackId==""?0:1;
        public string FocusItemId { get; }
        public bool FocusHeld { get; }
        public bool FocusWorn { get; }
        public int AvailableHands { get; }
        public IReadOnlyList<int> Dice { get; }
        public int CastingModifier { get; }
        public long RequestedHealing=>Dice.Sum()+(long)CastingModifier;
        public long HpBefore { get; }
        public long EffectiveMax { get; }
        public long Potential { get; }
        public long HpAfter { get; }
        public long ActualGain=>HpAfter-HpBefore;
        public bool ArmorEligible=>HpBefore<EffectiveMax-HpBefore;
        public uint RandomBefore { get; }
        public uint RandomAfter { get; }
        public long WordsConsumed { get; }
        public SpellEffectRecord ArmorEffect { get; }
        public SourceBlessingUse(string commandId,long revision,string actorId,string sourceBindingId,string sourceRevision,
            string targetId,SpellTurnIdentity turn,RuleTime at,int rpBefore,int surcharge,int dissonanceBefore,int dissonanceAfter,
            int appliedRefrain,string primingAttackId,RuleTime? primingExpiresAt,string focusItemId,bool focusHeld,bool focusWorn,
            int availableHands,IEnumerable<int> dice,int castingModifier,long hpBefore,long effectiveMax,long potential,long hpAfter,
            uint randomBefore,uint randomAfter,long words,SpellEffectRecord armorEffect=null)
        {
            var rolls=dice?.ToArray();
            if(new[]{commandId,actorId,sourceBindingId,targetId,focusItemId}.Any(x=>!Validation.ValidId(x))
                ||!CreatureActorRecord.Hex(sourceRevision,40)||revision<1||turn==null||turn.IsCarried||turn.ActorId!=actorId
                ||turn.LocalStart>int.MaxValue||at<default(RuleTime)||rpBefore<2||rpBefore>1000||surcharge<0||surcharge>3||rpBefore<2+surcharge
                ||dissonanceBefore<0||appliedRefrain<0||appliedRefrain>3||primingAttackId==null
                ||(primingAttackId!=""&&!Validation.ValidId(primingAttackId))||(primingAttackId!="")!=primingExpiresAt.HasValue
                ||primingExpiresAt.HasValue&&primingExpiresAt.Value<=at
                ||dissonanceAfter!=checked(dissonanceBefore+1+appliedRefrain-(primingAttackId==""?0:1))
                ||!focusHeld&&!focusWorn||availableHands<0||availableHands>2||availableHands==0&&!focusHeld
                ||rolls==null||rolls.Length!=2||rolls.Any(x=>x<1||x>6)||castingModifier<0||castingModifier>30
                ||hpBefore<0||effectiveMax<1||hpBefore>effectiveMax||hpAfter<hpBefore||hpAfter>effectiveMax
                ||potential<0||potential>rolls.Sum()+(long)castingModifier||hpAfter-hpBefore>Math.Min(potential,effectiveMax-hpBefore)
                ||randomBefore==0||randomAfter==0||words<2)
                throw new ArgumentException("Invalid source Blessing casting or healing transaction.");
            uint random=randomBefore;long consumed=0;
            foreach(int die in rolls){var draw=DiceStream.Draw(random,6);if(draw.Value+1!=die)throw new ArgumentException("Blessing dice differ from retained stream.");random=draw.NextState;consumed=checked(consumed+draw.WordsConsumed);}
            if(random!=randomAfter||consumed!=words)throw new ArgumentException("Blessing RNG provenance differs.");
            bool eligible=hpBefore<effectiveMax-hpBefore;
            if((armorEffect!=null)!=eligible||armorEffect!=null&&(armorEffect.Id!=commandId+".blessing.ac"||armorEffect.CastId!=commandId||armorEffect.CastRevision!=revision
                ||armorEffect.SpellId!=CampfireBlessingProfile.SpellId||armorEffect.CasterId!=actorId||armorEffect.TargetId!=targetId
                ||armorEffect.StartedAt!=at||armorEffect.RequiresConcentration||armorEffect.ExpiryKind!=SpellExpiryKind.NextCasterStart
                ||armorEffect.EndReason!=SpellEffectEndReason.None&&armorEffect.EndReason!=SpellEffectEndReason.Expired))
                throw new ArgumentException("Blessing AC lost its pre-healing threshold or nonconcentration lifecycle.");
            CommandId=commandId;Revision=revision;ActorId=actorId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;
            TargetId=targetId;Turn=turn;At=at;RpBefore=rpBefore;Surcharge=surcharge;DissonanceBefore=dissonanceBefore;DissonanceAfter=dissonanceAfter;
            AppliedRefrain=appliedRefrain;PrimingAttackId=primingAttackId;PrimingExpiresAt=primingExpiresAt;FocusItemId=focusItemId;
            FocusHeld=focusHeld;FocusWorn=focusWorn;AvailableHands=availableHands;Dice=Array.AsReadOnly(rolls);CastingModifier=castingModifier;
            HpBefore=hpBefore;EffectiveMax=effectiveMax;Potential=potential;HpAfter=hpAfter;RandomBefore=randomBefore;RandomAfter=randomAfter;
            WordsConsumed=words;ArmorEffect=armorEffect;
        }
        public SourceBlessingUse WithArmorEffect(SpellEffectRecord effect)=>new SourceBlessingUse(CommandId,Revision,ActorId,SourceBindingId,SourceRevision,
            TargetId,Turn,At,RpBefore,Surcharge,DissonanceBefore,DissonanceAfter,AppliedRefrain,PrimingAttackId,PrimingExpiresAt,
            FocusItemId,FocusHeld,FocusWorn,AvailableHands,Dice,CastingModifier,HpBefore,EffectiveMax,Potential,HpAfter,RandomBefore,RandomAfter,WordsConsumed,effect);
    }
    /// <summary>Source-owned ordinary casting state. No parallel current value or legacy Cleric admission.</summary>
    public sealed class SourceBlessingRecord
    {
        public string OwnerId { get; }
        public string SourceBindingId { get; }
        public string SourceRevision { get; }
        public IReadOnlyList<SourceBlessingUse> Uses { get; }
        public IReadOnlyList<CastingActivityRecord> Activities { get; }
        public IReadOnlyList<CastingTurnEndRecord> TurnEnds { get; }
        public CastingStrainRecord Strain
        {
            get {
                var current=new CastingStrainRecord(OwnerId);
                var events=Uses.Select(x=>(at:x.At,revision:x.Revision,use:x,end:(CastingTurnEndRecord)null))
                    .Concat(TurnEnds.Select(x=>(at:x.At,revision:x.Revision,use:(SourceBlessingUse)null,end:x)))
                    .OrderBy(x=>x.at).ThenBy(x=>x.revision);
                foreach(var item in events) {
                    if(item.use!=null) {
                        var use=item.use;
                        if(use.DissonanceBefore!=current.Dissonance||current.RankedBlocked(2,use.CastingModifier)
                            ||use.Surcharge!=current.RankedSurcharge(2,use.CastingModifier))throw new ArgumentException("Blessing strain cost differs from preceding history.");
                        var next=current.BeginAdmittedCast(use.SpellId,1,use.Revision);
                        current=new CastingStrainRecord(OwnerId,checked(next.Dissonance-use.OathDiscount),next.LastSpellId,next.Refrain,next.LastCastRevision);
                        if(current.Dissonance!=use.DissonanceAfter||current.Refrain!=use.AppliedRefrain)throw new ArgumentException("Blessing Refrain or new-strain discount differs.");
                    } else {
                        if(item.end.Before!=current.Dissonance)throw new ArgumentException("Blessing regular-End strain predecessor differs.");
                        current=current.ReduceAtSettledEnd(item.end.MagicalActivity?0:1);
                        if(item.end.After!=current.Dissonance||item.end.Grounding)throw new ArgumentException("Blessing regular-End settlement differs.");
                    }
                }
                return current;
            }
        }
        public SourceBlessingRecord(string ownerId,string sourceBindingId,string sourceRevision,IEnumerable<SourceBlessingUse> uses=null,
            IEnumerable<CastingActivityRecord> activities=null,IEnumerable<CastingTurnEndRecord> turnEnds=null)
        {
            var u=(uses??Array.Empty<SourceBlessingUse>()).ToArray();var a=(activities??Array.Empty<CastingActivityRecord>()).ToArray();
            var e=(turnEnds??Array.Empty<CastingTurnEndRecord>()).ToArray();
            if(!Validation.ValidId(ownerId)||!Validation.ValidId(sourceBindingId)||!CreatureActorRecord.Hex(sourceRevision,40)
                ||u.Length>CampfireBlessingProfile.MaxUses||a.Length>CampfireBlessingProfile.MaxActivities||e.Length>CampfireBlessingProfile.MaxTurnEnds
                ||u.Any(x=>x==null||x.ActorId!=ownerId||x.SourceBindingId!=sourceBindingId||x.SourceRevision!=sourceRevision)
                ||a.Any(x=>x==null||x.Turn.ActorId!=ownerId||x.Kind!=CastingActivityKind.Spell&&x.Kind!=CastingActivityKind.MagicalClassAbility)
                ||e.Any(x=>x==null||x.Turn.ActorId!=ownerId||x.Grounding||x.Proficiency!=2)
                ||u.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()!=u.Length
                ||a.Select(x=>x.CommandId).Distinct(StringComparer.Ordinal).Count()!=a.Length
                ||e.Select(x=>x.Turn.Binding).Distinct(StringComparer.Ordinal).Count()!=e.Length
                ||u.Skip(1).Where((x,i)=>x.Revision<=u[i].Revision).Any()||a.Skip(1).Where((x,i)=>x.Revision<=a[i].Revision).Any()
                ||e.Skip(1).Where((x,i)=>x.At<=e[i].At||x.Revision<e[i].Revision).Any())throw new ArgumentException("Invalid source Blessing envelope.");
            OwnerId=ownerId;SourceBindingId=sourceBindingId;SourceRevision=sourceRevision;Uses=Array.AsReadOnly(u);Activities=Array.AsReadOnly(a);TurnEnds=Array.AsReadOnly(e);
        }
        public SourceBlessingRecord WithUses(IEnumerable<SourceBlessingUse> uses)=>new SourceBlessingRecord(OwnerId,SourceBindingId,SourceRevision,uses,Activities,TurnEnds);
        public SourceBlessingRecord WithActivities(IEnumerable<CastingActivityRecord> activities)=>new SourceBlessingRecord(OwnerId,SourceBindingId,SourceRevision,Uses,activities,TurnEnds);
        public SourceBlessingRecord WithTurnEnds(IEnumerable<CastingTurnEndRecord> turnEnds)=>new SourceBlessingRecord(OwnerId,SourceBindingId,SourceRevision,Uses,Activities,turnEnds);
    }
}
