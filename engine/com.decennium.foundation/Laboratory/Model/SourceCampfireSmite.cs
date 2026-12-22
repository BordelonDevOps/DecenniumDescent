#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireSmite;
        internal TestOnlySharedWorldPolicy EnableSourceCampfireSmite()
        {
            if(initializationStarted||!sourceCampfireLayOnHands||sourceCampfireSmite)
                throw new InvalidOperationException("Source Smite requires a fresh Lay on Hands policy.");
            sourceCampfireSmite=true;
            ContentFingerprint=CampfireSmiteProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-merciful-smite-v1|actual-hit-choice|one-composite-life-event|weapon-first-credit"
                +"|full-healing-allocation|review-c0238e2e-a8f1-580f-a6c8-5274090da19c|wire123");
            return this;
        }
        internal static NativeCommandConstraintV1 SourceSmiteConstraint(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireSmite.cs",line);

        internal static bool SourceSmiteCanOffer(Snapshot s,Command c,bool opportunity)
        {
            if(!CampfireSmiteProfile.Owns(s,c.Actor)||c.Kind!=CommandKind.AttackMeleeWeapon||opportunity
                ||!s.InventoryCombat||s.Encounter?.CurrentActor!=c.Actor||s.WorldSchedule==null
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.SlotAt(s.RuleClock))!=s.Encounter.TurnOrdinal)
                return false;
            var rp=s.ResonancePools.Single(x=>x.ActorId==c.Actor);
            return rp.Current>=1&&!s.SourceSmite.Elections.Any(x=>x.RpPaid>0
                &&CampfireSmiteProfile.Offer(s,x.AttackId).CalendarId==s.WorldSchedule.Id
                &&CampfireSmiteProfile.Offer(s,x.AttackId).Round==s.Encounter.Round);
        }
        internal static NativeCommandConstraintV1 SourceSmiteAttackCapacity(Snapshot s,Command c,bool opportunity)
        {
            if(!SourceSmiteCanOffer(s,c,opportunity))return null;
            if(s.SourceSmite.PendingHit!=null||CampfireSmiteProfile.PendingAllocation(s)!=null)
                return SourceSmiteConstraint("SmiteChoicePending");
            if(s.SourceSmite.Offers.Count>=CampfireContinuationProfile.Limit(s,CampfireSmiteProfile.MaxOffers)||s.Receipts.Length>=CombatHistoryCapacity.For(s).ReceiptsBeforeExit-4)
                return SourceSmiteConstraint("SmiteContinuationCapacityReached");
            return null;
        }
        internal static void OpenSourceSmiteHit(Snapshot s,Command c,string attackId,CombatAttackRoll attack,
            MeleeSourceRecord source,int dieSides,ActorLifeRecord target)
        {
            var item=s.PortableEquipment.Single(x=>x.Id==source.PhysicalWeaponId);
            var offer=new SourceSmiteOfferRecord(attackId,c.Id,s.Revision+1,c.Actor,c.Target,s.WorldSchedule.Id,
                s.Encounter.TurnOrdinal,s.Encounter.Round,s.RuleClock,c.Combat,attack,source,dieSides,
                item.OwnerId,item.CustodianId,target);
            s.SourceSmite=s.SourceSmite.WithOffers(s.SourceSmite.Offers.Append(offer),s);
            s.RandomState=attack.RandomAfter;
        }
        private static NativeCommandConstraintV1 SourceSmiteOpeningConstraint(Snapshot s,Command c)
        {
            if(!CampfireSmiteProfile.IsSelected(s))return null;
            if(s.SourceSmite.PendingHit!=null&&c.Kind!=CommandKind.ResolveMercifulSmite)
                return SourceSmiteConstraint("MercifulSmiteElectionPending");
            if(CampfireSmiteProfile.PendingAllocation(s)!=null&&c.Kind!=CommandKind.AllocateMercifulSmiteHealing)
                return SourceSmiteConstraint("MercifulSmiteHealingPending");
            return null;
        }
        private NativeCommandConstraintV1 SourceSmiteElectionConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireSmiteProfile.IsSelected(s)||s.SourceSmite==null)return SourceSmiteConstraint("MercifulSmiteUnavailable");
            var shape=CampfireSmiteProfile.PayloadConstraintV1(s,c);if(shape!=null)return shape;
            var offer=s.SourceSmite.PendingHit;
            if(offer==null)return SourceSmiteConstraint("NoPendingMercifulSmite");
            if(c.Target!=offer.AttackId||c.Actor!=offer.ActorId)return SourceSmiteConstraint("WrongMercifulSmiteElection");
            if(s.RuleClock!=offer.At||s.RandomState!=offer.RandomState||s.Encounter?.TurnOrdinal!=offer.TurnOrdinal
                ||s.Encounter.CurrentActor!=offer.ActorId||s.WorldSchedule.Id!=offer.CalendarId)
                return SourceSmiteConstraint("StaleMercifulSmiteElection");
            var rp=s.ResonancePools.Single(x=>x.ActorId==c.Actor);
            if(c.MercifulSmite.RpPaid>rp.Current)return SourceSmiteConstraint("InsufficientPaladinRp");
            if(c.MercifulSmite.RpPaid>0&&s.SourceSmite.Elections.Any(x=>x.RpPaid>0
                &&CampfireSmiteProfile.Offer(s,x.AttackId).CalendarId==offer.CalendarId
                &&CampfireSmiteProfile.Offer(s,x.AttackId).Round==offer.Round))
                return SourceSmiteConstraint("MercifulSmiteAlreadyUsedThisRound");
            return TestOnlyClubAttackPolicy.AssessSourceSmiteResume(s,offer);
        }
        private NativeResolutionFailureV1 ResolveSourceSmiteElectionFailureV1(Snapshot s,Command c)
        {
            var failure=SourceSmiteElectionConstraintV1(s,c);if(failure!=null)return failure;
            var offer=s.SourceSmite.PendingHit;
            var rp=s.ResonancePools.Single(x=>x.ActorId==c.Actor);
            var election=new SourceSmiteElectionRecord(c.Id,s.Revision+1,offer.AttackId,rp.Current,c.MercifulSmite.RpPaid);
            if(election.RpPaid>0)s.ResonancePools=s.ResonancePools.Select(x=>x==rp?x.Pay(election.RpPaid):x).ToArray();
            s.SourceSmite=s.SourceSmite.WithElections(s.SourceSmite.Elections.Append(election),s);
            if(election.RpPaid>0)RecordSourceBlessingActivity(s,c,new SpellTurnIdentity(offer.ActorId,offer.CalendarId,offer.TurnOrdinal,offer.TurnOrdinal),
                CastingActivityKind.MagicalClassAbility);
            var result=TestOnlyClubAttackPolicy.ResumeSourceSmite(s,offer,election.RpPaid);
            if(result!=null)return result;
            FinishSourceSmiteWithoutRecipients(s,c);
            ReconcileDyingCadences(s);PauseIncompatibleWork(s);return null;
        }
        private NativeCommandConstraintV1 SourceSmiteHealingConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireSmiteProfile.IsSelected(s))return SourceSmiteConstraint("MercifulSmiteUnavailable");
            var shape=CampfireSmiteProfile.PayloadConstraintV1(s,c);if(shape!=null)return shape;
            var election=CampfireSmiteProfile.PendingAllocation(s);
            if(election==null)return SourceSmiteConstraint("NoPendingMercifulSmiteHealing");
            var offer=CampfireSmiteProfile.Offer(s,election.AttackId);
            if(c.Actor!=offer.ActorId||c.Target!=offer.AttackId)return SourceSmiteConstraint("WrongMercifulSmiteHealing");
            var damage=s.MeleeAttacks.Single(x=>x.Id==offer.AttackId).Damage.Smite;
            if(c.SmiteHealing.Allocations.Count==0||c.SmiteHealing.TotalAllocated!=damage.HealingBudget)
                return SourceSmiteConstraint("MercifulSmiteFullAllocationRequired");
            foreach(var allocation in c.SmiteHealing.Allocations) {
                if(!SourceSmiteHealingRules.EligibleRecipient(s,c.Actor,allocation.TargetId))
                    return SourceSmiteConstraint("InvalidMercifulSmiteRecipient");
                if(s.PeriodicRiders.Any(x=>x.TargetId==allocation.TargetId&&x.Present
                    &&!(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonRules.IsBloodleech(x))
                    &&!(CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchRules.IsBleed(x))
                    &&(!SoldierSniperContent.IsEnabled(s)||!AmmunitionBleedRules.IsValidProfile(x))))
                    return SourceSmiteConstraint("MercifulSmiteHealingInteractionUnsupported");
            }
            if(s.MercyHealing.Length+c.SmiteHealing.Allocations.Count>CampfireHealingProfile.MaxMercyUses)
                return SourceSmiteConstraint("MercyHealingHistoryFull");
            return SourcePoisonRules.AssessHealingCapacity(s,c.SmiteHealing.Allocations.Select(x=>x.TargetId));
        }
        private NativeResolutionFailureV1 ResolveSourceSmiteHealingFailureV1(Snapshot s,Command c)
        {
            var failure=SourceSmiteHealingConstraintV1(s,c);if(failure!=null)return failure;
            var offer=CampfireSmiteProfile.Offer(s,c.Target);
            var damage=s.MeleeAttacks.Single(x=>x.Id==offer.AttackId).Damage.Smite;
            SourceSmiteHealingRules.SettleAllocation(s,c,offer,damage);
            ReconcileDyingCadences(s);PauseIncompatibleWork(s);return null;
        }
        internal static void FinishSourceSmiteWithoutRecipients(Snapshot s,Command c)
        {
            if(!CampfireSmiteProfile.IsSelected(s))return;
            var election=CampfireSmiteProfile.PendingAllocation(s);if(election==null)return;
            var offer=CampfireSmiteProfile.Offer(s,election.AttackId);
            if(s.Actors.Any(x=>SourceSmiteHealingRules.EligibleRecipient(s,offer.ActorId,x.Id)))return;
            s.SourceSmite=s.SourceSmite.WithHealing(s.SourceSmite.Healing.Append(new SourceSmiteHealingRecord(
                c.Id,s.Revision+1,offer.AttackId,s.RuleClock,new SmiteHealingRequest(Array.Empty<SmiteHealingAllocation>()),
                Array.Empty<InvocationHealingRecord>(),noLegalRecipients:true)),s);
        }
        private NativeCommandConstraintV1 SourceSmiteConstraintV1(Snapshot s,Command c)
            =>c.Kind==CommandKind.ResolveMercifulSmite?SourceSmiteElectionConstraintV1(s,c):SourceSmiteHealingConstraintV1(s,c);
        private CommandQueryResult QuerySourceSmite(Snapshot s,Command c)
        {
            var failure=SourceSmiteConstraintV1(s,c);
            return new CommandQueryResult(true,failure==null,failure?.NativeCode??"Available",s.Revision,
                failure==null&&c.Kind==CommandKind.ResolveMercifulSmite&&c.MercifulSmite.RpPaid>0
                    ?new[]{new CommandCost("rp",c.Actor,c.MercifulSmite.RpPaid)}:null);
        }
        private IEnumerable<Command> DiscoverSourceSmite(Snapshot s,Authority authority,string actor)
        {
            if(!CampfireSmiteProfile.Owns(s,actor))yield break;
            int index=0;
            Command Choice(CommandKind kind,string target,MercifulSmiteRequest pay=null,SmiteHealingRequest healing=null)
                =>new Command("camp.option.smite."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."
                    +(index++).ToString(CultureInfo.InvariantCulture),actor,s.Revision,kind,target,
                    mercifulSmite:pay,smiteHealing:healing);
            var pending=s.SourceSmite.PendingHit;
            if(pending!=null) {
                for(int rp=0;rp<=2;rp++) {
                    var c=Choice(CommandKind.ResolveMercifulSmite,pending.AttackId,new MercifulSmiteRequest(rp));
                    if(SourceSmiteElectionConstraintV1(s,c)==null)yield return c;
                }
                yield break;
            }
            var allocation=CampfireSmiteProfile.PendingAllocation(s);if(allocation==null)yield break;
            var damage=s.MeleeAttacks.Single(x=>x.Id==allocation.AttackId).Damage.Smite;
            var recipients=s.Actors.Where(x=>authority.Controls(x.Id)&&SourceSmiteHealingRules.EligibleRecipient(s,actor,x.Id))
                .Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            IEnumerable<SmiteHealingAllocation[]> Allocate(int start,int left,List<SmiteHealingAllocation> selected)
            {
                if(left==0){yield return selected.ToArray();yield break;}
                if(selected.Count==3)yield break;
                for(int i=start;i<recipients.Length;i++)for(int n=1;n<=left;n++) {
                    selected.Add(new SmiteHealingAllocation(recipients[i],n));
                    foreach(var row in Allocate(i+1,left-n,selected))yield return row;
                    selected.RemoveAt(selected.Count-1);
                }
            }
            foreach(var amounts in Allocate(0,damage.HealingBudget,new List<SmiteHealingAllocation>())) {
                var c=Choice(CommandKind.AllocateMercifulSmiteHealing,allocation.AttackId,healing:new SmiteHealingRequest(amounts));
                if(SourceSmiteHealingConstraintV1(s,c)==null)yield return c;
            }
        }
    }
}
#endif
