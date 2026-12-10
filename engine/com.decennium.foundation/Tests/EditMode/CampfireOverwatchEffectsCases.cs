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
        private static uint CampOwPushSeed(bool success)
        {
            for(uint seed=1;seed<1000000;seed++){
                var attack=PlaytestDice.RollD20(seed);if(attack.Natural<15||attack.Natural==20)continue;
                var damage=DiceStream.Draw(attack.NextRandomState,8);var save=PlaytestDice.RollD20(damage.NextState);
                if((save.Natural+1>=13)==success)return seed;
            }throw new InvalidOperationException("No bounded actual Push save input.");
        }
        private static uint CampOwBloodSeed()
        {
            for(uint seed=1;seed<1000000;seed++){
                var hit=PlaytestDice.RollD20(seed);if(hit.Natural<15||hit.Natural==20)continue;
                var weapon=DiceStream.Draw(hit.NextRandomState,6);var save=PlaytestDice.RollD20(weapon.NextState);
                if(save.Natural+1>=14)continue;
                var firstTick=DiceStream.Draw(save.NextRandomState,4);var shot=PlaytestDice.RollD20(firstTick.NextState);
                if(shot.Natural<15||shot.Natural==20)continue;
                var damage=DiceStream.Draw(shot.NextRandomState,8);var medicine=PlaytestDice.RollD20(damage.NextState);
                if(medicine.Natural+1>=13)return seed;
            }throw new InvalidOperationException("No bounded genuine Bloodleech/Overwatch/Medicine input.");
        }
        private static void AddCampfireOverwatchEffectsCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_overwatch_push_actual_save_and_displacement",()=>{
                foreach(bool success in new[]{false,true})foreach(bool blocked in new[]{false,true}){
                    uint seed=CampOwPushSeed(success);string soldier=CampfireSourceRosterContent.Soldier;
                    var s=CampOwLoaded(seed,afterDoff:v=>{
                        CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:3,y:1));CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:4,y:0));CampOwDeclineOas(v);
                        CampHealingAdvance(v,CampfireSourceScenario.Enemies[3],beneficiarySelection:CampOwBeneficiaries());
                        CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:blocked?4:3,y:blocked?4:3));
                    });
                    CampOwCommit(s,CampOwDesignation(s));CampOwTrigger(s,0,4,3);CampOwCommit(s,OverwatchResponse(s,true));
                    var checkpoint=Bytes(s);var restored=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),new SnapshotCodec().Decode(checkpoint),ExecutionProfile.Laboratory);
                    var choice=OverwatchRiderCommand(s,OverwatchRider.Push);var before=s.Capture();long hp=before.Lives.Single(x=>x.ActorId==CampfireSourceScenario.Enemies[0]).Hp;
                    CampOwCommit(s,choice);CampOwCommit(restored,choice);var after=s.Capture();var push=after.OverwatchRiderChoices.Single();
                    Require(push.SaveDc==13&&push.SaveModifier==1&&push.SaveSucceeded==success&&push.RandomBefore==before.RandomState
                        &&push.RandomAfter==after.RandomState&&push.RandomWordsConsumed>0&&push.FromX==4&&push.FromY==3
                        &&push.ToX==4&&push.ToY==(!success&&!blocked?4:3)&&push.MovedFeet==(!success&&!blocked?5:0)
                        &&after.Lives.Single(x=>x.ActorId==push.TargetId).Hp==hp&&Bytes(s).SequenceEqual(Bytes(restored))
                        &&TestOnlyClubAttackPolicy.PendingMove(after)==null,
                        "Actual Push lost STR+1/DC13, actual obstruction, single save, five-foot endpoint or invented collision damage/OA.");
                    var body=after.Actors.Single(x=>x.Id==push.TargetId);var hammer=after.PortableEquipment.Single(x=>x.OwnerId==push.TargetId&&x.ProfileId=="martial-melee-weapons.warhammer");
                    Require(body.X==push.ToX&&body.Y==push.ToY&&hammer.CustodianId==push.TargetId
                        &&after.WorldIntervals.Single(x=>x.ActorId==soldier).ReactionAvailable==false,
                        "Push detached actual custody or refunded the accepted Reaction.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-push-"+success+"-"+blocked+".ddsave"),after);
                }
                // Actual allied side occupants are passable difficult terrain, not completely blocked walls.
                foreach(bool bothFriendlySidesOccupied in new[]{false,true}){
                    uint diagonalSeed=CampOwPushSeed(false);var diagonal=CampOwLoaded(diagonalSeed,afterDoff:v=>{
                        if(!bothFriendlySidesOccupied){CampHealingAdvance(v,CampfireSourceScenario.Enemies[2],beneficiarySelection:CampOwBeneficiaries());
                            CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:2,y:4));}
                    });
                    CampOwCommit(diagonal,CampOwDesignation(diagonal));CampOwTrigger(diagonal,0,3,3);
                    CampOwCommit(diagonal,OverwatchResponse(diagonal,true));CampOwCommit(diagonal,OverwatchRiderCommand(diagonal,OverwatchRider.Push));
                    var d=diagonal.Capture().OverwatchRiderChoices.Single();
                    Require(d.FromX==3&&d.FromY==3&&d.ToX==4&&d.ToY==4&&d.MovedFeet==5,
                        "Source126 failed its sign-vector Push or treated passable friendly side occupants as completely blocked walls.");
                    new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-push-diagonal-"+bothFriendlySidesOccupied+".ddsave"),diagonal.Capture());
                }
                // Genuine hostile comparable-size side occupants block the diagonal edge.
                uint hostileSeed=CampOwPushSeed(false);
                Action<Simulation,int,int> step=(v,x,y)=>{CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:x,y:y));CampOwDeclineOas(v);};
                var hostile=CampOwLoaded(hostileSeed,afterDoff:v=>{
                    var none=Array.Empty<string>();
                    CampHealingAdvance(v,CampfireSourceScenario.Enemies[2],beneficiarySelection:none);step(v,2,4);step(v,1,4);
                    CampHealingAdvance(v,CampfireSourceScenario.Enemies[3],beneficiarySelection:none);step(v,3,4);step(v,2,4);
                    CampHealingAdvance(v,CampfireSourceScenario.Enemies[4],beneficiarySelection:none);step(v,1,3);step(v,0,3);
                    string paladin=CampfireSourceRosterContent.Paladin,cleric=CampfireSourceRosterContent.Cleric;
                    CampHealingAdvance(v,paladin,beneficiarySelection:none);step(v,0,1);step(v,1,2);
                    CampHealingAdvance(v,paladin,true,beneficiarySelection:none);step(v,2,3);
                    CampHealingAdvance(v,paladin,true,beneficiarySelection:none);step(v,3,4);
                    CampHealingAdvance(v,cleric,beneficiarySelection:none);step(v,1,1);step(v,1,2);
                    CampHealingAdvance(v,cleric,true,beneficiarySelection:none);step(v,2,3);step(v,3,3);
                    CampHealingAdvance(v,cleric,true,beneficiarySelection:none);step(v,4,3);
                });
                CampOwCommit(hostile,CampOwDesignation(hostile));CampOwTrigger(hostile,0,3,3);CampOwCommit(hostile,OverwatchResponse(hostile,true));
                var hostileCheckpoint=Bytes(hostile);var hostileRestored=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(hostileSeed),
                    new SnapshotCodec().Decode(hostileCheckpoint),ExecutionProfile.Laboratory);
                var hostileChoice=OverwatchRiderCommand(hostile,OverwatchRider.Push);CampOwCommit(hostile,hostileChoice);CampOwCommit(hostileRestored,hostileChoice);
                var blockedPush=hostile.Capture().OverwatchRiderChoices.Single();
                Require(!blockedPush.SaveSucceeded&&blockedPush.FromX==3&&blockedPush.FromY==3&&blockedPush.ToX==3&&blockedPush.ToY==3
                    &&blockedPush.MovedFeet==0&&Bytes(hostile).SequenceEqual(Bytes(hostileRestored)),
                    "Source126 passed through two actual comparable-size hostile side occupants or changed across pending-rider restore.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-push-hostile-corner.ddsave"),hostile.Capture());
                Require(!PlanarCombatGeometry.NeighborPassesCornerRule(new CombatCell(3,3),new CombatCell(4,4),true,true),
                    "Established pure corner helper permits two completely blocked orthogonal sides.");
                File.WriteAllText(Path.Combine(directory,"campfire-overwatch-push-corner-limit.txt"),
                    "GENUINE: friendly side occupants remain passable and diagonal Push moves five feet; actual Paladin/Cleric hostile side occupants block the same direction. No collision damage, alternative path, new terrain, or free movement budget is invented.\n");
            });
            cases.Add("campfire_overwatch_bloodleech_family_and_medicine",()=>{
                uint seed=CampOwBloodSeed();var s=CampOwLoaded(seed,afterDoff:v=>{
                    CampHealingAdvance(v,CampfireSourceRosterContent.Paladin,beneficiarySelection:CampOwBeneficiaries());
                    CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:0,y:1));CampOwCommit(v,Tac(v,CommandKind.TacticalStep,x:1,y:2));
                });string thief=CampfireSourceRosterContent.Thief,target=CampfireSourceScenario.Enemies[1];
                CampOwCommit(s,CampOwDesignation(s));CampHealingAdvance(s,thief,beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:1));CampOwCommit(s,CampPoisonCoat(s,"poison.bloodleech"));
                CampOwCommit(s,CampPoisonAttack(s,target));var blood=s.Capture().PeriodicRiders.Single();
                Require(blood.ProfileId=="thief.bloodleech.bleed"&&s.Capture().SourcePoison.Saves.Single().Success==false,"Actual prepared Bloodleech did not earn its source rider.");
                CampHealingAdvance(s,target,beneficiarySelection:CampOwBeneficiaries());
                Require(s.Capture().SourcePoison.Ticks.Count==1&&s.Capture().PeriodicRiders.Single().RemainingTicks==1,"Actual target Start did not consume Bloodleech's first tick.");
                CampOwCommit(s,Tac(s,CommandKind.TacticalStep,x:3,y:3));CampOwDeclineOas(s);
                CampOwCommit(s,OverwatchResponse(s,true));CampOwCommit(s,OverwatchRiderCommand(s,OverwatchRider.Bleed));
                var state=s.Capture();var ow=state.PeriodicRiders.Single(x=>x.ProfileId==PeriodicRiderFixture.ProfileId);
                Require(ow.SourceId=="soldier.overwatch"&&ow.OwnerId==CampfireSourceRosterContent.Soldier&&ow.TargetId==target
                    &&ow.FamilyId==blood.FamilyId&&ow.ApplyingDc==13&&ow.RemainingTicks==1
                    &&ow.NextStartSlot==state.PeriodicRiders.Single(x=>x.Id==blood.Id).NextStartSlot,
                    "Overwatch Bleed lost its actual owner/DC13 or was confused with Bloodleech/ammunition Bleed.");
                var both=Bytes(s);new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-two-bleed-families.ddsave"),state);
                var medicine=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),new SnapshotCodec().Decode(both),ExecutionProfile.Laboratory);
                string medic=CampfireSourceScenario.Enemies[2];CampHealingAdvance(medicine,medic,beneficiarySelection:CampOwBeneficiaries());
                string hammer=medicine.Capture().PortableEquipment.Single(x=>x.OwnerId==medic&&x.ProfileId=="martial-melee-weapons.warhammer").Id;
                CampOwCommit(medicine,new Command("camp.ow.medicine.release",medic,medicine.Capture().Revision,CommandKind.ReleaseMeleeGrip,hammer));
                CampOwCommit(medicine,Tac(medicine,CommandKind.CurePeriodicRider,ow.Id,actor:medic));var treated=medicine.Capture();
                var check=treated.PeriodicRiderEvents.Single(x=>x.Kind==PeriodicRiderEventKind.Medicine);
                Require(check.Dc==13&&check.Modifier==1&&check.Outcome==PeriodicRiderOutcome.MedicineSuccess&&check.WordsConsumed>0
                    &&!treated.PeriodicRiders.Single(x=>x.Id==ow.Id).Present&&treated.PeriodicRiders.Single(x=>x.Id==blood.Id).Present
                    &&treated.WorldIntervals.Single(x=>x.ActorId==medic).ActionSpent,
                    "Actual allied creature Medicine lost free hand, WIS+1/DC13, paid Action or cured the wrong rider.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-genuine-medicine.ddsave"),treated);
                var magic=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),new SnapshotCodec().Decode(both),ExecutionProfile.Laboratory);
                string paladin=CampfireSourceRosterContent.Paladin;CampHealingAdvance(magic,paladin,beneficiarySelection:CampOwBeneficiaries());
                CampOwCommit(magic,Tac(magic,CommandKind.TacticalStep,x:1,y:3));
                CampOwCommit(magic,Tac(magic,CommandKind.TacticalStep,x:2,y:4));CampOwDeclineOas(magic);
                CampOwCommit(magic,CampMeleeHandle(magic,paladin,paladin+".longsword.1",HandlingKind.Stow));
                var recipients=CampfireSourceScenario.Party.Concat(new[]{target}).ToArray();
                var touchAuthority=new Authority("camp.player",recipients,false,true,recipients,recipients);
                var heal=CampLayCommand(magic,target,1);CampHealingReject(magic,CampfireSourceScenario.PlayerAuthority(),heal);
                var beforeHealing=Bytes(magic);var livingBefore=magic.Capture().Lives.Single(x=>x.ActorId==target);
                // Unearned Corrupted component control only; the actual source126 roster has no Corrupted producer.
                var corrupted=CampHealingMechanicalCondition(magic.Capture(),target,"Corrupted","overwatch.mechanical.corrupted");
                var mechanicalPolicy=CampfireSourceScenario.CreateOverwatchPolicy(seed);uint mechanicalRandom=corrupted.RandomState;
                var quote=mechanicalPolicy.QueryCommand(corrupted,touchAuthority,heal);
                Require(quote.Admissible&&quote.Costs.Count==2&&quote.Costs.Any(x=>x.Kind=="action"&&x.Amount==1)
                    &&quote.Costs.Any(x=>x.Kind=="lay-on-hands"&&x.ResourceId==paladin&&x.Amount==1)
                    &&mechanicalPolicy.Resolve(corrupted,heal)==null,"Corrupted component control lost the actual one-point healing resolver and costs.");
                var zero=corrupted.SourceLayOnHands.Uses.Single();
                var zeroEvents=corrupted.PeriodicRiderEvents.Where(x=>x.Kind==PeriodicRiderEventKind.MagicalHealing).ToArray();
                Require(zero.Mode==LayOnHandsMode.Heal&&zero.CommandId==heal.Id&&zero.TargetId==target&&zero.RequestedHealing==1
                    &&zero.PointsPaid==1&&zero.PoolBefore==20&&zero.PoolAfter==19&&zero.Potential==0&&zero.ActualGain==0
                    &&corrupted.WorldIntervals.Single(x=>x.ActorId==paladin).ActionSpent
                    &&corrupted.Lives.Single(x=>x.ActorId==target).Hp==livingBefore.Hp&&corrupted.RandomState==mechanicalRandom
                    &&corrupted.PeriodicRiders.Single(x=>x.Id==ow.Id).EndingMethod=="healing"
                    &&corrupted.PeriodicRiders.Single(x=>x.Id==blood.Id).EndingMethod=="healing"&&corrupted.PeriodicRiders.All(x=>!x.Present)
                    &&zeroEvents.Length==2&&zeroEvents.Select(x=>x.EventId).Distinct().Count()==2
                    &&zeroEvents.Count(x=>x.EventId.StartsWith("overwatch.healing.",StringComparison.Ordinal))==1
                    &&zeroEvents.All(x=>x.ActorId==paladin&&x.TargetId==target&&x.SourceId=="source.UseLayOnHands"
                        &&x.Outcome==PeriodicRiderOutcome.HealingCure&&x.Amount==1&&x.HitPointGain==0
                        &&x.RandomBefore==mechanicalRandom&&x.RandomAfter==mechanicalRandom&&x.WordsConsumed==0)
                    &&corrupted.MercyHealing.Length==0&&TestOnlyClubAttackPolicy.ConditionsFor(corrupted,target).View().Has(ConditionKind.Corrupted)
                    &&beforeHealing.SequenceEqual(Bytes(magic)),
                    "Raw-positive Corrupted healing failed a source Bleed cure, changed HP/RNG, invented Mercy, cleansed Corrupted or mutated genuine history.");
                File.WriteAllText(Path.Combine(directory,"campfire-overwatch-mechanical-corrupted-cure.txt"),
                    "MECHANICAL ONLY: Corrupted is deliberately unearned on a detached copy of the genuine two-rider/free-hand touch checkpoint. The real one-point LoH resolver pays one Action and pool point; raw1 becomes adjusted0/gain0, yet both source Bleeds end through distinct cure events. Corrupted remains, HP/RNG and original genuine bytes stay unchanged; no Mercy, supported campaign restore or Corrupted producer is claimed.\n");
                // Genuine paid cleansing has no healing component and must not invoke either Bleed endpoint.
                var cleanse=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),new SnapshotCodec().Decode(beforeHealing),ExecutionProfile.Laboratory);
                var cleanseCommand=CampLayCommand(cleanse,target,5,LayOnHandsMode.CurePoisoned);
                CampHealingReject(cleanse,CampfireSourceScenario.PlayerAuthority(),cleanseCommand);CampLayCommit(cleanse,cleanseCommand,authority:touchAuthority);
                var cleansed=cleanse.Capture();var cleansing=cleansed.SourceLayOnHands.Uses.Single();
                Require(cleansing.Mode==LayOnHandsMode.CurePoisoned&&cleansing.PointsPaid==5&&cleansing.PoolBefore==20&&cleansing.PoolAfter==15
                    &&cleansing.RequestedHealing==0&&cleansing.Potential==0&&cleansing.ActualGain==0&&cleansing.EndedApplicationIds.Count==0
                    &&cleansed.WorldIntervals.Single(x=>x.ActorId==paladin).ActionSpent&&cleansed.RandomState==mechanicalRandom
                    &&cleansed.Lives.Single(x=>x.ActorId==target).Hp==livingBefore.Hp&&cleansed.MercyHealing.Length==0
                    &&cleansed.PeriodicRiders.Single(x=>x.Id==ow.Id).Present&&cleansed.PeriodicRiders.Single(x=>x.Id==blood.Id).Present
                    &&cleansed.PeriodicRiderEvents.All(x=>x.Kind!=PeriodicRiderEventKind.MagicalHealing)&&beforeHealing.SequenceEqual(Bytes(magic)),
                    "Genuine paid cure-only LoH invented a positive healing event, ended a Bleed, altered HP/RNG or spent the wrong resources.");
                var cleanseBytes=Bytes(cleanse);var restoredCleanse=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),
                    new SnapshotCodec().Decode(cleanseBytes),ExecutionProfile.Laboratory);
                Require(cleanseBytes.SequenceEqual(Bytes(restoredCleanse))&&restoredCleanse.Execute(touchAuthority,cleanseCommand).Outcome==Outcome.Duplicate
                    &&cleanseBytes.SequenceEqual(Bytes(restoredCleanse)),"Genuine cure-only negative failed strict restore/retry.");
                CampHealingReject(restoredCleanse,CampfireSourceScenario.PlayerAuthority(),cleanseCommand);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-genuine-cleansing-without-healing.ddsave"),cleansed);
                uint healingRandom=magic.Capture().RandomState;CampLayCommit(magic,heal,authority:touchAuthority);var healed=magic.Capture();
                var healing=healed.SourceLayOnHands.Uses.Single();
                Require(healing.TargetId==target&&healing.Potential==1&&healing.ActualGain==1&&healing.PoolAfter==19
                    &&healed.PeriodicRiders.All(x=>!x.Present&&x.EndingMethod=="healing")
                    &&healed.PeriodicRiderEvents.Count(x=>x.Kind==PeriodicRiderEventKind.MagicalHealing)==2
                    &&healed.SourcePoison.Ticks.Count==1&&healed.MercyHealing.Length==0&&healed.RandomState==healingRandom,
                    "Genuine positive source Lay on Hands lost separate Overwatch/Bloodleech cure hooks, finite payment, nonally status or pre-tick timing.");
                var magicBytes=Bytes(magic);var restoredMagic=new Simulation(CampfireSourceScenario.CreateOverwatchPolicy(seed),new SnapshotCodec().Decode(magicBytes),ExecutionProfile.Laboratory);
                Require(magicBytes.SequenceEqual(Bytes(restoredMagic))&&restoredMagic.Execute(touchAuthority,heal).Outcome==Outcome.Duplicate
                    &&magicBytes.SequenceEqual(Bytes(restoredMagic)),"Genuine nonally source Bleed cure did not restore/retry exactly.");
                CampHealingReject(restoredMagic,CampfireSourceScenario.PlayerAuthority(),heal);
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-genuine-lay-on-hands-cure.ddsave"),healed);
                CampHealingAdvance(s,target,true,beneficiarySelection:CampOwBeneficiaries());var final=s.Capture();
                var events=final.PeriodicRiderEvents.Where(x=>x.Kind==PeriodicRiderEventKind.Tick&&x.WorldSlot==ow.NextStartSlot).ToArray();
                Require(events.Length==2&&events.Single(x=>x.RiderId==blood.Id).Outcome==PeriodicRiderOutcome.Damage
                    &&events.Single(x=>x.RiderId==blood.Id).Die>=1&&events.Single(x=>x.RiderId==ow.Id).Outcome==PeriodicRiderOutcome.FamilyLost
                    &&events.Single(x=>x.RiderId==ow.Id).WordsConsumed==0&&events.Single(x=>x.RiderId==ow.Id).Die==0
                    &&final.PeriodicRiders.All(x=>!x.Present),"Same-family genuine due riders stacked RNG/damage or failed to consume the losing one-tick Overwatch rider.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-overwatch-genuine-family-arbitration.ddsave"),final);
            });
        }
    }
}
#endif
