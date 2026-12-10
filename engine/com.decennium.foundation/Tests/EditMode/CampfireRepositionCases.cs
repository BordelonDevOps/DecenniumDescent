#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Decennium.Foundation.Laboratory;
namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CampRepoCommit(Simulation s,Command c,List<Command> commands=null,Authority authority=null)
        {
            authority=authority??CampPoisonAuthority(c);var before=Bytes(s);var q=s.QueryCommand(authority,c);
            var a=s.AssessCommandFactsV1(authority,c,s.Capture().Revision);
            Require(q.Supported&&q.Admissible&&a.Admissible&&before.SequenceEqual(Bytes(s)),"Reposition read rejected/mutated "+c.Kind+": "+q.Code+" / "+a.Constraint?.NativeCode);
            if(c.Kind==CommandKind.ActivateTacticalReposition)Require(q.Costs.Count==1&&q.Costs.Single().Kind=="bonus-action"&&q.Costs.Single().ResourceId==""&&q.Costs.Single().Amount==1,"Activation cost was not exactly one shared Bonus Action.");
            if(c.Kind==CommandKind.TacticalRepositionStep)Require(q.Costs.Count==1&&q.Costs.Single().Kind=="reposition-feet"&&q.Costs.Single().ResourceId==""&&q.Costs.Single().Amount==5,"Actual cardinal step did not disclose five special-budget feet.");
            var result=s.Execute(authority,c);Require(result.Outcome==Outcome.Committed,"Reposition "+c.Kind+" rejected: "+result.Code);commands?.Add(c);
        }
        private static void CampRepoAdvance(Simulation s,string actor,bool next=false,List<Command> commands=null)
            =>CampTechAdvance(s,actor,next,commands,aggressive:actor==CampfireSourceRosterContent.Soldier);
        private static Simulation CampRepoReady(uint seed=1,List<Command> commands=null,bool guardedSoldier=false)
        {
            var s=World(CampfireSourceScenario.CreateRepositionPolicy(seed));
            CampRepoCommit(s,CampPoisonBegin(s),commands);CampRepoCommit(s,CampPoisonClock(s,1000),commands);CampRepoCommit(s,CampPoisonClock(s,27800),commands);
            CampHealingBegin(s,commands,Array.Empty<string>());CampRepoAdvance(s,CampfireSourceRosterContent.Cleric,commands:commands);
            CampRepoCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1),commands);
            CampTechAdvance(s,CampfireSourceRosterContent.Soldier,commands:commands,aggressive:!guardedSoldier);
            Require(s.Capture().WireSchemaVersion==128&&TestOnlyClubAttackPolicy.WalkingSpeed(s.Capture(),CampfireSourceRosterContent.Soldier)==(guardedSoldier?10:15)
                &&s.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==0&&s.Capture().AmmunitionLots.Single().AvailableQuantity==30,
                "Initial source Reposition setup changed actual load, Speed, original ammunition or version.");return s;
        }
        private static Simulation CampRepoLoaded(uint seed=1)
        {
            var s=CampRepoReady(seed);string soldier=CampfireSourceRosterContent.Soldier;
            string shield=s.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="armor-and-shields.shield").Id;
            CampRepoCommit(s,Portable(s,CommandKind.DoffPortableShield,shield,actor:soldier));
            CampRepoCommit(s,Portable(s,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Drop,actor:soldier));
            CampRepoAdvance(s,soldier,true);CampRepoCommit(s,CampSourceRanged(s,CommandKind.ReloadRepeatingCrossbow,amount:5));CampRepoAdvance(s,soldier,true);return s;
        }
        private static CharacterFeatureRuntimeRecord CampRepoRuntime(Snapshot s)=>s.CharacterFeatureRuntime.Single(x=>x.ActorId==CampfireSourceRosterContent.Soldier);
        private static void AddCampfireRepositionCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireRepositionContinuationCases(cases,directory);AddCampfireRepositionIntegrityCases(cases,directory);
            cases.Add("campfire_reposition_actual_burdened_budget_movement_and_lifetime",()=>{
                var s=CampRepoReady();string soldier=CampfireSourceRosterContent.Soldier;var before=s.Capture();var original=CampRepoRuntime(before);
                var activation=Tac(s,CommandKind.ActivateTacticalReposition);CampRepoCommit(s,activation);var active=s.Capture();var runtime=CampRepoRuntime(active);
                Require(runtime.RepositionBudgetRemaining==7&&runtime.RepositionRechargeRemaining==2&&runtime.RepositionTurnOrdinal==active.Encounter.TurnOrdinal
                    &&!active.BonusActions.Single(x=>x.ActorId==soldier).Available&&!runtime.BonusActionAvailable
                    &&active.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent==before.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent
                    &&active.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable==before.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable
                    &&active.RandomState==before.RandomState&&active.RepeatingCrossbows.Single().SameAs(before.RepeatingCrossbows.Single()),
                    "Actual burdened15→7 activation changed another allowance, inventory, RNG or used a fractional/rounded-up budget.");
                long ordinary=active.ActorMovement.Single(x=>x.ActorId==soldier).Spent;var interval=active.WorldIntervals.Single(x=>x.ActorId==soldier).MovementSpent;
                CampRepoCommit(s,Tac(s,CommandKind.TacticalRepositionStep,x:1,y:0));var moved=s.Capture();var move=moved.TacticalMoves.Last();
                Require(CampRepoRuntime(moved).RepositionBudgetRemaining==2&&move.ActorId==soldier&&move.Kind==TacticalMoveKind.TacticalReposition
                    &&move.Status==TacticalMoveStatus.Completed&&move.CostPaid==5&&move.Reactors.Count==0
                    &&moved.ActorMovement.Single(x=>x.ActorId==soldier).Spent==ordinary&&moved.WorldIntervals.Single(x=>x.ActorId==soldier).MovementSpent==interval
                    &&moved.Actors.Single(x=>x.Id==soldier).X==1&&moved.Actors.Single(x=>x.Id==soldier).Y==0
                    &&moved.RepeatingCrossbows.Single().CellX==1&&moved.RepeatingCrossbows.Single().CellY==0
                    &&moved.ShieldStationarity.Single(x=>x.ActorId==soldier).MovedSinceRegularStart&&moved.RandomState==before.RandomState,
                    "Completed Reposition lost physical weapon/body movement, spent ordinary movement or retained stationary shield entitlement.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),Tac(s,CommandKind.TacticalRepositionStep,x:2,y:0));
                CampRepoCommit(s,Tac(s,CommandKind.TacticalStep,x:2,y:0));Require(CampRepoRuntime(s.Capture()).RepositionBudgetRemaining==2
                    &&s.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).MovementSpent==interval+new RuleQuantity(5)
                    &&s.Capture().ActorMovement.Single(x=>x.ActorId==soldier).Spent==ordinary,"Ordinary continuation lost the owning world ledger or refilled/charged the separate budget.");
                CampRepoCommit(s,Tac(s,CommandKind.EndRegularTurn));var ended=CampRepoRuntime(s.Capture());
                Require(ended.RepositionTurnOrdinal==-1&&ended.RepositionBudgetRemaining==0&&ended.RepositionRechargeRemaining==2,"Unused budget survived actual owner End or recharge ticked early.");
                CampRepoAdvance(s,soldier);Require(CampRepoRuntime(s.Capture()).RepositionRechargeRemaining==1,"First actual owner Start did not tick2→1.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),Tac(s,CommandKind.ActivateTacticalReposition));
                CampRepoAdvance(s,soldier,true);Require(CampRepoRuntime(s.Capture()).RepositionRechargeRemaining==0,"Second owner Start did not tick1→0.");
                CampRepoCommit(s,Tac(s,CommandKind.ActivateTacticalReposition));Require(CampRepoRuntime(s.Capture()).RepositionBudgetRemaining==7,"Real refreshed activation inherited spent allowance.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-real-refresh.ddsave"),s.Capture());
                // Actual stance contrast: Guarded subtracts5 before the unchanged burden penalty.
                var guarded=CampRepoReady(guardedSoldier:true);CampRepoCommit(guarded,Tac(guarded,CommandKind.ActivateTacticalReposition));
                Require(TestOnlyClubAttackPolicy.WalkingSpeed(guarded.Capture(),soldier)==10&&CampRepoRuntime(guarded.Capture()).RepositionBudgetRemaining==5,
                    "Actual Guarded stance was ignored when capturing half-current-Speed.");
                CampRepoCommit(guarded,Tac(guarded,CommandKind.TacticalRepositionStep,x:1,y:0));
                Require(CampRepoRuntime(guarded.Capture()).RepositionBudgetRemaining==0&&guarded.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).MovementSpent==new RuleQuantity(0),
                    "Actual Guarded10-to5 route granted spare special or spent ordinary movement.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-guarded-current-speed.ddsave"),guarded.Capture());
            });
            cases.Add("campfire_reposition_shared_bonus_action_and_independent_technique_counters",()=>{
                string soldier=CampfireSourceRosterContent.Soldier,target=CampfireSourceScenario.Enemies[0];var player=CampfireSourceScenario.PlayerAuthority();
                var ow=CampRepoLoaded();CampRepoCommit(ow,CampOwDesignation(ow));CampHealingReject(ow,player,Tac(ow,CommandKind.ActivateTacticalReposition));
                Require(CampRepoRuntime(ow.Capture()).RepositionRechargeRemaining==0,"Failed activation after actual OW spent recharge.");
                var sniper=CampRepoLoaded(SeedForNatural(18));CampRepoCommit(sniper,CampSourceRanged(sniper,CommandKind.SniperShot,target));
                CampHealingReject(sniper,player,Tac(sniper,CommandKind.ActivateTacticalReposition));
                var reposition=CampRepoLoaded();CampRepoCommit(reposition,Tac(reposition,CommandKind.ActivateTacticalReposition));
                CampHealingReject(reposition,player,CampOwDesignation(reposition));CampHealingReject(reposition,player,CampSourceRanged(reposition,CommandKind.SniperShot,target));
                Require(reposition.Capture().RangedAttacks.Length==0&&reposition.Capture().RepeatingCrossbows.Single().LoadedBoltLots.Count==5,"Bonus Action refusal fired/consumed a projectile.");
                var independent=CampRepoLoaded(CampTechTwoHitSeed());CampRepoCommit(independent,CampSourceRanged(independent,CommandKind.CoveringFire,target));
                CampRepoCommit(independent,Tac(independent,CommandKind.ActivateTacticalReposition));var first=CampRepoRuntime(independent.Capture());
                Require(first.CoveringFireRechargeRemaining==2&&first.WarningShotRechargeRemaining==0&&first.RepositionRechargeRemaining==2,"Reposition overwrote the paid Covering counter.");
                CampRepoCommit(independent,Tac(independent,CommandKind.TacticalRepositionStep,x:1,y:0));CampRepoAdvance(independent,soldier,true);
                CampRepoCommit(independent,CampSourceRanged(independent,CommandKind.WarningShot,target));var second=CampRepoRuntime(independent.Capture());
                Require(second.RepositionRechargeRemaining==1&&second.CoveringFireRechargeRemaining==1&&second.WarningShotRechargeRemaining==2,"Shared owner Start or Warning merged independent counters.");
                CampRepoAdvance(independent,soldier,true);var third=CampRepoRuntime(independent.Capture());
                Require(third.RepositionRechargeRemaining==0&&third.CoveringFireRechargeRemaining==0&&third.WarningShotRechargeRemaining==1,"Separate counters did not retain their actual timelines.");
                CampRepoCommit(independent,Tac(independent,CommandKind.ActivateTacticalReposition));Require(CampRepoRuntime(independent.Capture()).WarningShotRechargeRemaining==1,"Second activation reset Warning.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-reposition-independent-counters.ddsave"),independent.Capture());
            });
        }
    }
}
#endif
