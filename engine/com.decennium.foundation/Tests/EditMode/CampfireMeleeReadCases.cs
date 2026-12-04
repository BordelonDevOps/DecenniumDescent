#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.Linq;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireMeleeReadCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_melee_public_discovery_and_movement_costs_are_pure_and_versioned",()=> {
                var policy=CampfireSourceScenario.CreateMeleePolicy();var simulation=World(policy);
                string paladin=CampfireSourceRosterContent.Paladin;var authority=CampfireSourceScenario.PlayerAuthority();
                var genesis=Bytes(simulation);
                Require(simulation.DiscoverCommands(authority,paladin).Any(x=>x.Command.Kind==CommandKind.BeginFixedEncounter&&x.Query.Admissible)
                    &&genesis.SequenceEqual(Bytes(simulation)),"Melee genesis discovery lost its actual entry or changed state.");
                CampSourceBegin(simulation);SourceClassStance(simulation);
                var move=Tac(simulation,CommandKind.TacticalStep,x:1,y:1);var before=simulation.Capture();var frozen=Bytes(simulation);
                var query=simulation.QueryCommand(authority,move);var assessment=simulation.AssessCommandFactsV1(authority,move,before.Revision);
                Require(query.Supported&&query.Admissible&&assessment.Admissible
                    &&query.Costs.Single().Kind=="movement-feet"&&query.Costs.Single().Amount==5
                    &&frozen.SequenceEqual(Bytes(simulation)),"Actual open five-foot step lost its pure advertised native movement cost.");
                CampSourceCommit(simulation,move);
                Require(simulation.Capture().WorldIntervals.Single(x=>x.ActorId==paladin).MovementSpent-before.WorldIntervals.Single(x=>x.ActorId==paladin).MovementSpent==new RuleQuantity(5),
                    "Actual step payment differed from the query cost.");
                frozen=Bytes(simulation);
                var options=simulation.DiscoverCommands(authority,paladin);
                var attacks=options.Where(x=>x.Command.Kind==CommandKind.AttackMeleeWeapon
                    &&x.Command.Target==CampfireSourceScenario.Enemies[5]&&x.Command.Combat.WeaponGripHands==1&&x.Query.Admissible).ToArray();
                foreach(AttackKnockoutMode knockout in Enum.GetValues(typeof(AttackKnockoutMode)))
                    foreach(PressHitInstruction press in Enum.GetValues(typeof(PressHitInstruction)))
                        Require(attacks.Any(x=>x.Command.Combat.Knockout==knockout&&x.Command.Combat.PressInstruction==press
                            &&x.Command.Combat.WeaponAbility==CharacterAbility.Strength
                            &&x.Command.Combat.WeaponId==paladin+".longsword.1"),"Native discovery omitted an admitted explicit knockout/Press choice.");
                var restricted=new Authority(authority.Principal,new[]{paladin});
                Require(!simulation.QueryCommand(restricted,attacks.First().Command).Admissible
                    &&simulation.DiscoverCommands(new Authority(authority.Principal,Array.Empty<string>()),paladin).Count==0
                    &&frozen.SequenceEqual(Bytes(simulation)),"Discovery or query bypassed current actor/item authority or changed native state.");
                CampSourceCommit(simulation,Tac(simulation,CommandKind.DropProne));
                var stand=Tac(simulation,CommandKind.StandFromProne);before=simulation.Capture();frozen=Bytes(simulation);
                query=simulation.QueryCommand(authority,stand);
                Require(query.Admissible&&query.Costs.Count==1&&query.Costs[0].Kind=="movement-feet"
                    &&query.Costs[0].Amount>0&&frozen.SequenceEqual(Bytes(simulation)),"Actual standing query lost its positive native movement cost or purity.");
                long standingCost=query.Costs[0].Amount;CampSourceCommit(simulation,stand);
                Require(simulation.Capture().WorldIntervals.Single(x=>x.ActorId==paladin).MovementSpent-before.WorldIntervals.Single(x=>x.ActorId==paladin).MovementSpent==new RuleQuantity(standingCost),
                    "Standing spent a different amount from its advertised cost.");
                var old=World(CampfireSourceScenario.CreatePolicy());CampSourceBegin(old);SourceClassStance(old);
                var oldBytes=Bytes(old);var oldQuery=old.QueryCommand(authority,Tac(old,CommandKind.TacticalStep,x:1,y:1));
                Require(old.Capture().WireSchemaVersion==Snapshot.CampfireGenesisSchema&&oldQuery.Admissible&&oldQuery.Costs.Count==0
                    &&old.QueryCommand(authority,CampMeleeAttack(old,paladin,CampfireSourceScenario.Enemies[5],paladin+".longsword.1")).Code=="UnsupportedOperation"
                    &&oldBytes.SequenceEqual(Bytes(old)),"New melee reads changed the accepted wire-117 profile.");
            });
            cases.Add("campfire_melee_crossbow_discovery_and_paid_handling_command_step_use_actual_receipts",()=> {
                var policy=CampfireSourceScenario.CreateMeleePolicy();var simulation=World(policy);
                string soldier=CampfireSourceRosterContent.Soldier,cleric=CampfireSourceRosterContent.Cleric;
                var authority=CampfireSourceScenario.PlayerAuthority();CampSourceBegin(simulation);SourceClassAdvance(simulation,soldier);
                var frozen=Bytes(simulation);
                var drop=simulation.DiscoverCommands(authority,soldier).Single(x=>x.Command.Kind==CommandKind.HandleMeleeWeapon
                    &&x.Command.Target==CampfireSourceRosterContent.SoldierWeaponId&&x.Command.Inventory.Handling==HandlingKind.Drop);
                Require(drop.Query.Admissible&&drop.Query.Costs.Single().Kind=="interaction"&&frozen.SequenceEqual(Bytes(simulation)),
                    "The actual native crossbow was absent from pure first-interaction discovery.");
                var noInventory=new Authority(authority.Principal,new[]{soldier});
                Require(!simulation.QueryCommand(noInventory,drop.Command).Admissible&&frozen.SequenceEqual(Bytes(simulation)),
                    "Crossbow handling query ignored its current inventory authority.");
                CampSourceCommit(simulation,drop.Command);
                var pickup=simulation.DiscoverCommands(authority,soldier).Single(x=>x.Command.Kind==CommandKind.HandleMeleeWeapon
                    &&x.Command.Target==CampfireSourceRosterContent.SoldierWeaponId&&x.Command.Inventory.Handling==HandlingKind.Pickup);
                Require(pickup.Query.Admissible&&pickup.Query.Costs.Any(x=>x.Kind=="interaction"&&x.Amount==1)
                    &&pickup.Query.Costs.Any(x=>x.Kind=="action"&&x.Amount==1),"Grounded native crossbow pickup did not disclose its second-interaction Action cost.");
                var draw=CampMeleeHandle(simulation,soldier,soldier+".dagger.1",HandlingKind.Retrieve);CampSourceCommit(simulation,draw);
                var s=simulation.Capture();frozen=Bytes(simulation);
                var firstOffer=new Command("camp.read.free.offer",soldier,s.Revision,CommandKind.OfferCommandStep,cleric,
                    combat:new CombatRequest(s.Encounter.CurrentTurnId,drop.Command.Id));
                Require(!simulation.QueryCommand(authority,firstOffer).Admissible
                    &&simulation.Execute(authority,firstOffer).Outcome==Outcome.Rejected&&frozen.SequenceEqual(Bytes(simulation)),
                    "A first free interaction was retroactively treated as the later paid Action.");
                var paidOffer=new Command("camp.read.paid.offer",soldier,s.Revision,CommandKind.OfferCommandStep,cleric,
                    combat:new CombatRequest(s.Encounter.CurrentTurnId,draw.Id));
                Require(simulation.QueryCommand(authority,paidOffer).Admissible&&frozen.SequenceEqual(Bytes(simulation)),
                    "The actual second-interaction Action could not support source Command Step.");
                CampSourceCommit(simulation,paidOffer);s=simulation.Capture();var offer=s.CommandStepOffers.Single();
                Require(offer.ActionId==draw.Id&&offer.Status==CommandStepOfferStatus.Pending,"Command Step substituted the wrong handling receipt.");
                var codec=new SnapshotCodec();var bytes=Bytes(simulation);
                var restored=new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory);
                Require(bytes.SequenceEqual(Bytes(restored)),"Paid-handling Command Step failed strict pending restore.");
                var decline=new Command("camp.read.paid.decline",cleric,s.Revision,CommandKind.RespondCommandStep,offer.Id,
                    combat:new CombatRequest(s.Encounter.CurrentTurnId,choice:false));
                CampSourceCommit(restored,decline);
                Require(restored.Capture().CommandStepOffers.Single().Status==CommandStepOfferStatus.Declined,
                    "Restored actual paid-handling offer could not be completed.");
            });
        }
    }
}
#endif
