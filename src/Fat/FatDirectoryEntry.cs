using System.Runtime.InteropServices;

namespace NoteOS.Fat;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public unsafe struct FatDirectoryEntry
{
    public fixed byte FileName[11];
    public byte Attributes;
    public byte Reserved;
    /// <summary>
    /// Creation time in hundredths of a second, although the official FAT Specification from Microsoft says it is tenths of a second. 
    /// Range 0-199 inclusive. Based on simple tests, Ubuntu16.10 stores either 0 or 100 while Windows7 stores 0-199 in this field. 
    /// </summary>
    public byte CreationTimeTenths;
    /// <summary>
    /// The time that the file was created. Multiply Seconds by 2. 
    /// Hour: 5 bits
    /// Minute: 6 bits
    /// Second: 5 bits
    /// </summary>
    public ushort CreationTime;
    /// <summary>
    /// The date that the file was created.
    /// Year: 7 bits
    /// Month: 4 bits
    /// Day: 5 bits
    /// </summary>
    public ushort CreationDate;
    /// <summary>
    /// The date that the file was last accessed at.
    /// Year: 7 bits
    /// Month: 4 bits
    /// Day: 5 bits
    /// </summary>
    public ushort LastAccessedDate;
    /// <summary>
    /// The high 16 bits of this entry's first cluster number. For FAT 12 and FAT 16 this is always zero. 
    /// </summary>
    public ushort FirstClusterHigh;
    /// <summary>
    /// The time that the file was last modified at. Multiply Seconds by 2. 
    /// Hour: 5 bits
    /// Minute: 6 bits
    /// Second: 5 bits
    /// </summary>
    public ushort LastModifiedTime;
    /// <summary>
    /// The date that the file was last modified at.
    /// Year: 7 bits
    /// Month: 4 bits
    /// Day: 5 bits
    /// </summary>
    public ushort LastModifiedDate;
    /// <summary>
    /// The low 16 bits of this entry's first cluster number. Use this number to find the first cluster for this entry. 
    /// </summary>
    public ushort FirstClusterLow;
    /// <summary>
    /// File size in bytes.
    /// </summary>
    public uint FileSize;
}