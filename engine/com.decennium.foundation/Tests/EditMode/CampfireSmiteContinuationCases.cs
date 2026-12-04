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
        private sealed class CampSmiteKnockoutInputs {internal uint Seed;internal int[] WeaponDamage;internal int Radiant;}
        private static CampSmiteKnockoutInputs CampSmiteKnockoutSeed()
        {
            for(uint seed=1;seed<1000000;seed++){
                uint r=seed;int hp=68;var amounts=new List<int>();
                for(int i=0;i<9;i++){
                    var hit=PlaytestDice.RollD20(r);if(hit.Natural<15||hit.Natural==20)break;r=hit.NextRandomState;
                    int weapon=CampSmiteDice(ref r,8,1)+4;if(weapon>=hp)break;amounts.Add(weapon);
                    if(hp-weapon>=6&&hp-weapon<=16){uint paid=r;int radiant=CampSmiteDice(ref paid,8,2);
                        if(radiant>=hp-weapon&&PlaytestDice.RollD20(paid).Natural>=15)
                            return new CampSmiteKnockoutInputs{Seed=seed,WeaponDamage=amounts.ToArray(),Radiant=radiant};}
                    hp-=weapon;
                }
            }throw new InvalidOperationException("No bounded real weapon-then-radiant knockout input sequence.");
        }
        private static void AddCampfireSmiteContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_smite_genuine_multi_recipient_budget_mercy_caps_and_five_paths",()=>{
                uint seed=CampSmiteInjurySeed();var policy=CampfireSourceScenario.CreateSmitePolicy(seed);var codec=new SnapshotCodec();
                var initial=Bytes(World(policy));var commands=new List<Command>();var s=CampSmiteInjured(seed,commands);
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric,soldier=CampfireSourceRosterContent.Soldier,enemy=CampfireSourceScenario.Enemies[5];
                Require(s.Capture().Lives.Single(x=>x.ActorId==paladin).Hp==36,"Real source injury did not establish the planned later positive cap.");
                CampSmiteCommit(s,CampMeleeAttack(s,paladin,enemy,paladin+".longsword.1"),commands);
                var checkpoint=Bytes(s);int checkpointCount=commands.Count;var offer=s.Capture().SourceSmite.PendingHit;
                Require(offer!=null&&offer.TargetBefore.Hp==68&&!offer.Attack.Critical,"Main route lost genuine pending normal hit.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-smite-pending-hit.ddsave"),s.Capture());
                CampSmiteCommit(s,CampSmiteElection(s,2),commands);var paid=s.Capture();var damage=paid.MeleeAttacks.Last().Damage.Smite;
                Require(damage.HealingBudget==3&&damage.Settled&&paid.ResonancePools.Single(x=>x.ActorId==paladin).Current==2,
                    "Normal paid attack did not expose its actual settled total budget3.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-smite-pending-allocation.ddsave"),paid);
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampSmiteAllocation(s,new[]{new SmiteHealingAllocation(CampfireSourceRosterContent.Thief,3)}));
                CampSmiteCommit(s,CampSmiteAllocation(s,CampSmiteBeneficiaries().Select(x=>new SmiteHealingAllocation(x,1))),commands);
                var healed=s.Capture();var primary=healed.SourceSmite.Healing.Single();
                Require(primary.Choice.TotalAllocated==3&&primary.Recipients.Count==3&&primary.Recipients.Single(x=>x.TargetId==soldier).ActualGain==0
                    &&primary.Recipients.Where(x=>x.TargetId!=soldier).All(x=>x.ActualGain==1)
                    &&healed.MercyHealing.Length==2&&healed.MercyHealing.All(x=>x.ProducerKind==SourceHealingProducerKind.MercifulSmite&&x.ProducerCommandId==primary.CommandId&&x.ActualGain==1)
                    &&healed.Lives.Single(x=>x.ActorId==paladin).Hp==38,"Total healing budget became per-recipient3, redistributed a cap or recursively copied recovery.");
                CampHealingAdvance(s,cleric,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingCommit(s,CampHealingRite(s,cleric),commands);
                Require(s.Capture().HealingRites.Single().ActualGain>0&&s.Capture().MercyHealing.Length==2,
                    "Actual later Cleric Rite refreshed already consumed same-round Mercy.");
                CampHealingAdvance(s,paladin,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
                CampSmiteCommit(s,CampMeleeAttack(s,paladin,enemy,paladin+".longsword.1"),commands);
                Require(s.Capture().SourceSmite.PendingHit.Attack.Critical,"Actual continuation lost selected critical RNG input.");
                CampSmiteCommit(s,CampSmiteElection(s,2),commands);CampSmiteFinishAllocation(s,paladin,commands);
                var final=s.Capture();var capped=final.SourceSmite.Healing.Last();
                Require(final.ResonancePools.Single(x=>x.ActorId==paladin).Current==0&&final.ResonancePools.Single(x=>x.ActorId==cleric).Current==7
                    &&final.MeleeAttacks.Last().Damage.Smite.Dice.Count==4&&capped.Choice.TotalAllocated==3
                    &&capped.Recipients.Single().Potential==3&&capped.Recipients.Single().ActualGain==2
                    &&final.MercyHealing.Last().ActualGain==0&&final.MercyHealing.Last().AllowanceConsumed
                    &&final.Lives.Single(x=>x.ActorId==paladin).Hp==40,"Critical continuation lost finite RP, capped positive healing or consumed zero Mercy.");
                // Once resources are truly exhausted, the next actual hit settles normally without a paid offer.
                CampHealingAdvance(s,paladin,true,commands,CampSmiteBeneficiaries());
                CampSmiteCommit(s,CampMeleeAttack(s,paladin,enemy,paladin+".longsword.1"),commands);
                Require(s.Capture().SourceSmite.PendingHit==null&&s.Capture().SourceSmite.Elections.Count==2,"Unfunded actual attack invented another Smite offer/payment.");
                var expected=Bytes(s);
                for(int mode=0;mode<5;mode++){
                    var path=mode==0?World(CampfireSourceScenario.CreateSmitePolicy(seed)):
                        new Simulation(CampfireSourceScenario.CreateSmitePolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                    foreach(var c in commands.Skip(mode==2?checkpointCount:0)){
                        CampSourceCommit(path,c);
                        if(mode==3){var bytes=Bytes(path);Require(path.Execute(CampSourceAuthority(c.Actor),c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(path)),"Smite complete-path retry repeated an original hit, payment, healing or round.");}
                        if(mode==4)path=new Simulation(CampfireSourceScenario.CreateSmitePolicy(seed),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                    }
                    Require(expected.SequenceEqual(Bytes(path)),"Complete Smite mode "+mode+" diverged.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-smite-path-"+mode+".ddsave"),path.Capture());
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-smite-five-paths.txt"),new[]{
                    "Commands="+commands.Count+"; bytes="+expected.Length+"; five equal final saves.",
                    "Fresh; restored genesis; restored actual pending hit; exact retry each command; restore each command.",
                    "Two actual Heavy Blows, normal and critical paid melee, full total allocation including full-HP zero, actual same-round Cleric Rite, positive cap, finite RP exhaustion and continued attack. No fabricated injury, paid history or extra Action."});
            });
            cases.Add("campfire_smite_genuine_composite_knockout_preserves_pending_choice_and_dropped_hammer",()=>{
                var plan=CampSmiteKnockoutSeed();var policy=CampfireSourceScenario.CreateSmitePolicy(plan.Seed);var s=World(policy);var codec=new SnapshotCodec();
                string paladin=CampfireSourceRosterContent.Paladin,enemy=CampfireSourceScenario.Enemies[5],hammer=enemy+".warhammer";
                CampHealingBegin(s,beneficiaries:CampSmiteBeneficiaries());CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1));
                for(int i=0;i<plan.WeaponDamage.Length;i++){
                    if(i>0)CampHealingAdvance(s,paladin,true,beneficiarySelection:CampSmiteBeneficiaries());
                    bool last=i==plan.WeaponDamage.Length-1;
                    CampSmiteCommit(s,CampMeleeAttack(s,paladin,enemy,paladin+".longsword.1",knockout:last?AttackKnockoutMode.AskIfEligible:AttackKnockoutMode.OrdinaryOutcome));
                    var offer=s.Capture().SourceSmite.PendingHit;Require(offer!=null,"Genuine knockout setup hit did not offer decline/pay.");
                    if(last)Require(offer.TargetBefore.Hp>plan.WeaponDamage[i],"Final weapon alone crossed zero; composite test premise is false.");
                    CampSmiteCommit(s,CampSmiteElection(s,last?2:0));
                    Require(s.Capture().MeleeAttacks.Last().Damage.Provenance.RawDamage==plan.WeaponDamage[i],"Actual weapon setup diverged from bounded RNG inputs.");
                }
                var pendingState=s.Capture();var pending=pendingState.MeleeAttacks.Single(x=>x.Pending);var component=pending.Damage.Smite;
                Require(component!=null&&!component.Settled&&component.Dice.Sum()==plan.Radiant&&CampfireSmiteProfile.PendingAllocation(pendingState)==null
                    &&pendingState.Lives.Single(x=>x.ActorId==enemy).Hp>0&&pendingState.Lives.Single(x=>x.ActorId==enemy).HeldItems.Contains(hammer),
                    "Smite allocated before combined KO settlement or prematurely dropped the actual hammer.");
                var bytes=Bytes(s);new FileSaveStore().Save(Path.Combine(directory,"campfire-smite-pending-knockout.ddsave"),pendingState);
                foreach(bool stable in new[]{false,true}){
                    var live=new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory);var restored=new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory);
                    var choice=CampfireKnockoutChoice(live,paladin,pending.Id,stable,"camp.smite.knockout.answer");
                    CampSmiteCommit(live,choice);CampSmiteCommit(restored,choice);var after=live.Capture();var actual=after.MeleeAttacks.Single(x=>x.Id==pending.Id);
                    var life=after.Lives.Single(x=>x.ActorId==enemy);
                    Require(actual.Attack.SameAs(pending.Attack)&&actual.Damage.Provenance.SameAs(pending.Damage.Provenance)
                        &&actual.Damage.Smite.Dice.SequenceEqual(component.Dice)&&actual.Damage.Smite.Settled
                        &&actual.Damage.Smite.ActualRadiantDamage>0&&actual.Damage.Smite.HealingBudget==3
                        &&life.Hp==0&&life.Stable==stable&&life.Dead==!stable&&!life.HeldItems.Contains(hammer)
                        &&after.PortableEquipment.Single(x=>x.Id==hammer).Placement==PortablePlacement.Ground,
                        "Combined KO replay rerolled components or lost actual non-PC death/stability and hammer drop.");
                    var answered=Bytes(live);Require(answered.SequenceEqual(Bytes(restored))&&live.Execute(CampfireSourceScenario.PlayerAuthority(),choice).Outcome==Outcome.Duplicate
                        &&answered.SequenceEqual(Bytes(live)),"Restored KO response/retry changed combined settlement.");
                    CampSmiteFinishAllocation(live);CampSmiteFinishAllocation(restored);
                    Require(Bytes(live).SequenceEqual(Bytes(restored)),"Post-KO full allocation diverged across restoration.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-smite-knockout-"+(stable?"stable":"dead")+".ddsave"),live.Capture());
                }
            });
            cases.Add("campfire_smite_genuine_zero_budget_and_off_turn_opportunity_exclusion",()=>{
                var zero=CampSmiteAtHit(CampSmiteZeroSeed());CampSmiteCommit(zero,CampSmiteElection(zero,1));var z=zero.Capture();
                Require(z.MeleeAttacks.Single().Damage.Smite.ActualRadiantDamage==1&&z.MeleeAttacks.Single().Damage.Smite.HealingBudget==0
                    &&CampfireSmiteProfile.PendingAllocation(z)==null&&z.SourceSmite.Healing.Count==0&&z.MercyHealing.Length==0,
                    "Genuine radiant1 invented a positive pool or healing choice.");
                var s=CampSmiteAtHit(SourceClassRepeatedHitSeed(8,2,5));var original=s.Capture().SourceSmite.PendingHit;CampSmiteCommit(s,CampSmiteElection(s,0));
                CampHealingAdvance(s,CampfireSourceScenario.Enemies[5],beneficiarySelection:CampSmiteBeneficiaries());
                CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3));var move=TestOnlyClubAttackPolicy.PendingMove(s.Capture());
                Require(move!=null&&move.Reactors[move.ResponseIndex]==CampfireSourceRosterContent.Paladin,"Genuine departure omitted Paladin OA.");
                var response=SourceClassAttack(s,CampfireSourceScenario.Enemies[5],"martial-melee-weapons.longsword",opportunity:true,moveId:move.Id);
                CampSmiteCommit(s,response);var after=s.Capture();
                Require(after.MeleeAttacks.Last().Opportunity&&after.MeleeAttacks.Last().Attack.Hit&&after.SourceSmite.Offers.Count==1
                    &&after.SourceSmite.PendingHit==null&&after.ResonancePools.Single(x=>x.ActorId==CampfireSourceRosterContent.Paladin).Current==4,
                    "Actual off-turn OA invented the unavailable level7 reactive Smite.");
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampSmiteElection(s,1,after.MeleeAttacks.Last().Id));
                CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampSmiteElection(s,1,original.AttackId));
                File.WriteAllLines(Path.Combine(directory,"campfire-smite-frequency-limits.txt"),new[]{
                    "Genuine declined own-turn hit and off-turn OA use real Actions/Reactions. Consumed offer cannot be reopened; no second eligible own-turn attack exists in this roster's one-Action round.",
                    "No invented second Action is presented as once-round gameplay qualification. Strict malformed history controls and actual round/source ledger validation retain their separate role."});
            });
        }
    }
}
#endif
