using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Decennium.Foundation
{
    // DDJ1 frames the complete canonical snapshot (including its receipt journal).
    // Checksums detect damaged frames. Only policy replay verifies game semantics.
    // Every frame commits to the previous digest, byte length, index and content.
    // No table sized by an untrusted frame or record count is materialized.
    internal sealed class CombatJournalStream : Stream
    {
        private const int Magic=0x314A4444; // DDJ1
        internal const int SegmentBytes=65536;
        private const int HeaderBytes=12, FrameOverhead=40, PrefixBytes=48;
        private readonly BinaryReader input;
        private readonly byte[] block=new byte[PrefixBytes+SegmentBytes];
        private readonly SHA256 hash=SHA256.Create();
        private int index,offset,available;
        private long position;
        public override long Length {get;}
        public override long Position { get=>position; set=>throw new NotSupportedException(); }
        public override bool CanRead=>true;
        public override bool CanSeek=>false;
        public override bool CanWrite=>false;
        public override void Flush(){}
        public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
        public override void SetLength(long length)=>throw new NotSupportedException();
        public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();

        internal static bool HasMarker(Stream source)
        {
            if(source.Length<4)return false;
            using(var reader=new BinaryReader(source,System.Text.Encoding.UTF8,true)){
                bool match=reader.ReadInt32()==Magic;
                source.Position=0;
                return match;
            }
        }

        // One encoding for an entire payload, including the final short page.
        private static void Header(byte[] page,long length,int index,int count)
        {
            for(int i=0;i<8;i++)page[32+i]=(byte)(length>>(8*i));
            for(int i=0;i<4;i++){
                page[40+i]=(byte)(index>>(8*i));
                page[44+i]=(byte)(count>>(8*i));
            }
        }

        internal static byte[] Pack(byte[] payload,int length)
        {
            // The backing store may have spare capacity. Only the written
            // prefix participates in the existing DDJ1 framing and digest.
            if(length<0||length>payload.Length)throw new ArgumentOutOfRangeException(nameof(length));
            long pages=(length+(long)SegmentBytes-1)/SegmentBytes;
            var result=new byte[checked((int)(HeaderBytes+length+pages*FrameOverhead))];
            var page=new byte[PrefixBytes+Math.Min(length,SegmentBytes)];
            using(var digest=SHA256.Create())
            using(var memory=new MemoryStream(result,true))
            using(var writer=new BinaryWriter(memory)){
                writer.Write(Magic);
                writer.Write((long)length);
                int cursor=0,index=0;
                while(cursor<length){
                    int size=Math.Min(SegmentBytes,length-cursor);
                    Header(page,length,index,size);
                    Buffer.BlockCopy(payload,cursor,page,PrefixBytes,size);
                    byte[] tag=digest.ComputeHash(page,0,PrefixBytes+size);
                    writer.Write(index++);
                    writer.Write(size);
                    writer.Write(payload,cursor,size);
                    writer.Write(tag);
                    Buffer.BlockCopy(tag,0,page,0,tag.Length);
                    cursor+=size;
                }
                writer.Flush();
                if(memory.Position!=result.Length)throw new InvalidDataException("Incomplete continuation output.");
                return result;
            }
        }

        internal CombatJournalStream(Stream source)
        {
            input=new BinaryReader(source,System.Text.Encoding.UTF8,true);
            if(source.Length<HeaderBytes||source.Length>int.MaxValue||input.ReadInt32()!=Magic)
                throw new InvalidDataException("Invalid continuation header.");
            Length=input.ReadInt64();
            long physical=source.Length-HeaderBytes;
            if(Length<40||Length>physical||physical-Length!=FrameOverhead*((Length-1)/SegmentBytes+1))
                throw new InvalidDataException("Incomplete or trailing continuation data.");
        }

        // The public save API returns byte[]. Refuse a container that it
        // could not round-trip. For files verify the entire chain before
        // trusting even an early record count or allocating its history.
        internal static void VerifyFile(FileStream file)
        {
            using(var journal=new CombatJournalStream(file)){
                while(journal.position<journal.Length){
                    journal.NextFrame();
                    journal.position+=journal.available;
                }
            }
            file.Position=0;
        }

        private void NextFrame()
        {
            int size=(int)Math.Min(SegmentBytes,Length-position);
            if(input.ReadInt32()!=index||input.ReadInt32()!=size)
                throw new InvalidDataException("Invalid continuation segment order or length.");
            Header(block,Length,index++,size);
            int received=0;
            while(received<size){
                int n=input.Read(block,PrefixBytes+received,size-received);
                if(n==0)throw new EndOfStreamException();
                received+=n;
            }
            byte[] tag=hash.ComputeHash(block,0,PrefixBytes+size);
            if(!tag.SequenceEqual(input.ReadBytes(32)))throw new InvalidDataException("Damaged continuation segment.");
            Buffer.BlockCopy(tag,0,block,0,tag.Length);
            offset=0;
            available=size;
        }

        public override int Read(byte[] buffer,int target,int count)
        {
            if(buffer==null)throw new ArgumentNullException(nameof(buffer));
            if(target<0||count<0||target>buffer.Length-count)throw new ArgumentOutOfRangeException();
            int copied=0;
            while(copied<count&&position<Length){
                if(offset==available)NextFrame();
                int n=Math.Min(available-offset,count-copied);
                Buffer.BlockCopy(block,PrefixBytes+offset,buffer,target+copied,n);
                offset+=n;
                position+=n;
                copied+=n;
            }
            return copied;
        }

        public override int ReadByte()
        {
            if(position>=Length)return -1;
            if(offset==available)NextFrame();
            position++;
            return block[PrefixBytes+offset++];
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing){input.Dispose();hash.Dispose();}
            base.Dispose(disposing);
        }
    }
}
