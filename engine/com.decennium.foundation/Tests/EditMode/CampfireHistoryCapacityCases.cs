#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void AddCampfireHistoryCapacityCases(Dictionary<string,Action> cases)
        {
            cases.Add("campfire_continuation_integrity",CheckContinuationIntegrity);
            cases.Add("campfire_completion_bounded_history_and_legacy_isolation",()=>{
                var legacy=CampfireSourceScenario.CreateApproachPolicy();
                var completion=CampfireSourceScenario.CreateCompletionPolicy();
                var codec=new SnapshotCodec();
                var prior=legacy.Initial();
                var next=completion.Initial();
                var small=CombatHistoryCapacity.For(prior);
                var large=CombatHistoryCapacity.For(next);
                Require(prior.WireSchemaVersion==133&&next.WireSchemaVersion==134&&prior.ContentFingerprint!=next.ContentFingerprint
                    &&CampfireApproachProfile.IsSelected(next)&&!CampfireCompletionProfile.IsSelected(prior)
                    &&CampfireCompletionProfile.IsSelected(next),"Completion did not select a distinct successor.");
                Require(small.ReceiptsBeforeExit==512&&small.TurnsBeforeExit==128&&small.Moves==64
                    &&small.MeleeAttacks==128&&small.PressOffers==128,"Earlier profile limits changed.");
                Require(large.Receipts==1024&&large.ReceiptsBeforeExit==1017&&large.Turns==256&&large.TurnsBeforeExit==254
                    &&large.Moves==512&&large.MeleeAttacks==256&&large.PressOffers==256,"Completion limits or exit reserve changed.");
                foreach(var source in new[]{prior,next}) {
                    var saved=codec.Encode(source);
                    var decoded=codec.Decode(saved);
                    var restored=new Simulation(source==prior?legacy:completion,decoded,ExecutionProfile.Laboratory);
                    Require(saved.SequenceEqual(Bytes(restored))&&source.WireSchemaVersion==decoded.WireSchemaVersion,
                        "Profile restore changed wire identity or bytes.");
                    Throws<ArgumentException>(()=>new Simulation(source==prior?completion:legacy,decoded,ExecutionProfile.Laboratory));
                    // Recompute the checksum so the profile/marker guard, not checksum rejection, is tested.
                    void RejectCorruption(Action<byte[]> change) {
                        var data=(byte[])saved.Clone();
                        change(data);
                        using(var sha=SHA256.Create())sha.ComputeHash(data,0,data.Length-32).CopyTo(data,data.Length-32);
                        Throws<InvalidDataException>(()=>codec.Decode(data));
                    }
                    RejectCorruption(data=>data[4]=(byte)(source==prior?134:133));
                    if(source==next)RejectCorruption(data=>data[data.Length-33]^=1);
                }

                // Count-only arithmetic probes. These detached arrays never enter a simulation,
                // persistence or replay. The real checkpoint and continuation are tested separately.
                bool Fits(Snapshot source,int moves,int offers,int melee,int receipts,int otherAttacks=0) {
                    var counts=source.Copy();
                    counts.TacticalMoves=new TacticalMoveRecord[moves];
                    counts.PressOffers=new PressOfferRecord[offers];
                    counts.MeleeAttacks=new MeleeAttackRecord[melee];
                    counts.TacticalAttackAudits=new TacticalAttackAuditRecord[melee+otherAttacks];
                    counts.Receipts=new CommandReceipt[receipts];
                    int steps=counts.Actors.Length+1;
                    return CombatHistoryCapacity.For(counts).CanReserveStep(counts,steps,steps*(counts.Actors.Length-1));
                }
                Require(!Fits(prior,54,0,18,249)&&!Fits(prior,54,0,18,214)&&!Fits(prior,53,0,18,249)
                    &&Fits(prior,53,0,18,214)&&Fits(next,54,0,18,249),"Round-seven reservation arithmetic differs.");
                Require(Fits(next,501,157,157,719)&&!Fits(next,502,157,157,719)&&!Fits(next,501,158,157,719)
                    &&!Fits(next,501,157,158,719)&&!Fits(next,501,157,157,720),"Continuation reservation crossed a bound.");

                Require(Fits(next,54,0,155,249,2)&&!Fits(next,54,0,155,249,3)
                    &&Fits(prior,53,0,18,214,141),"Shared attack audits exceeded capacity or altered the earlier profile.");

                long[] starts=Enumerable.Range(1,256).Select(n=>(long)n).ToArray();
                var order=next.Actors.Select(a=>a.Id);
                Throws<ArgumentException>(()=>new FixedEncounterRecord("legacy",default,order,starts.Take(129)));
                var encounter=new FixedEncounterRecord("completion",default,order,starts.Take(255),null,null,null,large);
                var exit=encounter.ObserveIn(next,256,255);
                Require(exit.StartRevisions.SequenceEqual(starts)&&exit.TurnOrdinal==255,"Exit lost retained starts.");
                Throws<ArgumentException>(()=>exit.ObserveIn(next,257,256));
                Throws<ArgumentException>(()=>encounter.ObserveIn(prior,256,255));
                next.TestOnly=false;
                Require(CombatHistoryCapacity.For(next).Moves==64&&CombatHistoryCapacity.ForRead(134,next).Moves==64,
                    "Completion bounds escaped TEST_ONLY.");
                Throws<ArgumentException>(()=>codec.Encode(next));
            });
        }
    }
}
#endif
