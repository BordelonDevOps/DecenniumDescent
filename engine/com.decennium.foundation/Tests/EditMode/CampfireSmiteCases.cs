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
        private static string[] CampSmiteBeneficiaries()=>new[]{CampfireSourceRosterContent.Paladin,CampfireSourceRosterContent.Cleric,CampfireSourceRosterContent.Soldier};
        private static Command CampSmiteElection(Simulation s,int cost,string attackId=null)
        {
            var x=s.Capture();return new Command("camp.smite.elect."+(x.Revision+1),CampfireSourceRosterContent.Paladin,x.Revision,
                CommandKind.ResolveMercifulSmite,attackId??x.SourceSmite.PendingHit.AttackId,mercifulSmite:new MercifulSmiteRequest(cost));
        }
        private static Command CampSmiteAllocation(Simulation s,IEnumerable<SmiteHealingAllocation> allocations,string attackId=null)
        {
            var x=s.Capture();return new Command("camp.smite.allocate."+(x.Revision+1),CampfireSourceRosterContent.Paladin,x.Revision,
                CommandKind.AllocateMercifulSmiteHealing,attackId??CampfireSmiteProfile.PendingAllocation(x).AttackId,smiteHealing:new SmiteHealingRequest(allocations));
        }
        private static void CampSmiteCommit(Simulation simulation,Command command,List<Command> commands=null,Authority authority=null)
        {
            authority=authority??CampSourceAuthority(command.Actor);var frozen=Bytes(simulation);
            var q=simulation.QueryCommand(authority,command);var a=simulation.AssessCommandFactsV1(authority,command,simulation.Capture().Revision);
            Require(q.Supported&&q.Admissible&&a.Admissible&&frozen.SequenceEqual(Bytes(simulation)),"Smite route read rejected/mutated "+command.Kind+": "+q.Code+" / "+a.Constraint?.NativeCode);
            if(command.Kind==CommandKind.ResolveMercifulSmite)Require(command.MercifulSmite.RpPaid==0?q.Costs.Count==0:
                q.Costs.Count==1&&q.Costs.Single().Kind=="rp"&&q.Costs.Single().ResourceId==command.Actor&&q.Costs.Single().Amount==command.MercifulSmite.RpPaid,
                "Smite election invented a second Action/Reaction or lost elected RP payment.");
            if(command.Kind==CommandKind.AllocateMercifulSmiteHealing)Require(q.Costs.Count==0,"Smite healing allocation invented a new payment.");
            var result=simulation.Execute(authority,command);Require(result.Outcome==Outcome.Committed,"Actual Smite route rejected "+command.Kind+": "+result.Code);commands?.Add(command);
        }
        private static Simulation CampSmiteAtHit(uint seed,List<Command> commands=null,AttackKnockoutMode knockout=AttackKnockoutMode.OrdinaryOutcome)
        {
            var s=World(CampfireSourceScenario.CreateSmitePolicy(seed));CampHealingBegin(s,commands,CampSmiteBeneficiaries());
            CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1),commands);
            CampSmiteCommit(s,CampMeleeAttack(s,CampfireSourceRosterContent.Paladin,CampfireSourceScenario.Enemies[5],CampfireSourceRosterContent.Paladin+".longsword.1",knockout:knockout),commands);
            return s;
        }
        private static void CampSmiteFinishAllocation(Simulation s,string target=null,List<Command> commands=null)
        {
            var pending=CampfireSmiteProfile.PendingAllocation(s.Capture());if(pending==null)return;
            int amount=s.Capture().MeleeAttacks.Single(x=>x.Id==pending.AttackId).Damage.Smite.HealingBudget;
            CampSmiteCommit(s,CampSmiteAllocation(s,new[]{new SmiteHealingAllocation(target??CampfireSourceRosterContent.Paladin,amount)}),commands);
        }
        private static int CampSmiteDice(ref uint state,int sides,int count)
        {int total=0;for(int i=0;i<count;i++){var d=DiceStream.Draw(state,sides);total+=d.Value+1;state=d.NextState;}return total;}
        private static uint CampSmiteZeroSeed()
        {
            for(uint seed=1;seed<1000000;seed++){
                var attack=PlaytestDice.RollD20(seed);if(attack.Natural<15||attack.Natural==20)continue;
                uint r=attack.NextRandomState;CampSmiteDice(ref r,8,1);if(CampSmiteDice(ref r,6,1)==1)return seed;
            }throw new InvalidOperationException("No bounded genuine zero-budget Smite input.");
        }
        private static uint CampSmiteInjurySeed()
        {
            // Select shared RNG inputs only. Every injury/payment below is earned through commands.
            for(uint seed=1;seed<1000000;seed++){
                uint r=seed;var first=PlaytestDice.RollD20(r);if(first.Natural<15||first.Natural==20)continue;r=first.NextRandomState;
                int cleric=CampSmiteDice(ref r,10,1)+2;if(cleric<5)continue;
                var second=PlaytestDice.RollD20(r);if(second.Natural<15||second.Natural==20)continue;r=second.NextRandomState;
                if(CampSmiteDice(ref r,10,1)+2!=4)continue;
                var hit=PlaytestDice.RollD20(r);if(hit.Natural<15||hit.Natural==20)continue;r=hit.NextRandomState;
                CampSmiteDice(ref r,8,1);if(CampSmiteDice(ref r,8,2)<6)continue;
                CampSmiteDice(ref r,8,1); // Actual Cleric Rite between the two Paladin turns.
                var critical=PlaytestDice.RollD20(r);if(critical.Natural!=20)continue;r=critical.NextRandomState;
                int weapon=CampSmiteDice(ref r,8,2)+4,radiant=CampSmiteDice(ref r,8,4);
                if(radiant>=6&&weapon+radiant<34)return seed;
            }throw new InvalidOperationException("No bounded two-injury/paid-Smite/critical continuation seed.");
        }
        private static Simulation CampSmiteInjured(uint seed,List<Command> commands=null)
        {
            var s=World(CampfireSourceScenario.CreateSmitePolicy(seed));CampHealingBegin(s,commands,CampSmiteBeneficiaries());
            string first=CampfireSourceScenario.Enemies[4],second=CampfireSourceScenario.Enemies[5];
            CampHealingAdvance(s,first,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
            CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:2),commands);CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:1),commands);
            CampHealingCommit(s,CampMeleeAttack(s,first,CampfireSourceRosterContent.Cleric),commands);
            CampHealingAdvance(s,second,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());
            CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:1,y:2),commands);CampHealingCommit(s,Tac(s,CommandKind.TacticalStep,x:0,y:1),commands);
            CampHealingCommit(s,CampMeleeAttack(s,second,CampfireSourceRosterContent.Paladin),commands);
            CampHealingAdvance(s,CampfireSourceRosterContent.Paladin,commands:commands,beneficiarySelection:CampSmiteBeneficiaries());return s;
        }
        private static void AddCampfireSmiteCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireSmiteContinuationCases(cases,directory);AddCampfireSmiteIntegrityCases(cases,directory);AddCampfireSmiteMechanicalCases(cases,directory);
            cases.Add("campfire_smite_genuine_decline_normal_critical_prices_and_no_extra_action",()=>{
                foreach(int natural in new[]{18,20})foreach(int paid in new[]{0,1,2}){
                    var s=CampSmiteAtHit(SeedForNatural(natural));var before=s.Capture();var offer=before.SourceSmite.PendingHit;
                    Require(offer!=null&&offer.Attack.Selected==natural&&offer.Attack.Critical==(natural==20)
                        &&before.MeleeAttacks.Length==0&&before.Lives.Single(x=>x.ActorId==offer.TargetId).Hp==68
                        &&before.RandomState==offer.Attack.RandomAfter&&before.WorldIntervals.Single(x=>x.ActorId==offer.ActorId).ActionSpent,
                        "After-hit offer rolled damage early, changed HP or failed to retain the actual Action/hit.");
                    var command=CampSmiteElection(s,paid);CampSmiteCommit(s,command);var after=s.Capture();var attack=after.MeleeAttacks.Single();
                    uint expected=offer.RandomState;int weapon=CampSmiteDice(ref expected,8,natural==20?2:1)+4;
                    Require(attack.Attack.SameAs(offer.Attack)&&attack.Damage.Provenance.RawDamage==weapon&&attack.Damage.Provenance.Groups.Count==1
                        &&attack.Damage.Dice.Count==(natural==20?2:1)&&after.ResonancePools.Single(x=>x.ActorId==offer.ActorId).Current==4-paid,
                        "Smite changed original weapon provenance, rerolled attack or paid wrong RP.");
                    if(paid==0)Require(attack.Damage.Smite==null&&attack.Damage.Total==weapon&&CampfireSmiteProfile.PendingAllocation(after)==null,
                        "Decline created radiant damage/healing or changed the original attack.");
                    else{
                        int n=(paid==1?1:2)*(natural==20?2:1),sides=paid==1?6:8;uint radiantBefore=expected;
                        int radiant=CampSmiteDice(ref expected,sides,n);var d=attack.Damage.Smite;
                        Require(d!=null&&d.Dice.Count==n&&d.DieSides==sides&&d.Dice.Sum()==radiant&&d.RandomBefore==radiantBefore&&d.RandomAfter==expected
                            &&d.RadiantDefense.Raw==radiant&&d.ActualRadiantDamage==radiant&&d.HealingBudget==Math.Min(3,radiant/2)
                            &&attack.Damage.Total==weapon+radiant&&d.WeaponDefense.Raw==weapon,"Paid Smite lost critical dice, separate attribution or bounded actual-damage budget.");
                        CampSmiteFinishAllocation(s);Require(s.Capture().MercyHealing.Length==0,"Full-HP allocation triggered Mercy without positive base recovery.");
                    }
                    var frozen=Bytes(s);Require(s.Execute(CampfireSourceScenario.PlayerAuthority(),command).Outcome==Outcome.Duplicate&&frozen.SequenceEqual(Bytes(s)),"Election retry repeated dice/payment.");
                    CampHealingReject(s,CampfireSourceScenario.PlayerAuthority(),CampMeleeAttack(s,offer.ActorId,offer.TargetId,offer.WeaponSource.PhysicalWeaponId));
                    Require(s.Capture().SourceInvocation.Dissonance==0&&s.Capture().CampfireResources.Single(x=>x.ResourceId=="paladin.lay-on-hands").Current==20,
                        "Smite borrowed spell strain or Lay on Hands funding.");
                }
            });
            cases.Add("campfire_smite_current_authority_pending_discovery_and_atomic_denials",()=>{
                var s=CampSmiteAtHit(SeedForNatural(18));var authority=CampfireSourceScenario.PlayerAuthority();string paladin=CampfireSourceRosterContent.Paladin;
                var offer=s.Capture().SourceSmite.PendingHit;var bytes=Bytes(s);var options=s.DiscoverCommands(authority,paladin).Where(x=>x.Command.Kind==CommandKind.ResolveMercifulSmite).ToArray();
                Require(options.Length==3&&options.Select(x=>x.Command.MercifulSmite.RpPaid).OrderBy(x=>x).SequenceEqual(new[]{0,1,2})
                    &&options.All(x=>x.Query.Admissible&&s.QueryCommand(authority,x.Command).Admissible
                        &&s.AssessCommandFactsV1(authority,x.Command,s.Capture().Revision).Admissible)&&bytes.SequenceEqual(Bytes(s)),"Pending election discovery/cost/assessment disagreed or mutated state.");
                var pay=CampSmiteElection(s,2);var noInventory=new Authority("camp.player",CampfireSourceScenario.Party,false,true,Array.Empty<string>(),CampfireSourceScenario.Party);
                CampHealingReject(s,noInventory,pay);CampHealingReject(s,new Authority("camp.player",Array.Empty<string>()),pay);
                CampHealingReject(s,authority,Tac(s,CommandKind.EndRegularTurn));CampHealingReject(s,authority,CampSmiteElection(s,2,"attack.absent"));
                CampSmiteCommit(s,pay);var paidState=s.Capture();var pending=CampfireSmiteProfile.PendingAllocation(paidState);
                Require(pending!=null,"Authority route requires actual positive healing budget.");
                int budget=paidState.MeleeAttacks.Single().Damage.Smite.HealingBudget;string cleric=CampfireSourceRosterContent.Cleric;
                var allocation=CampSmiteAllocation(s,new[]{new SmiteHealingAllocation(cleric,budget)});
                var onlyPaladin=new Authority("camp.player",new[]{paladin},false,true,new[]{paladin},new[]{paladin});
                CampHealingReject(s,onlyPaladin,allocation);CampHealingReject(s,authority,CampSmiteAllocation(s,Array.Empty<SmiteHealingAllocation>()));
                if(budget>1)CampHealingReject(s,authority,CampSmiteAllocation(s,new[]{new SmiteHealingAllocation(cleric,budget-1)}));
                CampHealingReject(s,authority,CampSmiteAllocation(s,new[]{new SmiteHealingAllocation(offer.TargetId,budget)}));
                var choices=s.DiscoverCommands(authority,paladin).Where(x=>x.Command.Kind==CommandKind.AllocateMercifulSmiteHealing).ToArray();bytes=Bytes(s);
                int expectedChoices=budget==1?4:budget==2?10:20;
                Require(choices.Length==expectedChoices&&choices.Select(x=>string.Join(";",x.Command.SmiteHealing.Allocations.Select(y=>y.TargetId+":"+y.Points))).Distinct().Count()==expectedChoices
                    &&choices.All(x=>x.Command.SmiteHealing.TotalAllocated==budget&&x.Query.Admissible
                    &&s.QueryCommand(authority,x.Command).Admissible&&s.AssessCommandFactsV1(authority,x.Command,s.Capture().Revision).Admissible)
                    &&bytes.SequenceEqual(Bytes(s)),"Allocation discovery lost full-budget choices or pure native facts.");
                CampSmiteCommit(s,allocation);bytes=Bytes(s);
                Require(s.Execute(authority,allocation).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(s)),"Allocation retry repeated healing.");
                CampHealingReject(s,onlyPaladin,allocation);CampHealingReject(s,noInventory,pay);
                CampHealingReject(s,authority,new Command(pay.Id,pay.Actor,pay.ExpectedRevision,pay.Kind,pay.Target,mercifulSmite:new MercifulSmiteRequest(1)));
                CampHealingReject(s,authority,new Command(allocation.Id,allocation.Actor,allocation.ExpectedRevision,allocation.Kind,allocation.Target,
                    smiteHealing:new SmiteHealingRequest(new[]{new SmiteHealingAllocation(paladin,budget)})));
                var codec=new SnapshotCodec();Require(bytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreateSmitePolicy(SeedForNatural(18)),codec.Decode(bytes),ExecutionProfile.Laboratory))),"Paid/allocation strict restore changed bytes.");
            });
        }
    }
}
#endif
