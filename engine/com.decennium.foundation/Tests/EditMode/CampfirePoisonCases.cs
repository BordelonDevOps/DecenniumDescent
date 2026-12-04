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
        private static Command CampPoisonBegin(Simulation simulation)
        {
            var s=simulation.Capture();return new Command("camp.poison.prepare."+(s.Revision+1),CampfireSourceRosterContent.Thief,s.Revision,
                CommandKind.BeginPoisonPreparation,CampfirePoisonProfile.SiteId);
        }
        private static Command CampPoisonClock(Simulation simulation,int seconds)
        {
            var s=simulation.Capture();return new Command("camp.poison.clock."+(s.Revision+1),CampfireSourceRosterContent.Thief,s.Revision,
                CommandKind.AdvanceClock,x:seconds,y:1);
        }
        private static Simulation CampPoisonPrepared(uint seed=1,List<Command> commands=null,Action<Simulation> partial=null)
        {
            var simulation=World(CampfireSourceScenario.CreatePoisonPolicy(seed));
            CampPoisonCommit(simulation,CampPoisonBegin(simulation),commands);
            CampPoisonCommit(simulation,CampPoisonClock(simulation,1000),commands,CampfireSourceScenario.PreparationClockAuthority());
            partial?.Invoke(simulation);
            CampPoisonCommit(simulation,CampPoisonClock(simulation,27800),commands,CampfireSourceScenario.PreparationClockAuthority());
            return simulation;
        }
        private static Authority CampPoisonAuthority(Command command)=>command.Kind==CommandKind.AdvanceClock
            ?CampfireSourceScenario.PreparationClockAuthority():CampSourceAuthority(command.Actor);
        private static bool CampPoisoned(Snapshot s,string actor)=>ConditionHistory.Restore(s.Conditions.Single(x=>x.Target==actor)).Ledger.View().Has(ConditionKind.Poisoned);
        private static Command CampPoisonInterrupt(Simulation simulation)
        {
            var s=simulation.Capture();return new Command("camp.poison.interrupt."+(s.Revision+1),CampfireSourceRosterContent.Thief,s.Revision,
                CommandKind.InterruptPoisonPreparation,s.SourcePoison.Active.Id);
        }
        private static Command CampPoisonCoat(Simulation simulation,string recipe="poison.venombite",string weapon=null)
        {
            var s=simulation.Capture();var dose=s.SourcePoison.Doses.Single(x=>x.RecipeId==recipe);
            return new Command("camp.poison.coat."+(s.Revision+1),CampfireSourceRosterContent.Thief,s.Revision,CommandKind.ApplyPreparedPoison,
                weapon??CampfireSourceRosterContent.Thief+".shortsword.1",poisonApply:new SourcePoisonApplyRequest(dose.Id));
        }
        private static void CampPoisonCommit(Simulation simulation,Command command,List<Command> commands=null,Authority authority=null)
        {
            authority=authority??CampSourceAuthority(command.Actor);var frozen=Bytes(simulation);var state=simulation.Capture();
            var query=simulation.QueryCommand(authority,command);var assessment=simulation.AssessCommandFactsV1(authority,command,state.Revision);
            Require(query.Supported&&query.Admissible&&assessment.Admissible&&frozen.SequenceEqual(Bytes(simulation)),
                "Poison route read rejected/mutated "+command.Kind+": "+query.Code+" / "+assessment.Constraint?.NativeCode);
            if(command.Kind==CommandKind.ApplyPreparedPoison)Require(query.Costs.Count==2
                &&query.Costs.Any(x=>x.Kind=="bonus-action"&&x.ResourceId==""&&x.Amount==1)
                &&query.Costs.Any(x=>x.Kind=="prepared-poison"&&x.ResourceId==command.PoisonApply.DoseId&&x.Amount==1),
                "Coating query lost the actual Bonus Action/dose or invented another Action.");
            var result=simulation.Execute(authority,command);
            Require(result.Outcome==Outcome.Committed,"Actual poison route rejected "+command.Kind+": "+result.Code);commands?.Add(command);
        }
        private static Command CampPoisonAttack(Simulation simulation,string target,bool opportunity=false,string moveId="")
        {
            var s=simulation.Capture();string thief=CampfireSourceRosterContent.Thief;
            return new Command("camp.poison.attack."+(s.Revision+1),thief,s.Revision,
                opportunity?CommandKind.RespondOpportunityAttack:CommandKind.AttackMeleeWeapon,opportunity?moveId:target,
                combat:new CombatRequest(s.Encounter.CurrentTurnId,thief+".shortsword.1",choice:opportunity,
                    pressInstruction:PressHitInstruction.KeepExisting,weaponAbility:CharacterAbility.Dexterity,weaponGripHands:1));
        }
        private static void CampPoisonAdverseApproach(Simulation simulation,List<Command> commands=null)
        {
            var prepared=simulation.Capture();Require(prepared.RuleClock==new RuleTime(28800)&&prepared.WorldSchedule.ProcessedSlot==48000,
                "Preparation did not retain the actual eight-hour shared clock/calendar cursor.");
            CampHealingBegin(simulation,commands,CampSmiteBeneficiaries());
            string paladin=CampfireSourceRosterContent.Paladin,soldier=CampfireSourceRosterContent.Soldier,thief=CampfireSourceRosterContent.Thief;
            // The actual ready Paladin sword otherwise qualifies the Thief's allied-threat Sneak Attack against Cleric.
            CampHealingCommit(simulation,CampMeleeHandle(simulation,paladin,paladin+".longsword.1",HandlingKind.Stow),commands);
            CampHealingAdvance(simulation,soldier,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1),commands);
            CampHealingAdvance(simulation,thief,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:2,y:0),commands);
            Require(simulation.Capture().Encounter.TurnOrdinal==prepared.WorldSchedule.ProcessedSlot+3,
                "Adverse route reset late encounter ordinals instead of advancing the existing calendar.");
        }
        private static uint CampPoisonClericSeed(bool firstMiss=false,bool medicine=false)
        {
            for(uint seed=1;seed<1000000;seed++){
                uint r=seed;if(firstMiss){var miss=PlaytestDice.RollD20(r);if(miss.Natural!=1)continue;r=miss.NextRandomState;}
                var hit=PlaytestDice.RollD20(r);if(hit.Natural<15||hit.Natural==20)continue;r=hit.NextRandomState;
                if(CampSmiteDice(ref r,6,1)!=1)continue;var save=PlaytestDice.RollD20(r);
                if(save.Natural>9)continue;
                if(medicine){r=save.NextRandomState;CampSmiteDice(ref r,4,1);if(PlaytestDice.RollD20(r).Natural<12)continue;}
                return seed;
            }throw new InvalidOperationException("No bounded normal shortsword5/CON+Faith failure input.");
        }
        // Internal owning-visibility component probe only; this is not a public observation API claim.
        private static bool CampPoisonInternalSightProbe(Snapshot state,string observer,string target)
        {
            var method=typeof(TestOnlyClubAttackPolicy).GetMethod("CanSee",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static,
                null,new[]{typeof(Snapshot),typeof(string),typeof(string)},null);
            Require(method!=null&&method.ReturnType==typeof(bool),"Owning visibility probe no longer matches ConditionCombatPolicy.CanSee.");
            return (bool)method.Invoke(null,new object[]{state,observer,target});
        }
        private static void AddCampfirePoisonCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfirePoisonContinuationCases(cases,directory);AddCampfirePoisonRecipeCases(cases,directory);
            AddCampfirePoisonIntegrityCases(cases,directory);AddCampfirePoisonMechanicalCases(cases,directory);
            cases.Add("campfire_poison_actual_preparation_clock_stock_and_interruption",()=>{
                string thief=CampfireSourceRosterContent.Thief;var policy=CampfireSourceScenario.CreatePoisonPolicy();var codec=new SnapshotCodec();var s=World(policy);
                var initial=s.Capture();Require(initial.SourcePoison.Doses.Count==0&&initial.SourcePoison.PreparationOpen&&!initial.SourcePoison.EnemiesLocal
                    &&CampfireSourceScenario.Enemies.All(x=>!CampfirePoisonProfile.IsLocal(initial,x))
                    &&CampfireSourceScenario.Enemies.All(x=>!CampPoisonInternalSightProbe(initial,thief,x)&&!CampPoisonInternalSightProbe(initial,x,thief))
                    &&PortableEquipmentRules.CarriedBurden(initial,thief).Pounds==new RuleQuantity(47,2),"Preparation genesis invented doses, locality or contents mass.");
                CampHealingReject(s,CampfireSourceScenario.PreparationClockAuthority(),CampPoisonBegin(s));
                CampHealingReject(s,CampfireSourceScenario.EnemyAuthority(),new Command("camp.poison.nonlocal.attack",CampfireSourceScenario.Enemies[0],initial.Revision,
                    CommandKind.AttackCreatureFeature,thief,combat:new CombatRequest("camp.nonlocal.turn",featureId:"deep-dwarf.heavy-blow")));
                var start=CampPoisonBegin(s);CampPoisonCommit(s,start);var active=s.Capture().SourcePoison.Active;
                Require(active!=null&&active.StartedAt==new RuleTime(0)&&active.ScheduledEnd==new RuleTime(28800)
                    &&active.VialIds.Count==3&&active.KitId==CampfirePoisonProfile.KitId&&active.SuppliesFactId==CampfirePoisonProfile.SuppliesFactId
                    &&s.Capture().Work.WorkerIntervals.Any(x=>x.JobId==active.Id&&x.WorkerId==thief&&x.Start==active.StartedAt&&x.End==active.ScheduledEnd)
                    &&active.VialIds.All(x=>CampfirePoisonProfile.ClaimsItem(s.Capture(),x))&&CampfirePoisonProfile.ClaimsItem(s.Capture(),active.KitId),
                    "Actual watch did not reserve the worker, issued kit and three vials.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),new Command("camp.poison.early-entry",thief,s.Capture().Revision,CommandKind.BeginFixedEncounter));
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampPoisonClock(s,1));
                var cancelled=CampPoisonInterrupt(s);CampPoisonCommit(s,cancelled);
                Require(s.Capture().SourcePoison.PreparationOpen&&!s.Capture().SourcePoison.SuppliesConsumed&&s.Capture().SourcePoison.Doses.Count==0
                    &&active.VialIds.All(x=>!CampfirePoisonProfile.ClaimsItem(s.Capture(),x)),"Zero-time cancellation consumed supplies or retained physical claims.");
                CampPoisonCommit(s,CampPoisonBegin(s));Require(s.Capture().SourcePoison.Active.Id!=active.Id,"Fresh zero-time restart reused its cancelled attempt identity.");
                CampPoisonCommit(s,CampPoisonClock(s,1000),authority:CampfireSourceScenario.PreparationClockAuthority());CampPoisonCommit(s,CampPoisonInterrupt(s));
                var closed=s.Capture();Require(closed.RuleClock==new RuleTime(1000)&&!closed.SourcePoison.PreparationOpen&&closed.SourcePoison.Doses.Count==0
                    &&closed.SourcePoison.BeneficialCompletedAt==null&&!closed.SourcePoison.SuppliesConsumed,"Elapsed interruption granted doses or retained an unauthorized later rest window.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampPoisonBegin(s));
                CampHealingReject(s,CampfireSourceScenario.PreparationClockAuthority(),CampPoisonClock(s,27800));
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-elapsed-interruption.ddsave"),closed);
                var commands=new List<Command>();var completed=CampPoisonPrepared(1,commands,p=>{
                    Require(p.Capture().SourcePoison.Doses.Count==0&&p.Capture().SourcePoison.Active!=null,"Partial elapsed preparation awarded early stock.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-preparation-partial.ddsave"),p.Capture());
                });var done=completed.Capture();var rest=done.SourcePoison.Attempts.Single();
                Require(rest.Status==RestIntervalStatus.Completed&&rest.EndedAt==new RuleTime(28800)&&done.RuleClock==new RuleTime(28800)
                    &&done.WorldSchedule.Origin==new RuleTime(0)&&done.WorldSchedule.ProcessedSlot==48000&&done.RandomState==initial.RandomState
                    &&done.SourcePoison.BeneficialCompletedAt==rest.EndedAt&&done.SourcePoison.SuppliesConsumed&&!done.SourcePoison.PreparationOpen
                    &&done.SourcePoison.Doses.Select(x=>x.RecipeId).OrderBy(x=>x).SequenceEqual(new[]{"poison.bloodleech","poison.crippler","poison.venombite"})
                    &&done.SourcePoison.Doses.All(x=>x.AttemptId==rest.Id&&x.ActorId==thief&&x.KitId==rest.KitId&&x.SuppliesFactId==rest.SuppliesFactId
                        &&x.At==rest.EndedAt&&x.MassPounds==new RuleQuantity(1,50)&&CampfirePoisonProfile.ContentMass(done,x.VialId)==new RuleQuantity(1,50))
                    &&PortableEquipmentRules.CarriedBurden(done,thief).Pounds==new RuleQuantity(589,25),"Completed source preparation lost exact stock, mass, clock or once-only provenance.");
                Require(done.Work.Lots.OrderBy(x=>x.Id).Select(x=>x.Id+"|"+x.Amount).SequenceEqual(initial.Work.Lots.OrderBy(x=>x.Id).Select(x=>x.Id+"|"+x.Amount))
                    &&done.ResonancePools.Select(x=>x.Current).SequenceEqual(initial.ResonancePools.Select(x=>x.Current)),
                    "One initial Watch invented ration conversion, eight-hour nutrition debit or unrelated resource recovery.");
                var bytes=Bytes(completed);Require(completed.Execute(CampfireSourceScenario.PreparationClockAuthority(),commands.Last()).Outcome==Outcome.Duplicate
                    &&bytes.SequenceEqual(Bytes(completed))&&bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),
                    "Completion retry/restore manufactured another dose or rest allowance.");
                CampHealingReject(completed,CampfireSourceScenario.PlayerAuthority(),CampPoisonBegin(completed));
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-prepared-three-doses.ddsave"),done);
            });
            cases.Add("campfire_poison_actual_coating_cost_attempts_and_expiry",()=>{
                uint seed=CampPoisonClericSeed(true);var s=CampPoisonPrepared(seed);CampPoisonAdverseApproach(s);
                string thief=CampfireSourceRosterContent.Thief,cleric=CampfireSourceRosterContent.Cleric;
                var coat=CampPoisonCoat(s);CampPoisonCommit(s,coat);var coating=s.Capture().SourcePoison.Coatings.Single();
                Require(coating.BonusActionPaid==1&&coating.AvailableHands>=1&&coating.WeaponId==thief+".shortsword.1"
                    &&coating.ExpiresAt==coating.At.AddSeconds(60)&&s.Capture().WorldIntervals.Single(x=>x.ActorId==thief).ActionSpent==false,
                    "Actual coating used an invented free hand, Action or expiry.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampPoisonCoat(s,"poison.bloodleech"));
                CampPoisonCommit(s,CampPoisonAttack(s,cleric));Require(!s.Capture().MeleeAttacks.Last().Attack.Hit&&s.Capture().SourcePoison.Coatings.Single().Present&&!CampPoisoned(s.Capture(),cleric),
                    "Genuine miss created poison or immediately exhausted both attempts.");
                CampHealingAdvance(s,thief,true,beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampPoisonCoat(s,"poison.bloodleech"));
                CampPoisonCommit(s,CampPoisonAttack(s,cleric));Require(s.Capture().MeleeAttacks.Last().Attack.Hit&&CampPoisoned(s.Capture(),cleric)
                    &&s.Capture().SourcePoison.Coatings.Single().EndReason==SourcePoisonCoatingEndReason.AttemptsSpent,
                    "Second actual attempt did not apply its genuine failed-save effect and exhaust the original coating.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-two-attempts.ddsave"),s.Capture());
                var timed=CampPoisonPrepared();CampPoisonAdverseApproach(timed);CampPoisonCommit(timed,CampPoisonCoat(timed));var expiry=timed.Capture().SourcePoison.Coatings.Single().ExpiresAt;
                int steps=0;while(timed.Capture().RuleClock<expiry){
                    CampHealingReady(timed,beneficiaries:CampSmiteBeneficiaries());var before=timed.Capture();
                    if(before.WorldSchedule.Start(before.WorldSchedule.ProcessedSlot+1)==expiry)new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-before-minute-expiry.ddsave"),before);
                    CampHealingCommit(timed,Tac(timed,CommandKind.EndRegularTurn));Require(++steps<=100,"One-minute coating route exceeded its real100-slot interval.");
                }
                Require(steps==100&&timed.Capture().RuleClock==expiry&&timed.Capture().SourcePoison.Coatings.Single().EndReason==SourcePoisonCoatingEndReason.Expired,
                    "Unused coating did not expire at its actual minute, independently of attack count.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-minute-expired.ddsave"),timed.Capture());
            });
        }
    }
}
#endif
