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
        private static CampfireKnockoutPlan CampGroundClericKnockoutInputs()
        {
            // Only a bounded shared-RNG input selection. Both injuries must be produced by native Heavy Blow commands.
            for(uint seed=1;seed<1000000;seed++) {
                uint random=seed;int hp=35;var amounts=new List<int>();bool valid=true;
                for(int i=0;i<2;i++) {
                    var attack=PlaytestDice.RollD20(random);if(attack.Natural!=20){valid=false;break;}
                    var a=DiceStream.Draw(attack.NextRandomState,10);var b=DiceStream.Draw(a.NextState,10);int damage=a.Value+b.Value+4;
                    var wound=PlaytestDice.RollD20(b.NextState);if(damage<18||wound.Natural<15){valid=false;break;}
                    hp-=damage;amounts.Add(damage);random=wound.NextRandomState;
                }
                if(!valid||hp>0)continue;var death=PlaytestDice.RollD20(random);
                if(death.Natural>=2&&death.Natural<=9)return new CampfireKnockoutPlan{Seed=seed,Damage=amounts.ToArray()};
            }
            throw new InvalidOperationException("No bounded real two-critical-hit Cleric incapacitation input sequence.");
        }
        private static void AddCampfireConsecrationIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_ground_genuine_creator_incapacity_does_not_end_fixed_zone",()=>{
                var inputs=CampGroundClericKnockoutInputs();var policy=CampfireSourceScenario.CreateConsecrationPolicy(inputs.Seed);
                var simulation=CampGroundAtCleric(inputs.Seed);string cleric=CampfireSourceRosterContent.Cleric,enemy=CampfireSourceScenario.Enemies[5];
                CampGroundCommit(simulation,CampConsecrate(simulation));var zone=simulation.Capture().SourceConsecration.Zones.Single();
                CampHealingAdvance(simulation,enemy);CampHealingCommit(simulation,Tac(simulation,CommandKind.TacticalStep,x:1,y:1));
                for(int i=0;i<2;i++) {
                    if(i>0)CampHealingAdvance(simulation,enemy,true);
                    CampHealingCommit(simulation,CampMeleeAttack(simulation,enemy,cleric));
                    Require(simulation.Capture().MeleeAttacks.Last().Attack.Critical&&simulation.Capture().MeleeAttacks.Last().Damage.Total==inputs.Damage[i],
                        "Actual critical Heavy Blow diverged from its selected source dice sequence.");
                }
                var down=simulation.Capture();Require(down.Lives.Single(x=>x.ActorId==cleric).Hp==0&&!down.Lives.Single(x=>x.ActorId==cleric).Dead
                    &&down.SourceConsecration.Zones.Single().Present(down.RuleClock)&&down.SourceConsecration.Zones.Single().ExpiresAt==zone.ExpiresAt,
                    "Real creator incapacity ended or retimed placed terrain.");
                CampHealingAdvance(simulation,cleric);var started=simulation.Capture();
                Require(started.Encounter.TurnOrdinal==21&&started.Lives.Single(x=>x.ActorId==cleric).Hp==0
                    &&started.LifeEvents.Any(x=>x.ActorId==cleric&&x.Kind==LifeEventKind.DeathSave)
                    &&started.SourceConsecration.Zones.Single().Present(started.RuleClock)
                    &&started.AbilityRecharges.Single(x=>x.ActorId==cleric&&x.AbilityId==ConsecrationProfile.Consecrate).Remaining==1,
                    "Mandatory unconscious owner Start failed actual death processing/recharge or incorrectly ended Ground.");
                var codec=new SnapshotCodec();var bytes=Bytes(simulation);Require(bytes.SequenceEqual(Bytes(new Simulation(policy,codec.Decode(bytes),ExecutionProfile.Laboratory))),
                    "Actual incapacitated creator with active zone failed strict restore.");
                CampHealingReject(simulation,CampfireSourceScenario.PlayerAuthority(),CampHealingRite(simulation,CampfireSourceRosterContent.Paladin));
                CampHealingAdvance(simulation,cleric,true);var expired=simulation.Capture();
                Require(expired.Encounter.TurnOrdinal==31&&expired.SourceConsecration.Zones.Single().End==ConsecrationEnd.Expiry
                    &&expired.SourceConsecration.Zones.Single().EndAt==zone.ExpiresAt,
                    "Placed terrain failed its original third-future-Start expiry after creator incapacity.");
                new FileSaveStore().Save(Path.Combine(directory,"campfire-ground-creator-incapacity.ddsave"),started);
            });
            cases.Add("campfire_ground_strict_zone_payment_predecessor_forgeries_and_old_profile_boundaries",()=>{
                uint seed=CampHealingInjurySeed();var policy=CampfireSourceScenario.CreateConsecrationPolicy(seed);var codec=new SnapshotCodec();
                var simulation=CampGroundInjured(seed);CampHealingCommit(simulation,CampHealingRite(simulation,CampfireSourceRosterContent.Paladin));
                var genuine=simulation.Capture();var baseline=Bytes(simulation);var zone=genuine.SourceConsecration.Zones.Single();
                string cleric=CampfireSourceRosterContent.Cleric;var rejected=new List<string>();
                void Reject(Snapshot bad,string label) {
                    bool denied=false;try {_=new Simulation(policy,codec.Decode(codec.Encode(bad)),ExecutionProfile.Laboratory);}
                    catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    Require(denied&&baseline.SequenceEqual(Bytes(simulation)),"Strict Ground restore accepted malformed "+label+" or changed genuine state.");rejected.Add(label);
                }
                var bad=genuine.Copy();bad.SourceConsecration=new SourceConsecrationRecord();Reject(bad,"removed paid zone and Ground history");
                bad=genuine.Copy();bad.SourceConsecration=bad.SourceConsecration.WithZones(new[]{new SourceConsecrationZone(zone.CommandId,zone.Revision,zone.OwnerId,
                    zone.SourceBindingId,zone.SourceRevision,zone.X,zone.Y,zone.At,zone.CalendarId,zone.TurnOrdinal,zone.ExpiresAt.AddSeconds(6),zone.RpBefore)});
                Reject(bad,"extended original zone deadline");
                bad=genuine.Copy();bad.SourceConsecration=bad.SourceConsecration.WithZones(new[]{new SourceConsecrationZone(zone.CommandId,zone.Revision,zone.OwnerId,
                    zone.SourceBindingId,zone.SourceRevision,4,4,zone.At,zone.CalendarId,zone.TurnOrdinal,zone.ExpiresAt,zone.RpBefore)});Reject(bad,"moved fixed center without command");
                bad=genuine.Copy();
                bad.ResonancePools=bad.ResonancePools.Select(x=>x.ActorId==cleric?new ResonancePoolRecord(cleric,x.Maximum,x.Current+2,x.InitialFunding):x).ToArray();
                Reject(bad,"refunded Consecrate RP");
                bad=genuine.Copy();bad.AbilityRecharges=bad.AbilityRecharges.Select(x=>x.ActorId==cleric&&x.AbilityId==ConsecrationProfile.Consecrate
                    ?new CharacterAbilityRechargeRecord(x.ActorId,x.AbilityId,x.EpochId,x.LastLocalStart,x.LastStartAt,0):x).ToArray();Reject(bad,"unearned early recharge reset");
                bad=genuine.Copy();bad.SourceConsecration=bad.SourceConsecration.WithHealing(Array.Empty<SourceConsecratedGroundHealing>());
                Reject(bad,"removed Ground immediate predecessor");
                var ground=genuine.SourceConsecration.Healing.Single();bad=genuine.Copy();bad.SourceConsecration=bad.SourceConsecration.WithHealing(new[]{
                    new SourceConsecratedGroundHealing(ground.RiteCommandId,"ground.missing-zone",ground.Revision,ground.At,ground.OwnerId,ground.TargetId,
                        ground.TargetX,ground.TargetY,ground.HpBefore,ground.Potential,ground.HpAfter)});Reject(bad,"Ground references nonexistent paid zone");
                foreach(int wire in new[]{117,118,119}) {
                    var oldPolicy=wire==117?CampfireSourceScenario.CreatePolicy():wire==118?CampfireSourceScenario.CreateMeleePolicy():CampfireSourceScenario.CreateHealingPolicy();
                    var old=World(oldPolicy);var bytes=Bytes(old);Require(old.Capture().WireSchemaVersion==wire&&old.Capture().SourceConsecration==null
                        &&bytes.SequenceEqual(Bytes(new Simulation(oldPolicy,codec.Decode(bytes),ExecutionProfile.Laboratory))),
                        "Accepted source profile"+wire+" changed or acquired120 terrain state.");
                    Throws<ArgumentException>(()=>new Simulation(oldPolicy,codec.Decode(baseline),ExecutionProfile.Laboratory));
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-ground-integrity.txt"),rejected.Concat(new[]{
                    "Malformed negative inputs only; no forged snapshot is adopted as gameplay. Actual117/118/119 factories remain separate; older retained input-byte evidence is reported separately."}));
            });
        }
    }
}
#endif
