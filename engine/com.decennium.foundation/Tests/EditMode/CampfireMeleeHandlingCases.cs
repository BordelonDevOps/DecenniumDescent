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
        private static void CampHandlingStance(Simulation simulation)
        {
            var s=simulation.Capture();
            if(!s.Stances.Any(x=>x.ActorId==s.Encounter.CurrentActor&&x.TurnOrdinal==s.Encounter.TurnOrdinal))
                CampSourceCommit(simulation,Tac(simulation,CommandKind.SelectCombatStance,stance:(int)CombatStance.Guarded));
        }

        private static void CampHandlingAdvance(Simulation simulation,string actor,bool next=false)
        {
            int count=0;
            while(next||simulation.Capture().Encounter.CurrentActor!=actor) {
                CampHandlingStance(simulation);CampSourceCommit(simulation,Tac(simulation,CommandKind.EndRegularTurn));
                next=false;Require(++count<=10,"Handling route exceeded one actual roster cycle.");
            }
            CampHandlingStance(simulation);
        }

        private static void CampHandlingReadAndCommit(Simulation simulation,Command command,params string[] costs)
        {
            var frozen=Bytes(simulation);var authority=CampSourceAuthority(command.Actor);
            var query=simulation.QueryCommand(authority,command);
            var facts=simulation.AssessCommandFactsV1(authority,command,simulation.Capture().Revision);
            Require(query.Supported&&query.Admissible&&facts.Admissible&&facts.InitialEligibility==true
                &&query.Costs.All(x=>x.Amount==1&&x.ResourceId=="")
                &&query.Costs.Select(x=>x.Kind).OrderBy(x=>x,StringComparer.Ordinal)
                    .SequenceEqual(costs.OrderBy(x=>x,StringComparer.Ordinal))
                &&frozen.SequenceEqual(Bytes(simulation)),
                "Handling query/assessment differed from the native command or changed state: "+command.Kind+" "+query.Code);
            CampSourceCommit(simulation,command);
        }

        private static string CampHandlingItem(Simulation simulation,string actor,string profile)
            =>simulation.Capture().PortableEquipment.Single(x=>x.OwnerId==actor&&x.ProfileId==profile).Id;

        private static void AddCampfireMeleeHandlingCases(Dictionary<string,Action> cases,string directory)
        {
            var codec=new SnapshotCodec();
            cases.Add("campfire_melee_paladin_shield_costs_actual_two_hand_use_and_free_grip_release",()=> {
                var policy=CampfireSourceScenario.CreateMeleePolicy(SeedForNatural(18));var simulation=World(policy);
                string paladin=CampfireSourceScenario.Party[0],enemy=CampfireSourceScenario.Enemies[5];
                string sword=CampHandlingItem(simulation,paladin,"martial-melee-weapons.longsword");
                string shield=CampHandlingItem(simulation,paladin,"armor-and-shields.shield");
                CampSourceBegin(simulation);CampHandlingStance(simulation);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
                RejectUnchanged(simulation,CampfireSourceScenario.PlayerAuthority(),
                    CampMeleeAttack(simulation,paladin,enemy,sword,hands:2),"SourceMeleeSupportingHandUnavailable");
                RejectUnchanged(simulation,CampfireSourceScenario.PlayerAuthority(),
                    Portable(simulation,CommandKind.HandlePortableEquipment,shield,handling:HandlingKind.Drop,actor:paladin),"ShieldMustBeDoffedToDrop");
                CampHandlingReadAndCommit(simulation,Portable(simulation,CommandKind.DoffPortableShield,shield,actor:paladin),"action");
                var doffed=simulation.Capture();
                Require(doffed.WorldIntervals.Single(x=>x.ActorId==paladin).ActionSpent
                    &&doffed.PortableEquipment.Single(x=>x.Id==shield).Placement==PortablePlacement.Carried
                    &&doffed.PortableEquipment.Single(x=>x.Id==shield).HeldHands==1,
                    "Paladin shield doff did not spend an Action and leave the actual shield held.");
                CampHandlingReadAndCommit(simulation,Portable(simulation,CommandKind.HandlePortableEquipment,shield,
                    handling:HandlingKind.Drop,actor:paladin),"interaction");
                Require(simulation.Capture().WorldIntervals.Single(x=>x.ActorId==paladin).Interactions==1
                    &&simulation.Capture().PortableEquipment.Single(x=>x.Id==shield).Placement==PortablePlacement.Ground
                    &&!simulation.Capture().Lives.Single(x=>x.ActorId==paladin).HeldItems.Contains(shield),
                    "Whole-shield drop was free or retained a held shield.");
                CampHandlingAdvance(simulation,paladin,true);
                var checkpoint=Bytes(simulation);var restored=new Simulation(policy,codec.Decode(checkpoint),ExecutionProfile.Laboratory);
                var attack=CampMeleeAttack(simulation,paladin,enemy,sword,hands:2);
                CampHandlingReadAndCommit(simulation,attack,"action");CampSourceCommit(restored,attack);
                var after=simulation.Capture();var hit=after.MeleeAttacks.Single();
                Require(hit.Attack.Hit&&hit.Damage.Provenance.Source.PhysicalWeaponId==sword
                    &&hit.Damage.Provenance.Source.GripHands==2&&hit.Damage.Provenance.Groups.First().DieSides==10
                    &&after.MeleeWeaponReadiness.Single(x=>x.ItemId==sword).GripHands==2,
                    "Lawfully cleared hands did not produce the actual versatile longsword attack and grip.");
                var release=new Command("camp.release."+(after.Revision+1),paladin,after.Revision,CommandKind.ReleaseMeleeGrip,sword);
                CampHandlingReadAndCommit(simulation,release);CampSourceCommit(restored,release);
                after=simulation.Capture();
                Require(after.WorldIntervals.Single(x=>x.ActorId==paladin).ActionSpent
                    &&after.WorldIntervals.Single(x=>x.ActorId==paladin).Interactions==0
                    &&after.MeleeWeaponReadiness.Single(x=>x.ItemId==sword).GripHands==1
                    &&after.PortableEquipment.Single(x=>x.Id==sword).Placement==PortablePlacement.Carried
                    &&after.Lives.Single(x=>x.ActorId==paladin).HeldItems.Contains(sword)
                    &&Bytes(simulation).SequenceEqual(Bytes(restored)),
                    "Support-hand release spent an interaction, dropped the whole sword, or changed after restore.");
                CampHandlingReadAndCommit(simulation,CampMeleeHandle(simulation,paladin,sword,HandlingKind.Drop),"interaction");
                after=simulation.Capture();var body=after.Actors.Single(x=>x.Id==paladin);var grounded=after.PortableEquipment.Single(x=>x.Id==sword);
                Require(after.WorldIntervals.Single(x=>x.ActorId==paladin).Interactions==1
                    &&after.MeleeWeaponReadiness.Single(x=>x.ItemId==sword).Kind==WeaponReadinessKind.Ground
                    &&grounded.GroundX==body.X&&grounded.GroundY==body.Y&&!after.Lives.Single(x=>x.ActorId==paladin).HeldItems.Contains(sword),
                    "Whole-sword drop did not pay interaction and synchronize readiness, life and physical position.");
                var final=Bytes(simulation);
                Require(final.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(final),ExecutionProfile.Laboratory))),"Grounded longsword did not strictly restore.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-melee-paladin-handling.ddsave"),after);
            });

            cases.Add("campfire_melee_soldier_crossbow_drop_body_dagger_and_pickup_pay_real_handling",()=> {
                var policy=CampfireSourceScenario.CreateMeleePolicy(SeedForNatural(18));var simulation=World(policy);
                string soldier=CampfireSourceScenario.Party[2],dagger=CampHandlingItem(simulation,soldier,"simple-melee-weapons.dagger");
                string crossbow=simulation.Capture().RepeatingCrossbows.Single().Id;
                CampSourceBegin(simulation);CampHandlingAdvance(simulation,soldier);
                RejectUnchanged(simulation,CampfireSourceScenario.PlayerAuthority(),CampMeleeHandle(simulation,soldier,dagger,HandlingKind.Retrieve),"HandlingHandRequired");
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:3,y:1));
                var drop=CampMeleeHandle(simulation,soldier,crossbow,HandlingKind.Drop);
                CampHandlingReadAndCommit(simulation,drop,"interaction");
                var dropped=simulation.Capture();var crossbowOnGround=dropped.RepeatingCrossbows.Single();
                Require(crossbowOnGround.HeldBy==""&&crossbowOnGround.GripHands==0
                    &&crossbowOnGround.CellX==3&&crossbowOnGround.CellY==1
                    &&!dropped.Lives.Single(x=>x.ActorId==soldier).HeldItems.Contains(crossbow)
                    &&dropped.WorldIntervals.Single(x=>x.ActorId==soldier).Interactions==1
                    &&!dropped.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent,
                    "The original crossbow did not really leave the Soldier's hand on the first interaction.");
                CampHandlingReadAndCommit(simulation,CampMeleeHandle(simulation,soldier,dagger,HandlingKind.Retrieve),"interaction","action");
                var drawn=simulation.Capture();
                Require(drawn.WorldIntervals.Single(x=>x.ActorId==soldier).ActionSpent
                    &&drawn.WorldIntervals.Single(x=>x.ActorId==soldier).Interactions==2
                    &&drawn.MeleeWeaponReadiness.Single(x=>x.ItemId==dagger).Kind==WeaponReadinessKind.Held
                    &&drawn.Lives.Single(x=>x.ActorId==soldier).HeldItems.Contains(dagger)
                    &&drawn.PortableEquipment.Single(x=>x.Id==dagger).ParentId=="",
                    "Drawing the actual body-stowed dagger invented a container or bypassed the second-interaction Action.");
                CampHandlingAdvance(simulation,soldier,true);
                CampHandlingReadAndCommit(simulation,CampMeleeAttack(simulation,soldier,CampfireSourceScenario.Enemies[5],dagger,CharacterAbility.Dexterity),"action");
                var hit=simulation.Capture().MeleeAttacks.Single();
                Require(hit.WeaponId==dagger&&hit.Damage.Provenance.Source.PhysicalWeaponId==dagger
                    &&hit.Damage.Provenance.Source.AttackAbility==CharacterAbility.Dexterity
                    &&simulation.Capture().RepeatingCrossbows.Single().HeldBy=="",
                    "Soldier melee substituted its original crossbow or a fixture weapon for the actual dagger.");
                CampHandlingReadAndCommit(simulation,CampMeleeHandle(simulation,soldier,dagger,HandlingKind.Stow),"interaction");
                Require(simulation.Capture().MeleeWeaponReadiness.Single(x=>x.ItemId==dagger).Kind==WeaponReadinessKind.BodyStowed
                    &&!simulation.Capture().Lives.Single(x=>x.ActorId==soldier).HeldItems.Contains(dagger),"Body stow retained held readiness.");
                RejectUnchanged(simulation,CampfireSourceScenario.PlayerAuthority(),CampMeleeHandle(simulation,soldier,crossbow,HandlingKind.Pickup),"ActionAlreadySpent");
                CampHandlingAdvance(simulation,soldier,true);
                CampHandlingReadAndCommit(simulation,CampMeleeHandle(simulation,soldier,crossbow,HandlingKind.Pickup),"interaction");
                var recovered=simulation.Capture();var original=recovered.RepeatingCrossbows.Single();
                Require(original.Id==crossbow&&original.HeldBy==soldier&&original.GripHands==1&&original.CellX==3&&original.CellY==1
                    &&original.LoadedBoltLots.Count==0&&recovered.AmmunitionLots.Single().AvailableQuantity==30
                    &&recovered.Lives.Single(x=>x.ActorId==soldier).HeldItems.Contains(crossbow),
                    "Native pickup changed the actual crossbow, ammunition, hand count or current position.");
                RejectUnchanged(simulation,CampfireSourceScenario.PlayerAuthority(),CampMeleeHandle(simulation,soldier,crossbow,HandlingKind.Stow),"CrossbowBodyStorageUnavailable");
                var bytes=Bytes(simulation);
                Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),"Body-stowed dagger/native crossbow pickup did not strictly restore.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-melee-soldier-handling.ddsave"),recovered);
            });

            cases.Add("campfire_melee_lost_warhammer_blocks_heavy_blow_and_retries_require_current_inventory",()=> {
                var policy=CampfireSourceScenario.CreateMeleePolicy(SeedForNatural(18));var simulation=World(policy);
                string enemy=CampfireSourceScenario.Enemies[1],soldier=CampfireSourceScenario.Party[2];
                string hammer=CampHandlingItem(simulation,enemy,"martial-melee-weapons.warhammer");
                CampSourceBegin(simulation);CampHandlingAdvance(simulation,enemy);
                CampSourceCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:3,y:1));
                var before=Bytes(simulation);var ready=simulation.QueryCommand(CampfireSourceScenario.EnemyAuthority(),CampMeleeAttack(simulation,enemy,soldier));
                Require(ready.Admissible&&before.SequenceEqual(Bytes(simulation)),"Actual held Heavy Blow was unavailable before weapon loss.");
                var drop=CampMeleeHandle(simulation,enemy,hammer,HandlingKind.Drop);
                CampHandlingReadAndCommit(simulation,drop,"interaction");
                var frozen=Bytes(simulation);
                var noInventory=new Authority("camp.enemies",CampfireSourceScenario.Enemies,false,true,Array.Empty<string>(),CampfireSourceScenario.Enemies);
                RejectUnchanged(simulation,noInventory,drop,"InventoryNotAuthorized");
                Require(simulation.Execute(CampfireSourceScenario.EnemyAuthority(),drop).Outcome==Outcome.Duplicate
                    &&frozen.SequenceEqual(Bytes(simulation)),"Authorized exact weapon-drop retry changed the held/ground state or budget.");
                var restored=new Simulation(policy,codec.Decode(frozen),ExecutionProfile.Laboratory);
                foreach(var path in new[]{simulation,restored}) {
                    var strike=CampMeleeAttack(path,enemy,soldier);var current=Bytes(path);
                    var query=path.QueryCommand(CampfireSourceScenario.EnemyAuthority(),strike);
                    var facts=path.AssessCommandFactsV1(CampfireSourceScenario.EnemyAuthority(),strike,path.Capture().Revision);
                    Require(!query.Admissible&&query.Code=="SourceMeleeWeaponNotHeld"&&!facts.Admissible
                        &&facts.Constraint?.NativeCode=="SourceMeleeWeaponNotHeld"&&current.SequenceEqual(Bytes(path)),
                        "A current or restored dropped warhammer still admitted the declared Heavy Blow feature.");
                    RejectUnchanged(path,CampfireSourceScenario.EnemyAuthority(),strike,"SourceMeleeWeaponNotHeld");
                    CampHandlingReadAndCommit(path,CampMeleeHandle(path,enemy,hammer,HandlingKind.Pickup),"interaction","action");
                    Require(path.Capture().MeleeWeaponReadiness.Single(x=>x.ItemId==hammer).GripHands==1
                        &&path.Capture().WorldIntervals.Single(x=>x.ActorId==enemy).ActionSpent,
                        "Actual weapon pickup invented a two-hand regrip or omitted its second-interaction Action.");
                    CampHandlingAdvance(path,enemy,true);
                    CampHandlingReadAndCommit(path,CampMeleeAttack(path,enemy,soldier),"action");
                }
                var final=simulation.Capture();var hit=final.MeleeAttacks.Single();
                Require(hit.WeaponId=="deep-dwarf.heavy-blow"&&hit.Damage.Provenance.Source.PhysicalWeaponId==hammer
                    &&hit.Damage.Provenance.Source.GripHands==2&&hit.Damage.Provenance.Source.BaseAttackModifier==5
                    &&hit.Damage.Provenance.Source.BaseDamageModifier==2
                    &&final.MeleeWeaponReadiness.Single(x=>x.ItemId==hammer).GripHands==2
                    &&Bytes(simulation).SequenceEqual(Bytes(restored)),
                    "Recovered actual warhammer did not regrip through the later lawful Heavy Blow use or replay identically.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-melee-heavy-blow-handling.ddsave"),final);
            });
        }
    }
}
#endif
