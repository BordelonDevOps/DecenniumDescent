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
        private bool sourceCampfireDivineSmite;
        internal TestOnlySharedWorldPolicy EnableSourceCampfireDivineSmite()
        {
            if(initializationStarted||!sourceCampfireHazard||sourceCampfireDivineSmite)
                throw new InvalidOperationException("Divine Smite requires a fresh source131 predecessor.");
            sourceCampfireDivineSmite=true;
            ContentFingerprint=CampfireDivineSmiteProfile.Prefix+TestOnlyContentManifest.Hash(ContentFingerprint
                +"|source132-divine-smite|contract-0de07f42e5caf8e0c460ac048ca6117da68511c25e4884530653bc07223ac47e"
                +"|ranged-nonweapon|action-conviction1-including-miss|pb-wis|60ft-perceived-enemy-clear-loe|scale-d8-plus-m"
                +"|one-radiant-event|no-recharge-no-weapon-no-spell-bonus|shared-conviction-chronology"
                +"|magical-class-activity-87125da6-ace5-5cae-8df5-b1abc5c8472f|no-strain-change|wire132");
            return this;
        }

        private static NativeCommandConstraintV1 DivineSmiteConstraint(string code,[CallerLineNumber]int line=0)
            =>new NativeCommandConstraintV1(code,"engine/com.decennium.foundation/Laboratory/Model/SourceCampfireDivineSmite.cs",line);
        private NativeCommandConstraintV1 SourceDivineSmiteConstraintV1(Snapshot s,Command c)
            =>AssessSourceDivineSmite(s,c,out _);
        private NativeCommandConstraintV1 AssessSourceDivineSmite(Snapshot s,Command c,out RangedAttackRequest request)
        {
            request=default;
            if(!CampfireDivineSmiteProfile.IsSelected(s)||s.SourceDivineSmite==null)
                return DivineSmiteConstraint("DivineSmiteUnavailable");
            var shape=CampfireDivineSmiteProfile.PayloadConstraintV1(s,c);if(shape!=null)return shape;
            if(!CampfireDivineSmiteProfile.Owns(s,c.Actor))return DivineSmiteConstraint("DivineSmiteNotOwned");
            if(!s.InventoryCombat||s.Encounter==null||s.WorldSchedule==null)
                return DivineSmiteConstraint("DivineSmiteContextUnsupported");
            if(PendingCalendarChoice(s)||s.MercyPending!=null||ManufacturingChoicePending(s)||HasPendingRecoveryOffer(s))
                return DivineSmiteConstraint("TacticalChoicePending");
            if(s.Encounter.CurrentActor!=c.Actor||s.InventoryTurnActor!=c.Actor
                ||s.WorldSchedule.ProcessedSlot!=s.WorldSchedule.SlotAt(s.RuleClock)
                ||s.WorldSchedule.LatestStart(c.Actor,s.WorldSchedule.ProcessedSlot)!=s.Encounter.TurnOrdinal
                ||Interval(s,c.Actor).LastStart!=s.Encounter.TurnOrdinal)
                return DivineSmiteConstraint("WrongRegularTurn");
            if(TestOnlyClubAttackPolicy.HasUnprocessedConditionDeadline(s))return DivineSmiteConstraint("ConditionBoundaryPending");
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action||!TestOnlyClubAttackPolicy.Aware(s,c.Actor))
                return DivineSmiteConstraint("ConditionPreventsAction");
            if(Interval(s,c.Actor).ActionSpent)return DivineSmiteConstraint("ActionAlreadySpent");
            if(!TestOnlyClubAttackPolicy.HasStance(s))return DivineSmiteConstraint("StanceRequired");
            if(OrdinaryInventory.Busy(s,c.Actor)||CharacterAdvancementRules.Busy(s,c.Actor)
                ||s.WorldTraversals.Any(x=>x.ActorId==c.Actor||x.ActorId==c.Target))
                return DivineSmiteConstraint("DivineSmiteRequiresStationaryAccess");
            var pool=s.CampfireResources.SingleOrDefault(x=>x.ActorId==c.Actor&&x.ResourceId=="cleric.conviction");
            if(pool==null)return DivineSmiteConstraint("ConvictionBalanceUnavailable");
            if(pool.Current<1)return DivineSmiteConstraint("InsufficientConviction");
            if(s.SourceDivineSmite.Uses.Count>=CampfireDivineSmiteProfile.MaxUses
                ||s.TacticalAttackAudits.Length>=SoldierTacticalFeatureValidation.MaxAttackAudits)
                return DivineSmiteConstraint("DivineSmiteHistoryFull");
            var caster=s.Actors.Single(x=>x.Id==c.Actor);var target=s.Actors.SingleOrDefault(x=>x.Id==c.Target);
            var life=s.Lives.SingleOrDefault(x=>x.ActorId==c.Target);
            if(target==null||life==null||life.Dead||!s.Encounter.Order.Contains(c.Target)
                ||SoldierTacticalFeatures.IsAlly(s,c.Actor,c.Target)||c.Actor==c.Target
                ||!CampfirePoisonProfile.IsLocal(s,c.Target))return DivineSmiteConstraint("DivineSmiteTargetUnavailable");
            long distance=PlanarCombatGeometry.DistanceFeet(new CombatCell(caster.X,caster.Y),new CombatCell(target.X,target.Y));
            bool visible=TestOnlyClubAttackPolicy.CanSee(s,c.Actor,c.Target);
            bool known=!ObservationRules.Enabled(s)||ObservationRules.LocationKnown(s,c.Actor,c.Target);
            bool clear=!ObservationRules.Enabled(s)||ObservationGeometry.LineOfEffectClear(s,c.Actor,c.Target);
            if(distance>60||!visible||!known||!clear)return DivineSmiteConstraint("DivineSmiteTargetUnavailable");
            if(SourceOverwatchAttackTriggerUnavailable(s,c.Actor,c.Target))return DivineSmiteConstraint("OverwatchAttackTriggerUnsupported");
            if(!TestOnlyClubAttackPolicy.DamageConditionCapacity(s,c.Target)||!SourceMeleeClassRules.HasDamageEvidenceCapacity(s))
                return DivineSmiteConstraint("DivineSmiteConsequenceCapacityReached");
            var poison=SourcePoisonRules.AssessAttackCapacity(s,c.Actor,c.Target,"");if(poison!=null)return poison;
            bool unseen=!TestOnlyClubAttackPolicy.CanSee(s,c.Target,c.Actor);
            bool attackerInvisibleKnown=!ObservationRules.Enabled(s)||ObservationRules.InvisibleRevealed(s,c.Target,c.Actor);
            bool targetInvisibleKnown=!ObservationRules.Enabled(s)||ObservationRules.InvisibleRevealed(s,c.Actor,c.Target);
            bool unseenAdvantage=unseen&&!(ObservationRules.Enabled(s)&&attackerInvisibleKnown
                &&ObservationRules.InvisibleIsOnlySightBlocker(s,c.Target,c.Actor));
            bool closeHostile=s.WorldSchedule.Order.Where(id=>id!=c.Actor&&!SoldierTacticalFeatures.IsAlly(s,c.Actor,id)
                &&CampfirePoisonProfile.IsLocal(s,id)).Any(id=>{
                    var body=s.Actors.Single(x=>x.Id==id);var other=s.Lives.Single(x=>x.ActorId==id);
                    bool incapacitated=other.Dead||other.Hp==0||TestOnlyClubAttackPolicy.ConditionsFor(s,id).View().Clauses.Incapacitated;
                    return PlanarCombatGeometry.CloseHostileDisadvantage(PlanarCombatGeometry.DistanceFeet(
                        new CombatCell(caster.X,caster.Y),new CombatCell(body.X,body.Y)),true,incapacitated,
                        TestOnlyClubAttackPolicy.CanSee(s,id,c.Actor));
                });
            var facts=CharacterRuleFacts.ForActor(s,c.Actor);var incoming=SoldierTacticalFeatures.ForAttack(s,c.Actor,c.Target);
            int flat=checked((s.Lives.Single(x=>x.ActorId==c.Actor).LinkedInjuries.Contains((int)Injury.OffensiveTrauma)?-1:0)
                -incoming.CoveringFirePenalty+incoming.TacticalAssessmentBonus+ExpeditionStrainRules.Current(s,c.Actor).AttackModifier
                +ConsecrationRules.AttackModifier(s,c.Actor)+SourcePoisonRules.AttackPenalty(s,c.Actor));
            int ac=EffectiveArmorClass(s,c.Target,ActorNumericFacts.ForActor(s,c.Target).AbilityScore(CharacterAbility.Dexterity));
            // The shared request's legacy ability parameter is named DexterityModifier;
            // this nonweapon source supplies its actual Wisdom modifier. The selected
            // calibration geometry has no cover contributors; blocked LOE was checked above.
            request=new RangedAttackRequest(distance,60,60,ac,facts.AbilityModifier(CharacterAbility.Wisdom),facts.ProficiencyBonus,true,flat,
                CombatCover.None,known,visible,clear,unseen,closeHostile,
                TestOnlyClubAttackPolicy.CombatConditions(s,c.Actor),TestOnlyClubAttackPolicy.CombatConditions(s,c.Target),
                attackerInvisibleLocationKnown:attackerInvisibleKnown,targetInvisibleLocationKnown:targetInvisibleKnown,
                frightenedSourceVisible:FrightenedRules.VisibleSource(s,c.Actor),
                additionalDisadvantageSources:(incoming.WarningShot?1:0)
                    +(TestOnlyClubAttackPolicy.DodgeEffective(s,c.Target)&&TestOnlyClubAttackPolicy.CanSee(s,c.Target,c.Actor)?1:0),
                targetUnseenDisadvantage:false,attackerUnseenAdvantage:unseenAdvantage);
            return RangedAttackRules.CheckLegality(request).Legal?null:DivineSmiteConstraint("DivineSmiteTargetUnavailable");
        }

        private NativeResolutionFailureV1 ResolveSourceDivineSmiteFailureV1(Snapshot s,Command c)
        {
            var unavailable=AssessSourceDivineSmite(s,c,out var request);if(unavailable!=null)return unavailable;
            var pool=s.CampfireResources.Single(x=>x.ActorId==c.Actor&&x.ResourceId=="cleric.conviction");
            var before=s.Lives.Single(x=>x.ActorId==c.Target);var facts=CharacterRuleFacts.ForActor(s,c.Actor);
            string attackId="divine.smite."+(s.Revision+1).ToString(CultureInfo.InvariantCulture);
            uint initial=s.RandomState;
            var capture=SoldierTacticalFeatures.CaptureAndConsumeFailureV1(s,attackId,c.Actor,c.Target,"",out _);
            if(capture!=null)return capture;
            var rolled=RangedAttackRules.Resolve(initial,request);
            if(!rolled.Legal)throw new InvalidOperationException("Admitted Divine Smite lost its retained attack facts.");
            SourcePoisonRules.ConsumeAttackPenalty(s,c.Actor,attackId);
            SetInterval(s,PayActionWithEvidenceV1(s,Interval(s,c.Actor)));
            s.CampfireResources=s.CampfireResources.Select(x=>x==pool?x.Pay(1):x).ToArray();
            uint next=rolled.RandomStateAfter;SourceDivineSmiteDamageRecord damage=null;
            if(rolled.Attack.Hit) {
                var dice=new List<int>();long words=0;int scale=1;
                for(int i=0;i<scale*(rolled.Critical?2:1);i++) {var draw=DiceStream.Draw(next,8);dice.Add(draw.Value+1);next=draw.NextState;words+=draw.WordsConsumed;}
                int modifier=Math.Max(1,facts.AbilityModifier(CharacterAbility.Wisdom));
                var defense=SharedTypedDamage.ResolveDivineSmite(s,c,attackId,c.Target,checked(dice.Sum(x=>(long)x)+modifier));
                uint effectsSeed=next;
                int constitution=checked(ActorNumericFacts.ForActor(s,c.Target).AbilityModifier(CharacterAbility.Constitution)
                    +CharacterAdvancementRules.SaveProficiencyBonus(s,c.Target,"CON")+ExpeditionStrainRules.Current(s,c.Target).SavingThrowModifier);
                var result=AuraOfFaithRules.Damage(s,before,attackId,defense.Effective,s.RuleClock,effectsSeed,
                    constitutionSaveModifier:constitution,critical:rolled.Critical,melee:false,knockout:KnockoutInstruction.OrdinaryOutcome);
                if(result.Pending!=null||result.Outcome==null)throw new InvalidOperationException("Divine Smite cannot elect knockout.");
                next=result.NextRandomState;
                damage=new SourceDivineSmiteDamageRecord(dice,modifier,defense,words,effectsSeed,next,result.WordsConsumed,
                    result.WoundRoll?.Natural??0,result.InjuryD6??0,result.StableD4??0,result.Outcome.TemporaryAbsorbed,result.Outcome.NormalHpLost);
                TestOnlyClubAttackPolicy.ApplyLife(s,before,result.Outcome.State);
            }
            var attack=new CombatAttackRoll(rolled.Roll.First,rolled.Roll.Second??0,rolled.Roll.Natural,rolled.AttackModifier,
                rolled.EffectiveArmorClass,rolled.Attack.Hit,rolled.Critical,initial,rolled.Roll.NextRandomState,rolled.Roll.WordsConsumed);
            var use=new SourceDivineSmiteUse(c.Id,attackId,s.Revision+1,c.Actor,c.Target,"cleric",SourceHealingClassRules.ClericSourceRevision(s),
                s.WorldSchedule.Id,s.Encounter.TurnOrdinal,s.RuleClock,pool.Current,facts.ProficiencyBonus,
                facts.AbilityModifier(CharacterAbility.Wisdom),1,attack,damage,before,s.Lives.Single(x=>x.ActorId==c.Target),
                new CastingActivityRecord(c.Id,s.Revision+1,new SpellTurnIdentity(c.Actor,s.WorldSchedule.Id,
                    s.Encounter.TurnOrdinal,s.Encounter.TurnOrdinal),s.RuleClock,CastingActivityKind.MagicalClassAbility));
            s.SourceDivineSmite=s.SourceDivineSmite.WithUses(s.SourceDivineSmite.Uses.Append(use));
            s.RandomState=next;ConsecrationRules.RecordAttack(s,attackId,c.Actor,attack.Modifier);
            SettleSpellDamage(s,c.Target,c.Actor,c.Id,damage?.Total??0);
            ReconcileDyingCadences(s);PauseIncompatibleWork(s);
            return null;
        }

        private IEnumerable<Command> DiscoverSourceDivineSmite(Snapshot s,string actor)
        {
            if(!CampfireDivineSmiteProfile.Owns(s,actor)||!s.InventoryCombat||s.Encounter?.CurrentActor!=actor)yield break;
            foreach(string target in CampfireSourceScenario.Enemies) {
                var command=new Command("camp.option.divine."+s.Revision.ToString(CultureInfo.InvariantCulture)+"."+target,
                    actor,s.Revision,CommandKind.UseDivineSmite,target);
                if(SourceDivineSmiteConstraintV1(s,command)==null)yield return command;
            }
        }
    }
}
#endif
