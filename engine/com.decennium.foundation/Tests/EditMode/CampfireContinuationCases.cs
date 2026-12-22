#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || HEADLESS_TESTS)
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Decennium.Foundation.Laboratory;

namespace Decennium.Foundation.Tests
{
    public static partial class FoundationCases
    {
        private static void CheckContinuationSegments(byte[] bytes)
        {
            const int header=12, frame=65536+40;
            Require(bytes.Length>header+2*frame,"Need two complete DDJ1 frames.");
            var codec=new SnapshotCodec();
            byte[] Changed(int offset) {
                var copy=(byte[])bytes.Clone();copy[offset]^=1;return copy;
            }
            // Missing, duplicated, swapped complete frames. Also try a later
            // digest, index, segment length, total length, and a truncated tail.
            var prefix=bytes.Take(header);
            var first=bytes.Skip(header).Take(frame);
            var second=bytes.Skip(header+frame).Take(frame);
            var tail=bytes.Skip(header+2*frame);
            foreach(var bad in new[]{
                prefix.Concat(first).Concat(tail).ToArray(),
                prefix.Concat(first).Concat(first).Concat(tail).ToArray(),
                prefix.Concat(second).Concat(first).Concat(tail).ToArray(),
                Changed(4),Changed(header+frame),Changed(header+frame+4),
                Changed(header+frame+120),Changed(header+2*frame-1),
                bytes.Take(bytes.Length-1).ToArray(),bytes.Concat(new byte[1]).ToArray()
            })Throws<InvalidDataException>(()=>codec.Decode(bad));
        }

        private static void CheckContinuationIntegrity()
        {
            const uint seed=9;
            const string hero=CampfireSourceRosterContent.Paladin;
            var codec=new SnapshotCodec();
            var old=new CampfireSourceSession(seed:seed,coordinated:true);
            var command=old.Options(hero).Single(c=>c.Kind==CommandKind.BeginCampfireApproach);
            Require(old.SubmitPlayer(command).Outcome==Outcome.Committed,"Missing coordinated approach.");
            var original=old.Save();
            var branch=old.ContinueCombat();
            var fresh=new CampfireSourceSession(seed:seed,continuation:true);
            Require(fresh.SubmitPlayer(command).Outcome==Outcome.Committed,"Missing continuation approach.");
            var bytes=branch.Save();
            Require(original.SequenceEqual(old.Save())&&bytes.SequenceEqual(fresh.Save())
                &&bytes.SequenceEqual(new CampfireSourceSession(seed:seed,saved:bytes,fullReplay:true).Save()),
                "Fork altered history or differs from the same command on new rules.");
            Throws<InvalidOperationException>(()=>branch.ContinueCombat());
            Throws<InvalidOperationException>(()=>new CampfireSourceSession(seed:seed,tactical:true).ContinueCombat());
            Throws<ArgumentException>(()=>new CampfireSourceSession(seed:seed+1,saved:bytes));
            var altered=codec.Decode(bytes);
            altered.RandomState^=1;
            var forged=codec.Encode(altered);
            Throws<ArgumentException>(()=>new CampfireSourceSession(seed:seed,saved:forged));
            // Independently reconstruct every tag. Rejection must not rely
            // on the outer checksum when a record was changed and re-framed.
            var payload=new byte[checked((int)BitConverter.ToInt64(bytes,4))];
            for(int offset=12,dest=0;offset<bytes.Length;){
                int size=BitConverter.ToInt32(bytes,offset+4);
                Buffer.BlockCopy(bytes,offset+8,payload,dest,size);
                offset+=size+40;dest+=size;
            }
            using(var hash=SHA256.Create()){
                var unframed=payload.Concat(hash.ComputeHash(payload)).ToArray();
                Throws<InvalidDataException>(()=>codec.Decode(unframed));
                byte[] Reframe(byte[] edited){
                    var tag=new byte[32];
                    for(int offset=12;offset<edited.Length;){
                        int size=BitConverter.ToInt32(edited,offset+4);
                        var input=tag.Concat(edited.Skip(4).Take(8)).Concat(edited.Skip(offset).Take(8+size)).ToArray();
                        tag=hash.ComputeHash(input);
                        tag.CopyTo(edited,offset+8+size);
                        offset+=size+40;
                    }
                    return edited;
                }
                Require(bytes.SequenceEqual(Reframe((byte[])bytes.Clone())),"Independent frame check failed.");
                void Reject(int index,int value){
                    var edited=(byte[])bytes.Clone();
                    BitConverter.GetBytes(value).CopyTo(edited,index);
                    Throws<InvalidDataException>(()=>codec.Decode(Reframe(edited)));
                }
                Reject(24,133);
                int start=Array.IndexOf(bytes,(byte)'j',32,altered.ContentFingerprint.Length);
                Require(start>=32,"Missing journal fingerprint.");
                Reject(start,BitConverter.ToInt32(new byte[]{97,57,45,48},0));
                var receipt=altered.Receipts.Single();
                int pos=System.Text.Encoding.ASCII.GetString(bytes).IndexOf(receipt.Principal,StringComparison.Ordinal);
                Require(pos>=32&&BitConverter.ToInt32(bytes,pos-8)==1,"Receipt count offset changed.");
                Reject(pos-8,int.MaxValue);
                int revision=pos+receipt.Principal.Length+8+receipt.Id.Length+receipt.Fingerprint.Length;
                Require(BitConverter.ToInt64(bytes,revision)==1,"Receipt revision offset changed.");
                Reject(revision,2);
                // An otherwise equivalent 0/2 clock must not be silently normalized.
                Reject(revision+16,2);
            }
            Require(original.SequenceEqual(old.Save())&&branch.Save().SequenceEqual(bytes),"Negative probes changed either owner.");
        }
    }
}
#endif
