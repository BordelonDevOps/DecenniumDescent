#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class TestOnlySharedWorldPolicy
    {
        private const string PeriodicImmunitySource="TEST_ONLY.periodic-family-immunity";
        private static bool PeriodicEventCommand(CommandKind kind)=>kind==CommandKind.DispatchFixturePeriodicRider
            ||kind==CommandKind.SetPeriodicRiderSuppression||kind==CommandKind.SetPeriodicFamilyImmunity
            ||kind==CommandKind.ApplyFixtureMagicalHealing;
        private static string EventIdentity(string kind,string value)
        {
            using(var sha=SHA256.Create())return "periodic."+kind+"."+string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(value)).Take(12).Select(b=>b.ToString("x2",CultureInfo.InvariantCulture)));
        }
        private static void AppendPeriodicEvent(Snapshot s,PeriodicRiderEventRecord value)
        {
            if(s.PeriodicRiderEvents.Length==PeriodicRiderValidation.MaxEvents)throw new ArgumentException("Periodic event history full.");
            if(s.PeriodicRiderEvents.Any(x=>x.EventId==value.EventId))throw new InvalidOperationException("Periodic event identity already exists.");
            s.PeriodicRiderEvents=s.PeriodicRiderEvents.Concat(new[]{value}).ToArray();
        }
        private static bool ImmuneToPeriodicFamily(Snapshot s,string target,string family)
            =>s.PeriodicImmunities.Any(x=>x.TargetId==target&&x.FamilyId==family&&x.Present);
        private static long NextStartSlot(Snapshot s,string actor)
        {
            var schedule=s.WorldSchedule;int index=schedule.Order.ToList().IndexOf(actor);
            if(index<0)throw new ArgumentException("Periodic target is outside the shared calendar.");
            long first=checked(schedule.ProcessedSlot+1);long offset=(index-first%schedule.Order.Count+schedule.Order.Count)%schedule.Order.Count;
            return checked(first+offset);
        }
        private string ResolvePeriodicEvent(Snapshot s,Command c)
        => ResolvePeriodicEventFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolvePeriodicEventFailureV1(Snapshot s,Command c)
        {
            if(periodicRider==null||s.SchemaVersion<Snapshot.PeriodicRiderSchema)return NativeResolutionFailureV1.AtOrigin("PeriodicRiderNotImplemented","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",37);
            if(c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null)return NativeResolutionFailureV1.AtOrigin("InvalidPeriodicRiderPayload","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",38);
            if(PendingCalendarChoice(s))return NativeResolutionFailureV1.AtOrigin("TacticalChoicePending","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",39);
            if(c.Kind==CommandKind.DispatchFixturePeriodicRider) {
                if(c.X!=0||c.Y!=0)return NativeResolutionFailureV1.AtOrigin("InvalidPeriodicRiderEvent","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",41);
                var fact=periodicRider.Applications.SingleOrDefault(x=>x.EventId==c.Target&&x.OwnerId==c.Actor);
                if(fact==null)return NativeResolutionFailureV1.AtOrigin("UnknownPeriodicRiderEvent","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",43);
                if(!s.InventoryCombat||s.Encounter==null)return NativeResolutionFailureV1.AtOrigin("PeriodicRiderRequiresTacticalEvent","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",44);
                if(fact.At!=s.RuleClock)return NativeResolutionFailureV1.AtOrigin("WrongPeriodicRiderEventTime","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",45);
                if(s.PeriodicRiderEvents.Any(x=>x.EventId==fact.EventId))return NativeResolutionFailureV1.AtOrigin("PeriodicRiderEventAlreadyResolved","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",46);
                if(s.Lives.Single(x=>x.ActorId==fact.OwnerId).Dead||s.Lives.Single(x=>x.ActorId==fact.OwnerId).Hp==0)return NativeResolutionFailureV1.AtOrigin("PeriodicSourceCannotAct","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",47);
                if(s.Lives.Single(x=>x.ActorId==fact.TargetId).Dead)return NativeResolutionFailureV1.AtOrigin("PeriodicTargetNotLiving","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",48);
                uint random=s.RandomState;var immune=ImmuneToPeriodicFamily(s,fact.TargetId,PeriodicRiderFixture.FamilyId);
                if(immune) {
                    AppendPeriodicEvent(s,new PeriodicRiderEventRecord(fact.EventId,PeriodicRiderEventKind.Prevented,PeriodicRiderOutcome.Immune,
                        s.Revision+1,s.RuleClock,-1,c.Actor,fact.TargetId,"",PeriodicRiderFixture.SourceId,true,0,0,0,0,0,0,random,random,0));
                    return null;
                }
                long marker=NextStartSlot(s,fact.TargetId);
                var prior=s.PeriodicRiders.SingleOrDefault(x=>x.Present&&x.OwnerId==fact.OwnerId&&x.TargetId==fact.TargetId
                    &&x.SourceId==PeriodicRiderFixture.SourceId&&x.ProfileId==PeriodicRiderFixture.ProfileId);
                if(prior!=null) {
                    var refreshed=prior.Refresh(marker);
                    s.PeriodicRiders=s.PeriodicRiders.Select(x=>x.Id==prior.Id?refreshed:x).ToArray();
                    AppendPeriodicEvent(s,new PeriodicRiderEventRecord(fact.EventId,PeriodicRiderEventKind.Refreshed,PeriodicRiderOutcome.None,
                        s.Revision+1,s.RuleClock,-1,c.Actor,fact.TargetId,prior.Id,PeriodicRiderFixture.SourceId,false,0,0,fact.ApplyingDc,0,0,0,random,random,0));
                } else {
                    if(s.PeriodicRiders.Length==PeriodicRiderValidation.MaxRiders)return NativeResolutionFailureV1.AtOrigin("PeriodicRiderCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",64);
                    var rider=new PeriodicRiderRecord(fact.RiderId,PeriodicRiderFixture.ProfileId,PeriodicRiderFixture.FamilyId,fact.OwnerId,
                        PeriodicRiderFixture.SourceId,fact.TargetId,fact.EventId,"piercing",fact.ApplyingDc,s.Revision+1,s.RuleClock,marker,1);
                    s.PeriodicRiders=s.PeriodicRiders.Concat(new[]{rider}).ToArray();
                    AppendPeriodicEvent(s,new PeriodicRiderEventRecord(fact.EventId,PeriodicRiderEventKind.Applied,PeriodicRiderOutcome.None,
                        s.Revision+1,s.RuleClock,-1,c.Actor,fact.TargetId,rider.Id,PeriodicRiderFixture.SourceId,false,0,0,fact.ApplyingDc,0,0,0,random,random,0));
                }
                return null;
            }
            if(c.Kind==CommandKind.SetPeriodicRiderSuppression) {
                if((c.X!=0&&c.X!=1)||c.Y!=0)return NativeResolutionFailureV1.AtOrigin("InvalidPeriodicSuppression","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",74);
                var rider=s.PeriodicRiders.SingleOrDefault(x=>x.Id==c.Target&&x.Present);
                if(rider==null||rider.OwnerId!=c.Actor||rider.ProfileId!=PeriodicRiderFixture.ProfileId)return NativeResolutionFailureV1.AtOrigin("PeriodicRiderUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",76);
                bool value=c.X==1;if(rider.Suppressed==value)return NativeResolutionFailureV1.AtOrigin("PeriodicSuppressionUnchanged","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",77);
                s.PeriodicRiders=s.PeriodicRiders.Select(x=>x.Id==rider.Id?x.WithSuppressed(value):x).ToArray();
                AppendPeriodicEvent(s,new PeriodicRiderEventRecord(EventIdentity("suppression",N(s.Revision+1)),PeriodicRiderEventKind.Suppression,
                    PeriodicRiderOutcome.None,s.Revision+1,s.RuleClock,-1,c.Actor,rider.TargetId,rider.Id,rider.SourceId,value,0,0,0,0,0,0,s.RandomState,s.RandomState,0));
                return null;
            }
            if(c.Kind==CommandKind.SetPeriodicFamilyImmunity) {
                if(c.Target!=c.Actor||(c.X!=0&&c.X!=1)||c.Y!=0)return NativeResolutionFailureV1.AtOrigin("InvalidPeriodicImmunity","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",84);
                var active=s.PeriodicImmunities.SingleOrDefault(x=>x.TargetId==c.Actor&&x.FamilyId==PeriodicRiderFixture.FamilyId&&x.Present);
                if(c.X==1) {
                    if(active!=null)return NativeResolutionFailureV1.AtOrigin("PeriodicImmunityAlreadyPresent","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",87);
                    if(s.PeriodicImmunities.Length==PeriodicRiderValidation.MaxImmunities)return NativeResolutionFailureV1.AtOrigin("PeriodicImmunityCapacityReached","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",88);
                    var grant=new PeriodicFamilyImmunityRecord("periodic.immunity."+N(s.Revision+1),c.Actor,PeriodicRiderFixture.FamilyId,PeriodicImmunitySource,s.RuleClock);
                    s.PeriodicImmunities=s.PeriodicImmunities.Concat(new[]{grant}).ToArray();
                } else {
                    if(active==null)return NativeResolutionFailureV1.AtOrigin("PeriodicImmunityUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",92);
                    s.PeriodicImmunities=s.PeriodicImmunities.Select(x=>x.Id==active.Id?x.End(s.RuleClock):x).ToArray();
                }
                AppendPeriodicEvent(s,new PeriodicRiderEventRecord(EventIdentity("immunity",N(s.Revision+1)),PeriodicRiderEventKind.FamilyImmunity,
                    PeriodicRiderOutcome.None,s.Revision+1,s.RuleClock,-1,c.Actor,c.Actor,"",PeriodicImmunitySource,c.X==1,0,0,0,0,0,0,s.RandomState,s.RandomState,0));
                return null;
            }
            if(c.Kind==CommandKind.ApplyFixtureMagicalHealing) {
                var fact=periodicRider.Healing;
                if(fact==null||fact.CasterId!=c.Actor||fact.TargetId!=c.Target||c.X!=0||c.Y!=0)return NativeResolutionFailureV1.AtOrigin("UnknownFixtureHealingEvent","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",101);
                if(s.PeriodicRiderEvents.Any(x=>x.EventId==fact.EventId))return NativeResolutionFailureV1.AtOrigin("FixtureHealingAlreadyApplied","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",102);
                var before=s.Lives.Single(x=>x.ActorId==fact.TargetId);var view=View(s,fact.TargetId);
                long potential=view.HealingPotential(fact.Potential),gain=0;bool healingOccurred=potential>0&&!before.Dead;
                if(healingOccurred) {
                    var lifeBefore=ActorLifeRules.ReadForResolution(s,before);
                    var after=PlaytestLife.Heal(lifeBefore,potential);gain=Math.Max(0,after.Hp-lifeBefore.Hp);
                    TestOnlyClubAttackPolicy.ApplyLife(s,before,after);
                    foreach(var rider in s.PeriodicRiders.Where(x=>x.TargetId==fact.TargetId&&x.ProfileId==PeriodicRiderFixture.ProfileId&&x.Present).ToArray())
                        s.PeriodicRiders=s.PeriodicRiders.Select(x=>x.Id==rider.Id?x.End(s.RuleClock,"healing"):x).ToArray();
                    if(ammunitionBleedEnabled)AmmunitionBleedRules.CureFromPositiveMagicalHealing(s,fact.TargetId,potential);
                    PauseIncompatibleWork(s);ReconcileTraversal(s);
                }
                AppendPeriodicEvent(s,new PeriodicRiderEventRecord(fact.EventId,PeriodicRiderEventKind.MagicalHealing,
                    healingOccurred?PeriodicRiderOutcome.HealingCure:PeriodicRiderOutcome.NoPositiveHealing,s.Revision+1,s.RuleClock,-1,c.Actor,fact.TargetId,"",
                    "TEST_ONLY.fixture-positive-potential-healing",healingOccurred,0,0,0,0,potential,gain,s.RandomState,s.RandomState,0));
                return null;
            }
            return NativeResolutionFailureV1.AtOrigin("PeriodicRiderCommandNotImplemented","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",118);
        }
        private static RuleTime? NextPeriodicMarker(Snapshot s)
        {
            if(s.SchemaVersion<Snapshot.PeriodicRiderSchema||s.PeriodicRiders.Length==0)return null;
            var starts=s.PeriodicRiders.Where(x=>x.Present).Select(x=>s.WorldSchedule.Start(x.NextStartSlot)).Where(x=>x>s.RuleClock).ToArray();
            return starts.Length==0?(RuleTime?)null:starts.Min();
        }
        private void ProcessPeriodicRiderMarker(Snapshot s,long previousSlot,Command cause=null)
        {
            if((periodicRider==null&&!ammunitionBleedEnabled&&!CampfirePoisonProfile.IsSelected(s))||s.WorldSchedule.ProcessedSlot==previousSlot||s.WorldSchedule.Start(s.WorldSchedule.ProcessedSlot)!=s.RuleClock)return;
            long slot=s.WorldSchedule.ProcessedSlot;
            var due=s.PeriodicRiders.Where(x=>x.Present&&x.NextStartSlot==slot).OrderBy(x=>x.TargetId,StringComparer.Ordinal)
                .ThenBy(x=>x.ApplicationOrder).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            if(due.Length==0)return;
            if(due.Any(AmmunitionBleedRules.IsProfile)&&(!ammunitionBleedEnabled||!SoldierSniperContent.IsEnabled(s)))
                throw new InvalidOperationException("Ammunition Bleed requires its versioned content profile.");
            foreach(var group in due.GroupBy(x=>x.TargetId,StringComparer.Ordinal)) {
                var targetId=group.Key;var target=s.Lives.Single(x=>x.ActorId==targetId);bool dead=target.Dead;
                var eligible=group.Where(x=>!dead&&!x.Suppressed&&!ImmuneToPeriodicFamily(s,x.TargetId,x.FamilyId))
                    .OrderByDescending(AmmunitionBleedRules.ExpectedDamageTimesTwo)
                    .ThenBy(x=>x.ApplicationOrder).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
                string winner=eligible.FirstOrDefault()?.Id??"";
                foreach(var rider in group.OrderBy(x=>x.ApplicationOrder).ThenBy(x=>x.Id,StringComparer.Ordinal)) {
                    uint beforeRandom=s.RandomState;int die=0;long damage=0,words=0;uint afterRandom=beforeRandom;
                    bool immune=ImmuneToPeriodicFamily(s,rider.TargetId,rider.FamilyId);
                    PeriodicRiderOutcome outcome;
                    if(dead)outcome=PeriodicRiderOutcome.TargetDead;
                    else if(immune)outcome=PeriodicRiderOutcome.Immune;
                    else if(rider.Suppressed)outcome=PeriodicRiderOutcome.Suppressed;
                    else if(rider.Id!=winner)outcome=PeriodicRiderOutcome.FamilyLost;
                    else {
                        long unmitigated;
                        if(AmmunitionBleedRules.IsProfile(rider))unmitigated=AmmunitionBleedRules.TickDamage;
                        else {
                            var draw=DiceStream.Draw(s.RandomState,4);die=draw.Value+1;afterRandom=draw.NextState;words=draw.WordsConsumed;
                            unmitigated=die;
                        }
                        string tickId=EventIdentity("tick",rider.Id+"|"+slot.ToString(CultureInfo.InvariantCulture));
                        var typed=SharedTypedDamage.Resolve(s,tickId,rider.TargetId,rider.DamageType,unmitigated);
                        damage=typed.Effective;SourcePoisonRules.RecordTick(s,rider,tickId,typed);
                        var character=ActorNumericFacts.ForActor(s,rider.TargetId);
                        int constitutionSave=checked(character.AbilityModifier(CharacterAbility.Constitution)
                            +CharacterAdvancementRules.SaveProficiencyBonus(s,rider.TargetId,"CON")
                            +ExpeditionStrainRules.Current(s,rider.TargetId).SavingThrowModifier);
                        var result=AuraOfFaithRules.Damage(s,target,CampfirePoisonProfile.IsSelected(s)?tickId:cause?.Id??rider.Id,damage,s.RuleClock,afterRandom,
                            constitutionSaveModifier:constitutionSave,melee:false);
                        s.RandomState=result.NextRandomState;afterRandom=s.RandomState;words=checked(words+result.WordsConsumed);
                        TestOnlyClubAttackPolicy.ApplyLife(s,target,result.Outcome.State);
                        target=s.Lives.Single(x=>x.ActorId==rider.TargetId);outcome=PeriodicRiderOutcome.Damage;
                        if(damage>0)SourceThiefRules.BreakVanish(s,rider.OwnerId,"owner-damage");
                        PauseIncompatibleWork(s);ReconcileTraversal(s);
                    }
                    s.PeriodicRiders=s.PeriodicRiders.Select(x=>x.Id==rider.Id
                        ?x.ConsumeTick(checked(slot+s.WorldSchedule.Order.Count),s.RuleClock):x).ToArray();
                    AppendPeriodicEvent(s,new PeriodicRiderEventRecord(EventIdentity("tick",rider.Id+"|"+slot.ToString(CultureInfo.InvariantCulture)),
                        PeriodicRiderEventKind.Tick,outcome,s.Revision+1,s.RuleClock,slot,rider.OwnerId,rider.TargetId,rider.Id,rider.SourceId,
                        rider.Id==winner,0,0,0,die,damage,0,beforeRandom,afterRandom,words));
                    SettleSpellDamage(s,rider.TargetId,rider.OwnerId,cause?.Id,damage);
                }
            }
        }
        private NativeCommandConstraintV1 PeriodicMedicineOuterConstraintV1(Snapshot s,Command c)
        {
            if(c.Kind==CommandKind.CurePeriodicRider&&(connectedCombat==null||!s.InventoryCombat))return new NativeCommandConstraintV1("MedicineRequiresTacticalAction", "engine/com.decennium.foundation/Laboratory/Model/TestOnlySharedWorldPolicy.cs", 996);
            return null;
        }

        private NativeCommandConstraintV1 AssessPeriodicMedicineConstraintV1(Snapshot s,Command c,out PeriodicRiderRecord rider,out WorldIntervalRecord interval,out int modifier,out bool disadvantage)
        {
            rider=null;interval=null;modifier=0;disadvantage=false;
            if((periodicRider==null&&!ammunitionBleedEnabled&&!CampfirePoisonProfile.IsSelected(s))||s.SchemaVersion<Snapshot.PeriodicRiderSchema)return new NativeCommandConstraintV1("PeriodicRiderNotImplemented", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 171);
            if(c.Inventory!=null||c.Combat!=null||c.Advancement!=null||c.Ranged!=null||c.X!=0||c.Y!=0)return new NativeCommandConstraintV1("InvalidMedicineRequest", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 172);
            if(!s.InventoryCombat||s.Encounter==null)return new NativeCommandConstraintV1("MedicineRequiresTacticalAction", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 173);
            if(PendingCalendarChoice(s))return new NativeCommandConstraintV1("TacticalChoicePending", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 174);
            if(c.Actor!=s.Encounter.CurrentActor||c.Target=="")return new NativeCommandConstraintV1("WrongRegularTurn", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 175);
            rider=s.PeriodicRiders.SingleOrDefault(x=>x.Id==c.Target&&x.Present);
            if(rider==null)return new NativeCommandConstraintV1("PeriodicRiderUnavailable", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 177);
            if(CampfirePoisonProfile.IsSelected(s)&&(!(SourcePoisonRules.IsBloodleech(rider)
                ||CampfireOverwatchProfile.IsSelected(s)&&SourceOverwatchRules.IsBleed(rider))||s.PeriodicRiderEvents.Length>=PeriodicRiderValidation.MaxEvents))
                return new NativeCommandConstraintV1("PoisonMedicineUnavailable","engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs",177);
            if(AmmunitionBleedRules.IsProfile(rider)&&(!ammunitionBleedEnabled||!SoldierSniperContent.IsEnabled(s)
                ||!AmmunitionBleedRules.IsValidProfile(rider)))
                return new NativeCommandConstraintV1("PeriodicRiderUnavailable", "engine/com.decennium.foundation/Laboratory/Model/AmmunitionBleedRules.cs", 1);
            var medic=s.Actors.Single(x=>x.Id==c.Actor);string patientId=rider.TargetId;var patient=s.Actors.Single(x=>x.Id==patientId);
            if(medic.Id!=patient.Id&&Math.Max(Math.Abs((long)medic.X-patient.X),Math.Abs((long)medic.Y-patient.Y))>1)return new NativeCommandConstraintV1("MedicineTargetOutOfReach", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 179);
            if(AvailableHands(s,c.Actor)<1)return new NativeCommandConstraintV1("UsableHandRequired", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 180);
            interval=Interval(s,c.Actor);if(interval.ActionSpent)return new NativeCommandConstraintV1("ActionAlreadySpent", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 181);
            if(!CapableWorker(s,c.Actor)||!Permissions(s,c.Actor).Action)return new NativeCommandConstraintV1("ConditionPreventsAction", "engine/com.decennium.foundation/Laboratory/Model/SharedPeriodicRider.cs", 182);
            var life=s.Lives.Single(x=>x.ActorId==c.Actor);
            modifier=AbilityCheckRules.Derive(s,c.Actor,"medicine",CharacterAbility.Wisdom).Total;
            var view=View(s,c.Actor);disadvantage=view.Clauses.Has(ConditionClause.Poisoned);
            return null;
        }

        private string ResolvePeriodicMedicine(Snapshot s,Command c)
        => ResolvePeriodicMedicineFailureV1(s,c)?.Code;

        private NativeResolutionFailureV1 ResolvePeriodicMedicineFailureV1(Snapshot s,Command c)
        {
            var failure=AssessPeriodicMedicineConstraintV1(s,c,out var rider,out var interval,out int modifier,out bool disadvantage);if(failure!=null)return failure;
            uint before=s.RandomState;var roll=PlaytestDice.RollD20(before,disadvantage?0:0,disadvantage?1:0);
            var check=PlaytestRolls.TaskCheck(roll.Natural,modifier,rider.ApplyingDc);bool success=check.Success;
            var degree=check.Degree==TaskDegree.CriticalFailure?PeriodicRiderCheckDegree.CriticalFailure
                :check.Degree==TaskDegree.Failure?PeriodicRiderCheckDegree.Failure
                :check.Degree==TaskDegree.Success?PeriodicRiderCheckDegree.Success:PeriodicRiderCheckDegree.CriticalSuccess;
            SetInterval(s,PayActionWithEvidenceV1(s,interval));s.RandomState=roll.NextRandomState;
            if(success)s.PeriodicRiders=s.PeriodicRiders.Select(x=>x.Id==rider.Id?x.End(s.RuleClock,"medicine"):x).ToArray();
            AppendPeriodicEvent(s,new PeriodicRiderEventRecord(EventIdentity("medicine",N(s.Revision+1)),PeriodicRiderEventKind.Medicine,
                success?PeriodicRiderOutcome.MedicineSuccess:PeriodicRiderOutcome.MedicineFailure,s.Revision+1,s.RuleClock,-1,c.Actor,rider.TargetId,rider.Id,
                "medicine",success,roll.Natural,modifier,rider.ApplyingDc,0,0,0,before,s.RandomState,roll.WordsConsumed,degree,check.Total));
            return null;
        }
    }
}
#endif
