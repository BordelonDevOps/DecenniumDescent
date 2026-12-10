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
        private static void CampTechCommit(Simulation s,Command c,List<Command> commands=null)
        {
            var authority=CampPoisonAuthority(c);var before=Bytes(s);var q=s.QueryCommand(authority,c);
            var a=s.AssessCommandFactsV1(authority,c,s.Capture().Revision);
            Require(q.Supported&&q.Admissible&&a.Admissible&&before.SequenceEqual(Bytes(s)),
                "Source technique read rejected/mutated "+c.Kind+": "+q.Code+" / "+a.Constraint?.NativeCode);
            if(c.Kind==CommandKind.WarningShot||c.Kind==CommandKind.CoveringFire)
                Require(q.Costs.Count==2&&q.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)
                    &&q.Costs.Any(x=>x.Kind=="ammunition"&&x.Amount==1&&x.ResourceId==s.Capture().RepeatingCrossbows.Single().LoadedBoltLots[0]),
                    "Technique did not disclose its actual Action and loaded projectile.");
            var result=s.Execute(authority,c);Require(result.Outcome==Outcome.Committed,"Source technique "+c.Kind+" rejected: "+result.Code);commands?.Add(c);
        }
        private static void CampTechAdvance(Simulation s,string actor,bool next=false,List<Command> commands=null,bool aggressive=false)
        {
            int count=0;
            while(next||s.Capture().Encounter.CurrentActor!=actor){
                CampHealingReady(s,commands,Array.Empty<string>());CampTechCommit(s,Tac(s,CommandKind.EndRegularTurn),commands);
                next=false;Require(++count<=10,"Technique route exceeded one real ten-actor cycle.");
            }
            if(aggressive&&!s.Capture().Stances.Any(x=>x.ActorId==actor&&x.TurnOrdinal==s.Capture().Encounter.TurnOrdinal))
                CampTechCommit(s,Tac(s,CommandKind.SelectCombatStance,stance:(int)CombatStance.Aggressive),commands);
            CampHealingReady(s,commands,Array.Empty<string>());
        }
        private static Simulation CampTechLoaded(uint seed,List<Command> commands=null,int bolts=5,Action<Simulation> afterDoff=null,bool aggressive=false)
        {
            var s=World(CampfireSourceScenario.CreateTechniquesPolicy(seed));string soldier=CampfireSourceRosterContent.Soldier;
            CampTechCommit(s,CampPoisonBegin(s),commands);CampTechCommit(s,CampPoisonClock(s,1000),commands);CampTechCommit(s,CampPoisonClock(s,27800),commands);
            Require(s.Capture().WorldSchedule.ProcessedSlot==48000&&s.Capture().SourcePoison.Doses.Count==3,"Technique setup invented preparation/calendar.");
            CampHealingBegin(s,commands,Array.Empty<string>());CampTechAdvance(s,soldier,commands:commands);
            string shield=s.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="armor-and-shields.shield").Id;
            CampTechCommit(s,Portable(s,CommandKind.DoffPortableShield,shield,actor:soldier),commands);
            CampTechCommit(s,Portable(s,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Drop,actor:soldier),commands);
            afterDoff?.Invoke(s);CampTechAdvance(s,soldier,true,commands);
            CampTechCommit(s,CampSourceRanged(s,CommandKind.ReloadRepeatingCrossbow,amount:bolts),commands);
            CampTechAdvance(s,soldier,true,commands,aggressive);
            var v=s.Capture();Require(v.WireSchemaVersion==127&&v.RepeatingCrossbows.Single().LoadedBoltLots.Count==bolts
                &&v.AmmunitionLots.Single().AvailableQuantity==30-bolts&&!v.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,
                "Technique setup lost explicit source127, paid loading or finite original Standard stock.");return s;
        }
        private static void AddCampfireTechniquesCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireTechniquesContinuationCases(cases,directory);AddCampfireTechniquesIntegrityCases(cases,directory);AddCampfireTechniquesMechanicalCases(cases,directory);
            cases.Add("campfire_techniques_actual_damage_payment_hit_critical_and_miss",()=>{
                foreach(var kind in new[]{CommandKind.CoveringFire,CommandKind.WarningShot})foreach(int natural in new[]{1,18,20}){
                    var s=CampTechLoaded(SeedForNatural(natural),aggressive:true);string soldier=CampfireSourceRosterContent.Soldier;
                    var before=s.Capture();var c=CampSourceRanged(s,kind,CampfireSourceScenario.Enemies[0]);CampTechCommit(s,c);var v=s.Capture();
                    var shot=v.RangedAttacks.Single();var runtime=v.CharacterFeatureRuntime.Single(x=>x.ActorId==soldier);
                    Require(shot.Attack.Selected==natural&&v.RepeatingCrossbows.Single().LoadedBoltLots.Count==4&&v.AmmunitionLots.Single().AvailableQuantity==25
                        &&v.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent&&v.BonusActions.Single(x=>x.ActorId==soldier).Available
                        &&runtime.CoveringFireRechargeRemaining==(kind==CommandKind.CoveringFire?2:0)
                        &&runtime.WarningShotRechargeRemaining==(kind==CommandKind.WarningShot?2:0),"Legal technique lost actual payment or separate Recharge2.");
                    if(natural==1)Require(!shot.Attack.Hit&&shot.Damage.Dice.Count==0&&shot.Damage.DiceWords==0&&v.SoldierTacticalEffects.Length==0,
                        "A paid natural-one miss rolled damage or applied a hit rider.");
                    else {
                        int flat=kind==CommandKind.WarningShot?2:7;var amendment=shot.Damage.Amendment;
                        Require(shot.Attack.Hit&&shot.Attack.Critical==(natural==20)&&shot.Damage.Dice.Count==(natural==20?2:1)
                            &&shot.Damage.Dice.All(x=>x>=1&&x<=10)&&shot.Damage.FlatModifier==flat&&shot.Damage.Total==shot.Damage.Dice.Sum()+flat
                            &&amendment.BaseDieSides==10&&amendment.DexterityModifier==(kind==CommandKind.WarningShot?0:3)
                            &&amendment.AmmunitionModifier==2&&amendment.OtherModifier==(kind==CommandKind.WarningShot?0:2)
                            &&amendment.ConcealmentBonus==0&&v.SoldierTacticalEffects.Single().OriginAttackId==shot.Id,
                            "Source technique changed d10, doubled flats, granted Warning DEX/Aggressive, omitted Standard+2 or borrowed Sniper concealment.");
                    }
                    var paid=Bytes(s);Require(s.Execute(CampfireSourceScenario.PlayerAuthority(),c).Outcome==Outcome.Duplicate&&paid.SequenceEqual(Bytes(s)),"Exact technique retry paid or rolled twice.");
                    Require(before.RepeatingCrossbows.Single().LoadedBoltLots.Count-v.RepeatingCrossbows.Single().LoadedBoltLots.Count==1,"Technique consumed more than one projectile.");
                }
            });
            cases.Add("campfire_techniques_independent_recharge_and_exact_effect_expiry",()=>{
                string soldier=CampfireSourceRosterContent.Soldier,target=CampfireSourceScenario.Enemies[0];
                var s=CampTechLoaded(CampTechTwoHitSeed());CampTechCommit(s,CampSourceRanged(s,CommandKind.CoveringFire,target));
                var active=s.Capture().SoldierTacticalEffects.Single();var saved=Bytes(s);
                s=new Simulation(CampfireSourceScenario.CreateTechniquesPolicy(CampTechTwoHitSeed()),new SnapshotCodec().Decode(saved),ExecutionProfile.Laboratory);
                Require(saved.SequenceEqual(Bytes(s))&&active.ExpiryActorId==soldier&&active.ExpiryPhase==SoldierTacticalEffectPhase.Start,"Active Covering/recharge did not restore exactly.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-techniques-active-covering.ddsave"),s.Capture());
                CampTechAdvance(s,soldier,true);var first=s.Capture().CharacterFeatureRuntime.Single(x=>x.ActorId==soldier);
                Require(s.Capture().SoldierTacticalEffects.Single().Status==SoldierTacticalEffectStatus.Expired&&first.CoveringFireRechargeRemaining==1&&first.WarningShotRechargeRemaining==0,
                    "Covering did not expire at next owner Start or its independent recharge did not tick once.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampSourceRanged(s,CommandKind.CoveringFire,target));
                CampTechCommit(s,CampSourceRanged(s,CommandKind.WarningShot,target));var warning=s.Capture().SoldierTacticalEffects.Last();
                CampTechAdvance(s,target);Require(s.Capture().SoldierTacticalEffects.Single(x=>x.Id==warning.Id).Status==SoldierTacticalEffectStatus.Active,
                    "Warning expired at target Start rather than future End.");
                CampTechCommit(s,Tac(s,CommandKind.EndRegularTurn));CampHealingReady(s,beneficiaries:Array.Empty<string>());
                Require(s.Capture().SoldierTacticalEffects.Single(x=>x.Id==warning.Id).Status==SoldierTacticalEffectStatus.Expired,"Warning survived its exact future target End.");
                CampTechAdvance(s,soldier);var second=s.Capture().CharacterFeatureRuntime.Single(x=>x.ActorId==soldier);
                Require(second.CoveringFireRechargeRemaining==0&&second.WarningShotRechargeRemaining==1,"Separate recharge cursors were merged/reset.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampSourceRanged(s,CommandKind.WarningShot,target));
                CampTechAdvance(s,soldier,true);Require(s.Capture().CharacterFeatureRuntime.Single(x=>x.ActorId==soldier).WarningShotRechargeRemaining==0,"Warning Recharge2 failed its second owner Start.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-techniques-expired-recharged.ddsave"),s.Capture());
            });
        }
        private static uint CampTechTwoHitSeed()
        {
            for(uint seed=1;seed<1000000;seed++){
                var first=PlaytestDice.RollD20(seed);if(first.Natural<15||first.Natural==20)continue;
                var damage=DiceStream.Draw(first.NextRandomState,10);var second=PlaytestDice.RollD20(damage.NextState);
                if(second.Natural>=15&&second.Natural<20)return seed;
            }throw new InvalidOperationException("No bounded two-technique-hit seed.");
        }
    }
}
#endif
