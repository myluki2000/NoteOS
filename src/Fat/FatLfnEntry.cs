using System.Runtime.InteropServices;

namespace NoteOS.Fat;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public unsafe struct FatLfnEntry
{
    public byte SequenceNumber;
    public fixed ushort Name1[5];
    public byte Attributes;
    public byte Type;
    public byte Checksum;
    public fixed ushort Name2[6];
    public ushort FirstCluster;
    public fixed ushort Name3[2];
}