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
        private static string[] CampLayBeneficiaries()=>new[]{CampfireSourceRosterContent.Paladin,CampfireSourceRosterContent.Cleric};
        private static Command CampLayCommand(Simulation simulation,string target,int points=4,LayOnHandsMode mode=LayOnHandsMode.Heal)
        {
            var s=simulation.Capture();return new Command("camp.lay."+(s.Revision+1),CampfireSourceRosterContent.Paladin,s.Revision,
                CommandKind.UseLayOnHands,target,layOnHands:new LayOnHandsRequest(mode,points));
        }
        private static void CampLayCommit(Simulation simulation,Command command,List<Command> commands=null,Authority authority=null)
        {
            authority=authority??CampSourceAuthority(command.Actor);var bytes=Bytes(simulation);
            var query=simulation.QueryCommand(authority,command);var assessment=simulation.AssessCommandFactsV1(authority,command,simulation.Capture().Revision);
            Require(query.Supported&&query.Admissible&&assessment.Admissible&&bytes.SequenceEqual(Bytes(simulation)),
                "Lay on Hands read rejected or mutated "+command.Kind+": "+query.Code+" / "+assessment.Constraint?.NativeCode);
            if(command.Kind==CommandKind.UseLayOnHands)
                Require(query.Costs.Count==2&&query.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)
                    &&query.Costs.Any(x=>x.Kind=="lay-on-hands"&&x.ResourceId==command.Actor&&x.Amount==command.LayOnHands.Points),
                    "Lay on Hands query lost elected finite pool points or invented RP cost.");
            var result=simulation.Execute(authority,command);Require(result.Outcome==Outcome.Committed,"Actual Lay on Hands route rejected "+command.Kind+": "+result.Code);
            commands?.Add(command);
        }
        private static void CampLayBegin(Simulation simulation,List<Command> commands=null)
        {
            CampHealingBegin(simulation,commands,CampLayBeneficiaries());
            string paladin=CampfireSourceRosterContent.Paladin;
            CampHealingCommit(simulation,CampMeleeHandle(simulation,paladin,paladin+".longsword.1",HandlingKind.Stow),commands);
        }
        private static Simulation CampLayAtPaladin(uint seed=1)
        {
            var simulation=World(CampfireSourceScenario.CreateLayOnHandsPolicy(seed));CampLayBegin(simulation);return simulation;
        }
        private static uint CampLayInjurySeed()
        {
            for(uint seed=1;seed<100000;seed++) {
                var attack=PlaytestDice.RollD20(seed);if(attack.Natural<15||attack.Natural==20)continue;
                if(DiceStream.Draw(attack.NextRandomState,10).Value+3>=10)return seed;
            }
            throw new InvalidOperationException("No bounded ordinary Heavy Blow input for finite Lay on Hands recovery.");
        }
        private static Simulation CampLayInjured(uint seed)
        {
            var simulation=CampLayAtPaladin(seed);string enemy=CampfireSourceScenario.Enemies[5];
            CampHealingAdvance(simulation,enemy,beneficiarySelection:CampLayBeneficiaries());
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
            CampHealingCommit(simulation,CampMeleeAttack(simulation,enemy,CampfireSourceRosterContent.Cleric));
            CampHealingAdvance(simulation,CampfireSourceRosterContent.Paladin,beneficiarySelection:CampLayBeneficiaries());return simulation;
        }
        private static void AddCampfireLayOnHandsCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireLayOnHandsContinuationCases(cases,directory);AddCampfireLayOnHandsMechanicalCases(cases,directory);
            AddCampfireLayOnHandsIntegrityCases(cases,directory);
            cases.Add("campfire_lay_on_hands_genuine_elected_points_caps_and_zero_gain",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                var simulation=CampLayInjured(CampLayInjurySeed());int spent=0;uint random=simulation.Capture().RandomState;
                foreach(int points in new[]{1,2,3,4,4}) {
                    if(spent>0)CampHealingAdvance(simulation,paladin,true,beneficiarySelection:CampLayBeneficiaries());
                    var before=simulation.Capture();int priorMercy=before.MercyHealing.Length;long missing=35-before.Lives.Single(x=>x.ActorId==cleric).Hp;
                    CampLayCommit(simulation,CampLayCommand(simulation,cleric,points));var after=simulation.Capture();var use=after.SourceLayOnHands.Uses.Last();spent+=points;
                    Require(after.WireSchemaVersion==122&&use.PointsPaid==points&&use.PoolBefore==20-spent+points&&use.PoolAfter==20-spent
                        &&use.Potential==points&&use.ActualGain==Math.Min(points,missing)&&use.RandomBefore==random&&use.RandomAfter==random&&use.WordsConsumed==0
                        &&after.RandomState==random&&after.RuleClock==before.RuleClock&&after.CampfireResources.Single(x=>x.ResourceId=="paladin.lay-on-hands").Current==20-spent
                        &&after.ResonancePools.Single(x=>x.ActorId==paladin).Current==4&&after.HealingRites.Length==0&&after.SourceRadianceUses.Length==0
                        &&after.SourceAuraHealing.Length==0&&after.SourceConsecration.Healing.Count==0&&after.SourceInvocation.Uses.Count==0,
                        "Actual finite elected healing changed RNG, paid RP, imported Cleric riders or lost independent caps.");
                    if(use.ActualGain>0) {
                        var mercy=after.MercyHealing.Last();Require(after.MercyHealing.Length==priorMercy+1&&mercy.ProducerKind==SourceHealingProducerKind.LayOnHands
                            &&mercy.ProducerCommandId==use.CommandId&&mercy.ProducerTargetId==cleric&&mercy.RiteCommandId==""&&mercy.BaseGain==use.ActualGain
                            &&mercy.HpBefore==use.HpAfter&&mercy.ActualGain==Math.Min(1,35-use.HpAfter),"Lay on Hands Mercy lost actual producer/gain/cap provenance.");
                    } else Require(after.MercyHealing.Length==priorMercy,"Zero original Lay on Hands gain consumed Mercy.");
                }
                var uses=simulation.Capture().SourceLayOnHands.Uses;
                Require(uses.Count==5&&uses[3].ActualGain>0&&uses[3].ActualGain<4&&uses[4].ActualGain==0,
                    "Genuine healing sequence failed to reach independent capped and full-HP controls.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-lay-on-hands-capped-zero.ddsave"),simulation.Capture());
            });
            cases.Add("campfire_lay_on_hands_genuine_shared_mercy_across_actual_actor_turns",()=>{
                foreach(bool invocation in new[]{false,true}) {
                    var simulation=CampLayInjured(CampLayInjurySeed());string cleric=CampfireSourceRosterContent.Cleric;
                    CampLayCommit(simulation,CampLayCommand(simulation,cleric));var first=simulation.Capture();var mercy=first.MercyHealing.Single();
                    Require(mercy.ActualGain==1&&first.Lives.Single(x=>x.ActorId==cleric).Hp<35,"Actual first producer left no genuine second healing opportunity.");
                    CampHealingAdvance(simulation,cleric,beneficiarySelection:CampLayBeneficiaries());
                    if(invocation)CampInvocationCommit(simulation,CampInvocation(simulation,new[]{cleric}));
                    else CampHealingCommit(simulation,CampHealingRite(simulation,cleric));
                    var after=simulation.Capture();long gain=invocation?after.SourceInvocation.Uses.Single().Recipients.Single().ActualGain:after.HealingRites.Single().ActualGain;
                    Require(gain>0&&after.MercyHealing.Length==1&&after.MercyHealing.Single().ProducerKind==SourceHealingProducerKind.LayOnHands
                        &&after.MercyHealing.Single().ProducerCommandId==mercy.ProducerCommandId&&after.Encounter.Round==mercy.Qualification.Round,
                        "Actual next-actor Rite/Invocation reset the shared source/recipient/calendar-round Mercy allowance.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-lay-on-hands-then-"+(invocation?"invocation":"rite")+".ddsave"),after);
                }
            });
            cases.Add("campfire_lay_on_hands_genuine_pool_exhaustion_and_touch_authority",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                var simulation=World(CampfireSourceScenario.CreateLayOnHandsPolicy());var authority=CampfireSourceScenario.PlayerAuthority();
                CampHealingBegin(simulation,beneficiaries:CampLayBeneficiaries());
                CampHealingReject(simulation,authority,CampLayCommand(simulation,cleric));
                CampHealingReject(simulation,authority,CampLayCommand(simulation,cleric,5,LayOnHandsMode.CurePoisoned));
                CampHealingCommit(simulation,CampMeleeHandle(simulation,paladin,paladin+".longsword.1",HandlingKind.Stow));
                var bytes=Bytes(simulation);
                var options=simulation.DiscoverCommands(authority,paladin).Where(x=>x.Command.Kind==CommandKind.UseLayOnHands).ToArray();
                foreach(string target in new[]{paladin,cleric})foreach(int points in new[]{1,2,3,4})
                    Require(options.Any(x=>x.Command.Target==target&&x.Command.LayOnHands.Mode==LayOnHandsMode.Heal&&x.Command.LayOnHands.Points==points&&x.Query.Admissible),
                        "Lay on Hands discovery omitted an actual touched creature/elected point count.");
                Require(options.Where(x=>x.Query.Admissible).All(x=>simulation.QueryCommand(authority,x.Command).Admissible
                    &&simulation.AssessCommandFactsV1(authority,x.Command,simulation.Capture().Revision).Admissible)&&bytes.SequenceEqual(Bytes(simulation)),
                    "Lay on Hands discovery disagreed with pure query/assessment.");
                foreach(int points in new[]{0,5})Throws<ArgumentException>(()=>new LayOnHandsRequest(LayOnHandsMode.Heal,points));
                foreach(string target in new[]{CampfireSourceRosterContent.Soldier,"camp.lay.unknown"})CampHealingReject(simulation,authority,CampLayCommand(simulation,target));
                CampHealingReject(simulation,authority,CampLayCommand(simulation,cleric,5,LayOnHandsMode.DiseaseSave));
                var command=CampLayCommand(simulation,cleric);var onlyCaster=new Authority(authority.Principal,new[]{paladin},false,true,new[]{paladin},new[]{paladin});
                CampHealingReject(simulation,onlyCaster,command);CampLayCommit(simulation,command);var paid=Bytes(simulation);
                Require(simulation.Execute(authority,command).Outcome==Outcome.Duplicate&&paid.SequenceEqual(Bytes(simulation)),"Authorized Lay on Hands retry repeated pool expenditure.");
                CampHealingReject(simulation,onlyCaster,command);CampHealingReject(simulation,new Authority(authority.Principal,Array.Empty<string>()),command);
                CampHealingReject(simulation,authority,new Command(command.Id,command.Actor,command.ExpectedRevision,command.Kind,cleric,
                    layOnHands:new LayOnHandsRequest(LayOnHandsMode.Heal,3)));
                for(int i=1;i<5;i++){CampHealingAdvance(simulation,paladin,true,beneficiarySelection:CampLayBeneficiaries());CampLayCommit(simulation,CampLayCommand(simulation,paladin));}
                CampHealingAdvance(simulation,paladin,true,beneficiarySelection:CampLayBeneficiaries());var exhausted=simulation.Capture();
                Require(exhausted.CampfireResources.Single(x=>x.ResourceId=="paladin.lay-on-hands").Current==0
                    &&!exhausted.WorldIntervals.Single(x=>x.ActorId==paladin).ActionSpent&&exhausted.ResonancePools.Single(x=>x.ActorId==paladin).Current==4
                    &&exhausted.RandomState==1&&exhausted.SourceLayOnHands.Uses.All(x=>x.ActualGain==0)&&exhausted.MercyHealing.Length==0,
                    "Actual five paid full-HP uses refilled the pool, paid RP, drew dice or generated Mercy.");
                CampHealingReject(simulation,authority,CampLayCommand(simulation,paladin,1));
                new FileSaveStore().Save(Path.Combine(directory,"campfire-lay-on-hands-exhausted.ddsave"),exhausted);
            });
            cases.Add("campfire_lay_on_hands_genuine_authorized_living_nonally_and_restore",()=>{
                var simulation=CampLayAtPaladin();string enemy=CampfireSourceScenario.Enemies[5],paladin=CampfireSourceRosterContent.Paladin;
                CampHealingAdvance(simulation,enemy,beneficiarySelection:CampLayBeneficiaries());
                CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
                CampHealingAdvance(simulation,paladin,beneficiarySelection:CampLayBeneficiaries());
                var actors=CampfireSourceScenario.Party.Concat(new[]{enemy}).ToArray();var authority=new Authority("camp.player",actors,false,true,actors,actors);
                var command=CampLayCommand(simulation,enemy,1);CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),command);
                Require(simulation.DiscoverCommands(authority,paladin).Any(x=>x.Command.Kind==CommandKind.UseLayOnHands&&x.Command.Target==enemy&&x.Query.Admissible),
                    "Discovery silently restricted living touch healing to allies.");
                CampLayCommit(simulation,command,authority:authority);var saved=Bytes(simulation);var restored=new Simulation(CampfireSourceScenario.CreateLayOnHandsPolicy(),
                    new SnapshotCodec().Decode(saved),ExecutionProfile.Laboratory);
                Require(saved.SequenceEqual(Bytes(restored))&&restored.Capture().SourceLayOnHands.Uses.Single().TargetId==enemy
                    &&restored.Capture().SourceLayOnHands.Uses.Single().ActualGain==0&&restored.Capture().MercyHealing.Length==0
                    &&restored.Execute(authority,command).Outcome==Outcome.Duplicate&&saved.SequenceEqual(Bytes(restored)),
                    "Authorized real nonally touch failed strict restore/retry or invented an allied Mercy grant.");
                CampHealingReject(restored,CampfireSourceScenario.PlayerAuthority(),command);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-lay-on-hands-living-nonally.ddsave"),restored.Capture());
            });
        }
    }
}
#endif
