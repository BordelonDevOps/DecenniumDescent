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
        private static string[] CampPoisonBeneficiaries()=>new[]{CampfireSourceRosterContent.Paladin,CampfireSourceRosterContent.Cleric,CampfireSourceRosterContent.Thief};
        private static Simulation CampPoisonEnemyReady(uint seed)
        {
            var s=CampPoisonPrepared(seed);CampHealingBegin(s,beneficiaries:CampSmiteBeneficiaries());string paladin=CampfireSourceRosterContent.Paladin;
            CampHealingCommit(s,CampMeleeHandle(s,paladin,paladin+".longsword.1",HandlingKind.Stow));
            CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1)); // actual10ft Mercy coverage of Thief(3,1)
            CampHealingAdvance(s,CampfireSourceRosterContent.Thief,beneficiarySelection:CampPoisonBeneficiaries());
            CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:1));return s;
        }
        private static uint CampPoisonCriticalSeed(bool success=false,bool refresh=false)
        {
            for(uint seed=1;seed<1000000;seed++){
                var hit=PlaytestDice.RollD20(seed);if(hit.Natural!=20)continue;uint r=hit.NextRandomState;CampSmiteDice(ref r,6,2);
                var save=PlaytestDice.RollD20(r);if((save.Natural+1>=14)!=success)continue;r=save.NextRandomState;
                if(!refresh)return seed;var second=PlaytestDice.RollD20(r);if(second.Natural<15||second.Natural==20)continue;r=second.NextRandomState;
                CampSmiteDice(ref r,6,1);if(PlaytestDice.RollD20(r).Natural==13)return seed;
            }throw new InvalidOperationException("No bounded critical recipe/save/refresh input sequence.");
        }
        private static uint CampPoisonBloodleechSeed()
        {
            for(uint seed=1;seed<1000000;seed++){
                var injury=PlaytestDice.RollD20(seed);if(injury.Natural<15||injury.Natural==20)continue;uint r=injury.NextRandomState;
                if(CampSmiteDice(ref r,10,1)+2!=5)continue;
                var first=PlaytestDice.RollD20(r);if(first.Natural!=20)continue;r=first.NextRandomState;CampSmiteDice(ref r,6,2);
                var save=PlaytestDice.RollD20(r);if(save.Natural+1>=14)continue;r=save.NextRandomState;
                CampSmiteDice(ref r,4,1);CampSmiteDice(ref r,4,1); // one actual recovery, then first due target-Start tick
                var second=PlaytestDice.RollD20(r);if(second.Natural!=20)continue;r=second.NextRandomState;CampSmiteDice(ref r,6,2);
                if(PlaytestDice.RollD20(r).Natural+1<14)return seed;
            }throw new InvalidOperationException("No bounded actual injury/two-critical Bloodleech input sequence.");
        }
        private static uint CampPoisonDwarfSeed()
        {
            for(uint seed=1;seed<1000000;seed++){
                var hit=PlaytestDice.RollD20(seed);if(hit.Natural<15||hit.Natural==20)continue;uint r=hit.NextRandomState;CampSmiteDice(ref r,6,1);
                var a=PlaytestDice.RollD20(r);var b=PlaytestDice.RollD20(a.NextRandomState);
                if(a.Natural<=7&&b.Natural>=15)return seed;
            }throw new InvalidOperationException("No bounded actual dwarf-advantage save input.");
        }
        private static void AddCampfirePoisonRecipeCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_poison_genuine_venombite_critical_refresh_and_saves",()=>{
                uint seed=CampPoisonCriticalSeed(refresh:true);var s=CampPoisonEnemyReady(seed);string thief=CampfireSourceRosterContent.Thief,enemy=CampfireSourceScenario.Enemies[1];
                CampPoisonCommit(s,CampPoisonCoat(s));CampPoisonCommit(s,CampPoisonAttack(s,enemy));var first=s.Capture();var original=first.SourcePoison.Applications.Single();
                Require(first.MeleeAttacks.Single().Attack.Critical&&first.SourcePoison.Saves.Single().VenombiteModifier==0
                    &&original.CriticalComponentId!=""&&original.CriticalExpiresAt==first.WorldSchedule.Start(48006)&&CampPoisoned(first,enemy),
                    "Creating critical poison penalized its own save or lost the separate next-save rider.");
                CampHealingAdvance(s,enemy,beneficiarySelection:CampPoisonBeneficiaries());CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3));
                var move=TestOnlyClubAttackPolicy.PendingMove(s.Capture());Require(move!=null&&move.Reactors[move.ResponseIndex]==thief,"Actual coated Thief departure omitted its lawful OA.");
                var checkpoint=Bytes(s);var response=CampPoisonAttack(s,enemy,true,move.Id);
                var restored=new Simulation(CampfireSourceScenario.CreatePoisonPolicy(seed),new SnapshotCodec().Decode(checkpoint),ExecutionProfile.Laboratory);
                CampPoisonCommit(s,response);CampPoisonCommit(restored,response);var after=s.Capture();var save=after.SourcePoison.Saves.Last();var refresh=after.SourcePoison.Applications.Last();
                Require(after.MeleeAttacks.Last().Opportunity&&!after.MeleeAttacks.Last().Attack.Critical&&save.First==13&&save.Selected==13
                    &&save.ConstitutionModifier==1&&save.VenombiteModifier==-1&&save.Modifier==0&&!save.Success&&!save.RawDisadvantage
                    &&after.SourcePoison.Consumptions.Single().ApplicationId==original.Id&&after.SourcePoison.Consumptions.Single().Component==SourcePoisonComponentKind.Critical
                    &&refresh.CriticalComponentId==""&&refresh.NextTargetTurn==48015&&refresh.NormalExpiresAt==after.WorldSchedule.Start(48016)
                    &&ConditionHistory.Restore(after.Conditions.Single(x=>x.Target==enemy)).Ledger.Applications.Count(x=>x.Application.Kind==ConditionKind.Poisoned&&x.Present(new EffectClockMarker(after.RuleClock)))==1,
                    "Actual next-save consumption/normal refresh stacked poison, rearmed critical use or used current target End.");
                var answered=Bytes(s);Require(answered.SequenceEqual(Bytes(restored))&&s.Execute(CampfireSourceScenario.PlayerAuthority(),response).Outcome==Outcome.Duplicate
                    &&answered.SequenceEqual(Bytes(s)),"Pending OA restore/retry repeated a poison attempt, save or penalty consumption.");
                CampHealingAdvance(s,CampfireSourceScenario.Enemies[2],beneficiarySelection:CampPoisonBeneficiaries());Require(CampPoisoned(s.Capture(),enemy),"Normal OA refresh was shortened to the original/current End.");
                CampHealingAdvance(s,enemy,beneficiarySelection:CampPoisonBeneficiaries());CampHealingCommit(s,Tac(s,CommandKind.EndRegularTurn));
                Require(!CampPoisoned(s.Capture(),enemy)&&s.Capture().RuleClock==refresh.NormalExpiresAt,"Refreshed actual poison exceeded its next-future End.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-critical-refresh-expired.ddsave"),s.Capture());
                var dwarf=CampPoisonPrepared(CampPoisonDwarfSeed());CampHealingBegin(dwarf,beneficiaries:CampSmiteBeneficiaries());
                CampHealingAdvance(dwarf,thief,beneficiarySelection:CampSmiteBeneficiaries());CampPoisonCommit(dwarf,CampPoisonCoat(dwarf));
                string soldier=CampfireSourceRosterContent.Soldier;CampPoisonCommit(dwarf,CampPoisonAttack(dwarf,soldier));var qualified=dwarf.Capture().SourcePoison.Saves.Single();
                Require(qualified.RawAdvantage&&!qualified.RawDisadvantage&&qualified.Second>qualified.First&&qualified.Selected==qualified.Second
                    &&qualified.ConstitutionModifier==3&&qualified.ProficiencyBonus==2&&qualified.Aura.Bonus==1&&qualified.Modifier==6&&qualified.Success
                    &&dwarf.Capture().SourcePoison.Applications.Count==0&&!CampPoisoned(dwarf.Capture(),soldier)&&dwarf.Capture().Lives.Single(x=>x.ActorId==soldier).Hp<40,
                    "Actual dwarf advantage, CON proficiency/Faith or successful-save weapon-damage separation was lost.");
                // A separate actual poisoned-recipient attack proves attack disadvantage; no general ability-check command is invented.
                var impaired=CampPoisonCleric(CampPoisonClericSeed());string cleric=CampfireSourceRosterContent.Cleric;
                CampHealingAdvance(impaired,cleric,beneficiarySelection:CampSmiteBeneficiaries());CampHealingCommit(impaired,CampMeleeHandle(impaired,cleric,cleric+".mace.1",HandlingKind.Retrieve));
                CampHealingCommit(impaired,CampMeleeAttack(impaired,cleric,thief,cleric+".mace.1"));var roll=impaired.Capture().MeleeAttacks.Last().Attack;
                Require(roll.Second>0&&roll.Selected==Math.Min(roll.First,roll.Second)&&CampPoisoned(impaired.Capture(),cleric),"Native Poisoned failed to disadvantage the actual recipient's attack.");
            });
            cases.Add("campfire_poison_genuine_bloodleech_ticks_critical_healing_and_refresh",()=>{
                uint seed=CampPoisonBloodleechSeed();var s=CampPoisonEnemyReady(seed);string thief=CampfireSourceRosterContent.Thief,enemy=CampfireSourceScenario.Enemies[1];
                CampHealingAdvance(s,enemy,beneficiarySelection:CampPoisonBeneficiaries());CampHealingCommit(s,CampMeleeAttack(s,enemy,thief));
                Require(s.Capture().Lives.Single(x=>x.ActorId==thief).Hp==30,"Bloodleech recovery setup did not earn actual5 damage.");
                CampHealingAdvance(s,thief,beneficiarySelection:CampPoisonBeneficiaries());CampPoisonCommit(s,CampPoisonCoat(s,"poison.bloodleech"));CampPoisonCommit(s,CampPoisonAttack(s,enemy));
                var applied=s.Capture();var heal=applied.SourcePoison.CriticalHealing.Single();var rider=applied.PeriodicRiders.Single();
                Require(applied.MeleeAttacks.Last().Attack.Critical&&!applied.SourcePoison.Saves.Single().Success&&heal.Natural>=1&&heal.Natural<=4
                    &&heal.ActualGain==heal.Natural&&heal.HpBefore==30&&applied.MercyHealing.Single().ProducerKind==SourceHealingProducerKind.Bloodleech
                    &&applied.MercyHealing.Single().ActualGain==1&&rider.ProfileId=="thief.bloodleech.bleed"&&rider.FamilyId=="family.bleeding"
                    &&rider.DamageType=="piercing"&&rider.RemainingTicks==2&&!CampPoisoned(applied,enemy),
                    "Actual critical Bloodleech lost nonmagical recovery, independent Mercy, source physical type or separate Bleed identity.");
                var checkpoint=Bytes(s);var normal=new Simulation(CampfireSourceScenario.CreatePoisonPolicy(seed),new SnapshotCodec().Decode(checkpoint),ExecutionProfile.Laboratory);
                CampHealingAdvance(normal,enemy,beneficiarySelection:CampPoisonBeneficiaries());CampHealingAdvance(normal,enemy,true,beneficiarySelection:CampPoisonBeneficiaries());
                var ticks=normal.Capture().PeriodicRiderEvents.Where(x=>x.RiderId==rider.Id&&x.Kind==PeriodicRiderEventKind.Tick).ToArray();
                Require(ticks.Length==2&&ticks.All(x=>x.Die>=1&&x.Die<=4&&x.WordsConsumed>0)&&normal.Capture().SourcePoison.Ticks.Count==2
                    &&!normal.Capture().PeriodicRiders.Single().Present&&normal.Capture().Lives.Single(x=>x.ActorId==enemy).Hp==applied.Lives.Single(x=>x.ActorId==enemy).Hp-ticks.Sum(x=>x.Amount),
                    "Bloodleech did not roll and consume exactly its next two real target-Start ticks.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-bloodleech-two-starts.ddsave"),normal.Capture());
                CampHealingAdvance(s,enemy,beneficiarySelection:CampPoisonBeneficiaries());CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3));
                var move=TestOnlyClubAttackPolicy.PendingMove(s.Capture());CampPoisonCommit(s,CampPoisonAttack(s,enemy,true,move.Id));
                Require(s.Capture().MeleeAttacks.Last().Attack.Critical&&!s.Capture().SourcePoison.Saves.Last().Success
                    &&s.Capture().SourcePoison.CriticalHealing.Count==1&&s.Capture().SourcePoison.CriticalHealing.Single().Id==heal.Id
                    &&s.Capture().MercyHealing.Length==1&&s.Capture().PeriodicRiders.Length==1&&s.Capture().PeriodicRiders.Single().RemainingTicks==2,
                    "Second actual critical with the same dose rerolled recovery, copied Mercy or stacked Bleed.");
                CampHealingAdvance(s,enemy,true,beneficiarySelection:CampPoisonBeneficiaries());CampHealingAdvance(s,enemy,true,beneficiarySelection:CampPoisonBeneficiaries());
                Require(s.Capture().SourcePoison.Ticks.Count==3&&!s.Capture().PeriodicRiders.Single().Present,
                    "Actual refresh did not preserve its already resolved tick and two renewed future starts.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-bloodleech-critical-once-per-dose.ddsave"),s.Capture());
            });
            cases.Add("campfire_poison_genuine_crippler_attack_speed_and_failed_save_gate",()=>{
                string enemy=CampfireSourceScenario.Enemies[1],thief=CampfireSourceRosterContent.Thief;
                foreach(bool success in new[]{false,true}){
                    var s=CampPoisonEnemyReady(CampPoisonCriticalSeed(success));CampPoisonCommit(s,CampPoisonCoat(s,"poison.crippler"));CampPoisonCommit(s,CampPoisonAttack(s,enemy));
                    Require(s.Capture().MeleeAttacks.Single().Attack.Critical&&s.Capture().SourcePoison.Saves.Single().Success==success
                        &&s.Capture().Lives.Single(x=>x.ActorId==enemy).Hp<68&&!CampPoisoned(s.Capture(),enemy),
                        "Critical recipe route lost weapon damage or silently substituted Poisoned.");
                    CampHealingAdvance(s,enemy,beneficiarySelection:CampPoisonBeneficiaries());long speed=TestOnlyClubAttackPolicy.WalkingSpeed(s.Capture(),enemy);
                    Require(speed==(success?35:17)&&s.Capture().SourcePoison.Applications.Count==(success?0:1),"Failed-save critical half Speed was omitted or applied on a successful save.");
                    CampHealingCommit(s,CampMeleeAttack(s,enemy,thief));var attack=s.Capture().MeleeAttacks.Last();
                    Require(attack.Attack.Modifier==(success?5:4)&&s.Capture().SourcePoison.Consumptions.Count==(success?0:1)
                        &&(success||s.Capture().SourcePoison.Consumptions.Single().Component==SourcePoisonComponentKind.Normal)
                        &&TestOnlyClubAttackPolicy.WalkingSpeed(s.Capture(),enemy)==speed,
                        "Crippler's next-attack consumption erased independent Speed or applied more than the printed penalty.");
                    CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:1));CampHealingCommit(s,Tac(s,CommandKind.EndRegularTurn));
                    Require(TestOnlyClubAttackPolicy.WalkingSpeed(s.Capture(),enemy)==35,"Crippler critical Speed persisted beyond its actual target End.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-poison-crippler-"+(success?"saved":"failed")+".ddsave"),s.Capture());
                }
            });
        }
    }
}
#endif
