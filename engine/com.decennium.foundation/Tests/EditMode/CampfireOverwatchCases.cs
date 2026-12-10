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
        private static string[] CampOwBeneficiaries()=>new[]{CampfireSourceRosterContent.Paladin,CampfireSourceRosterContent.Cleric};
        private static void CampOwDeclineOas(Simulation s,List<Command> commands=null)
        {
            while(TestOnlyClubAttackPolicy.PendingMove(s.Capture())!=null){
                var move=TestOnlyClubAttackPolicy.PendingMove(s.Capture());
                CampOwCommit(s,Tac(s,CommandKind.RespondOpportunityAttack,move.Id,actor:move.Reactors[move.ResponseIndex],choice:false),commands);
            }
        }
        private static Command CampOwDesignation(Simulation s,int x=2,int y=2)
        {
            var v=s.Capture();return new Command("camp.ow.designate."+(v.Revision+1),CampfireSourceRosterContent.Soldier,v.Revision,
                CommandKind.DesignateOverwatch,v.Encounter.CurrentTurnId,x:x,y:y);
        }
        private static void CampOwCommit(Simulation s,Command c,List<Command> commands=null)
        {
            var authority=CampPoisonAuthority(c);var bytes=Bytes(s);var query=s.QueryCommand(authority,c);
            var assessment=s.AssessCommandFactsV1(authority,c,s.Capture().Revision);
            Require(query.Supported&&query.Admissible&&assessment.Admissible&&bytes.SequenceEqual(Bytes(s)),
                "Source Overwatch read rejected/mutated "+c.Kind+": "+query.Code+" / "+assessment.Constraint?.NativeCode);
            if(c.Kind==CommandKind.DesignateOverwatch)Require(query.Costs.Count==1&&query.Costs.Single().Kind=="bonus-action"&&query.Costs.Single().Amount==1,"Designation cost is not the actual Bonus Action.");
            if(c.Kind==CommandKind.RespondOverwatch)Require(c.Combat.Choice
                ?query.Costs.Count==2&&query.Costs.Any(x=>x.Kind=="reaction"&&x.Amount==1)
                    &&query.Costs.Any(x=>x.Kind=="ammunition"&&x.ResourceId==s.Capture().RepeatingCrossbows.Single().LoadedBoltLots[0]&&x.Amount==1)
                :query.Costs.Count==0,"Overwatch response advertised an invented Action or omitted actual payment.");
            if(c.Kind==CommandKind.ResolveOverwatchRider)Require(query.Costs.Count==0,"Rider choice charged a second Action/Reaction.");
            var result=s.Execute(authority,c);Require(result.Outcome==Outcome.Committed,"Source Overwatch "+c.Kind+" rejected: "+result.Code);
            commands?.Add(c);
        }
        private static Simulation CampOwPrepared(uint seed,List<Command> commands=null)
        {
            var s=World(CampfireSourceScenario.CreateOverwatchPolicy(seed));
            CampOwCommit(s,CampPoisonBegin(s),commands);CampOwCommit(s,CampPoisonClock(s,1000),commands);
            CampOwCommit(s,CampPoisonClock(s,27800),commands);
            Require(s.Capture().RuleClock==new RuleTime(28800)&&s.Capture().WorldSchedule.ProcessedSlot==48000
                &&s.Capture().SourcePoison.Doses.Count==3,"Overwatch setup fabricated preparation, dose stock or the shared calendar.");
            CampHealingBegin(s,commands,CampOwBeneficiaries());return s;
        }
        private static Simulation CampOwLoaded(uint seed,List<Command> commands=null,int bolts=5,Action<Simulation> afterDoff=null)
        {
            var s=CampOwPrepared(seed,commands);string soldier=CampfireSourceRosterContent.Soldier;
            CampHealingAdvance(s,soldier,commands:commands,beneficiarySelection:CampOwBeneficiaries());
            string shield=s.Capture().PortableEquipment.Single(x=>x.OwnerId==soldier&&x.ProfileId=="armor-and-shields.shield").Id;
            CampOwCommit(s,Portable(s,CommandKind.DoffPortableShield,shield,actor:soldier),commands);
            CampOwCommit(s,Portable(s,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Drop,actor:soldier),commands);
            afterDoff?.Invoke(s);
            CampHealingAdvance(s,soldier,true,commands,CampOwBeneficiaries());
            CampOwCommit(s,CampSourceRanged(s,CommandKind.ReloadRepeatingCrossbow,amount:bolts),commands);
            var v=s.Capture();Require(v.WireSchemaVersion==126&&v.RepeatingCrossbows.Single().LoadedBoltLots.Count==bolts
                &&v.AmmunitionLots.Single().AvailableQuantity==30-bolts&&v.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,
                "Actual source Overwatch reload lost wire126, finite Standard stock or its paid Action.");return s;
        }
        private static void CampOwTrigger(Simulation s,int enemy,int x,int y,List<Command> commands=null)
        {
            string target=CampfireSourceScenario.Enemies[enemy];
            CampHealingAdvance(s,target,commands:commands,beneficiarySelection:CampOwBeneficiaries());
            CampOwCommit(s,Tac(s,CommandKind.TacticalStep,x:x,y:y),commands);
            Require(s.Capture().OverwatchOffers.Any(o=>o.Status==OverwatchOfferStatus.Pending&&o.OwnerId==CampfireSourceRosterContent.Soldier&&o.TargetId==target),
                "Actual completed enemy movement did not create its source-owned Overwatch offer.");
        }
        private static uint CampOwTwoHitSeed()
        {
            for(uint seed=1;seed<1000000;seed++){
                var first=PlaytestDice.RollD20(seed);if(first.Natural<15||first.Natural==20)continue;
                var die=DiceStream.Draw(first.NextRandomState,8);var second=PlaytestDice.RollD20(die.NextState);
                if(second.Natural>=15&&second.Natural<20)return seed;
            }throw new InvalidOperationException("No bounded two-source-Overwatch-hit input.");
        }
        private static void CampOwReplay(uint seed,byte[] initial,List<Command> commands,int checkpointCount,byte[] checkpoint,byte[] expected,string directory)
        {
            var codec=new SnapshotCodec();
            for(int mode=0;mode<5;mode++){
                var s=mode==0?World(CampfireSourceScenario.CreateOverwatchPolicy(seed)):
                    new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                foreach(var c in commands.Skip(mode==2?checkpointCount:0)){
                    var authority=CampPoisonAuthority(c);var result=s.Execute(authority,c);
                    Require(result.Outcome==Outcome.Committed,"Overwatch complete mode "+mode+" rejected "+c.Kind+": "+result.Code);
                    if(mode==3){var before=Bytes(s);Require(s.Execute(authority,c).Outcome==Outcome.Duplicate&&before.SequenceEqual(Bytes(s)),"Overwatch exact retry repeated a consequence.");}
                    if(mode==4)s=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),codec.Decode(Bytes(s)),ExecutionProfile.Laboratory);
                }
                Require(expected.SequenceEqual(Bytes(s)),"Complete source Overwatch mode "+mode+" diverged.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-path-"+mode+".ddsave"),s.Capture());
            }
            File.WriteAllLines(Path.Combine(directory,"campfire-overwatch-five-paths.txt"),new[]{
                "Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.",
                "Fresh; restored zero-dose genesis; restored actual pending enemy response; exact retry each command; restore each command.",
                "Real eight-hour preparation, paid shield handling/reload, two distinct source enemies, real movement and response/rider choices, expiry and continuation."});
        }
        private static void AddCampfireOverwatchCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireOverwatchContinuationCases(cases,directory);AddCampfireOverwatchEffectsCases(cases,directory);
            AddCampfireOverwatchIntegrityCases(cases,directory);AddCampfireOverwatchLifeCases(cases,directory);
            cases.Add("campfire_overwatch_paid_hit_critical_miss_decline_and_expiry",()=>{
                foreach(int natural in new[]{1,18,20})foreach(bool accept in new[]{false,true}){
                    var s=CampOwLoaded(SeedForNatural(natural));string soldier=CampfireSourceRosterContent.Soldier;
                    CampOwCommit(s,CampOwDesignation(s));var zone=s.Capture().OverwatchDesignations.Single(x=>x.Status==OverwatchDesignationStatus.Active);
                    Require(!s.Capture().BonusActions.Single(x=>x.ActorId==soldier).Available,"Actual designation did not spend its Bonus Action.");
                    CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampOwDesignation(s));
                    CampOwTrigger(s,0,3,3);var before=s.Capture();CampOwCommit(s,OverwatchResponse(s,accept));var after=s.Capture();
                    Require(after.RepeatingCrossbows.Single().LoadedBoltLots.Count==(accept?4:5)
                        &&after.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable==!accept
                        &&after.TacticalActors.Single(x=>x.ActorId==soldier).ReactionAvailable==!accept,
                        "Source Overwatch lost exact shared Reaction/loaded Standard payment or refunded a miss.");
                    if(accept){
                        var shot=after.RangedAttacks.Single();Require(shot.AttackerId==soldier&&shot.TargetId==CampfireSourceScenario.Enemies[0]
                            &&shot.WeaponId==CampfireSourceRosterContent.SoldierWeaponId&&shot.Attack.Selected==natural&&shot.Attack.Hit==(natural!=1),
                            "Source shot retained fixture identities or changed its actual attack roll.");
                        if(shot.Attack.Hit){Require(shot.Damage.Dice.Count==(natural==20?2:1)&&shot.Damage.Dice.All(x=>x>=1&&x<=8)
                            &&shot.Damage.Amendment.AttackKind=="overwatch"&&shot.Damage.Amendment.BaseDieSides==8
                            &&shot.Damage.Amendment.DexterityModifier==3&&shot.Damage.Amendment.AmmunitionModifier==2
                            &&shot.Damage.Amendment.OtherModifier==0&&!shot.Damage.Amendment.Concealed,
                            "Overwatch damage substituted ordinary d10/Sniper d12, doubled flats or omitted actual Standard+2.");
                            CampOwCommit(s,OverwatchRiderCommand(s,OverwatchRider.Snare));
                        } else Require(after.OverwatchRiderChoices.Length==0,"Miss opened a hit rider choice.");
                    } else Require(after.RandomState==before.RandomState&&after.RangedAttacks.Length==0
                        &&after.OverwatchIntervals.OrderByDescending(x=>x.LastRegularStart).First().ShotStatus==OverwatchShotStatus.Forfeited,
                        "Base decline rerolled or retained an unselected upgraded wait entitlement.");
                    CampHealingAdvance(s,CampfireSourceScenario.Enemies[1],beneficiarySelection:CampOwBeneficiaries());
                    CampOwCommit(s,Tac(s,CommandKind.TacticalStep,x:4,y:2));
                    Require(!s.Capture().OverwatchOffers.Any(x=>x.Status==OverwatchOfferStatus.Pending),"Spent/forfeited interval offered a second shot.");
                    CampHealingAdvance(s,soldier,beneficiarySelection:CampOwBeneficiaries());
                    Require(!s.Capture().OverwatchDesignations.Any(x=>x.Id==zone.Id&&x.Status==OverwatchDesignationStatus.Active)
                        &&s.Capture().WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable
                        &&s.Capture().BonusActions.Single(x=>x.ActorId==soldier).Available,
                        "Actual next Soldier Start did not expire the zone and refresh its legitimate budgets.");
                }
            });
        }
    }
}
#endif
