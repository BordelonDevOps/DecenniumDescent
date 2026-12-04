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
        private static Command CampConsecrate(Simulation simulation,int x=3,int y=3)
        {
            var s=simulation.Capture();return new Command("camp.ground."+(s.Revision+1),CampfireSourceRosterContent.Cleric,s.Revision,
                CommandKind.UseConsecrate,consecrate:new ConsecrateRequest(x,y));
        }
        private static void CampGroundCommit(Simulation simulation,Command command,List<Command> commands=null)
        {
            if(command.Kind==CommandKind.UseConsecrate) {
                var frozen=Bytes(simulation);var query=simulation.QueryCommand(CampSourceAuthority(command.Actor),command);
                Require(query.Supported&&query.Admissible&&query.Costs.Count==2
                    &&query.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)&&query.Costs.Any(x=>x.Kind=="rp"&&x.ResourceId==command.Actor&&x.Amount==2)
                    &&frozen.SequenceEqual(Bytes(simulation)),"Source Consecrate query lost its exact pure Action/2RP cost.");
            }
            CampHealingCommit(simulation,command,commands);
        }
        private static Simulation CampGroundAtCleric(uint seed,List<Command> commands=null)
        {
            var simulation=World(CampfireSourceScenario.CreateConsecrationPolicy(seed));
            CampHealingBegin(simulation,commands);CampHealingAdvance(simulation,CampfireSourceRosterContent.Cleric,commands:commands);return simulation;
        }
        private static Simulation CampGroundInjured(uint seed,int center=3,bool moveCreator=false)
        {
            var simulation=CampGroundAtCleric(seed);CampGroundCommit(simulation,CampConsecrate(simulation,center,center));
            if(moveCreator)CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:0,y:1));
            string enemy=CampfireSourceScenario.Enemies[5];CampHealingAdvance(simulation,enemy);
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
            CampHealingCommit(simulation,CampMeleeAttack(simulation,enemy,CampfireSourceRosterContent.Paladin));
            CampHealingAdvance(simulation,CampfireSourceRosterContent.Cleric);return simulation;
        }
        private static void AddCampfireConsecrationCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireConsecrationMechanicalCases(cases,directory);
            AddCampfireConsecrationIntegrityCases(cases,directory);
            cases.Add("campfire_ground_genuine_creation_healing_expiry_paid_recast_five_paths",()=>{
                uint seed=CampHealingInjurySeed();var policy=CampfireSourceScenario.CreateConsecrationPolicy(seed);var simulation=World(policy);
                var initial=Bytes(simulation);var codec=new SnapshotCodec();var commands=new List<Command>();
                string cleric=CampfireSourceRosterContent.Cleric,paladin=CampfireSourceRosterContent.Paladin,enemy=CampfireSourceScenario.Enemies[5];
                CampHealingBegin(simulation,commands);CampHealingAdvance(simulation,cleric,commands:commands);
                var before=simulation.Capture();var create=CampConsecrate(simulation);CampGroundCommit(simulation,create,commands);
                var created=simulation.Capture();var zone=created.SourceConsecration.Zones.Single();
                Require(created.WireSchemaVersion==120&&created.Consecration==null&&zone.X==3&&zone.Y==3&&zone.TurnOrdinal==1
                    &&zone.RpBefore==9&&zone.RpAfter==7&&zone.ExpiresAt==created.WorldSchedule.Start(31)
                    &&created.AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==ConsecrationProfile.Consecrate).Remaining==3
                    &&created.RandomState==before.RandomState&&created.RuleClock==before.RuleClock,
                    "Actual source Consecrate changed RNG/time, funding, center or third-future-own-start deadline.");
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampHealingRite(simulation,paladin));
                CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:0,y:1),commands);
                CampHealingAdvance(simulation,enemy,commands:commands);
                CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1),commands);
                CampHealingCommit(simulation,CampMeleeAttack(simulation,enemy,paladin),commands);
                Require(simulation.Capture().MeleeAttacks.Last().Attack.Modifier==5,"A genuine Humanoid Heavy Blow acquired an Undead penalty.");
                CampHealingCommit(simulation,Tac(simulation,CommandKind.EndRegularTurn),commands);
                var checkpoint=Bytes(simulation);int checkpointCount=commands.Count;
                Require(simulation.Capture().MercyPending!=null&&simulation.Capture().SourceConsecration.Zones.Single().Present(simulation.Capture().RuleClock),
                    "Five-path checkpoint must be a genuine pending Mercy choice while paid Ground remains active.");
                CampHealingAdvance(simulation,cleric,commands:commands);
                Require(simulation.Capture().AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==ConsecrationProfile.Consecrate).Remaining==2,
                    "First future owner Start did not tick recharge exactly once.");
                CampHealingCommit(simulation,CampHealingRite(simulation,paladin),commands);var healed=simulation.Capture();
                var rite=healed.HealingRites.Single();var ground=healed.SourceConsecration.Healing.Single();var radiance=healed.SourceRadianceUses.Single();
                var faith=healed.SourceAuraHealing.Single();var mercy=healed.MercyHealing.Single();
                Require(rite.ActualGain>0&&ground.ActualGain==1&&ground.ZoneCommandId==zone.CommandId&&ground.HpBefore==rite.HpAfter
                    &&radiance.BaseHpAfter==rite.HpAfter&&radiance.HpBefore==ground.HpAfter&&faith.HpBefore==radiance.HpAfter
                    &&mercy.HpBefore==faith.HpAfter&&healed.ResonancePools.Single(x=>x.ActorId==cleric).Current==5
                    &&healed.SourceConsecration.Zones.Single().X==3&&healed.SourceConsecration.Zones.Single().Y==3,
                    "Actual base/Ground/Radiance/Faith/Mercy chain lost its original cause, predecessor, fixed center or finite payment.");
                CampHealingAdvance(simulation,paladin,commands:commands);
                CampHealingCommit(simulation,CampMeleeAttack(simulation,paladin,enemy,paladin+".longsword.1"),commands);
                Require(simulation.Capture().MeleeAttacks.Last().Attack.Modifier==6,"A genuine source Paladin attack acquired an Undead penalty.");
                CampHealingAdvance(simulation,cleric,commands:commands);
                var second=simulation.Capture();Require(second.Encounter.TurnOrdinal==21&&second.SourceConsecration.Zones.Single().Present(second.RuleClock)
                    &&second.AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==ConsecrationProfile.Consecrate).Remaining==1,
                    "Second future owner Start ended the zone early or refreshed recharge.");
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampConsecrate(simulation,4,4));
                CampHealingAdvance(simulation,cleric,true,commands);var expired=simulation.Capture();
                Require(expired.Encounter.TurnOrdinal==31&&expired.RuleClock==zone.ExpiresAt
                    &&expired.SourceConsecration.Zones.Single().End==ConsecrationEnd.Expiry
                    &&expired.SourceConsecration.Zones.Single().EndAt==zone.ExpiresAt
                    &&expired.AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==ConsecrationProfile.Consecrate).Remaining==0,
                    "Third future owner Start failed expiry-before-command and independent recharge settlement.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-ground-expired.ddsave"),expired);
                CampGroundCommit(simulation,CampConsecrate(simulation,4,4),commands);var final=simulation.Capture();var expected=Bytes(simulation);
                Require(final.SourceConsecration.Zones.Count==2&&final.SourceConsecration.Zones[0].End==ConsecrationEnd.Expiry
                    &&final.SourceConsecration.Zones[1].End==ConsecrationEnd.Active&&final.SourceConsecration.Zones[1].RpBefore==5
                    &&final.SourceConsecration.Zones[1].RpAfter==3&&final.SourceConsecration.Zones[1].ExpiresAt==final.WorldSchedule.Start(61),
                    "Tied paid recast rewrote expired history as active replacement, refunded RP or moved its new deadline.");
                for(int mode=0;mode<5;mode++) {
                    var path=mode==0?World(CampfireSourceScenario.CreateConsecrationPolicy(seed))
                        :new Simulation(CampfireSourceScenario.CreateConsecrationPolicy(seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                    foreach(var command in commands.Skip(mode==2?checkpointCount:0)) {
                        CampSourceCommit(path,command);
                        if(mode==3) {
                            var bytes=Bytes(path);Require(path.Execute(CampSourceAuthority(command.Actor),command).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(path)),
                                "Ground route retry repeated selection, payment, recharge, healing, expiry or RNG.");
                        }
                        if(mode==4)path=new Simulation(CampfireSourceScenario.CreateConsecrationPolicy(seed),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                    }
                    Require(expected.SequenceEqual(Bytes(path)),"Complete source Ground route mode "+mode+" diverged.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-ground-path-"+mode+".ddsave"),path.Capture());
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-ground-five-paths.txt"),new[]{
                    "Fresh; restored genesis; restored active zone with actual pending Mercy choice; exact retry each command; restore each command.",
                    "Commands="+commands.Count+"; all five final saves equal; bytes="+expected.Length+".",
                    "Genuine create, injury, ordered Ground healing, fixed-center movement, Humanoid attacks, expiry-before-tied-recast and finite RP9->7->5->3. No120 Undead or active-replacement producer claimed."});
            });
            cases.Add("campfire_ground_genuine_radius_cap_and_zero_base_controls",()=>{
                foreach(int center in new[]{3,4}) {
                    var simulation=CampGroundInjured(CampHealingInjurySeed(),center,true);
                    CampHealingCommit(simulation,CampHealingRite(simulation,CampfireSourceRosterContent.Paladin));var s=simulation.Capture();
                    Require(s.HealingRites.Single().ActualGain>0&&s.SourceConsecration.Healing.Count==(center==3?1:0)
                        &&s.SourceConsecration.Zones.Single().X==center&&s.SourceConsecration.Zones.Single().Y==center
                        &&s.Actors.Single(x=>x.Id==CampfireSourceRosterContent.Cleric).X==0,
                        "Genuine15ft inclusive/20ft outside Ground membership followed its moved creator or ignored the source radius.");
                }
                var capped=CampGroundInjured(CampHealingInjurySeed(true));CampHealingCommit(capped,CampHealingRite(capped,CampfireSourceRosterContent.Paladin));
                var cap=capped.Capture();Require(cap.HealingRites.Single().ActualGain>0&&cap.SourceConsecration.Healing.Single().ActualGain==1
                    &&cap.SourceRadianceUses.Single().AdditionalGain==0&&cap.SourceAuraHealing.Single().ActualGain==0&&cap.MercyHealing.Single().ActualGain==0
                    &&cap.MercyHealing.Single().AllowanceConsumed,"Ground did not fill the final point before separately capped downstream riders.");
                var full=CampGroundAtCleric(1);CampGroundCommit(full,CampConsecrate(full));CampHealingAdvance(full,CampfireSourceRosterContent.Cleric,true);
                CampHealingCommit(full,CampHealingRite(full,CampfireSourceRosterContent.Paladin));var zero=full.Capture();
                Require(zero.HealingRites.Single().ActualGain==0&&zero.SourceConsecration.Healing.Count==0&&zero.SourceRadianceUses.Length==0
                    &&zero.SourceAuraHealing.Length==0&&zero.MercyHealing.Length==0&&zero.ResonancePools.Single(x=>x.ActorId==CampfireSourceRosterContent.Cleric).Current==5,
                    "Zero original HP gain invented Ground or other riders, or skipped actual payment.");
            });
            cases.Add("campfire_ground_genuine_discovery_authority_recharge_and_finite_rp",()=>{
                string cleric=CampfireSourceRosterContent.Cleric;var simulation=CampGroundAtCleric(1);var authority=CampfireSourceScenario.PlayerAuthority();
                var before=Bytes(simulation);var options=simulation.DiscoverCommands(authority,cleric).Where(x=>x.Command.Kind==CommandKind.UseConsecrate).ToArray();
                Require(options.Length>0&&options.Any(x=>x.Command.GetConsecrateRequest().X==3&&x.Command.GetConsecrateRequest().Y==3&&x.Query.Admissible)
                    &&options.Where(x=>x.Query.Admissible).All(x=>simulation.QueryCommand(authority,x.Command).Admissible
                        &&simulation.AssessCommandFactsV1(authority,x.Command,simulation.Capture().Revision).Admissible)
                    &&before.SequenceEqual(Bytes(simulation)),"Source terrain discovery disagreed with pure native assessment/query.");
                var create=CampConsecrate(simulation);CampGroundCommit(simulation,create);var paid=Bytes(simulation);
                Require(simulation.Execute(authority,create).Outcome==Outcome.Duplicate&&paid.SequenceEqual(Bytes(simulation)),"Consecrate retry repeated cost or recharge.");
                CampHealingReject(simulation,new Authority(authority.Principal,Array.Empty<string>()),create);
                CampHealingReject(simulation,authority,new Command(create.Id,create.Actor,create.ExpectedRevision,create.Kind,consecrate:new ConsecrateRequest(4,4)));
                for(int i=0;i<3;i++) {
                    CampHealingAdvance(simulation,cleric,true);
                    if(i<2)CampHealingReject(simulation,authority,CampConsecrate(simulation));
                    CampHealingCommit(simulation,CampHealingRite(simulation,cleric));
                }
                CampHealingAdvance(simulation,cleric,true);var state=simulation.Capture();
                Require(state.ResonancePools.Single(x=>x.ActorId==cleric).Current==1
                    &&state.AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==ConsecrationProfile.Consecrate).Remaining==0
                    &&!state.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent,"Finite-RP denial did not reach an actual ready owner Action and recharge.");
                CampHealingReject(simulation,authority,CampConsecrate(simulation));
            });
        }
    }
}
#endif
