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
        private static string[] CampInvocationBeneficiaries()=>new[]{CampfireSourceRosterContent.Paladin,CampfireSourceRosterContent.Cleric,CampfireSourceRosterContent.Soldier};
        private static Command CampInvocation(Simulation simulation,string[] targets=null,string cureTarget="",RadianceCurePreference cure=RadianceCurePreference.None)
        {
            var s=simulation.Capture();return new Command("camp.invocation."+(s.Revision+1),CampfireSourceRosterContent.Cleric,s.Revision,
                CommandKind.UseDivineInvocation,divineInvocation:new DivineInvocationRequest(targets??CampInvocationBeneficiaries(),cureTarget,cure));
        }
        private static void CampInvocationCommit(Simulation simulation,Command command,List<Command> commands=null)
        {
            if(command.Kind==CommandKind.UseDivineInvocation) {
                var before=Bytes(simulation);var q=simulation.QueryCommand(CampSourceAuthority(command.Actor),command);
                Require(q.Supported&&q.Admissible&&q.Costs.Count==3&&q.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)
                    &&q.Costs.Any(x=>x.Kind=="rp"&&x.ResourceId==command.Actor&&x.Amount==3)
                    &&q.Costs.Any(x=>x.Kind=="conviction"&&x.ResourceId==command.Actor&&x.Amount==2)
                    &&before.SequenceEqual(Bytes(simulation)),"Invocation query lost exact pure Action/3RP/2Conviction costs.");
            }
            CampHealingCommit(simulation,command,commands);
        }
        private static Simulation CampInvocationAtCleric(uint seed,List<Command> commands=null)
        {
            var simulation=World(CampfireSourceScenario.CreateInvocationPolicy(seed));
            CampHealingBegin(simulation,commands,CampInvocationBeneficiaries());
            CampHealingAdvance(simulation,CampfireSourceRosterContent.Cleric,commands:commands,beneficiarySelection:CampInvocationBeneficiaries());return simulation;
        }
        private static uint CampInvocationInjurySeed()
        {
            // Only initial shared-RNG selection; actual source commands earn both injuries below.
            for(uint seed=1;seed<1000000;seed++) {
                var a=PlaytestDice.RollD20(seed);if(a.Natural<15||a.Natural==20)continue;
                var d1=DiceStream.Draw(a.NextRandomState,10);
                var b=PlaytestDice.RollD20(d1.NextState);if(b.Natural<15||b.Natural==20)continue;
                var d2=DiceStream.Draw(b.NextRandomState,10);var heal=DiceStream.Draw(d2.NextState,8);
                int amount=heal.Value+5;
                if(d1.Value+3<amount&&d2.Value+3>=amount+3)return seed;
            }
            throw new InvalidOperationException("No bounded two-source-hit/shared-heal input sequence.");
        }
        private static Simulation CampInvocationInjured(uint seed,List<Command> commands=null,bool ground=false,Action<Simulation> pending=null)
        {
            var simulation=CampInvocationAtCleric(seed,commands);
            if(ground)CampGroundCommit(simulation,CampConsecrate(simulation),commands);
            string first=CampfireSourceScenario.Enemies[4],second=CampfireSourceScenario.Enemies[5];
            CampHealingAdvance(simulation,first,commands:commands,beneficiarySelection:CampInvocationBeneficiaries());
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:2),commands);
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1),commands);
            CampHealingCommit(simulation,CampMeleeAttack(simulation,first,CampfireSourceRosterContent.Cleric),commands);
            CampHealingAdvance(simulation,second,commands:commands,beneficiarySelection:CampInvocationBeneficiaries());
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:2),commands);
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:0,y:1),commands);
            CampHealingCommit(simulation,CampMeleeAttack(simulation,second,CampfireSourceRosterContent.Paladin),commands);
            CampHealingCommit(simulation,Tac(simulation,CommandKind.EndRegularTurn),commands);
            Require(simulation.Capture().MercyPending!=null,"Invocation route lost actual pending Paladin start.");pending?.Invoke(simulation);
            CampHealingAdvance(simulation,CampfireSourceRosterContent.Cleric,commands:commands,beneficiarySelection:CampInvocationBeneficiaries());
            return simulation;
        }
        private static void AddCampfireInvocationCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireInvocationMechanicalCases(cases,directory);AddCampfireInvocationIntegrityCases(cases,directory);
            cases.Add("campfire_invocation_genuine_shared_roll_caps_mercy_recharge_five_paths",()=>{
                uint seed=CampInvocationInjurySeed();var policy=CampfireSourceScenario.CreateInvocationPolicy(seed);var codec=new SnapshotCodec();
                byte[] initial=Bytes(World(policy)),checkpoint=null;int checkpointCount=0;var commands=new List<Command>();
                var simulation=CampInvocationInjured(seed,commands,true,s=>{checkpoint=Bytes(s);checkpointCount=commands.Count;});
                var before=simulation.Capture();string cleric=CampfireSourceRosterContent.Cleric,paladin=CampfireSourceRosterContent.Paladin;
                var command=CampInvocation(simulation);CampInvocationCommit(simulation,command,commands);var paid=simulation.Capture();
                var use=paid.SourceInvocation.Uses.Single();var draw=DiceStream.Draw(before.RandomState,8);
                var capped=use.Recipients.Single(x=>x.TargetId==cleric);var open=use.Recipients.Single(x=>x.TargetId==paladin);
                var full=use.Recipients.Single(x=>x.TargetId==CampfireSourceRosterContent.Soldier);
                Require(paid.WireSchemaVersion==121&&paid.BishopEntry==null&&use.Modifier==4&&use.Die==draw.Value+1
                    &&use.RandomBefore==before.RandomState&&use.RandomAfter==draw.NextState&&paid.RandomState==draw.NextState
                    &&use.Recipients.Count==3&&use.Recipients.All(x=>x.Potential==use.RequestedHealing)
                    &&capped.ActualGain>0&&capped.ActualGain<use.RequestedHealing&&capped.HpAfter==35
                    &&open.ActualGain==use.RequestedHealing&&full.ActualGain==0&&use.RpBefore==7&&use.RpAfter==4
                    &&use.ConvictionBefore==5&&use.ConvictionAfter==3&&use.DissonanceBefore==0&&use.DissonanceAfter==0&&use.ActualVent==0
                    &&paid.RuleClock==before.RuleClock,"Source Invocation lost shared1d8+4, independent caps, exact payment or zero-floor vent.");
                Require(paid.HealingRites.Length==0&&paid.SourceRadianceUses.Length==0&&paid.SourceAuraHealing.Length==0
                    &&paid.SourceConsecration.Healing.Count==0&&paid.SourceConsecration.Zones.Single().Present(paid.RuleClock),
                    "Invocation forged a Rite or received Ground/Rite-only Radiance/Faith healing while actual terrain was active.");
                Require(paid.MercyHealing.Length==2&&paid.MercyHealing.All(x=>x.ProducerKind==SourceHealingProducerKind.DivineInvocation
                    &&x.ProducerCommandId==use.CommandId&&x.ProducerTargetId==x.Qualification.TargetId&&x.RiteCommandId==""
                    &&x.BaseGain==use.Recipients.Single(y=>y.TargetId==x.Qualification.TargetId).ActualGain)
                    &&paid.MercyHealing.Single(x=>x.Qualification.TargetId==cleric).ActualGain==0
                    &&paid.MercyHealing.Single(x=>x.Qualification.TargetId==paladin).ActualGain==1,
                    "Invocation Mercy lost typed recipient provenance, positive original gain or separate capped recovery.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-invocation-paid-active-ground.ddsave"),paid);
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampInvocation(simulation));
                for(int start=21;start<=41;start+=10) {
                    CampHealingAdvance(simulation,cleric,true,commands,CampInvocationBeneficiaries());var current=simulation.Capture();
                    Require(current.Encounter.TurnOrdinal==start&&current.AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==BishopProfile.Invocation).Remaining==(41-start)/10,
                        "Invocation recharge did not tick exactly at the next three actual owner Starts.");
                    if(start<41)CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampInvocation(simulation));
                }
                CampInvocationCommit(simulation,CampInvocation(simulation),commands);var final=simulation.Capture();var expected=Bytes(simulation);
                Require(final.SourceInvocation.Uses.Count==2&&final.SourceInvocation.Uses.Last().RpAfter==1&&final.SourceInvocation.Uses.Last().ConvictionAfter==1
                    &&final.SourceConsecration.Zones.Single().End==ConsecrationEnd.Expiry,"Genuine continuation refilled resources or refreshed placed terrain.");
                for(int mode=0;mode<5;mode++) {
                    var path=mode==0?World(CampfireSourceScenario.CreateInvocationPolicy(seed))
                        :new Simulation(CampfireSourceScenario.CreateInvocationPolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                    foreach(var c in commands.Skip(mode==2?checkpointCount:0)) {
                        CampSourceCommit(path,c);
                        if(mode==3){var bytes=Bytes(path);Require(path.Execute(CampSourceAuthority(c.Actor),c).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(path)),
                            "Invocation retry repeated a draw, payment, selection, healing or vent.");}
                        if(mode==4)path=new Simulation(CampfireSourceScenario.CreateInvocationPolicy(seed),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                    }
                    Require(expected.SequenceEqual(Bytes(path)),"Complete Invocation route mode "+mode+" diverged.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-invocation-path-"+mode+".ddsave"),path.Capture());
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-invocation-five-paths.txt"),new[]{"Commands="+commands.Count+"; bytes="+expected.Length+"; five exact final saves.",
                    "Fresh, restored genesis, restored actual pending Mercy with active Ground and two actual injuries, exact retry each command, restore each command.",
                    "Genuine shared Invocation draw, independent capped/uncapped/zero gains, typed Mercy, finite resources, recharge and continuation. No synthetic producer history."});
            });
            cases.Add("campfire_invocation_all_legal_subsets_current_authority_and_pure_reads",()=>{
                var simulation=CampInvocationAtCleric(1);var authority=CampfireSourceScenario.PlayerAuthority();string cleric=CampfireSourceRosterContent.Cleric;
                var before=Bytes(simulation);var options=simulation.DiscoverCommands(authority,cleric).Where(x=>x.Command.Kind==CommandKind.UseDivineInvocation).ToArray();
                var subsets=options.Where(x=>x.Query.Admissible).Select(x=>string.Join(",",x.Command.DivineInvocation.TargetIds)).Distinct().ToArray();
                Require(subsets.Length==14&&options.All(x=>x.Command.DivineInvocation.TargetIds.Count>=1&&x.Command.DivineInvocation.TargetIds.Count<=3)
                    &&options.Where(x=>x.Query.Admissible).All(x=>simulation.QueryCommand(authority,x.Command).Admissible
                        &&simulation.AssessCommandFactsV1(authority,x.Command,simulation.Capture().Revision).Admissible)
                    &&before.SequenceEqual(Bytes(simulation)),"Invocation discovery omitted a legal party subset or disagreed with pure assessment.");
                foreach(var targets in new[]{Array.Empty<string>(),new[]{cleric,cleric},CampfireSourceScenario.Party.ToArray()})
                    Throws<ArgumentException>(()=>new DivineInvocationRequest(targets));
                foreach(string target in new[]{CampfireSourceScenario.Enemies[0],"campfire.unknown"})
                    CampHealingReject(simulation,authority,CampInvocation(simulation,new[]{target}));
                var command=CampInvocation(simulation);var controlled=CampfireSourceScenario.Party.Where(x=>x!=CampfireSourceRosterContent.Soldier).ToArray();
                var missingRecipient=new Authority(authority.Principal,controlled,false,true,controlled,controlled);
                uint unspentRandom=simulation.Capture().RandomState;CampHealingReject(simulation,missingRecipient,command);
                Require(simulation.Capture().RandomState==unspentRandom,"Denied recipient authority consumed Invocation RNG.");
                CampInvocationCommit(simulation,command);var paid=Bytes(simulation);uint paidRandom=simulation.Capture().RandomState;
                CampHealingReject(simulation,missingRecipient,command);
                Require(simulation.Capture().RandomState==paidRandom,"Revoked recipient authority was checked after replay or redrew Invocation RNG.");
                Require(simulation.Execute(authority,command).Outcome==Outcome.Duplicate&&paid.SequenceEqual(Bytes(simulation)),"Authorized Invocation retry repeated settlement.");
                CampHealingReject(simulation,new Authority(authority.Principal,Array.Empty<string>()),command);
                CampHealingReject(simulation,authority,new Command(command.Id,command.Actor,command.ExpectedRevision,command.Kind,
                    divineInvocation:new DivineInvocationRequest(new[]{cleric})));
                CampHealingAdvance(simulation,CampfireSourceRosterContent.Soldier);
                CampHealingReject(simulation,authority,CampInvocation(simulation));
            });
            cases.Add("campfire_invocation_genuine_finite_conviction_and_combined_rp_chronology",()=>{
                string cleric=CampfireSourceRosterContent.Cleric;var simulation=CampInvocationAtCleric(1);CampInvocationCommit(simulation,CampInvocation(simulation));
                for(int i=0;i<3;i++)CampHealingAdvance(simulation,cleric,true,beneficiarySelection:CampInvocationBeneficiaries());
                CampInvocationCommit(simulation,CampInvocation(simulation));var second=simulation.Capture();
                Require(second.ResonancePools.Single(x=>x.ActorId==cleric).Current==3&&second.CampfireResources.Single(x=>x.ActorId==cleric&&x.ResourceId=="cleric.conviction").Current==1,
                    "Two actual Invocations did not consume finite3RP/2Conviction each.");
                for(int i=0;i<3;i++)CampHealingAdvance(simulation,cleric,true,beneficiarySelection:CampInvocationBeneficiaries());
                var ready=simulation.Capture();Require(!ready.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent
                    &&ready.AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==BishopProfile.Invocation).Remaining==0
                    &&ready.ResonancePools.Single(x=>x.ActorId==cleric).Current==3,"Conviction denial did not reach lawful Action/recharge with sufficient RP.");
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampInvocation(simulation));
                CampHealingCommit(simulation,CampHealingRite(simulation,cleric));
                Require(simulation.Capture().ResonancePools.Single(x=>x.ActorId==cleric).Current==1&&simulation.Capture().HealingRites.Single().ActualGain==0,
                    "Actual Rite following Invocation did not share finite RP or fabricated full-HP gain.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-invocation-finite-resources.ddsave"),simulation.Capture());
            });
        }
    }
}
#endif
