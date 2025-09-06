using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace NoteOS.Fat;

public unsafe struct DirectoryEnumerator
{
    private uint firstCluster;
    private uint currentCluster;
    private uint currentEntryInCluster;

    private FatVolume* volume;

    public DirectoryEnumerator(FatVolume* volume, uint firstCluster)
    {
        this.firstCluster = firstCluster;
        this.currentCluster = firstCluster;
        this.volume = volume;
    }

    private FatDirectoryEntry current;
    public FatDirectoryEntry Current => current;

    public bool MoveNext()
    {
        uint bytesPerCluster = (uint)volume->BytesPerCluster;

        byte* clusterBytes = stackalloc byte[(int)volume->BytesPerCluster];
        bool result = volume->ReadCluster(currentCluster, clusterBytes);
        Debug.Assert(result, "Failed to read directory sectors.");
        fixed (FatDirectoryEntry* currentPtr = &current)
        {
            Unsafe.Memcpy(currentPtr, clusterBytes + currentEntryInCluster * sizeof(FatDirectoryEntry), (uint)sizeof(FatDirectoryEntry));
            if (*(byte*)currentPtr == 0x0)
            {
                Debug.WriteLine("End of directory.");
                return false; // End of directory
            }
        }

        currentEntryInCluster++;
        if (currentEntryInCluster >= volume->BytesPerCluster / sizeof(FatDirectoryEntry))
        {
            currentCluster = volume->NextClusterAddress(currentCluster);
            currentEntryInCluster = 0;
        }

        return true;
    }

    public void Reset()
    {
        currentCluster = firstCluster;
        currentEntryInCluster = 0;
    }
}