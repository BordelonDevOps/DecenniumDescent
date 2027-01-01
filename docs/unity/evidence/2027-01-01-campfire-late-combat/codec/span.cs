using System;
public static class ByteSpanProbe
{
    public static bool Check(byte[] actual, byte[] expected, int offset,int count) =>
        actual.AsSpan().SequenceEqual(expected) && actual.AsSpan(0,count).SequenceEqual(expected.AsSpan(offset,count));
}
