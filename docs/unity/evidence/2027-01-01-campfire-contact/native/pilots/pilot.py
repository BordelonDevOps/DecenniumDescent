from pathlib import Path
import sys
pkg=Path('com.decennium.foundation')
base=Path('artifacts/lag13')/sys.argv[1]
base.mkdir(exist_ok=True)
def edit(src,*pairs):
    p=next(pkg.glob(src))
    s=p.read_bytes()
    for a,b in pairs:
        a=a.encode();b=b.encode()
        if a not in s:a=a.replace(b'\n',b'\r\n')
        assert s.count(a)==1,(src,a)
        s=s.replace(a,b)
    (base/p.name).write_bytes(s)
read='read' in sys.argv
write='write' in sys.argv
cs=[]
if read:
    edit('Runtime/Persistence/CombatJournalStream.cs',('        public override int Read(byte[] buffer,int target,int count)', '''        // Only bytes in a frame already authenticated by NextFrame. For a
        // new frame, a crossing, or the end of the journal let Read handle
        // the complete operation, including partial input and its errors.
        internal bool TryTakeVerified(int count, out ReadOnlySpan<byte> bytes)
        {
            if (count <= 0 || count > available - offset) {
                bytes = default;
                return false;
            }
            bytes = new ReadOnlySpan<byte>(block, PrefixBytes + offset, count);
            offset += count;
            position += count;
            return true;
        }

        public override int Read(byte[] buffer,int target,int count)'''.replace('authenticated','checked')))
    cs.extend([
        ('            internal JournalReader(Stream stream):base(stream,Utf8,true){}','''            internal readonly CombatJournalStream Pages;
            internal JournalReader(Stream stream):base(stream,Utf8,true){ Pages=stream as CombatJournalStream; }

            // Consume primitives directly only when entirely in the current verified page.
            public override int ReadInt32() => Pages != null && Pages.TryTakeVerified(4,out var bytes)
                ? System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(bytes) : base.ReadInt32();
            public override uint ReadUInt32() => Pages != null && Pages.TryTakeVerified(4,out var bytes)
                ? System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes) : base.ReadUInt32();
            public override long ReadInt64() => Pages != null && Pages.TryTakeVerified(8,out var bytes)
                ? System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(bytes) : base.ReadInt64();'''),
        ('                // Match ReadBytes across short reads.', '''                if (journal.Pages != null && journal.Pages.TryTakeVerified(n,out var pageBytes))
                    return Utf8.GetString(pageBytes);
                // Match ReadBytes across short reads.''')])
if write:
    cs.extend([
        ('internal readonly byte[] TextBytes=new byte[Utf8.GetMaxByteCount(ShortText)];','internal readonly byte[] TextBytes=new byte[sizeof(int)+Utf8.GetMaxByteCount(ShortText)];'),
        ('''                int count=Utf8.GetBytes(value,0,value.Length,journal.TextBytes,0);
                writer.Write(count);
                writer.Write(journal.TextBytes,0,count);''','''                // The same little-endian byte count and strict UTF-8 bytes, in one write.
                int count=Utf8.GetBytes(value,0,value.Length,journal.TextBytes,sizeof(int));
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(journal.TextBytes,count);
                writer.Write(journal.TextBytes,0,sizeof(int)+count);''')])
if cs:edit('Runtime/Persistence/SnapshotCodec.cs',*cs)
if 'burden' in sys.argv:
    edit('Laboratory/Model/PortableEquipment.cs',('''            var current = item;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            while (current.ParentId != "") {
                if (!seen.Add(current.ParentId)) return false;
                current = s.PortableEquipment.Single(x => x.Id == current.ParentId);
            }''','''            // Most items are roots or direct children. Only a second parent
            // can repeat an ID. Keep the same Single checks and visit order.
            var current = item;
            if (current.ParentId != "") {
                var first = current.ParentId;
                current = s.PortableEquipment.Single(x => x.Id == first);
                if (current.ParentId != "") {
                    var seen = new HashSet<string>(StringComparer.Ordinal) { first };
                    do {
                        if (!seen.Add(current.ParentId)) return false;
                        current = s.PortableEquipment.Single(x => x.Id == current.ParentId);
                    } while (current.ParentId != "");
                }
            }'''))


