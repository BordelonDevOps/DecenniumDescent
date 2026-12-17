#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireTenShotCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_ten_shot_native",()=>{
                var policy=CampfireSourceScenario.CreateTenShotPolicy();
                var sim=new Simulation(policy,policy.Initial(),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                var player=CampfireSourceScenario.PlayerAuthority();
                var start=sim.Capture();var bow=ApproachCrossbow(start);var lot=CampfireSourceRosterContent.SoldierAmmoLotId;
                void Stock(int loaded,int reserve,int spent) {
                    var state=sim.Capture();var item=ApproachCrossbow(state);
                    Require(item.ProfileId==CampfireTenShotProfile.WeaponProfileId&&item.GripHands==2
                        &&item.HeldBy==ApproachSoldier&&item.LoadedBoltLots.SequenceEqual(Enumerable.Repeat(lot,loaded))
                        &&ApproachReserve(state)==reserve&&state.RangedAttacks.Length==spent
                        &&state.RangedAttacks.All(x=>x.AmmunitionLotId==lot)&&loaded+reserve+spent==30,
                        "Unexpected Soldier grip, stock or provenance at revision "+state.Revision);
                }
                void Restore(string name) {
                    var bytes=Bytes(sim);EntrySave(sim,Path.Combine(directory,name+".ddsave"));
                    var restored=new CampfireSourceSession(saved:bytes);
                    Require(bytes.SequenceEqual(restored.Save())&&CampfireTenShotProfile.IsSelected(restored.Capture()),
                        "Ten-shot restore changed the active profile or bytes at "+name);
                }
                Stock(10,20,0);Restore("ten-shot-fresh");
                var legacy=World(CampfireSourceScenario.CreateCompletionPolicy());var old=legacy.Capture();
                var oldBow=ApproachCrossbow(old);var oldBytes=Bytes(legacy);
                Require(start.Revision==0&&start.WireSchemaVersion==134&&start.TestOnly&&CampfireTenShotProfile.IsSelected(start)
                    &&!start.PortableEquipment.Any(x=>x.OwnerId==ApproachSoldier&&x.ProfileId=="armor-and-shields.shield")
                    &&!start.Lives.Single(x=>x.ActorId==ApproachSoldier).HeldItems.Contains(ApproachShield)
                    &&CampfireTenShotProfile.Capacity(start,bow)==10&&CampfireTenShotProfile.Capacity(old,oldBow)==5
                    &&oldBow.GripHands==1&&oldBow.LoadedBoltLots.Count==0&&ApproachReserve(old)==30
                    &&ApproachShieldState(old).Placement==PortablePlacement.Worn
                    &&oldBytes.SequenceEqual(new CampfireSourceSession(saved:oldBytes,tenShot:true).Save()),
                    "Legacy profile changed or fresh successor supplied the wrong equipment.");
                var description=new SoldierSniperCommandsV1(sim).Describe(player,ApproachSoldier,0).Weapons.Single();
                Require(description.MagazineCapacity==10&&description.Loaded.Count==10
                    &&description.Loaded.All(x=>x.LotId==lot)&&new SoldierSniperCommandsV1(legacy)
                        .Describe(player,ApproachSoldier,0).Weapons.Single().MagazineCapacity==5,
                    "Authorized weapon description does not reflect its own version.");
                Throws<ArgumentException>(()=>bow.WithMagazine(Enumerable.Repeat(lot,11).ToArray()));
                Throws<ArgumentException>(()=>oldBow.WithMagazine(Enumerable.Repeat(lot,6).ToArray()));
                var wrong=start.Copy();wrong.RepeatingCrossbows=new[]{oldBow};
                wrong.AmmunitionLots=old.AmmunitionLots;
                Throws<ArgumentException>(()=>Validation.Snapshot(wrong));
                wrong=old.Copy();wrong.RepeatingCrossbows=new[]{bow};wrong.AmmunitionLots=start.AmmunitionLots;
                Throws<ArgumentException>(()=>Validation.Snapshot(wrong));
                wrong=start.Copy();wrong.AmmunitionLots=old.AmmunitionLots;
                Throws<ArgumentException>(()=>Validation.Snapshot(wrong));
                TenShotBadWireCount(Bytes(sim),bow,11);TenShotBadWireCount(oldBytes,oldBow,6);
                // A full ten-shot load has no ordinary reload to interrupt. Exercise
                // cancellation on the genuine empty completion predecessor instead.
                var oldPolicy=CampfireSourceScenario.CreateCompletionPolicy();
                ApproachOwnStart(legacy);
                ApproachPending(legacy,ApproachChoice(oldPolicy,legacy,CommandKind.DoffPortableShield),6,true);
                ApproachAdvance(legacy,6);
                ApproachPending(legacy,ApproachChoice(oldPolicy,legacy,CommandKind.HandlePortableEquipment,
                    c=>c.Inventory.Handling==HandlingKind.Drop&&c.Target==ApproachShield),1,false);
                ApproachAdvance(legacy,1);ApproachOwnStart(legacy);
                var oldReload=ApproachChoice(oldPolicy,legacy,CommandKind.ReloadRepeatingCrossbow);
                Require(oldReload.Ranged.Amount==5,"Legacy reload amount changed.");
                ApproachPending(legacy,oldReload,6,true);ApproachAdvance(legacy,2);
                ApproachCommit(legacy,ApproachChoice(oldPolicy,legacy,CommandKind.CancelCampfireActivity));
                Require(ApproachCrossbow(legacy.Capture()).LoadedBoltLots.Count==0&&ApproachReserve(legacy.Capture())==30
                    &&ApproachInterval(legacy.Capture()).ActionSpent&&legacy.Capture().SourceApproach.PendingActivity==null,
                    "Cancelling an ordinary reload moved bolts or refunded its Action.");

                // Only admitted commands construct the fight. Defenders hold position
                // on purpose, isolating ammunition consumption from opponent tactics.
                Command Find(string actor,CommandKind kind,Func<Command,bool> choose=null) {
                    var grant=CampfireSourceScenario.Enemies.Contains(actor)?CampfireSourceScenario.EnemyAuthority():player;
                    return policy.DiscoverCommands(sim.Capture(),grant,actor)
                        .FirstOrDefault(c=>c.Kind==kind&&(choose==null||choose(c))&&sim.QueryCommand(grant,c).Admissible);
                }
                void Play(Command command) {
                    Require(command!=null,"Missing native choice at revision "+sim.Capture().Revision);
                    var result=sim.Execute(EntryGrant(command),command);
                    Require(result.Outcome==Outcome.Committed,command.Kind+" failed at revision "+command.ExpectedRevision+": "+result.Code);
                }
                void ReachTurn(string wanted,bool advance) {
                    if(advance)Play(Find(sim.Capture().Encounter.CurrentActor,CommandKind.EndRegularTurn));
                    for(int i=0;i<10;i++) {
                        var state=sim.Capture();var actor=state.Encounter.CurrentActor;
                        if(state.MercyPending!=null)Play(Find(CampfireSourceRosterContent.Paladin,CommandKind.SelectMercyBeneficiaries,
                            c=>c.MercySelection.BeneficiaryIds.Count==0));
                        var stance=Find(actor,CommandKind.SelectCombatStance,c=>c.Combat.Stance==(int)CombatStance.Guarded);
                        if(stance!=null)Play(stance);
                        if(actor==wanted)return;
                        Play(Find(actor,CommandKind.EndRegularTurn));
                    }
                    throw new Exception("No turn for "+wanted);
                }
                void SoldierTurn(bool advance)=>ReachTurn(ApproachSoldier,advance);
                void Branch(Action test) {
                    var main=sim;var original=policy;
                    policy=CampfireSourceScenario.CreateTenShotPolicy();
                    sim=new Simulation(policy,new SnapshotCodec().Decode(Bytes(main)),ExecutionProfile.Laboratory,CommandVerification.VerifiedPrefix);
                    test();sim=main;policy=original;
                }
                Command Reload(int count) {
                    var state=sim.Capture();
                    return new Command("camp.test.reload."+state.Revision+"."+count,ApproachSoldier,state.Revision,
                        CommandKind.ReloadRepeatingCrossbow,ranged:new RangedRequest(state.Encounter.CurrentTurnId,bow.Id,lot,count));
                }
                Play(Find(ApproachSoldier,CommandKind.BeginCampfireApproach));
                Play(Find(ApproachSoldier,CommandKind.DeclareCampfireOpening,c=>c.CampfireOpening.Intent.Kind==CommandKind.SniperShot));
                if(sim.Capture().SourceApproach.Phase==CampfireApproachPhase.InitiativeChoice)
                    Play(Find(ApproachSoldier,CommandKind.ResolveCampfireInitiativeTie));
                Play(Find(ApproachSoldier,CommandKind.DiscardCampfireOpening));
                SoldierTurn(false);
                RejectUnchanged(sim,player,Reload(1),"MagazineFull");
                for(int x=4;x<=9;x++) {
                    Command Move()=>Find(ApproachSoldier,CommandKind.TacticalStep,c=>c.X==x&&c.Y==3);
                    var step=Move();if(step==null){SoldierTurn(true);step=Move();}
                    Play(step);
                }
                Stock(10,20,0);
                var kinds=new[]{CommandKind.AttackRepeatingCrossbow,CommandKind.SniperShot,CommandKind.WarningShot,
                    CommandKind.CoveringFire,CommandKind.AttackRepeatingCrossbow,CommandKind.AttackRepeatingCrossbow};
                for(int i=0;i<kinds.Length;i++) {
                    if(i>0)SoldierTurn(true);
                    if(i==1) {
                        RejectUnchanged(sim,player,Reload(2),"ReloadExceedsMagazineCapacity");
                        Require(Find(ApproachSoldier,CommandKind.ReloadRepeatingCrossbow)?.Ranged.Amount==1,
                            "A one-bolt gap offered more than one bolt.");
                    }
                    var shot=Find(ApproachSoldier,kinds[i]);Require(shot!=null,"Missing actual attack option: "+kinds[i]);
                    Play(shot);Stock(9-i,20,i+1);
                    Require(ApproachInterval(sim.Capture()).ActionSpent,"Firing did not spend the Action.");
                    if(i==0) {
                        ApproachDuplicate(sim,shot);Restore("ten-shot-nine-left");
                        Branch(()=>{
                            Play(Find(ApproachSoldier,CommandKind.DesignateOverwatch,c=>c.X==10&&c.Y==5));
                            string dwarf=CampfireSourceScenario.Enemies[1];ReachTurn(dwarf,true);
                            Play(Find(dwarf,CommandKind.TacticalStep,c=>c.X==10&&c.Y==6));
                            var accept=Find(ApproachSoldier,CommandKind.RespondOverwatch,c=>c.Combat.Choice);
                            Play(accept);Stock(8,20,2);ApproachDuplicate(sim,accept);
                            var after=sim.Capture();
                            Require(!ApproachInterval(after).ReactionAvailable&&after.RangedAttacks.Last().Damage.Amendment.AttackKind=="overwatch",
                                "Overwatch did not spend its reaction and one real bolt.");
                            Restore("ten-shot-overwatch");
                        });
                        Branch(()=>{
                            Command Handle(string item,HandlingKind kind)=>Find(ApproachSoldier,CommandKind.HandleMeleeWeapon,
                                c=>c.Target==item&&c.Inventory.Handling==kind);
                            Play(Handle(bow.Id,HandlingKind.Drop));SoldierTurn(true);
                            Play(Handle(ApproachSoldier+".dagger.1",HandlingKind.Retrieve));
                            Play(Handle(bow.Id,HandlingKind.Pickup));
                            SoldierTurn(true); // The second interaction spent the preceding Action.
                            Require(ApproachCrossbow(sim.Capture()).GripHands==1,"A dagger and crossbow were both held in two hands.");
                            RejectUnchanged(sim,player,Reload(1),"LoadingHandRequired");
                            var oneHanded=policy.DiscoverCommands(sim.Capture(),player,ApproachSoldier)
                                .First(c=>c.Kind==CommandKind.AttackRepeatingCrossbow);
                            RejectUnchanged(sim,player,oneHanded,"TwoHandsRequired");
                        });
                    }
                }
                SoldierTurn(true);RejectUnchanged(sim,player,Reload(6),"ReloadExceedsActionLimit");
                // Isolated amount predicate only. This detached copy is deliberately
                // not a playable state, a submitted command or a saved encounter.
                var low=sim.Capture();low.AmmunitionLots=new[]{low.AmmunitionLots.Single().WithAvailable(1)};
                Require(policy.QueryCommand(low,player,Reload(2)).Code=="InsufficientCarriedBolts",
                    "Reload request ignored the available reserve.");
                Branch(()=>{
                    for(int fired=7;fired<=10;fired++) {
                        Play(Find(ApproachSoldier,CommandKind.AttackRepeatingCrossbow));
                        Stock(10-fired,20,fired);SoldierTurn(true);
                    }
                    var empty=policy.DiscoverCommands(sim.Capture(),player,ApproachSoldier)
                        .First(c=>c.Kind==CommandKind.AttackRepeatingCrossbow);
                    RejectUnchanged(sim,player,empty,"NoAmmunition");
                    Restore("ten-shot-empty");
                    Play(Find(ApproachSoldier,CommandKind.ReloadRepeatingCrossbow));Stock(5,15,10);
                    SoldierTurn(true);Play(Find(ApproachSoldier,CommandKind.ReloadRepeatingCrossbow));Stock(10,10,10);
                });
                var reload=Find(ApproachSoldier,CommandKind.ReloadRepeatingCrossbow);
                Require(reload?.Ranged.Amount==5,"A six-bolt gap should still offer one paid transfer of five.");
                var copy=new CampfireSourceSession(saved:Bytes(sim));
                Play(reload);Stock(9,15,6);ApproachDuplicate(sim,reload);
                Require(ApproachInterval(sim.Capture()).ActionSpent&&copy.SubmitPlayer(reload).Outcome==Outcome.Committed
                    &&Bytes(sim).SequenceEqual(copy.Save()),"Paid reload diverged after restore.");
                SoldierTurn(true);Play(Find(ApproachSoldier,CommandKind.ReloadRepeatingCrossbow));
                Stock(10,14,6);Restore("ten-shot-refilled");
            });
        }

        // Change just the serialized count and repair the checksum to exercise
        // each profile's decoder bound, independent of constructor validation.
        private static void TenShotBadWireCount(byte[] bytes,RepeatingCrossbowRecord bow,int invalid)
        {
            using var buffer=new MemoryStream();
            using var writer=new BinaryWriter(buffer);
            foreach(string value in new[]{bow.Id,bow.ProfileId,bow.OwnerId,bow.CustodianId,bow.HeldBy}) {
                var encoded=Encoding.UTF8.GetBytes(value);writer.Write(encoded.Length);writer.Write(encoded);
            }
            writer.Write(bow.GripHands);writer.Write(bow.CellX);writer.Write(bow.CellY);writer.Flush();
            var prefix=buffer.ToArray();int index=bytes.AsSpan().IndexOf(prefix);
            Require(index>=0&&BitConverter.ToInt32(bytes,index+prefix.Length)==bow.LoadedBoltLots.Count,"Missing original magazine count.");
            bytes[index+prefix.Length]=(byte)invalid;Resign(bytes);
            Throws<InvalidDataException>(()=>new SnapshotCodec().Decode(bytes));
        }
    }
}
#endif
