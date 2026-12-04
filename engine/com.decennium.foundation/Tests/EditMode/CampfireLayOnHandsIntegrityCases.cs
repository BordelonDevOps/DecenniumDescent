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
        private static SourceLayOnHandsUse CampLayCopyUse(SourceLayOnHandsUse x,int? poolBefore=null,string target=null)
            =>new SourceLayOnHandsUse(x.CommandId,x.Revision,x.ActorId,x.SourceBindingId,x.SourceRevision,x.CalendarId,x.TurnOrdinal,x.At,
                target??x.TargetId,x.Choice,poolBefore??x.PoolBefore,x.HpBefore,x.Potential,x.HpAfter,x.RandomBefore,x.CureAt,x.CureOperationId,x.EndedApplicationIds);
        private static void AddCampfireLayOnHandsIntegrityCases(Dictionary<string,Action> cases,string directory)
        {
            cases.Add("campfire_lay_on_hands_strict_pool_recipient_cure_and_mercy_forgeries",()=>{
                uint seed=CampLayInjurySeed();var policy=CampfireSourceScenario.CreateLayOnHandsPolicy(seed);var simulation=CampLayInjured(seed);
                string cleric=CampfireSourceRosterContent.Cleric,paladin=CampfireSourceRosterContent.Paladin;
                CampLayCommit(simulation,CampLayCommand(simulation,cleric));var genuine=simulation.Capture();var use=genuine.SourceLayOnHands.Uses.Single();
                byte[] baseline=Bytes(simulation);var codec=new SnapshotCodec();var rejected=new List<string>();
                void Reject(Func<Snapshot> malformed,string label) {
                    bool denied=false;try{var bad=malformed();_=new Simulation(policy,codec.Decode(codec.Encode(bad)),ExecutionProfile.Laboratory);}
                    catch(ArgumentException){denied=true;}catch(InvalidDataException){denied=true;}
                    Require(denied&&baseline.SequenceEqual(Bytes(simulation)),"Strict Lay on Hands boundary accepted "+label+" or changed genuine state.");rejected.Add(label);
                }
                Reject(()=>{var s=genuine.Copy();s.SourceLayOnHands=s.SourceLayOnHands.WithUses(Array.Empty<SourceLayOnHandsUse>());return s;},"removed actual finite healing history");
                Reject(()=>{var s=genuine.Copy();s.CampfireResources=s.CampfireResources.Select(x=>x.ActorId==paladin&&x.ResourceId=="paladin.lay-on-hands"
                    ?new CampfireResourcePoolRecord(x.ActorId,x.ResourceId,x.Maximum,x.Current+4,x.FundingId,x.InitialAmount):x).ToArray();return s;},"refunded Lay on Hands pool");
                Reject(()=>{var s=genuine.Copy();s.SourceLayOnHands=s.SourceLayOnHands.WithUses(new[]{CampLayCopyUse(use,poolBefore:19)});return s;},"invented finite payment predecessor");
                Reject(()=>{var s=genuine.Copy();s.SourceLayOnHands=s.SourceLayOnHands.WithUses(new[]{CampLayCopyUse(use,target:paladin)});return s;},"substituted unselected recipient");
                Reject(()=>{var s=genuine.Copy();s.MercyHealing=Array.Empty<SourceMercyHealingRecord>();return s;},"removed actual typed Mercy allowance");
                Reject(()=>{var s=genuine.Copy();var m=s.MercyHealing.Single();s.MercyHealing=new[]{new SourceMercyHealingRecord(m.ProducerCommandId,m.Revision,m.At,m.Qualification,
                    m.BaseGain,m.HpBefore,m.Potential,m.HpAfter,SourceHealingProducerKind.HealingRite)};return s;},"relabeled finite healing as a Rite producer");
                Reject(()=>{var s=genuine.Copy();var forged=new SourceLayOnHandsUse(use.CommandId,use.Revision,use.ActorId,use.SourceBindingId,use.SourceRevision,
                    use.CalendarId,use.TurnOrdinal,use.At,use.TargetId,new LayOnHandsRequest(LayOnHandsMode.CurePoisoned,5),20,use.HpBefore,0,use.HpBefore,
                    use.RandomBefore,use.CureAt,use.CommandId+".hands.cure",new[]{"lay.forged.poison"});s.SourceLayOnHands=s.SourceLayOnHands.WithUses(new[]{forged});return s;},
                    "forged cure producer and nonexistent ended condition");
                Reject(()=>{var s=genuine.Copy();var forged=new SourceLayOnHandsUse(use.CommandId,use.Revision,use.ActorId,use.SourceBindingId,use.SourceRevision,
                    use.CalendarId,use.TurnOrdinal,use.At,use.TargetId,new LayOnHandsRequest(LayOnHandsMode.DiseaseSave,5),20,use.HpBefore,0,use.HpBefore,
                    use.RandomBefore,use.CureAt);s.SourceLayOnHands=s.SourceLayOnHands.WithUses(new[]{forged});return s;},"invented unsupported disease-save history");
                foreach(int wire in new[]{117,118,119,120,121}) {
                    var oldPolicy=wire==117?CampfireSourceScenario.CreatePolicy():wire==118?CampfireSourceScenario.CreateMeleePolicy():wire==119?CampfireSourceScenario.CreateHealingPolicy()
                        :wire==120?CampfireSourceScenario.CreateConsecrationPolicy():CampfireSourceScenario.CreateInvocationPolicy();
                    var old=World(oldPolicy);byte[] bytes=Bytes(old);Require(old.Capture().WireSchemaVersion==wire&&old.Capture().SourceLayOnHands==null
                        &&bytes.SequenceEqual(Bytes(new Simulation(oldPolicy,codec.Decode(bytes),ExecutionProfile.Laboratory))),"Accepted old source factory acquired122 Lay on Hands state.");
                    Throws<ArgumentException>(()=>new Simulation(oldPolicy,codec.Decode(baseline),ExecutionProfile.Laboratory));
                }
                File.WriteAllLines(Path.Combine(directory,"campfire-lay-on-hands-integrity.txt"),rejected.Concat(new[]{
                    "Negative forged inputs only; constructor/codec/supported replay rejection is distinguished from genuine gameplay. Actual117–121 factories remain separate; original accepted save-byte inputs are retained separately."}));
            });
        }
    }
}
#endif
