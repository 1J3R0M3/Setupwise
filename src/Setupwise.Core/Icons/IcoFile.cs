using System.Buffers.Binary;

namespace Setupwise.Core.Icons;

/// <summary>Reads the image list of a Windows <c>.ico</c> file (for the notification area icon, R-24).</summary>
public static class IcoFile
{
    /// <summary>
    /// The image that fits <paramref name="size"/> pixels best: the smallest one that is at least that big (Windows
    /// scales it down cleanly), or the biggest one if all are smaller. Null if the data is not a valid icon file.
    /// </summary>
    public static (int Offset, int Length, int Size)? Pick(ReadOnlySpan<byte> ico, int size)
    {
        if (ico.Length < 6 || BinaryPrimitives.ReadUInt16LittleEndian(ico) != 0 || BinaryPrimitives.ReadUInt16LittleEndian(ico[2..]) != 1)
            return null;
        var count = BinaryPrimitives.ReadUInt16LittleEndian(ico[4..]);
        (int Offset, int Length, int Size)? best = null;
        for (var i = 0; i < count; i++)
        {
            var entryStart = 6 + (16 * i);
            if (entryStart + 16 > ico.Length) return null;
            var entry = ico.Slice(entryStart, 16);
            var width = entry[0] == 0 ? 256 : entry[0]; // 0 means 256
            var length = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]);
            var offset = BinaryPrimitives.ReadInt32LittleEndian(entry[12..]);
            if (length <= 0 || offset < 0 || (long)offset + length > ico.Length) continue;

            var candidate = (offset, length, width);
            if (best is not { } current) best = candidate;
            else if (current.Size < size ? width > current.Size : width >= size && width < current.Size) best = candidate;
        }
        return best;
    }
}
