using System;
using System.Numerics;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using NoteOS;
using NoteOS.EfiProtocols;
using NoteOS.Ahci;
using NoteOS.ExtensionMethods;

namespace NoteOS.Fat;

public unsafe struct FatDrive
{
    private HbaPort* port;

    private MasterBootRecord mbr;

    public FatVolumeInlineArray Volumes;

    public FatDrive(HbaPort* port)
    {
        this.port = port;

        byte* firstSectorBytes = stackalloc byte[512];
        bool result = port->Read(0x0, 0x0, 1, (byte*)firstSectorBytes);
        Debug.Assert(result, "Failed to read first sector of disk.");

        // check if first sector is MBR or VBR
        if (firstSectorBytes[0] == 0xEB && firstSectorBytes[1] == 0x3C && firstSectorBytes[2] == 0x90)
        {
            Debug.WriteLine("First sector is VBR.");
            Volumes[0] = new FatVolume(port, new MbrPartitionTableEntry { LbaStartAddress = 0x0 });
        }
        else
        {
            Debug.WriteLine("First sector is MBR.");
            fixed (MasterBootRecord* mbrPtr = &this.mbr)
            {
                Debug.WriteLine("Reading MBR...");
                result = port->Read(0x0, 0x0, 1, (byte*)mbrPtr);
                Debug.Assert(result, "Failed to read MBR of disk.");
            }
            for (int i = 0; i < 4; i++)
            {
                if (mbr.PartitionTableEntries[i].HasPartition)
                {
                    Volumes[i] = new FatVolume(port, mbr.PartitionTableEntries[i]);
                }
            }
        }
    }
}

[InlineArray(4)]
public struct FatVolumeInlineArray
{
    FatVolume? Element;
}

public unsafe struct FatVolume
{

    private HbaPort* port;
    private MbrPartitionTableEntry partitionTableEntry;

    private FatBootSector bootSector;

    /// <summary>
    /// Total sectors in volume (including VBR).
    /// </summary>
    public uint TotalSectors => (bootSector.TotalSectors16 == 0) ? bootSector.TotalSectors32 : bootSector.TotalSectors16;

    /// <summary>
    /// FAT size in sectors.
    /// </summary>
    public uint FatSize
    {
        get
        {
            fixed (FatBootSector* bsPtr = &bootSector)
            {
                return (bootSector.TableSize16 == 0)
                    ? ((Fat32ExtendedBootSector*)bsPtr->ExtendedSection)->TableSize32
                    : bootSector.TableSize16;
            }
        }
    }

    /// <summary>
    /// The size of the root directory (unless volume is FAT32, in which case the size will be 0).
    /// This calculation will round up. 32 is the size of a FAT directory in bytes. 
    /// </summary>
    public uint RootDirectorySectorCount => (((uint)bootSector.RootEntryCount * 32 + bootSector.BytesPerSector - 1) / bootSector.BytesPerSector);

    /// <summary>
    /// The first data sector (that is, the first sector in which directories and files may be stored)
    /// </summary>
    public uint FirstDataSector => bootSector.ReservedSectorCount + bootSector.TableCount * FatSize + RootDirectorySectorCount;

    /// <summary>
    /// The first sector in the File Allocation Table.
    /// </summary>
    public uint FirstFatSector => bootSector.ReservedSectorCount;

    /// <summary>
    /// The total number of data sectors.
    /// </summary>
    public uint DataSectorCount => TotalSectors - (bootSector.ReservedSectorCount + (bootSector.TableCount * FatSize) + RootDirectorySectorCount);

    /// <summary>
    /// The total number of clusters.
    /// This rounds down.
    /// </summary>
    public uint TotalClusterCount => DataSectorCount / bootSector.SectorsPerCluster;
    public uint BytesPerCluster => (uint)bootSector.SectorsPerCluster * bootSector.BytesPerSector;

    public FatType FatType
    {
        get
        {
            if (bootSector.BytesPerSector == 0)
                return FatType.EXFAT;
            else if (TotalClusterCount < 4085)
                return FatType.FAT12;
            else if (TotalClusterCount < 65525)
                return FatType.FAT16;
            else
                return FatType.FAT32;
        }
    }

    public FatVolume(HbaPort* port, MbrPartitionTableEntry partitionTableEntry)
    {
        this.port = port;
        this.partitionTableEntry = partitionTableEntry;

        byte* bootSectorBytes = stackalloc byte[512];

        Debug.WriteLine("Reading VBR of partition...");
        bool result = port->Read(partitionTableEntry.LbaStartAddress, 0x0, 1, bootSectorBytes);

        Debug.Assert(result, "Failed to read VBR of partition.");
        fixed (FatBootSector* bootSectorPtr = &bootSector)
        {
            Unsafe.Memcpy((void*)bootSectorPtr, bootSectorBytes, (uint)sizeof(FatBootSector));
        }

        if (FatType != FatType.FAT32)
        {
            Debug.Fail("Only FAT32 volumes are supported.");
        }
    }

    public DirectoryEnumerator GetEnumerator()
    {
        uint rootCluster32 = 0;
        fixed (FatBootSector* bsPtr = &bootSector)
        {
            rootCluster32 = ((Fat32ExtendedBootSector*)bsPtr->ExtendedSection)->RootCluster;
        }

        ref FatVolume self = ref this;
        fixed(FatVolume* thisPtr = &self)
        {
            GraphicsOutputProtocol.PrintLine(BytesPerCluster.ToString(true));
            Debug.Write("Root cluster: ");
            Debug.WriteLine(rootCluster32, true);
            DirectoryEnumerator result = new DirectoryEnumerator(thisPtr, rootCluster32);
            return result;
        }
    }

    public bool ReadCluster(uint cluster, byte* buffer)
    {
        Debug.Write("Reading cluster: ");
        Debug.WriteLine(cluster, true);
        ulong sector = FirstSectorOfCluster(cluster);
        Debug.Write("Sector: ");
        Debug.WriteLine(sector, true);
        Debug.Write("Sectors per cluster: ");
        Debug.WriteLine(bootSector.SectorsPerCluster, true);
        bool result = port->Read((uint)sector, (uint)(sector >> 32), bootSector.SectorsPerCluster, buffer);
        if(result) {
            Debug.WriteLine("Read cluster successfully.");
        } else {
            Debug.WriteLine("Failed to read cluster.");
            Debug.Fail("Failed to read cluster.");
        }
        return result;
    }

    public ulong FirstSectorOfCluster(uint cluster)
    {
        return ((ulong)(cluster - 2) * bootSector.SectorsPerCluster) + FirstDataSector;
    }

    public uint NextClusterAddress(uint cluster)
    {
        if (FatType != FatType.FAT16 && FatType != FatType.FAT32)
        {
            Debug.Fail("Only FAT16 and FAT32 are supported.");
        }

        uint fatOffset = cluster * (uint)(FatType switch
        {
            FatType.FAT16 => 2,
            FatType.FAT32 => 4,
            _ => 0
        });
        uint sector = FirstFatSector + (fatOffset / bootSector.BytesPerSector);
        uint offset = fatOffset % bootSector.BytesPerSector;

        byte* fatSectorBytes = stackalloc byte[bootSector.BytesPerSector];
        bool result = port->Read(sector, 0, 1, fatSectorBytes);
        Debug.Assert(result, "Failed to read FAT sector.");

        uint nextCluster = *(uint*)fatSectorBytes[offset];
        if (FatType == FatType.FAT16)
        {
            return nextCluster & 0xFFFF;
        }
        else if (FatType == FatType.FAT32)
        {
            return nextCluster & 0x0FFFFFFF;
        }

        Debug.Fail("Only FAT16 and FAT32 are supported.");
        return 0x0;
    }
}

public enum FatType
{
    FAT12,
    FAT16,
    FAT32,
    EXFAT
}
