using System;
using System.Linq;

namespace Decennium.Foundation
{
    public static class CampfireBlessingProfile
    {
        public const string Prefix="TEST_ONLY.campfire-blessing-v1-";
        public const byte Marker=0xCE;
        public const int MaxUses=128,MaxActivities=512,MaxTurnEnds=2048;
        public const string FeatureId="paladin.supplement.oath-of-mercy.blessing-of-the-meek",SpellId=FeatureId;
        public const string OathPrimingFeatureId="paladin.engine.oath-melee-entitlement";
        public static bool SelectedFingerprint(string value)=>value!=null&&value.StartsWith(Prefix,StringComparison.Ordinal)||CampfirePoisonProfile.SelectedFingerprint(value);
        public static bool IsSelected(Snapshot s)=>s?.CampfireGenesis!=null&&SelectedFingerprint(s.ContentFingerprint);
        public static bool Owns(Snapshot s,string actor)=>IsSelected(s)&&s.CharacterFeatureGrants.Any(x=>x.ActorId==actor
            &&x.FeatureId==FeatureId&&x.ClassName=="Paladin"&&x.ClassLevel==3&&x.Origin==CharacterFeatureGrantOrigin.SourceBuildAutomatic
            &&CampfireGenesisProfile.ValidGrant(s,x));
        public static int RpPaidBefore(Snapshot s,string actor,long revision)=>IsSelected(s)&&s.SourceBlessing?.OwnerId==actor
            ?s.SourceBlessing.Uses.Where(x=>x.Revision<revision).Sum(x=>x.RpPaid):0;
        public static int ArmorBonus(Snapshot s,string target)=>IsSelected(s)&&s.SourceBlessing!=null&&s.SourceBlessing.Uses.Any(x=>
            x.TargetId==target&&x.ArmorEffect!=null&&x.ArmorEffect.Present&&x.At<=s.RuleClock&&x.ArmorEffect.ExpiresAt>s.RuleClock)?2:0;
        public static SourceOathEntitlementRecord CurrentOathEntitlement(Snapshot s,string actor,long beforeRevision=long.MaxValue)
            =>Entitlement(s,actor,beforeRevision,s?.RuleClock??default(RuleTime));
        private static SourceOathEntitlementRecord Entitlement(Snapshot s,string actor,long beforeRevision,RuleTime at)
        {
            if(!Owns(s,actor)||s.SourceBlessing==null||s.WorldSchedule==null)return null;
            long consumed=s.SourceBlessing.Uses.Where(x=>x.Revision<beforeRevision).Select(x=>x.Revision).DefaultIfEmpty(0).Max();
            foreach(var hit in s.MeleeAttacks.Where(x=>x.AttackerId==actor&&x.Attack.Hit&&x.Revision>consumed&&x.Revision<beforeRevision
                &&x.Damage.Provenance!=null&&x.Damage.Provenance.AppliedFeatureIds.Contains(OathPrimingFeatureId,StringComparer.Ordinal))
                .OrderByDescending(x=>x.Revision)) {
                long slot=s.WorldSchedule.SlotAt(hit.At),prior=s.WorldSchedule.LatestStart(actor,slot);
                long next=prior<0?s.WorldSchedule.Order.ToList().IndexOf(actor):checked(prior+s.WorldSchedule.Order.Count);
                var expires=s.WorldSchedule.Start(checked(next+1));
                if(hit.At<=at&&at<expires)return new SourceOathEntitlementRecord(hit.Id,hit.Revision,expires);
            }
            return null;
        }
        public static NativeCommandConstraintV1 PayloadConstraintV1(Snapshot s,Command c)
        {
            const string site="engine/com.decennium.foundation/Runtime/Core/CampfireBlessingProfile.cs";
            if(!IsSelected(s))return new NativeCommandConstraintV1("SourceBlessingUnsupported",site,37);
            if(c.SpellCast==null||c.Kind!=CommandKind.CastKnownSpell||c.SpellCast.SpellId!=SpellId||!Validation.ValidId(c.Target)
                ||!Validation.ValidId(c.SpellCast.FocusItemId)||c.SpellCast.WillingTarget||c.SpellCast.ElectFocusedDc||c.X!=0||c.Y!=0
                ||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.OverwatchRider!=OverwatchRider.None
                ||c.SuppressionFire!=null||c.DefensiveFormation!=null||c.ExpeditionAssignment!=null||c.HarvestSelection!=null
                ||c.MiningSelection!=null||c.ProspectingExposure!=null||c.RouteMappingWork!=null||c.IntimidatingPresence!=null
                ||c.HealingRite!=null||c.Guidance!=null||c.SanctuaryResponse!=null||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null
                ||c.MercySelection!=null||c.LayOnHands!=null||c.MercifulSmite!=null||c.SmiteHealing!=null)
                return new NativeCommandConstraintV1("UnexpectedBlessingPayload",site,45);
            return null;
        }
        internal static void ValidateMercy(Snapshot s,SourceMercyHealingRecord heal)
        {
            var use=s.SourceBlessing?.Uses.SingleOrDefault(x=>x.CommandId==heal.ProducerCommandId);
            if(!IsSelected(s)||heal.ProducerKind!=SourceHealingProducerKind.Blessing||use==null||use.TargetId!=heal.ProducerTargetId
                ||use.Revision!=heal.Revision||use.At!=heal.At||use.ActualGain<=0||use.ActualGain!=heal.BaseGain||use.HpAfter!=heal.HpBefore)
                throw new ArgumentException("Blessing Mercy lost its paid positive original healing.");
        }
        private static Command Receipt(Snapshot s,string id,long revision)
        {var r=s.Receipts.SingleOrDefault(x=>x.Id==id&&x.Revision==revision);return r==null?null:CommandHistory.Read(r);}
        private static void Turn(Snapshot s,SpellTurnIdentity turn,long revision,RuleTime at)
        {
            var calendar=s.WorldSchedule;var encounter=EncounterHistory.AtRevision(s,revision);
            int actual=encounter==null?-1:encounter.ObservedOrdinals.Where((x,i)=>encounter.StartRevisions[i]<=revision).DefaultIfEmpty(-1).Last();
            if(turn==null||turn.IsCarried||turn.EpochId!=calendar.Id||turn.LocalStart!=turn.GlobalStart||turn.LocalStart!=actual
                ||encounter==null||!EncounterHistory.MatchesTurn(encounter,actual,turn.ActorId)||!encounter.OrderAt(actual).SequenceEqual(calendar.Order)
                ||calendar.LatestStart(turn.ActorId,actual)!=actual||at<calendar.Start(actual)||at>=calendar.Start(checked(actual+1))||at>s.RuleClock)
                throw new ArgumentException("Source casting lost its actual regular-turn identity.");
        }
        internal static void Validate(Snapshot s, Validation.ReceiptReader reader)
        {
            bool selected=IsSelected(s);
            if((s.SourceBlessing!=null)!=selected||SelectedFingerprint(s.ContentFingerprint)&&!selected)throw new ArgumentException("Source Blessing envelope mismatch.");
            if(!selected)return;
            var record=s.SourceBlessing;var calendar=s.WorldSchedule;var source=s.CampfireGenesis.Sources.SingleOrDefault(x=>x.Id==record.SourceBindingId);
            var character=s.Characters.SingleOrDefault(x=>x.ActorId==record.OwnerId);var build=CampfireGenesisProfile.Character(s,record.OwnerId);
            var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==record.OwnerId);
            if(!s.TestOnly||s.SchemaVersion!=Snapshot.SharedCharacterAdvancementSchema||calendar==null||calendar.Order.Count!=10
                ||record.SourceBindingId!="paladin-oaths"||source==null||source.Revision!=record.SourceRevision||!Owns(s,record.OwnerId)
                ||character==null||build==null||!build.SourceBindingIds.Contains(record.SourceBindingId)||character.Levels.Count(x=>x.ClassName=="Paladin")!=4
                ||character.Abilities[(int)CharacterAbility.Charisma]!=14||pool==null||pool.InitialFunding.Amount!=4
                ||!s.CampfireGenesis.Allocations.Any(x=>x.ActorId==record.OwnerId&&x.Kind=="KnownSpell"&&x.ProfileId==SpellId
                    &&x.SourceBindingId==record.SourceBindingId&&x.Quantity==new RuleQuantity(1))
                ||s.ConnectedClericCasting||s.CastingStrain.Length!=0||s.SpellCasts.Length!=0||s.CastingActivities.Length!=0||s.CastingTurnEnds.Length!=0||s.SpellEffects.Length!=0)
                throw new ArgumentException("Blessing requires actual Paladin4 source casting and finite shared RP4.");
            foreach(var use in record.Uses) {
                var command=Receipt(s,use.CommandId,use.Revision);var target=s.Lives.SingleOrDefault(x=>x.ActorId==use.TargetId);
                var focus=s.PortableEquipment.SingleOrDefault(x=>x.Id==use.FocusItemId);var prime=Entitlement(s,use.ActorId,use.Revision,use.At);
                if(use.Revision>s.Revision||command?.Kind!=CommandKind.CastKnownSpell||command.Actor!=use.ActorId||command.Target!=use.TargetId
                    ||PayloadConstraintV1(s,command)!=null||command.SpellCast.FocusItemId!=use.FocusItemId||use.CastingModifier!=2
                    ||use.RpBefore!=pool.InitialFunding.Amount-RpPaidBefore(s,use.ActorId,use.Revision)-CampfireSmiteProfile.RpPaidBefore(s,use.ActorId,use.Revision)
                    ||target==null||CampfireGenesisProfile.Character(s,use.TargetId)==null||use.EffectiveMax>target.MaximumHp
                    ||focus==null||focus.ProfileId!="holy-symbols.amulet"||!s.CampfireGenesis.Allocations.Any(x=>x.ActorId==use.ActorId&&x.Kind=="PhysicalItem"
                        &&x.ParentId==focus.Id&&x.ProfileId==focus.ProfileId)
                    ||use.PrimingAttackId!=(prime?.AttackId??"")||use.PrimingExpiresAt!=prime?.ExpiresAt
                    ||record.Uses.Any(x=>x!=use&&x.Turn.SameAs(use.Turn)))
                    throw new ArgumentException("Blessing receipt, source, payment or priming chronology differs.");
                Turn(s,use.Turn,use.Revision,use.At);
                if(use.ArmorEffect!=null) {
                    var effect=use.ArmorEffect;long next=checked(use.Turn.LocalStart+calendar.Order.Count);
                    if(effect.ExpiryTurn.ActorId!=use.ActorId||effect.ExpiryTurn.EpochId!=calendar.Id||effect.ExpiryTurn.LocalStart!=next
                        ||effect.ExpiryTurn.GlobalStart!=next||effect.ExpiresAt!=calendar.Start(next)
                        ||effect.Present!=(s.RuleClock<effect.ExpiresAt)||!effect.Present&&(effect.EndedAt!=effect.ExpiresAt
                            ||effect.EndRevision>s.Revision||Receipt(s,effect.EndCauseId,effect.EndRevision)==null))
                        throw new ArgumentException("Blessing armor lost its actual next-Start expiry.");
                }
            }
            if(s.Receipts.Count(x=>reader.Read(x).Kind==CommandKind.CastKnownSpell)!=record.Uses.Count)
                throw new ArgumentException("Blessing cast receipt coverage differs.");
            foreach(var activity in record.Activities) {
                if(activity.Revision>s.Revision||Receipt(s,activity.CommandId,activity.Revision)==null)throw new ArgumentException("Source casting activity lost its receipt.");
                Turn(s,activity.Turn,activity.Revision,activity.At);
                bool spell=record.Uses.Any(x=>x.CommandId==activity.CommandId&&x.Revision==activity.Revision&&x.At==activity.At&&x.Turn.SameAs(activity.Turn));
                bool hands=s.SourceLayOnHands.Uses.Any(x=>x.CommandId==activity.CommandId&&x.Revision==activity.Revision&&x.ActorId==record.OwnerId
                    &&x.At==activity.At&&x.CalendarId==activity.Turn.EpochId&&x.TurnOrdinal==activity.Turn.LocalStart);
                bool smite=s.SourceSmite.Elections.Any(x=>x.CommandId==activity.CommandId&&x.Revision==activity.Revision&&!x.Declined
                    &&s.SourceSmite.Offers.Any(o=>o.AttackId==x.AttackId&&o.ActorId==record.OwnerId&&o.At==activity.At
                        &&o.CalendarId==activity.Turn.EpochId&&o.TurnOrdinal==activity.Turn.LocalStart));
                if(activity.Kind!=(spell?CastingActivityKind.Spell:CastingActivityKind.MagicalClassAbility)||!spell&&!hands&&!smite)
                    throw new ArgumentException("Casting activity has no actual paid magical producer.");
            }
            if(record.Activities.Count!=record.Uses.Count+s.SourceLayOnHands.Uses.Count(x=>x.ActorId==record.OwnerId)+s.SourceSmite.Elections.Count(x=>!x.Declined))
                throw new ArgumentException("Source casting activity coverage differs.");
            foreach(var end in record.TurnEnds) {
                var command=Receipt(s,end.CauseId,end.Revision);
                if(end.Revision>s.Revision||end.Turn.IsCarried||end.Turn.EpochId!=calendar.Id||end.Turn.LocalStart!=end.Turn.GlobalStart
                    ||calendar.LatestStart(record.OwnerId,end.Turn.LocalStart)!=end.Turn.LocalStart||end.At!=calendar.Start(checked(end.Turn.LocalStart+1))
                    ||end.At>s.RuleClock||!CampfireApproachProfile.IsRegularEnd(s,command)||command.Actor!=record.OwnerId
                    ||end.MagicalActivity!=record.Activities.Any(x=>x.Turn.SameAs(end.Turn))||end.Grounding||end.Proficiency!=2)
                    throw new ArgumentException("Source casting regular-End settlement lost its actual cause or activity.");
            }
            // Every completed observed owner interval with nonzero strain or magic requires an End witness.
            if(s.Encounter!=null) {
                foreach(long start in s.Encounter.ObservedOrdinals.Where(x=>calendar.LatestStart(record.OwnerId,x)==x)) {
                    var at=calendar.Start(checked(start+1));if(at>s.RuleClock)continue;
                    var end=record.TurnEnds.SingleOrDefault(x=>x.Turn.LocalStart==start);
                    var preceding=new SourceBlessingRecord(record.OwnerId,record.SourceBindingId,record.SourceRevision,
                        record.Uses.Where(x=>x.At<at),record.Activities.Where(x=>x.At<at),record.TurnEnds.Where(x=>x.At<at));
                    if(end==null&&(preceding.Strain.Dissonance>0||record.Activities.Any(x=>x.Turn.LocalStart==start)))
                        throw new ArgumentException("Source casting omitted a required actual regular End.");
                }
            }
            var current=record.Strain;
            if(current.ActorId!=record.OwnerId)throw new ArgumentException("Source casting owner differs.");
            // Selected-policy canonical replay supplies historical component, perception, living/ally and healing restriction truth.
        }
    }
}
