using System;
using System.Collections.Generic;
using System.Linq;

namespace Decennium.Foundation
{
    public enum SourceCampfireHazardTrigger { Movement, ForcedMovement, RegularStart }
    public sealed class SourceCampfireHazardOccurrence
    {
        public string Id { get; } public long Revision { get; } public RuleTime At { get; }
        public string ActorId { get; } public string CalendarId { get; } public int TurnOrdinal { get; }
        public SourceCampfireHazardTrigger Trigger { get; } public string CauseId { get; }
        public uint RandomBefore { get; } public TypedDamageRecord Defense { get; } public CombatDamageRoll Damage { get; }
        public ActorLifeRecord Before { get; } public ActorLifeRecord After { get; }
        public SourceCampfireHazardOccurrence(string id,long revision,RuleTime at,string actorId,string calendarId,int turnOrdinal,
            SourceCampfireHazardTrigger trigger,string causeId,uint randomBefore,TypedDamageRecord defense,CombatDamageRoll damage,ActorLifeRecord before,ActorLifeRecord after)
        {
            if(new[]{id,actorId,calendarId,causeId}.Any(x=>!Validation.ValidId(x))||revision<1||at<default(RuleTime)||turnOrdinal<0
                ||!Enum.IsDefined(typeof(SourceCampfireHazardTrigger),trigger)||randomBefore==0||defense==null||damage==null||before==null||after==null
                ||before.ActorId!=actorId||after.ActorId!=actorId||before.Dead||before.MaximumHp!=after.MaximumHp||after.Hp>before.Hp
                ||defense.EventId!=id||defense.Revision!=revision||defense.At!=at||defense.TargetId!=actorId||defense.DamageType!="fire"
                ||defense.SuccessfulSaveHalf||defense.ConditionOperationCount<0||damage.Provenance!=null||damage.Smite!=null
                ||damage.Dice.Count!=1||damage.Dice[0]!=defense.Raw||damage.Total!=defense.Effective)
                throw new ArgumentException("Invalid actual campfire damage occurrence.");
            var die=DiceStream.Draw(randomBefore,4);
            if(die.Value+1!=damage.Dice[0]||die.NextState!=damage.EffectsSeed||die.WordsConsumed!=damage.DiceWords)
                throw new ArgumentException("Campfire die differs from its retained RNG.");
            uint random=damage.EffectsSeed;long words=0;
            void Draw(int sides,int natural){if(natural==0)return;var d=DiceStream.Draw(random,sides);if(d.Value+1!=natural)throw new ArgumentException("Campfire life die differs.");random=d.NextState;words=checked(words+d.WordsConsumed);}
            Draw(20,damage.WoundNatural);Draw(6,damage.InjuryD6);Draw(4,damage.StableD4);
            if(random!=damage.FinalRandom||words!=damage.EffectsWords)throw new ArgumentException("Campfire life RNG boundary differs.");
            Id=id;Revision=revision;At=at;ActorId=actorId;CalendarId=calendarId;TurnOrdinal=turnOrdinal;Trigger=trigger;CauseId=causeId;
            RandomBefore=randomBefore;Defense=defense;Damage=damage;Before=before;After=after;
        }
    }
    public sealed class SourceCampfireHazardRecord
    {
        public string HazardId=>CampfireHazardProfile.HazardId;
        public IReadOnlyList<SourceCampfireHazardOccurrence> Occurrences { get; }
        public SourceCampfireHazardRecord(IEnumerable<SourceCampfireHazardOccurrence> occurrences=null)
            : this(null,occurrences) { }
        public SourceCampfireHazardRecord(Snapshot scope,IEnumerable<SourceCampfireHazardOccurrence> occurrences)
        {
            var a=(occurrences??Array.Empty<SourceCampfireHazardOccurrence>()).ToArray();
            if(a.Length>CampfireHazardProfile.MaxOccurrences&&!CampfireContinuationProfile.IsHeader(scope)||a.Any(x=>x==null)||a.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=a.Length
                ||a.GroupBy(x=>x.CalendarId+"|"+x.ActorId+"|"+x.TurnOrdinal).Any(g=>g.Count()!=1))throw new ArgumentException("Duplicate or excessive campfire occurrence.");
            Occurrences=Array.AsReadOnly(a);
        }
        public SourceCampfireHazardRecord WithOccurrences(IEnumerable<SourceCampfireHazardOccurrence> occurrences,Snapshot scope=null)=>new SourceCampfireHazardRecord(scope,occurrences);
    }
    public static class CampfireHazardProfile
    {
        public const string Prefix="TEST_ONLY.campfire-fire-v1-";
        public const byte Marker=0xD5;
        public const string HazardId="campfire.native-fire.3.3";
        public const int CellX=3,CellY=3,MaxOccurrences=128;
        public static bool SelectedFingerprint(string value)=>value!=null&&(value.StartsWith(Prefix,StringComparison.Ordinal)||CampfireDivineSmiteProfile.SelectedFingerprint(value));
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool IsCell(int x,int y)=>x==CellX&&y==CellY;
        public static bool IsCell(Snapshot s,int x,int y)=>x==CampfireApproachProfile.FireX(s)&&y==CampfireApproachProfile.FireY(s);
        public static bool ValidAuraCause(Snapshot s,SourceAuraOfFaithSaveRecord save)=>IsSelected(s)&&save.Consumer==AuraSaveConsumer.Wound
            &&s.SourceHazard!=null&&s.SourceHazard.Occurrences.Any(x=>x.Id==save.CauseId&&x.Revision==save.Revision&&x.At==save.At
                &&x.ActorId==save.Qualification.TargetId&&x.Damage.WoundNatural==save.Natural);
        internal static void Validate(Snapshot s)
        {
            bool selected=IsSelected(s);
            if(!selected){if(s.SourceHazard!=null||SelectedFingerprint(s.ContentFingerprint))throw new ArgumentException("Campfire hazard requires its selected source profile.");return;}
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema||s.SourceHazard==null
                ||s.SourceHazard.Occurrences.Count>CampfireContinuationProfile.Limit(s,MaxOccurrences))throw new ArgumentException("Missing source campfire hazard.");
            foreach(var x in s.SourceHazard.Occurrences) {
                var e=EncounterHistory.AtRevision(s,x.Revision);
                if(e==null||x.Revision>s.Revision||x.At>s.RuleClock||x.CalendarId!=s.WorldSchedule.Id
                    ||!s.Actors.Any(a=>a.Id==x.ActorId)||!s.Receipts.Any(r=>r.Revision==x.Revision)
                    ||e.ObservedOrdinals.Where((n,i)=>e.StartRevisions[i]<=x.Revision).Last()!=x.TurnOrdinal
                    ||x.At<s.WorldSchedule.Start(x.TurnOrdinal)||x.At>=s.WorldSchedule.Start(x.TurnOrdinal+1))
                    throw new ArgumentException("Campfire occurrence lost its actual encounter turn.");
                bool cause=x.Trigger==SourceCampfireHazardTrigger.Movement
                    ?s.TacticalMoves.Any(m=>m.Id==x.CauseId&&m.ActorId==x.ActorId&&m.Status==TacticalMoveStatus.Completed&&m.ResolvedRevision==x.Revision&&IsCell(s,m.ToX,m.ToY)&&!IsCell(s,m.FromX,m.FromY))
                    :x.Trigger==SourceCampfireHazardTrigger.ForcedMovement
                        ?s.OverwatchRiderChoices.Any(r=>r.Id==x.CauseId&&r.TargetId==x.ActorId&&r.ResolvedRevision==x.Revision&&r.Choice==OverwatchRider.Push&&IsCell(s,r.ToX,r.ToY)&&!IsCell(s,r.FromX,r.FromY))
                        :x.CauseId==e.Id+".turn."+x.TurnOrdinal&&EncounterHistory.MatchesTurn(e,x.TurnOrdinal,x.ActorId)
                            &&e.ObservedOrdinals.Where((n,i)=>e.StartRevisions[i]==x.Revision).Contains(x.TurnOrdinal);
                if(!cause)throw new ArgumentException("Campfire occurrence lacks its actual arrival or own Start.");
                var creature=s.Creatures.SingleOrDefault(a=>a.ActorId==x.ActorId);
                string resistance=creature!=null&&creature.DamageResistances.Contains("fire")?creature.SourceId:"";
                string immunity=creature!=null&&creature.DamageImmunities.Contains("fire")?creature.SourceId:"";
                var journal=s.Conditions.Single(a=>a.Target==x.ActorId);
                if(x.Defense.InnateResistanceSource!=resistance||x.Defense.ImmunitySource!=immunity||x.Defense.ConditionPolicyId!=journal.PolicyId
                    ||x.Defense.ConditionOperationCount>journal.Operations.Count||!x.Defense.ConditionOrigin.Equals(journal.Origin))
                    throw new ArgumentException("Campfire defenses lost their native sources.");
                if(x.Damage.WoundNatural!=0&&s.SourceAuraSaves.Count(a=>ValidAuraCause(s,a)&&a.CauseId==x.Id)!=1)
                    throw new ArgumentException("Campfire Wound lacks its actual owning save.");
            }
            // Exact historical positions, defense predicates, life settlement and omitted
            // occurrence prevention are proved by the selected policy's canonical replay.
        }
    }
}
