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
        private bool sourceCampfireBlessing;
        internal const string SourceBlessingFocusId="camp.party.paladin.amulet.1";

        internal TestOnlySharedWorldPolicy EnableSourceCampfireBlessing()
        {
            if(initializationStarted||!sourceCampfireSmite||sourceCampfireBlessing)
                throw new InvalidOperationException("Source Blessing requires a fresh source Smite policy.");
            sourceCampfireBlessing=true;
            ContentFingerprint=CampfireBlessingProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source-blessing-v1|actual-paladin-rp-strain-refrain|one-use-oath-hit|preheal-half-caster-start-ac|typed-mercy"
                +"|components-19ca3146-c5c6-58fa-8e72-b24b5953628b|activity-5cf78503-e5ea-5c2e-9de9-76d179f04823|wire124");
            return this;
        }

        private static NativeCommandConstraintV1 SourceBlessingConstraint(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireBlessing.cs",line);

        private NativeCommandConstraintV1 SourceBlessingConstraintV1(Snapshot s,Command c)
        {
            if(!CampfireBlessingProfile.IsSelected(s)||s.SourceBlessing==null)
                return SourceBlessingConstraint("BlessingUnavailable");
            var shape=CampfireBlessingProfile.PayloadConstraintV1(s,c);if(shape!=null)return shape;
            if(!CampfireBlessingProfile.Owns(s,c.Actor))return SourceBlessingConstraint("BlessingNotOwned");
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null)
                return SourceBlessingConstraint("BlessingContextUnsupported");
            if(PendingCalendarChoice(s)||s.MercyPending!=null||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return SourceBlessingConstraint("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal)
                return SourceBlessingConstraint("WrongRegularTurn");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))
                return SourceBlessingConstraint("ConditionBoundaryPending");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)
                return SourceBlessingConstraint("ConditionPreventsAction");
            if(Interval(s,c.Actor).ActionSpent)return SourceBlessingConstraint("ActionAlreadySpent");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>x.ActorId==c.Actor||x.ActorId==c.Target))
                return SourceBlessingConstraint("BlessingRequiresStationaryAccess");
            if(!TestOnlyClubAttackPolicy.HasStance(s))return SourceBlessingConstraint("StanceRequired");
            // Explicit V/S/F completion for this card, using the actual issued symbol.
            if(View(s,c.Actor).BlocksAudibleFeatures)return SourceBlessingConstraint("SpellVerbalComponentUnavailable");
            var focus=s.PortableEquipment.SingleOrDefault(x=>x.Id==c.SpellCast.FocusItemId);
            bool held=focus!=null&&focus.Placement==PortablePlacement.Carried&&focus.HeldHands==1;
            bool worn=focus!=null&&focus.Placement==PortablePlacement.Worn&&focus.HeldHands==0;
            if(focus==null||focus.Id!=SourceBlessingFocusId||focus.ProfileId!="holy-symbols.amulet"
                ||focus.OwnerId!=c.Actor||focus.CustodianId!=c.Actor||focus.ParentId!=""||!held&&!worn
                ||!PortableEquipmentRules.Accessible(s,c.Actor,focus)||PortableEquipmentRules.HasPendingClaim(s,focus))
                return SourceBlessingConstraint("BlessingFocusUnavailable");
            int hands=SourceMeleeFreeHands(s,c.Actor);
            if(hands<1&&!(held&&hands==0))return SourceBlessingConstraint("SpellSomaticHandUnavailable");
            var actor=s.Actors.Single(x=>x.Id==c.Actor);
            var target=s.Actors.SingleOrDefault(x=>x.Id==c.Target);
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==c.Target);
            var creature=s.Creatures.SingleOrDefault(x=>x.ActorId==c.Target);
            if(target==null||life==null||life.Dead||!s.Encounter.Order.Contains(c.Target)
                ||!SoldierTacticalFeatures.IsAlly(s,c.Actor,c.Target)
                ||creature!=null&&creature.LivingRecipient!=LivingRecipientQualification.Living)
                return SourceBlessingConstraint("BlessingTargetUnavailable");
            if(PlanarCombatGeometry.DistanceFeet(new CombatCell(actor.X,actor.Y),new CombatCell(target.X,target.Y))>30
                ||ObservationRules.Enabled(s)&&!ObservationGeometry.LineOfEffectClear(s,c.Actor,c.Target)
                ||c.Actor!=c.Target&&!TestOnlyClubAttackPolicy.CanSee(s,c.Actor,c.Target))
                return SourceBlessingConstraint("BlessingTargetUnavailable");
            if(s.PeriodicRiders.Any(x=>x.TargetId==c.Target&&x.Present
                &&!(CampfirePoisonProfile.IsSelected(s)&&SourcePoisonRules.IsBloodleech(x))
                &&!(CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchRules.IsBleed(x))
                &&(!SoldierSniperContent.IsEnabled(s)||!AmmunitionBleedRules.IsValidProfile(x))))
                return SourceBlessingConstraint("BlessingSourceInteractionUnsupported");
            var strain=s.SourceBlessing.Strain;
            var facts=CharacterRuleFacts.ForActor(s,c.Actor);
            int modifier=facts.AbilityModifier(CharacterAbility.Charisma),pb=facts.ProficiencyBonus;
            if(strain.RankedBlocked(pb,modifier))return SourceBlessingConstraint("RankedCastingBlockedByDissonance");
            int cost=checked(2+strain.RankedSurcharge(pb,modifier));
            var pool=s.ResonancePools.SingleOrDefault(x=>x.ActorId==c.Actor);
            if(pool==null||pool.Maximum!=DeriveResonanceMaximum(s.Characters.Single(x=>x.ActorId==c.Actor)))
                return SourceBlessingConstraint("ResonancePoolUnavailable");
            if(pool.Current<cost)return SourceBlessingConstraint("InsufficientResonance");
            if(s.SourceBlessing.Uses.Count>=CampfireBlessingProfile.MaxUses
                ||s.SourceBlessing.Activities.Count>=CampfireBlessingProfile.MaxActivities
                ||s.SourceBlessing.TurnEnds.Count>=CampfireBlessingProfile.MaxTurnEnds||strain.Dissonance>int.MaxValue-4)
                return SourceBlessingConstraint("BlessingHistoryFull");
            if(!Validation.ValidId(c.Id+".blessing.ac"))return SourceBlessingConstraint("BlessingIdentityCapacityReached");
            var mercy=SourceMercyRules.QualifyCurrent(s,c.Target);
            if(mercy?.Eligible==true&&!SourceMercyRules.HealingUsed(s,mercy)
                &&s.MercyHealing.Length>=CampfireHealingProfile.MaxMercyUses)
                return SourceBlessingConstraint("MercyHealingHistoryFull");
            return SourcePoisonRules.AssessHealingCapacity(s,new[]{c.Target});
        }

        private NativeResolutionFailureV1 ResolveSourceBlessingFailureV1(Snapshot s,Command c)
        {
            var failure=SourceBlessingConstraintV1(s,c);if(failure!=null)return failure;
            var epoch=s.WorldSchedule;
            var turn=new SpellTurnIdentity(c.Actor,epoch.Id,s.Encounter.TurnOrdinal,s.Encounter.TurnOrdinal);
            var pool=s.ResonancePools.Single(x=>x.ActorId==c.Actor);
            var strain=s.SourceBlessing.Strain;
            var facts=CharacterRuleFacts.ForActor(s,c.Actor);int modifier=facts.AbilityModifier(CharacterAbility.Charisma);
            int surcharge=strain.RankedSurcharge(facts.ProficiencyBonus,modifier);
            var generated=strain.BeginAdmittedCast(CampfireBlessingProfile.SpellId,1,s.Revision+1);
            var entitlement=CampfireBlessingProfile.CurrentOathEntitlement(s,c.Actor);
            int after=generated.Dissonance-(entitlement==null?0:Math.Min(1,generated.Dissonance-strain.Dissonance));
            var focus=s.PortableEquipment.Single(x=>x.Id==c.SpellCast.FocusItemId);
            var before=s.Lives.Single(x=>x.ActorId==c.Target);
            var actualLife=ActorLifeRules.ReadForResolution(s,before);
            uint initial=s.RandomState;var first=DiceStream.Draw(initial,6);var second=DiceStream.Draw(first.NextState,6);
            int[] dice={first.Value+1,second.Value+1};
            long potential=View(s,c.Target).HealingPotential(dice.Sum()+modifier);
            SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
            s.ResonancePools=s.ResonancePools.Select(x=>x==pool?x.Pay(2+surcharge):x).ToArray();
            var healed=PlaytestLife.Heal(actualLife,potential);
            TestOnlyClubAttackPolicy.ApplyLife(s,before,healed);
            AmmunitionBleedRules.CureFromPositiveMagicalHealing(s,c.Target,potential);
            SourcePoisonRules.CureBloodleechFromMagicalHealing(s,c,c.Target,dice.Sum()+modifier,healed.Hp-before.Hp);
            SourceOverwatchRules.CureFromMagicalHealing(s,c,c.Target,dice.Sum()+modifier,potential,healed.Hp-before.Hp);
            s.RandomState=second.NextState;
            SpellEffectRecord armor=null;
            if(before.Hp<actualLife.MaximumHp-before.Hp) {
                long next=checked(turn.LocalStart+epoch.Order.Count);
                armor=new SpellEffectRecord(c.Id+".blessing.ac",c.Id,s.Revision+1,CampfireBlessingProfile.SpellId,c.Actor,c.Target,
                    s.RuleClock,epoch.Start(next),SpellExpiryKind.NextCasterStart,new SpellTurnIdentity(c.Actor,epoch.Id,next,next),false);
            }
            var use=new SourceBlessingUse(c.Id,s.Revision+1,c.Actor,s.SourceBlessing.SourceBindingId,s.SourceBlessing.SourceRevision,
                c.Target,turn,s.RuleClock,pool.Current,surcharge,strain.Dissonance,after,generated.Refrain,
                entitlement?.AttackId??"",entitlement?.ExpiresAt,focus.Id,focus.Placement==PortablePlacement.Carried&&focus.HeldHands==1,
                focus.Placement==PortablePlacement.Worn,SourceMeleeFreeHands(s,c.Actor),dice,modifier,before.Hp,
                actualLife.MaximumHp,potential,s.Lives.Single(x=>x.ActorId==c.Target).Hp,initial,s.RandomState,
                checked(first.WordsConsumed+second.WordsConsumed),armor);
            s.SourceBlessing=s.SourceBlessing.WithUses(s.SourceBlessing.Uses.Append(use));
            RecordSourceBlessingActivity(s,c,turn,CastingActivityKind.Spell);
            SourceBlessingRules.SettleAfterBaseEffect(s,c,use);
            ReconcileDyingCadences(s);PauseIncompatibleWork(s);
            return null;
        }

        private static void RecordSourceBlessingActivity(Snapshot s,Command c,SpellTurnIdentity turn,CastingActivityKind kind)
        {
            if(!CampfireBlessingProfile.IsSelected(s)||s.SourceBlessing==null||c.Actor!=s.SourceBlessing.OwnerId)return;
            if(s.SourceBlessing.Activities.Count>=CampfireBlessingProfile.MaxActivities)
                throw new ArgumentException("Blessing activity history is full.");
            if(s.SourceBlessing.Activities.Any(x=>x.CommandId==c.Id))
                throw new ArgumentException("A committed magical activity cannot be recorded twice.");
            s.SourceBlessing=s.SourceBlessing.WithActivities(s.SourceBlessing.Activities.Append(
                new CastingActivityRecord(c.Id,s.Revision+1,turn,s.RuleClock,kind)));
        }

        // Called once on real time advancement, before the incoming Start's processing.
        private static void SettleSourceBlessingTime(Snapshot s,RuleTime from,RuleTime to,Command cause)
        {
            if(!CampfireBlessingProfile.IsSelected(s)||s.SourceBlessing==null||to<=from)return;
            var record=s.SourceBlessing;var epoch=s.WorldSchedule;
            if(epoch==null||from<epoch.Origin)return;
            foreach(var use in record.Uses.Where(x=>x.ArmorEffect?.Present==true&&x.ArmorEffect.ExpiresAt<=to).ToArray()) {
                if(cause==null)throw new ArgumentException("Blessing expiry requires the actual clock command.");
                var ended=use.WithArmorEffect(use.ArmorEffect.End(cause.Id,s.Revision+1,use.ArmorEffect.ExpiresAt,SpellEffectEndReason.Expired));
                record=record.WithUses(record.Uses.Select(x=>x.CommandId==use.CommandId?ended:x));
            }
            long local=epoch.LatestStart(record.OwnerId,epoch.SlotAt(from));
            if(local<0)local=epoch.Order.ToList().IndexOf(record.OwnerId);
            if(epoch.Start(local+1)<=from)local=checked(local+epoch.Order.Count);
            while(epoch.Start(local+1)<=to) {
                var turn=new SpellTurnIdentity(record.OwnerId,epoch.Id,local,local);
                var activities=record.Activities.Where(x=>x.Turn.SameAs(turn)).ToArray();
                var strain=record.Strain;
                if(strain.Dissonance==0&&activities.Length==0)break;
                if(cause==null||record.TurnEnds.Count>=CampfireBlessingProfile.MaxTurnEnds)
                    throw new ArgumentException("Blessing End history capacity or command unavailable.");
                bool magical=activities.Any(x=>x.IsMagical);
                int after=magical?strain.Dissonance:Math.Max(0,strain.Dissonance-1);
                record=record.WithTurnEnds(record.TurnEnds.Append(new CastingTurnEndRecord(turn,cause.Id,s.Revision+1,
                    epoch.Start(local+1),strain.Dissonance,after,magical,false,CharacterRuleFacts.ForActor(s,record.OwnerId).ProficiencyBonus)));
                local=checked(local+epoch.Order.Count);
            }
            s.SourceBlessing=record;
        }

        private CommandQueryResult QuerySourceBlessing(Snapshot s,Command c)
        {
            var failure=SourceBlessingConstraintV1(s,c);
            return new CommandQueryResult(true,failure==null,failure?.NativeCode??"Available",s.Revision,
                failure==null?SourceBlessingCosts(s,c):null);
        }
        private static IEnumerable<CommandCost> SourceBlessingCosts(Snapshot s,Command c)
        {
            var facts=CharacterRuleFacts.ForActor(s,c.Actor);
            return new[]{new CommandCost("action","",1),new CommandCost("rp",c.Actor,
                2+s.SourceBlessing.Strain.RankedSurcharge(facts.ProficiencyBonus,facts.AbilityModifier(CharacterAbility.Charisma)))};
        }
        private IEnumerable<Command> DiscoverSourceBlessing(Snapshot s,Authority authority,string actor)
        {
            if(!CampfireBlessingProfile.Owns(s,actor)||!s.InventoryCombat||s.Encounter?.CurrentActor!=actor
                ||PendingCalendarChoice(s)||s.MercyPending!=null)yield break;
            var focus=s.PortableEquipment.SingleOrDefault(x=>x.Id==SourceBlessingFocusId);
            if(focus==null||!authority.MayUseInventory(focus.OwnerId))yield break;
            int index=0;
            foreach(var target in s.Actors.Where(x=>authority.Controls(x.Id)).OrderBy(x=>x.Id,StringComparer.Ordinal)) {
                var command=new Command("camp.option.blessing."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."
                    +(index++).ToString(CultureInfo.InvariantCulture),actor,s.Revision,CommandKind.CastKnownSpell,target.Id,
                    spellCast:new SpellCastRequest(CampfireBlessingProfile.SpellId,SourceBlessingFocusId));
                if(SourceBlessingConstraintV1(s,command)==null)yield return command;
            }
        }
    }
}
#endif
