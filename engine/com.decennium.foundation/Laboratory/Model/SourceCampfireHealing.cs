#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private bool sourceCampfireHealing;

        internal TestOnlySharedWorldPolicy EnableSourceCampfireHealing()
        {
            if(initializationStarted||!sourceCampfireMelee||sourceCampfireHealing)
                throw new InvalidOperationException("Source healing requires a fresh source Campfire melee policy.");
            sourceCampfireHealing=true;
            ContentFingerprint=CampfireHealingProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-rite-radiance-faith-mercy-v1|actual-start-selection|independent-round-allowances"
                +"|review-78c09c58-dc5f-50e5-b4ab-2c8ea73acd4d|wire119");
            return this;
        }

        private static NativeCommandConstraintV1 SourceHealingConstraint(string code)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireHealing.cs",24);

        private NativeCommandConstraintV1 SourceHealingRiteConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireHealingProfile.IsSelected(s)||c.Actor!=CampfireSourceRosterContent.Cleric)
                return SourceHealingConstraint("HealingRiteUnavailable");
            if(!s.InventoryCombat||s.Encounter==null)return SourceHealingConstraint("HealingRiteContextUnsupported");
            if(PendingCalendarChoice(s)||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return SourceHealingConstraint("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor)
                return SourceHealingConstraint("WrongRegularTurn");
            if(!SourceMeleeClassRules.Owns(s,c.Actor,ClericRpProfile.HealingRite))
                return SourceHealingConstraint("HealingRiteNotOwned");
            var character=s.Characters.Single(x=>x.ActorId==c.Actor);
            if(character.Levels.Count(x=>x.ClassName=="Cleric")!=4)
                return SourceHealingConstraint("HealingRiteClassUnsupported");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)
                return SourceHealingConstraint("ConditionPreventsAction");
            if(Interval(s,c.Actor).ActionSpent)return SourceHealingConstraint("ActionAlreadySpent");
            if(OrdinaryInventory.Busy(s,c.Actor)||s.WorldTraversals.Any(x=>(x.ActorId==c.Actor||x.ActorId==c.Target)&&!SourceApproachSpatial.RetainedEntryPose(s,x)))
                return SourceHealingConstraint("HealingRiteRequiresStationaryAccess");
            var target=s.Actors.SingleOrDefault(x=>x.Id==c.Target);
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==c.Target);
            if(target==null||life==null||life.Dead||!s.Encounter.Order.Contains(c.Target)
                ||!SoldierTacticalFeatures.IsAlly(s,c.Actor,c.Target)
                ||s.Creatures.Any(x=>x.ActorId==c.Target&&x.LivingRecipient!=LivingRecipientQualification.Living))
                return SourceHealingConstraint("HealingRiteTargetUnavailable");
            var actor=s.Actors.Single(x=>x.Id==c.Actor);
            if(!SourceApproachSpatial.Within(s,actor,target,30)
                ||ObservationRules.Enabled(s)&&!ObservationGeometry.LineOfEffectClear(s,c.Actor,c.Target)
                ||c.Actor!=c.Target&&!TestOnlyClubAttackPolicy.CanSee(s,c.Actor,c.Target))
                return SourceHealingConstraint("HealingRiteTargetUnavailable");
            if(s.PeriodicRiders.Any(x=>x.TargetId==c.Target&&x.Present
                &&!(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonRules.IsBloodleech(x))
                &&!(CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchRules.IsBleed(x))
                &&(!SoldierSniperContent.IsEnabled(s)||!AmmunitionBleedRules.IsValidProfile(x))))
                return SourceHealingConstraint("HealingRiteSourceInteractionUnsupported");
            var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==c.Actor);
            if(pool==null||pool.Maximum!=DeriveResonanceMaximum(character))
                return SourceHealingConstraint("ResonancePoolUnavailable");
            if(pool.Current<2)return SourceHealingConstraint("InsufficientResonance");
            if(s.HealingRites.Length>=CampfireHealingProfile.MaxHealing)
                return SourceHealingConstraint("HealingRiteHistoryFull");
            if(s.Consecration?.Healing.Count>=ConsecrationRecord.MaxHealing)
                return SourceHealingConstraint("GroundHealingHistoryFull");
            if(s.SourceConsecration?.Healing.Count>=CampfireConsecrationProfile.MaxHealing)
                return SourceHealingConstraint("GroundHealingHistoryFull");
            return SourceHealingClassRules.RadianceConstraintV1(s,c);
        }

        // Called only after the owning Begin/End command finishes mandatory start processing.
        // Healing an unconscious owner during its turn does not manufacture another start.
        private static void ProduceSourceMercyStart(Snapshot s,Command initiating)
        {
            if(!CampfireHealingProfile.IsSelected(s)||!s.InventoryCombat||s.Encounter==null
                ||s.Encounter.CurrentActor!=CampfireSourceRosterContent.Paladin
                ||!SourceMercyRules.OwnerConscious(s,CampfireSourceRosterContent.Paladin))return;
            if(s.MercyPending!=null)throw new InvalidOperationException("A Mercy choice cannot replace an unanswered start.");
            string calendar=WorldTiming.ForEncounter(s).Id;
            if(s.MercySelections.Any(x=>x.Offer.CalendarId==calendar&&x.Offer.TurnOrdinal==s.Encounter.TurnOrdinal))
                throw new InvalidOperationException("A Mercy choice already settled this actual start.");
            if(s.MercySelections.Length>=CampfireContinuationProfile.Limit(s,CampfireHealingProfile.MaxMercySelections))
                throw new InvalidOperationException("Mercy selection history is full.");
            s.MercyPending=new MercyStartOfferRecord("mercy.start."+(s.Revision+1).ToString(CultureInfo.InvariantCulture),
                initiating.Id,s.Revision+1,CampfireSourceRosterContent.Paladin,calendar,
                s.Encounter.TurnOrdinal,s.Encounter.Round,s.RuleClock);
        }

        private static NativeCommandConstraintV1 MercySelectionConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireHealingProfile.IsSelected(s))return SourceHealingConstraint("MercySelectionUnavailable");
            var offer=s.MercyPending;
            if(offer==null||c.Actor!=offer.SourceActorId||c.Target!=offer.OfferId||c.MercySelection==null)
                return SourceHealingConstraint("MercyStartChoiceUnavailable");
            if(c.X!=0||c.Y!=0||c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null
                ||c.OverwatchRider!=OverwatchRider.None||c.SuppressionFire!=null||c.DefensiveFormation!=null
                ||c.ExpeditionAssignment!=null||c.HarvestSelection!=null||c.MiningSelection!=null
                ||c.ProspectingExposure!=null||c.RouteMappingWork!=null||c.IntimidatingPresence!=null
                ||c.HealingRite!=null||c.SpellCast!=null||c.Guidance!=null||c.SanctuaryResponse!=null
                ||c.DivineInvocation!=null||c.GetConsecrateRequest()!=null)
                return SourceHealingConstraint("InvalidMercySelectionRequest");
            if(!s.InventoryCombat||s.Encounter==null||s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor
                ||s.Encounter.TurnOrdinal!=offer.TurnOrdinal||s.Encounter.Round!=offer.Round
                ||s.RuleClock!=offer.At||WorldTiming.ForEncounter(s).Id!=offer.CalendarId)
                return SourceHealingConstraint("WrongRegularTurn");
            if(!SourceMercyRules.OwnerConscious(s,c.Actor))return SourceHealingConstraint("MercyOwnerUnavailable");
            if(s.MercySelections.Length>=CampfireContinuationProfile.Limit(s,CampfireHealingProfile.MaxMercySelections))
                return SourceHealingConstraint("MercySelectionHistoryFull");
            foreach(string target in c.MercySelection.BeneficiaryIds)
                if(!SourceMercyRules.EligibleBeneficiary(s,c.Actor,target))
                    return SourceHealingConstraint("MercyBeneficiaryUnavailable");
            return null;
        }

        private static NativeResolutionFailureV1 ResolveMercySelectionFailureV1(Snapshot s,Command c)
        {
            var failure=MercySelectionConstraintV1(s,c);if(failure!=null)return failure;
            var qualifications=c.MercySelection.BeneficiaryIds.Select(target=>
                SourceMercyRules.QualifySelection(s,c.Actor,target,c.Id)).ToArray();
            s.MercySelections=s.MercySelections.Append(new SourceMercySelectionRecord(c.Id,s.Revision+1,
                s.RuleClock,s.MercyPending,qualifications)).ToArray();
            s.MercyPending=null;
            return null;
        }

        private IEnumerable<Command> DiscoverSourceHealing(Snapshot s,string actor)
        {
            int index=0;
            string Id()=>"camp.healing."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."
                +(index++).ToString(CultureInfo.InvariantCulture);
            if(s.MercyPending!=null) {
                if(s.MercyPending.SourceActorId!=actor)yield break;
                var eligible=CampfireSourceScenario.Party.Where(target=>SourceMercyRules.EligibleBeneficiary(s,actor,target))
                    .OrderBy(x=>x,StringComparer.Ordinal).ToArray();
                for(int mask=0;mask<(1<<eligible.Length);mask++) {
                    var ids=eligible.Where((_,i)=>(mask&(1<<i))!=0).ToArray();
                    if(ids.Length<=3)yield return new Command(Id(),actor,s.Revision,CommandKind.SelectMercyBeneficiaries,
                        s.MercyPending.OfferId,mercySelection:new MercySelectionRequest(ids));
                }
                yield break;
            }
            if(actor!=CampfireSourceRosterContent.Cleric||!s.InventoryCombat||s.Encounter?.CurrentActor!=actor
                ||PendingCalendarChoice(s))yield break;
            foreach(string target in CampfireSourceScenario.Party.OrderBy(x=>x,StringComparer.Ordinal))
                foreach(RadianceCurePreference preference in new[]{RadianceCurePreference.None,
                    RadianceCurePreference.Frightened,RadianceCurePreference.Poisoned})
                    yield return new Command(Id(),actor,s.Revision,CommandKind.UseHealingRite,target,
                        healingRite:preference==RadianceCurePreference.None?null:new HealingRiteRequest(preference));
        }
    }
}
#endif
