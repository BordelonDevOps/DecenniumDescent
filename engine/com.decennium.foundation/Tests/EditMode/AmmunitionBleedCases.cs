#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        // These are isolated lifecycle controls on detached snapshots. They are not
        // evidence of source-built Soldier acquisition, projectile attacks or accepted saves.
        private static Snapshot AmmunitionBleedControl(out TestOnlySharedWorldPolicy policy,bool tactical=false)
        {
            policy=PeriodicPolicy(PeriodicFixture(new[]{PeriodicApp()}));
            typeof(TestOnlySharedWorldPolicy).GetField("ammunitionBleedEnabled",BindingFlags.Instance|BindingFlags.NonPublic)
                .SetValue(policy,true);
            var simulation=World(policy);if(tactical)PeriodicBegin(simulation);
            var snapshot=simulation.Capture();
            snapshot.ContentFingerprint="TEST_ONLY.soldier-sniper-v1-"+new string('a',64);
            return snapshot;
        }
        private static object InvokeAmmunitionBleedControl(TestOnlySharedWorldPolicy policy,string method,params object[] arguments)
        {
            try {return typeof(TestOnlySharedWorldPolicy).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(policy,arguments);}
            catch(TargetInvocationException ex) {throw ex.InnerException??ex;}
        }
        private static void AmmunitionBleedApplyControl(TestOnlySharedWorldPolicy policy,Snapshot snapshot,string shooter,string hit)
        {
            var cause=new Command("cause."+hit,shooter,snapshot.Revision,CommandKind.AttackRepeatingCrossbow,TestOnlyPolicy.ActorId);
            InvokeAmmunitionBleedControl(policy,"ApplyAmmunitionBleedAfterHit",snapshot,cause,TestOnlyPolicy.ActorId,hit);
            snapshot.Revision++;
        }
        private static void AmmunitionBleedTickControl(TestOnlySharedWorldPolicy policy,Snapshot snapshot,long marker)
        {
            long previous=snapshot.WorldSchedule.ProcessedSlot;
            snapshot.WorldSchedule=snapshot.WorldSchedule.At(marker);
            snapshot.RuleClock=snapshot.WorldSchedule.Start(marker);
            InvokeAmmunitionBleedControl(policy,"ProcessPeriodicRiderMarker",snapshot,previous,null);
            snapshot.Revision++;
        }
        private static void AddAmmunitionBleedCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("ammunition_bleed_isolated_two_starts_no_damage_rng",()=>{
                var s=AmmunitionBleedControl(out var p);uint random=s.RandomState;
                long hp=s.Lives.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).Hp;
                AmmunitionBleedApplyControl(p,s,AdditionalTacticalActor.Id,"ammo.hit.one");
                var rider=s.PeriodicRiders.Single();long first=rider.NextStartSlot;
                AmmunitionBleedTickControl(p,s,first);
                Require(s.PeriodicRiders.Single().RemainingTicks==1&&s.PeriodicRiders.Single().NextStartSlot==first+s.WorldSchedule.Order.Count,
                    "First future start did not leave exactly one future ammunition tick.");
                var tick=s.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.Tick);
                Require(tick.Amount==1&&tick.Die==0&&tick.WordsConsumed==0&&s.RandomState==random,
                    "A fixed ammunition tick drew a damage die or changed the expected damage.");
                int events=s.PeriodicRiderEvents.Length;
                InvokeAmmunitionBleedControl(p,"ProcessPeriodicRiderMarker",s,first,null);
                Require(events==s.PeriodicRiderEvents.Length,"Repeated marker processing duplicated an ammunition tick.");
                AmmunitionBleedTickControl(p,s,s.PeriodicRiders.Single().NextStartSlot);
                Require(!s.PeriodicRiders.Single().Present&&s.PeriodicRiderEvents.Count(x=>x.Kind==PeriodicRiderEventKind.Tick)==2
                    &&s.Lives.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).Hp==hp-2&&s.RandomState==random,
                    "Ammunition Bleed did not end after two fixed-damage target starts.");
            });
            cases.Add("ammunition_bleed_isolated_cross_shooter_refresh_retains_history",()=>{
                var s=AmmunitionBleedControl(out var p);
                AmmunitionBleedApplyControl(p,s,AdditionalTacticalActor.Id,"ammo.hit.original");
                var original=s.PeriodicRiders.Single();
                AmmunitionBleedApplyControl(p,s,TestOnlyPolicy.ActorId,"ammo.hit.before-tick");
                Require(s.PeriodicRiders.Length==1&&s.PeriodicRiders.Single().RemainingTicks==2,
                    "Another shooter stacked rather than refreshed ammunition Bleed.");
                AmmunitionBleedTickControl(p,s,s.PeriodicRiders.Single().NextStartSlot);
                var history=s.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.Tick);
                AmmunitionBleedApplyControl(p,s,TestOnlyPolicy.ActorId,"ammo.hit.after-tick");
                var refreshed=s.PeriodicRiders.Single();
                Require(refreshed.Id==original.Id&&refreshed.OriginEventId==original.OriginEventId
                    &&refreshed.ApplicationOrder==original.ApplicationOrder&&refreshed.RemainingTicks==2
                    &&s.PeriodicRiderEvents.Any(x=>x.SameAs(history))
                    &&s.PeriodicRiderEvents.Count(x=>x.Kind==PeriodicRiderEventKind.Refreshed)==2
                    &&s.PeriodicRiderEvents.Last().ActorId==TestOnlyPolicy.ActorId,
                    "Refresh lost original identity/resolved history or failed to retain the refreshing shooter cause.");
            });
            cases.Add("ammunition_bleed_isolated_d4_arbitration_consumes_loser_tick",()=>{
                var s=AmmunitionBleedControl(out var p);
                AmmunitionBleedApplyControl(p,s,AdditionalTacticalActor.Id,"ammo.hit.earlier");
                var ammo=s.PeriodicRiders.Single();
                var overwatch=new PeriodicRiderRecord("overwatch.control",PeriodicRiderFixture.ProfileId,PeriodicRiderFixture.FamilyId,
                    AdditionalTacticalActor.Id,PeriodicRiderFixture.SourceId,TestOnlyPolicy.ActorId,"overwatch.hit.control","piercing",12,
                    s.Revision,s.RuleClock,ammo.NextStartSlot,1);
                s.PeriodicRiders=s.PeriodicRiders.Concat(new[]{overwatch}).ToArray();
                uint before=s.RandomState;var expected=DiceStream.Draw(before,4);
                AmmunitionBleedTickControl(p,s,ammo.NextStartSlot);
                var ticks=s.PeriodicRiderEvents.Where(x=>x.Kind==PeriodicRiderEventKind.Tick).ToArray();
                Require(ticks.Single(x=>x.RiderId==ammo.Id).Outcome==PeriodicRiderOutcome.FamilyLost
                    &&ticks.Single(x=>x.RiderId==ammo.Id).Amount==0&&ticks.Single(x=>x.RiderId==ammo.Id).WordsConsumed==0
                    &&ticks.Single(x=>x.RiderId==overwatch.Id).Die==expected.Value+1&&s.RandomState==expected.NextState
                    &&s.PeriodicRiders.Single(x=>x.Id==ammo.Id).RemainingTicks==1&&!s.PeriodicRiders.Single(x=>x.Id==overwatch.Id).Present,
                    "Expected-damage arbitration did not let d4 win while consuming the ammunition's losing due tick.");
                AmmunitionBleedTickControl(p,s,s.PeriodicRiders.Single(x=>x.Id==ammo.Id).NextStartSlot);
                Require(s.PeriodicRiderEvents.Last(x=>x.Kind==PeriodicRiderEventKind.Tick).Amount==1,
                    "The ammunition lost its independent second future tick.");
            });
            cases.Add("ammunition_bleed_isolated_immunity_suppression_and_healing",()=>{
                var s=AmmunitionBleedControl(out var p);
                s.PeriodicImmunities=new[]{new PeriodicFamilyImmunityRecord("bleed.immune",TestOnlyPolicy.ActorId,
                    AmmunitionBleedRules.FamilyId,"control.immunity",s.RuleClock)};
                AmmunitionBleedApplyControl(p,s,AdditionalTacticalActor.Id,"ammo.hit.immune");
                Require(s.PeriodicRiders.Length==0&&s.PeriodicRiderEvents.Single().Outcome==PeriodicRiderOutcome.Immune,
                    "Initial family immunity admitted an ammunition rider.");
                s.PeriodicImmunities=s.PeriodicImmunities.Select(x=>x.End(s.RuleClock)).ToArray();
                AmmunitionBleedApplyControl(p,s,AdditionalTacticalActor.Id,"ammo.hit.suppressed");
                s.PeriodicRiders=s.PeriodicRiders.Select(x=>x.WithSuppressed(true)).ToArray();uint random=s.RandomState;
                AmmunitionBleedTickControl(p,s,s.PeriodicRiders.Single().NextStartSlot);
                Require(s.PeriodicRiders.Single().RemainingTicks==1&&s.PeriodicRiderEvents.Last().Outcome==PeriodicRiderOutcome.Suppressed
                    &&s.RandomState==random,"Suppression paused the clock or drew an unnecessary die.");
                Require(AmmunitionBleedRules.CureFromPositiveMagicalHealing(s,TestOnlyPolicy.ActorId,0)==0
                    &&s.PeriodicRiders.Single().Present,"Zero-potential healing cured ammunition Bleed.");
                Require(AmmunitionBleedRules.CureFromPositiveMagicalHealing(s,TestOnlyPolicy.ActorId,1)==1
                    &&!s.PeriodicRiders.Single().Present&&s.PeriodicRiders.Single().EndingMethod=="healing",
                    "Positive-potential healing at full HP did not cure a suppressed ammunition record.");
            });
            cases.Add("ammunition_bleed_isolated_legacy_profile_stays_unmodified",()=>{
                var s=AmmunitionBleedControl(out var p);
                var legacy=new PeriodicRiderRecord("legacy.bleed",PeriodicRiderFixture.ProfileId,PeriodicRiderFixture.FamilyId,
                    AdditionalTacticalActor.Id,PeriodicRiderFixture.SourceId,TestOnlyPolicy.ActorId,"legacy.hit","piercing",12,
                    0,s.RuleClock,s.WorldSchedule.Order.Count,1);
                s.PeriodicRiders=new[]{legacy};
                Require(AmmunitionBleedRules.CureFromPositiveMagicalHealing(s,TestOnlyPolicy.ActorId,1)==0
                    &&s.PeriodicRiders.Single().SameAs(legacy),"The new cure broadened to a legacy source profile.");
                var ended=legacy.ConsumeTick(legacy.NextStartSlot+s.WorldSchedule.Order.Count,new RuleTime(6));
                Require(ended.SameAs(legacy.End(new RuleTime(6),"tick")),"The generic tick transition changed legacy one-tick record bytes.");
            });
            cases.Add("ammunition_bleed_isolated_medicine_uses_dc10_and_real_action",()=>{
                var s=AmmunitionBleedControl(out var p,true);
                AmmunitionBleedApplyControl(p,s,AdditionalTacticalActor.Id,"ammo.hit.medicine");
                var rider=s.PeriodicRiders.Single();
                s.PeriodicRiders=new[]{rider.WithSuppressed(true)};
                var command=new Command("medicine.ammunition.control",TestOnlyPolicy.ActorId,s.Revision,
                    CommandKind.CurePeriodicRider,rider.Id);
                s.RandomState=PeriodicSeed(x=>x.Natural==12);
                var failure=InvokeAmmunitionBleedControl(p,"ResolvePeriodicMedicineFailureV1",s,command);
                Require(failure==null,"The suppressed ammunition record could not use its explicit Medicine endpoint.");
                var medicine=s.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.Medicine);
                Require(medicine.Dc==10&&medicine.Outcome==PeriodicRiderOutcome.MedicineSuccess
                    &&medicine.ActorId==TestOnlyPolicy.ActorId&&medicine.RiderId==rider.Id
                    &&s.WorldIntervals.Single(x=>x.ActorId==TestOnlyPolicy.ActorId).ActionSpent
                    &&s.PeriodicRiders.Single().EndingMethod=="medicine",
                    "Medicine borrowed the firing class DC, skipped its Action, or failed to cure the selected record.");
            });
            cases.Add("ammunition_bleed_isolated_version_and_duplicate_target_guards",()=>{
                var s=AmmunitionBleedControl(out var p);
                AmmunitionBleedApplyControl(p,s,AdditionalTacticalActor.Id,"ammo.hit.validation");
                PeriodicRiderValidation.Validate(s);
                string fingerprint=s.ContentFingerprint;s.ContentFingerprint="TEST_ONLY.legacy-periodic-control";
                Throws<ArgumentException>(()=>PeriodicRiderValidation.Validate(s));s.ContentFingerprint=fingerprint;
                var original=s.PeriodicRiders.Single();
                var other=new PeriodicRiderRecord("ammo.illegal-duplicate",original.ProfileId,original.FamilyId,TestOnlyPolicy.ActorId,
                    original.SourceId,original.TargetId,"other.hit","piercing",10,s.Revision,s.RuleClock,original.NextStartSlot,2);
                s.PeriodicRiders=s.PeriodicRiders.Concat(new[]{other}).ToArray();
                Throws<ArgumentException>(()=>PeriodicRiderValidation.Validate(s));
                s.PeriodicRiders=new[]{original};PeriodicRiderValidation.Validate(s);
            });
        }
    }
}
#endif
