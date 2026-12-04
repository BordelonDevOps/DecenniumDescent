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
        private static Command CampHealingSelection(Simulation simulation, params string[] beneficiaries)
        {
            var s=simulation.Capture();var offer=s.MercyPending;
            return new Command("camp.healing.mercy."+(s.Revision+1),offer.SourceActorId,s.Revision,
                CommandKind.SelectMercyBeneficiaries,offer.OfferId,mercySelection:new MercySelectionRequest(beneficiaries));
        }
        private static Command CampHealingRite(Simulation simulation,string target,RadianceCurePreference? cure=RadianceCurePreference.None)
        {
            var s=simulation.Capture();
            return new Command("camp.healing.rite."+(s.Revision+1),CampfireSourceRosterContent.Cleric,s.Revision,
                CommandKind.UseHealingRite,target,healingRite:cure.HasValue?new HealingRiteRequest(cure.Value):null);
        }
        private static void CampHealingCommit(Simulation simulation,Command command,List<Command> commands=null)
        {
            var frozen=Bytes(simulation);var authority=CampSourceAuthority(command.Actor);
            var query=simulation.QueryCommand(authority,command);
            var assessment=simulation.AssessCommandFactsV1(authority,command,simulation.Capture().Revision);
            Require(query.Supported&&query.Admissible&&assessment.Admissible&&frozen.SequenceEqual(Bytes(simulation)),
                "Campfire healing route read rejected or mutated "+command.Kind+": "+query.Code+" / "+assessment.Constraint?.NativeCode);
            if(command.Kind==CommandKind.UseHealingRite)
                Require(query.Costs.Count==2&&query.Costs.Any(x=>x.Kind=="action"&&x.ResourceId==""&&x.Amount==1)
                    &&query.Costs.Any(x=>x.Kind=="rp"&&x.ResourceId==command.Actor&&x.Amount==2),
                    "Source Rite query did not disclose exactly one Action and two of the actual caster's RP.");
            if(command.Kind==CommandKind.SelectMercyBeneficiaries)
                Require(query.Costs.Count==0,"Actual Mercy selection advertised an invented resource cost.");
            CampSourceCommit(simulation,command);commands?.Add(command);
        }
        private static void CampHealingReady(Simulation simulation,List<Command> commands=null,string[] beneficiaries=null)
        {
            if(simulation.Capture().MercyPending!=null)
                CampHealingCommit(simulation,CampHealingSelection(simulation,beneficiaries??new[]{CampfireSourceRosterContent.Paladin}),commands);
            var s=simulation.Capture();var life=s.Lives.Single(x=>x.ActorId==s.Encounter.CurrentActor);
            // Mandatory start processing owns death saves. An unconscious actor does not select a stance.
            if(life.Hp>0&&!life.Dead&&!s.Stances.Any(x=>x.ActorId==life.ActorId&&x.TurnOrdinal==s.Encounter.TurnOrdinal))
                CampHealingCommit(simulation,Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Guarded),commands);
        }
        private static void CampHealingBegin(Simulation simulation,List<Command> commands=null,string[] beneficiaries=null)
        {
            var s=simulation.Capture();
            CampHealingCommit(simulation,new Command("camp.healing.begin",CampfireSourceRosterContent.Paladin,s.Revision,CommandKind.BeginFixedEncounter),commands);
            CampHealingReady(simulation,commands,beneficiaries);
        }
        private static void CampHealingAdvance(Simulation simulation,string actor,bool next=false,List<Command> commands=null,string[] beneficiarySelection=null)
        {
            int count=0;
            while(next||simulation.Capture().Encounter.CurrentActor!=actor) {
                CampHealingReady(simulation,commands,beneficiarySelection);
                CampHealingCommit(simulation,Tac(simulation,CommandKind.EndRegularTurn),commands);
                next=false;Require(++count<=10,"Healing route exceeded one actual ten-actor cycle.");
            }
            CampHealingReady(simulation,commands,beneficiarySelection);
        }
        private static void CampHealingReject(Simulation simulation,Authority authority,Command command)
        {
            var frozen=Bytes(simulation);var result=simulation.Execute(authority,command);
            Require(result.Outcome==Outcome.Rejected&&frozen.SequenceEqual(Bytes(simulation)),
                "Rejected healing boundary changed state: "+command.Kind+" / "+result.Code);
        }
        // Select only shared-RNG inputs; every actual injury below is earned by a native Heavy Blow.
        private static uint CampHealingInjurySeed(bool capped=false)
        {
            for(uint seed=1;seed<1000000;seed++) {
                var attack=PlaytestDice.RollD20(seed);if(attack.Natural<15||attack.Natural==20)continue;
                var damage=DiceStream.Draw(attack.NextRandomState,10);int injury=damage.Value+3;
                var heal=DiceStream.Draw(damage.NextState,8);int amount=heal.Value+5;
                if(capped?injury==amount+1:injury>=amount+3)return seed;
            }
            throw new InvalidOperationException("No bounded source injury/heal input sequence.");
        }
        private static Simulation CampHealingInjured(uint seed,bool self=false,string[] beneficiaries=null)
        {
            var simulation=World(CampfireSourceScenario.CreateHealingPolicy(seed));CampHealingBegin(simulation,beneficiaries:beneficiaries);
            string enemy=CampfireSourceScenario.Enemies[5];CampHealingAdvance(simulation,enemy);
            CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
            CampHealingCommit(simulation,CampMeleeAttack(simulation,enemy,self?CampfireSourceRosterContent.Cleric:CampfireSourceRosterContent.Paladin));
            CampHealingAdvance(simulation,CampfireSourceRosterContent.Cleric,beneficiarySelection:beneficiaries);return simulation;
        }
        private static void AddCampfireHealingCases(Dictionary<string,Action> cases,string directory)
        {
            AddCampfireHealingContinuationCases(cases,directory);
            AddCampfireHealingMechanicalCases(cases,directory);
            AddCampfireHealingIntegrityCases(cases,directory);
            cases.Add("campfire_healing_actual_injury_pays_source_costs_and_selected_riders",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                uint seed=CampHealingInjurySeed();var policy=CampfireSourceScenario.CreateHealingPolicy(seed);
                var simulation=CampHealingInjured(seed);var before=simulation.Capture();var codec=new SnapshotCodec();
                var command=CampHealingRite(simulation,paladin,RadianceCurePreference.Poisoned);
                var observed=Bytes(simulation);var options=simulation.DiscoverCommands(CampfireSourceScenario.PlayerAuthority(),cleric)
                    .Where(x=>x.Command.Kind==CommandKind.UseHealingRite&&x.Command.Target==paladin).ToArray();
                Require(options.Length==3&&options.Select(x=>x.Command.HealingRite?.CurePreference??RadianceCurePreference.None).Distinct().Count()==3
                    &&options.All(x=>x.Query.Admissible&&x.Query.Costs.Count==2
                        &&x.Query.Costs.Any(cost=>cost.Kind=="action"&&cost.Amount==1)
                        &&x.Query.Costs.Any(cost=>cost.Kind=="rp"&&cost.ResourceId==cleric&&cost.Amount==2)
                        &&simulation.QueryCommand(CampfireSourceScenario.PlayerAuthority(),x.Command).Admissible
                        &&simulation.AssessCommandFactsV1(CampfireSourceScenario.PlayerAuthority(),x.Command,before.Revision).Admissible)
                    &&observed.SequenceEqual(Bytes(simulation)),"Rite discovery omitted explicit cure variants or disagreed with pure cost/assessment facts.");
                var clericOnly=new Authority("camp.player",new[]{cleric});
                CampHealingReject(simulation,clericOnly,command);
                var restored=new Simulation(policy,codec.Decode(Bytes(simulation)),ExecutionProfile.Laboratory);
                CampHealingCommit(simulation,command);CampHealingCommit(restored,command);
                var after=simulation.Capture();var rite=after.HealingRites.Single();var draw=DiceStream.Draw(before.RandomState,8);
                Require(rite.ActorId==cleric&&rite.TargetId==paladin&&rite.Die==draw.Value+1&&rite.Modifier==4
                    &&rite.RpBefore==9&&rite.RpPaid==2&&rite.RpAfter==7&&rite.ActualGain==rite.Die+4
                    &&rite.RandomBefore==before.RandomState&&rite.RandomAfter==draw.NextState&&rite.WordsConsumed==draw.WordsConsumed
                    &&after.RandomState==draw.NextState&&after.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent
                    &&after.Lives.Single(x=>x.ActorId==paladin).Hp==rite.HpAfter+3
                    &&after.ResonancePools.Single(x=>x.ActorId==cleric).Current==7,
                    "Actual level-four Rite lost d8+4, Action/2RP, shared RNG, or its three distinct source riders.");
                Require(after.SourceRadianceUses.Length==1&&after.SourceAuraHealing.Length==1&&after.MercyHealing.Length==1
                    &&after.SourceRadianceUses.Single().EndedApplicationIds.Count==0
                    &&after.CampfireResources.Zip(before.CampfireResources,(a,b)=>a.Current==b.Current).All(x=>x)
                    &&after.BishopEntry==null&&!after.ConnectedClericRp&&!after.ConnectedClericSettlement,
                    "Source healing fabricated a cure, spent other resources, or substituted earned Cleric/Bishop history.");
                var paid=Bytes(simulation);Require(paid.SequenceEqual(Bytes(restored)),"Actual paid healing diverged after pre-command restore.");
                Require(simulation.Execute(CampfireSourceScenario.PlayerAuthority(),command).Outcome==Outcome.Duplicate&&paid.SequenceEqual(Bytes(simulation)),
                    "Exact healing retry repeated payment, RNG, cure or aura consumption.");
                CampHealingReject(simulation,new Authority("camp.player",Array.Empty<string>()),command);
                CampHealingReject(simulation,clericOnly,command);
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),new Command(command.Id,command.Actor,command.ExpectedRevision,
                    command.Kind,cleric,healingRite:command.HealingRite));
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampHealingRite(simulation,paladin));
                Require(paid.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(paid),ExecutionProfile.Laboratory))),"Consumed healing ledgers failed strict restore.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-healing-paid.ddsave"),after);
            });
            cases.Add("campfire_healing_full_hp_and_actual_rp_exhaustion_do_not_trigger_riders",()=>{
                var simulation=World(CampfireSourceScenario.CreateHealingPolicy(1));CampHealingBegin(simulation);
                string cleric=CampfireSourceRosterContent.Cleric,paladin=CampfireSourceRosterContent.Paladin;
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampHealingRite(simulation,cleric));
                CampHealingAdvance(simulation,cleric);
                var s=simulation.Capture();
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),new Command("camp.heal.wrong-owner",paladin,s.Revision,CommandKind.UseHealingRite,cleric));
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampHealingRite(simulation,CampfireSourceScenario.Enemies[5]));
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampHealingRite(simulation,"camp.unknown"));
                for(int i=0;i<4;i++) {
                    if(i>0)CampHealingAdvance(simulation,cleric,true);
                    var before=simulation.Capture();var command=CampHealingRite(simulation,cleric,i%2==0?(RadianceCurePreference?)null:RadianceCurePreference.None);
                    CampHealingCommit(simulation,command);var after=simulation.Capture();var rite=after.HealingRites.Last();
                    Require(rite.ActualGain==0&&rite.RpPaid==2&&after.ResonancePools.Single(x=>x.ActorId==cleric).Current==7-2*i
                        &&after.RandomState!=before.RandomState&&after.SourceRadianceUses.Length==0&&after.SourceAuraHealing.Length==0&&after.MercyHealing.Length==0,
                        "Full-HP paid Rite skipped payment/RNG or invented positive-gain riders.");
                }
                CampHealingAdvance(simulation,cleric,true);var exhausted=simulation.Capture();
                Require(!exhausted.WorldIntervals.Single(x=>x.ActorId==cleric).ActionSpent,"Exhaustion control did not reach an available actual Action.");
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampHealingRite(simulation,cleric));
                Require(exhausted.HealingRites.Length==4&&exhausted.ResonancePools.Single(x=>x.ActorId==cleric).Current==1,
                    "Finite RP was replenished by calendar turns, selection or full-HP healing.");
            });
            cases.Add("campfire_healing_positive_base_caps_later_riders_but_consumes_mercy",()=>{
                var simulation=CampHealingInjured(CampHealingInjurySeed(true));
                CampHealingCommit(simulation,CampHealingRite(simulation,CampfireSourceRosterContent.Paladin));var s=simulation.Capture();
                var rite=s.HealingRites.Single();var mercy=s.MercyHealing.Single();
                Require(rite.ActualGain>0&&s.SourceRadianceUses.Length==1&&s.SourceAuraHealing.Length==1
                    &&s.Lives.Single(x=>x.ActorId==CampfireSourceRosterContent.Paladin).Hp==40
                    &&mercy.HpBefore==40&&mercy.HpAfter==40&&mercy.ActualGain==0&&mercy.AllowanceConsumed,
                    "Preceding Radiance filled HP but Mercy failed to retain a consumed zero-gain allowance.");
                var codec=new SnapshotCodec();var bytes=Bytes(simulation);
                Require(bytes.SequenceEqual(Bytes(new Simulation(CampfireSourceScenario.CreateHealingPolicy(CampHealingInjurySeed(true)),codec.Decode(bytes),ExecutionProfile.Laboratory))),
                    "Capped consumed allowance changed through restore.");
            });
            cases.Add("campfire_healing_mercy_genuine_selected_recipient_respects_ten_feet",()=>{
                string cleric=CampfireSourceRosterContent.Cleric;uint seed=CampHealingInjurySeed();
                foreach(bool outside in new[]{false,true}) {
                    var simulation=CampHealingInjured(seed,true,new[]{cleric});
                    Require(simulation.Capture().MercySelections.Last().BeneficiaryIds.SequenceEqual(new[]{cleric}),
                        "Actual owner start did not select the injured Cleric.");
                    if(outside)foreach(var point in new[]{new[]{0,1},new[]{0,2},new[]{0,3}}) {
                        CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:point[0],y:point[1]));
                        var pending=TestOnlyClubAttackPolicy.PendingMove(simulation.Capture());
                        while(pending!=null) {
                            var current=simulation.Capture();
                            CampHealingCommit(simulation,new Command("camp.mercy.range.decline."+(current.Revision+1),pending.Reactors[pending.ResponseIndex],
                                current.Revision,CommandKind.RespondOpportunityAttack,pending.Id,combat:new CombatRequest(current.Encounter.CurrentTurnId,choice:false)));
                            pending=TestOnlyClubAttackPolicy.PendingMove(simulation.Capture());
                        }
                    }
                    CampHealingCommit(simulation,CampHealingRite(simulation,cleric));var after=simulation.Capture();
                    Require(after.SourceAuraHealing.Single().Qualification.Qualified&&after.SourceRadianceUses.Single().AdditionalGain==1
                        &&after.MercyHealing.Length==(outside?0:1),
                        "A real selected recipient outside10ft borrowed Mercy, or self Faith acquired Mercy's range.");
                    if(!outside)Require(after.MercyHealing.Single().Qualification.Round==after.Encounter.Round
                        &&after.MercyHealing.Single().Qualification.SelectionCommandId==after.MercySelections.Last().CommandId,
                        "Consumed Mercy did not bind its actual selection/calendar round.");
                }
            });
            cases.Add("campfire_healing_source_self_and_real_twenty_foot_aura_boundary",()=>{
                var self=CampHealingInjured(CampHealingInjurySeed(),true,Array.Empty<string>());
                CampHealingCommit(self,CampHealingRite(self,CampfireSourceRosterContent.Cleric));var healed=self.Capture();
                Require(healed.HealingRites.Single().ActualGain>0&&healed.SourceRadianceUses.Length==1&&healed.SourceAuraHealing.Length==1&&healed.MercyHealing.Length==0,
                    "Actual Cleric self-healing lost its selected source riders or fabricated Mercy beneficiaries.");
                var remote=CampHealingInjured(CampHealingInjurySeed(),false,Array.Empty<string>());
                foreach(var point in new[]{new[]{0,1},new[]{0,2},new[]{0,3},new[]{0,4}}) {
                    CampHealingCommit(remote,Tac(remote,CommandKind.TacticalStep,x:point[0],y:point[1]));
                    var pending=TestOnlyClubAttackPolicy.PendingMove(remote.Capture());
                    while(pending!=null) {
                        var s=remote.Capture();string reactor=pending.Reactors[pending.ResponseIndex];
                        CampHealingCommit(remote,new Command("camp.heal.decline."+(s.Revision+1),reactor,s.Revision,CommandKind.RespondOpportunityAttack,pending.Id,
                            combat:new CombatRequest(s.Encounter.CurrentTurnId,choice:false)));
                        pending=TestOnlyClubAttackPolicy.PendingMove(remote.Capture());
                    }
                }
                var before=remote.Capture();CampHealingCommit(remote,CampHealingRite(remote,CampfireSourceRosterContent.Paladin));var after=remote.Capture();
                Require(after.Actors.Single(x=>x.Id==CampfireSourceRosterContent.Cleric).Y==4&&after.HealingRites.Single().ActualGain>0
                    &&after.SourceRadianceUses.Length==1&&after.SourceAuraHealing.Length==1&&!after.SourceAuraHealing.Single().Qualification.Qualified
                    &&after.SourceAuraHealing.Single().ActualGain==0&&after.RandomState!=before.RandomState,
                    "Actual twenty-foot Rite borrowed the fifteen-foot Aura or ceased to be legal ranged healing.");
            });
        }
    }
}
#endif


