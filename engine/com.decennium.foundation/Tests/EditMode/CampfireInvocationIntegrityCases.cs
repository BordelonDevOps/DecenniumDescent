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
        private static void AddCampfireInvocationIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_invocation_strict_payment_recipients_mercy_and_source_forgeries",()=>{
                uint seed=CampInvocationInjurySeed();var policy=CampfireSourceScenario.CreateInvocationPolicy(seed);var codec=new SnapshotCodec();
                var simulation=CampInvocationInjured(seed);CampInvocationCommit(simulation,CampInvocation(simulation));var genuine=simulation.Capture();
                byte[] baseline=Bytes(simulation);string cleric=CampfireSourceRosterContent.Cleric;var use=genuine.SourceInvocation.Uses.Single();var rejected=new List<string>();
                void Reject(Snapshot bad,string label) {
                    bool denied=false;try{_=new Simulation(policy,codec.Decode(codec.Encode(bad)),ExecutionProfile.Laboratory);}
                    catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    Require(denied&&baseline.SequenceEqual(Bytes(simulation)),"Strict Invocation restore accepted malformed "+label+" or changed genuine state.");rejected.Add(label);
                }
                var bad=genuine.Copy();bad.SourceInvocation=bad.SourceInvocation.WithUses(Array.Empty<SourceDivineInvocationUse>());Reject(bad,"removed actual paid Invocation history");
                bad=genuine.Copy();bad.ResonancePools=bad.ResonancePools.Select(x=>x.ActorId==cleric?new ResonancePoolRecord(x.ActorId,x.Maximum,x.Current+3,x.InitialFunding):x).ToArray();
                Reject(bad,"refunded Invocation RP");
                bad=genuine.Copy();bad.CampfireResources=bad.CampfireResources.Select(x=>x.ActorId==cleric&&x.ResourceId=="cleric.conviction"
                    ?new CampfireResourcePoolRecord(x.ActorId,x.ResourceId,x.Maximum,x.Current+2,x.FundingId,x.InitialAmount):x).ToArray();Reject(bad,"refunded Invocation Conviction");
                bad=genuine.Copy();bad.SourceInvocation=bad.SourceInvocation.WithUses(new[]{CampInvocationCopyUse(use,modifier:5)});Reject(bad,"wrong source WIS modifier");
                bad=genuine.Copy();bad.SourceInvocation=bad.SourceInvocation.WithUses(new[]{CampInvocationCopyUse(use,dissonance:3)});Reject(bad,"unearned positive Dissonance predecessor");
                bad=genuine.Copy();bad.SourceInvocation=bad.SourceInvocation.WithUses(new[]{CampInvocationCopyUse(use,recipients:use.Recipients.Select(x=>x.TargetId==CampfireSourceRosterContent.Soldier
                    ?new InvocationHealingRecord(x.TargetId,x.HpBefore,x.Potential,x.HpAfter+1):x))});Reject(bad,"healed full-HP recipient beyond actual maximum");
                bad=genuine.Copy();bad.AbilityRecharges=bad.AbilityRecharges.Select(x=>x.ActorId==cleric&&x.AbilityId==BishopProfile.Invocation
                    ?new CharacterAbilityRechargeRecord(x.ActorId,x.AbilityId,x.EpochId,x.LastLocalStart,x.LastStartAt,0):x).ToArray();Reject(bad,"unearned Invocation recharge reset");
                bad=genuine.Copy();bad.MercyHealing=Array.Empty<SourceMercyHealingRecord>();Reject(bad,"removed actual recipient Mercy consumption");
                foreach(int wire in new[]{117,118,119,120}) {
                    var oldPolicy=wire==117?CampfireSourceScenario.CreatePolicy():wire==118?CampfireSourceScenario.CreateMeleePolicy():wire==119?CampfireSourceScenario.CreateHealingPolicy():CampfireSourceScenario.CreateConsecrationPolicy();
                    var old=World(oldPolicy);byte[] bytes=Bytes(old);Require(old.Capture().WireSchemaVersion==wire&&old.Capture().SourceInvocation==null
                        &&bytes.SequenceEqual(Bytes(new Simulation(oldPolicy,codec.Decode(bytes),ExecutionProfile.Laboratory))),"Old source factory acquired121 Invocation state.");
                    Throws<ArgumentException>(()=>new Simulation(oldPolicy,codec.Decode(baseline),ExecutionProfile.Laboratory));
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-invocation-integrity.txt"),rejected.Concat(new[]{
                    "Malformed negative inputs only; no invented snapshot adopted as gameplay. Actual117/118/119/120 factories stay separate; retained older byte witnesses are separately reported."}));
            });
        }
    }
}
#endif
