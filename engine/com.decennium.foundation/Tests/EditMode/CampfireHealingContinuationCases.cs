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
        private static CampfireKnockoutPlan CampHealingKnockoutPlan()
        {
            for(uint seed=1;seed<1000000;seed++) {
                uint random=seed;int hp=40;var damage=new List<int>();
                for(int turn=0;turn<9;turn++) {
                    var attack=PlaytestDice.RollD20(random);if(attack.Natural<15||attack.Natural==20)break;
                    var die=DiceStream.Draw(attack.NextRandomState,10);int applied=die.Value+3;
                    damage.Add(applied);hp-=applied;random=die.NextState;if(hp>0)continue;
                    var wound=PlaytestDice.RollD20(random);if(wound.Natural<10)break;
                    var death=PlaytestDice.RollD20(wound.NextRandomState);
                    if(death.Natural>=2&&death.Natural<=9)return new CampfireKnockoutPlan{Seed=seed,Damage=damage.ToArray()};
                    break;
                }
            }
            throw new InvalidOperationException("No bounded actual knockout/death-save/heal input plan.");
        }
        private static void AddCampfireHealingContinuationCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_healing_real_dying_stable_revival_preparation_continuation_five_paths",()=>{
                string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric,enemy=CampfireSourceScenario.Enemies[5];
                string weapon=paladin+".longsword.1";var plan=CampHealingKnockoutPlan();var codec=new SnapshotCodec();
                var summaries=new List<string>();
                foreach(bool stable in new[]{false,true}) {
                    var policy=CampfireSourceScenario.CreateHealingPolicy(plan.Seed);var simulation=World(policy);
                    var initial=Bytes(simulation);var commands=new List<Command>();CampHealingBegin(simulation,commands);
                    CampHealingAdvance(simulation,enemy,commands:commands);
                    CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1),commands);
                    for(int i=0;i<plan.Damage.Length;i++) {
                        if(i>0)CampHealingAdvance(simulation,enemy,true,commands);
                        CampHealingCommit(simulation,CampMeleeAttack(simulation,enemy,paladin,
                            knockout:i==plan.Damage.Length-1?AttackKnockoutMode.AskIfEligible:AttackKnockoutMode.OrdinaryOutcome),commands);
                        Require(simulation.Capture().MeleeAttacks.Last().Damage.Total==plan.Damage[i],"Actual native injury diverged from selected random inputs.");
                    }
                    var pending=simulation.Capture().MeleeAttacks.Single(x=>x.Pending);
                    var checkpoint=Bytes(simulation);int checkpointCount=commands.Count;
                    CampHealingCommit(simulation,CampfireKnockoutChoice(simulation,enemy,pending.Id,stable,"camp.heal.knockout.answer"),commands);
                    var knocked=simulation.Capture();var zero=knocked.Lives.Single(x=>x.ActorId==paladin);
                    Require(zero.Hp==0&&!zero.Dead&&zero.Stable==stable&&zero.Prone&&!zero.HeldItems.Contains(weapon)
                        &&knocked.PortableEquipment.Single(x=>x.Id==weapon).Placement==PortablePlacement.Ground,
                        "Real knockout did not establish actual zero-HP recovery and physical preparation obligations.");
                    CampHealingAdvance(simulation,cleric,commands:commands);
                    var before=simulation.Capture();var target=before.Lives.Single(x=>x.ActorId==paladin);
                    Require(target.Hp==0&&!target.Dead&&target.Stable==stable&&before.MercyPending==null,
                        "Mandatory unconscious Paladin start softlocked, skipped real life processing or revived without the Rite.");
                    if(!stable)Require(before.LifeEvents.Any(x=>x.ActorId==paladin&&x.Kind==LifeEventKind.DeathSave)
                        &&target.DeathFailures>0,"Dying recovery route skipped the actual intervening death save.");
                    var riteCommand=CampHealingRite(simulation,paladin);CampHealingCommit(simulation,riteCommand,commands);
                    var revived=simulation.Capture();var life=revived.Lives.Single(x=>x.ActorId==paladin);
                    Require(life.Hp>0&&!life.Dead&&!life.Stable&&life.DeathFailures==0&&life.DeathSuccesses==0&&life.StableUntil==null
                        &&life.Prone&&life.LinkedInjuries.SequenceEqual(target.LinkedInjuries)&&!life.HeldItems.Contains(weapon)
                        &&revived.PortableEquipment.Single(x=>x.Id==weapon).Placement==PortablePlacement.Ground
                        &&revived.SourceAuraHealing.Single().Qualification.Qualified
                        &&revived.HealingRites.Single().HpBefore==0&&revived.SourceRadianceUses.Single().AdditionalGain==1,
                        "Rite revival erased Wounds/Prone/equipment obligations or qualified Faith before actual recovery.");
                    CampHealingAdvance(simulation,paladin,commands:commands);
                    CampHealingCommit(simulation,Tac(simulation,CommandKind.StandFromProne),commands);
                    CampHealingCommit(simulation,CampMeleeHandle(simulation,paladin,weapon,HandlingKind.Pickup),commands);
                    CampHealingCommit(simulation,CampMeleeAttack(simulation,paladin,enemy,weapon),commands);
                    var final=simulation.Capture();var expected=Bytes(simulation);
                    Require(!final.Lives.Single(x=>x.ActorId==paladin).Prone&&final.Lives.Single(x=>x.ActorId==paladin).HeldItems.Contains(weapon)
                        &&final.MeleeAttacks.Last().AttackerId==paladin&&final.ResonancePools.Single(x=>x.ActorId==cleric).Current==7
                        &&commands.Count>=49,"Connected recovery skipped actual paid preparation or continued attack.");
                    for(int mode=0;mode<5;mode++) {
                        var path=mode==0?World(CampfireSourceScenario.CreateHealingPolicy(plan.Seed))
                            :new Simulation(CampfireSourceScenario.CreateHealingPolicy(plan.Seed),codec.Decode(mode==2?checkpoint:initial),ExecutionProfile.Laboratory);
                        foreach(var command in commands.Skip(mode==2?checkpointCount:0)) {
                            CampSourceCommit(path,command);
                            if(mode==3) {
                                var bytes=Bytes(path);
                                Require(path.Execute(CampSourceAuthority(command.Actor),command).Outcome==Outcome.Duplicate&&bytes.SequenceEqual(Bytes(path)),
                                    "Exact recovery retry repeated selection, RNG, injury, payment, healing or handling.");
                            }
                            if(mode==4)path=new Simulation(CampfireSourceScenario.CreateHealingPolicy(plan.Seed),codec.Decode(Bytes(path)),ExecutionProfile.Laboratory);
                        }
                        Require(expected.SequenceEqual(Bytes(path)),"Complete "+(stable?"Stable":"Dying")+" recovery mode "+mode+" diverged.");
                        new FileSaveStore().Save(Path.Combine(directory,"campfire-healing-"+(stable?"stable":"dying")+"-path-"+mode+".ddsave"),path.Capture());
                    }
                    summaries.Add((stable?"Stable":"Dying")+": Commands="+commands.Count+"; bytes="+expected.Length+"; five complete paths match.");
                }
                summaries.Add("Fresh; restored genesis; restored genuine pending knockout; exact retry after every command; restore after every command.");
                summaries.Add("Actual native injury, mandatory life processing, paid healing, standing, weapon pickup and continued melee; no synthetic history or complete-fight claim.");
                File.WriteAllLines(Path.Combine(directory,"campfire-healing-five-paths.txt"),summaries);
            });
            cases.Add("campfire_healing_mercy_pending_zero_selection_authority_and_version_boundaries",()=>{
                var policy=CampfireSourceScenario.CreateHealingPolicy();var simulation=World(policy);var codec=new SnapshotCodec();
                var genesis=simulation.Capture();Require(genesis.WireSchemaVersion==119&&genesis.MercyPending==null&&genesis.MercySelections.Length==0,
                    "Healing genesis fabricated a first-turn Mercy selection.");
                CampHealingCommit(simulation,new Command("camp.heal.pending.begin",CampfireSourceRosterContent.Paladin,genesis.Revision,CommandKind.BeginFixedEncounter));
                var pending=simulation.Capture();Require(pending.MercyPending!=null&&pending.MercyPending.TurnOrdinal==pending.Encounter.TurnOrdinal
                    &&pending.MercyPending.Round==pending.Encounter.RoundAt(pending.Encounter.TurnOrdinal),"Actual owner start failed to produce the pending selection.");
                var bytes=Bytes(simulation);var restored=new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory);
                Require(bytes.SequenceEqual(Bytes(restored)),"Pending Mercy choice did not strictly restore.");
                var authority=CampfireSourceScenario.PlayerAuthority();var selections=simulation.DiscoverCommands(authority,CampfireSourceRosterContent.Paladin);
                Require(selections.Count==8&&selections.All(x=>x.Command.Kind==CommandKind.SelectMercyBeneficiaries&&x.Query.Admissible&&x.Query.Costs.Count==0
                        &&simulation.QueryCommand(authority,x.Command).Admissible&&simulation.AssessCommandFactsV1(authority,x.Command,pending.Revision).Admissible)
                    &&selections.Any(x=>x.Command.MercySelection.BeneficiaryIds.Count==0)&&selections.Any(x=>x.Command.MercySelection.BeneficiaryIds.Count==3)
                    &&simulation.DiscoverCommands(new Authority(authority.Principal,Array.Empty<string>()),CampfireSourceRosterContent.Paladin).Count==0
                    &&bytes.SequenceEqual(Bytes(simulation)),"Pending Mercy discovery omitted a real0–3 choice, bypassed authority, advertised costs or mutated state.");
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),Tac(simulation,CommandKind.EndRegularTurn));
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Guarded));
                CampHealingReject(simulation,new Authority("camp.player",new[]{CampfireSourceRosterContent.Cleric}),CampHealingSelection(simulation));
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampHealingSelection(simulation,CampfireSourceScenario.Enemies[5]));
                var zero=CampHealingSelection(simulation);CampHealingCommit(simulation,zero);CampHealingCommit(restored,zero);
                var after=simulation.Capture();Require(after.MercyPending==null&&after.MercySelections.Single().BeneficiaryIds.Count==0
                    &&after.RandomState==pending.RandomState&&!after.WorldIntervals.Single(x=>x.ActorId==CampfireSourceRosterContent.Paladin).ActionSpent
                    &&Bytes(simulation).SequenceEqual(Bytes(restored)),"Zero selection cost resources, invented beneficiaries, or diverged after pending restore.");
                var settled=Bytes(simulation);Require(simulation.Execute(CampfireSourceScenario.PlayerAuthority(),zero).Outcome==Outcome.Duplicate&&settled.SequenceEqual(Bytes(simulation)),
                    "Exact zero-selection retry created another selection or changed allowances.");
                CampHealingReject(simulation,new Authority("camp.player",Array.Empty<string>()),zero);
                var conflict=new Command(zero.Id,zero.Actor,zero.ExpectedRevision,zero.Kind,zero.Target,
                    mercySelection:new MercySelectionRequest(new[]{CampfireSourceRosterContent.Paladin}));
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),conflict);
                CampHealingAdvance(simulation,CampfireSourceRosterContent.Paladin,true);
                Require(simulation.Capture().MercySelections.Length==2&&simulation.Capture().MercySelections.Last().Offer.Round>after.MercySelections.Single().Offer.Round,
                    "Next actual owner start failed to use its new owning round.");
                foreach(bool melee in new[]{false,true}) {
                    var oldPolicy=melee?CampfireSourceScenario.CreateMeleePolicy():CampfireSourceScenario.CreatePolicy();
                    var old=World(oldPolicy);var oldBytes=Bytes(old);
                    Require(old.Capture().WireSchemaVersion==(melee?118:117)&&old.Capture().MercyPending==null&&old.Capture().MercySelections.Length==0
                        &&oldBytes.SequenceEqual(Bytes(new Simulation(oldPolicy,codec.Decode(oldBytes),ExecutionProfile.Laboratory))),
                        "Accepted117/118 factory or save acquired119 Mercy state.");
                    Throws<ArgumentException>(()=>new Simulation(oldPolicy,codec.Decode(bytes),ExecutionProfile.Laboratory));
                }
            });
        }
    }
}
#endif
