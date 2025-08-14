using System;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace NoteOS.GarbageCollection;

public static unsafe class GC {
    private static void* stackBase;

    private const bool ENABLE_DEBUG = true;
    
    public static void Setup() {
        stackBase = get_stack_pointer();
        if (stackBase == null) {
            Debug.Fail("Failed to get stack pointer.");
        }
        if (ENABLE_DEBUG) {
            Debug.Write("Garbage collector initialized. Base stack pointer: ");
            Debug.WriteLine((nuint)stackBase, true);
        }
    }

    public static void Collect() {
        void* dataStart = get_data_start();
        void* dataEnd = get_data_end();

        if (dataStart == null || dataEnd == null) {
            Debug.Fail("Failed to get data segment bounds.");
            return;
        }

        void** dataPtr = dataStart;
        while ((nuint)dataPtr < (nuint)dataEnd) {
            void* objPtr = *dataPtr;
            if (objPtr != null) {
                // Here we would normally check if the object is reachable.
                // For now, we just print the address of the object.
                Debug.WriteLine($"Found object at: {(nuint)obj}");
            }
            dataPtr++;
        }
    }

    [DllImport("baselib", CallingConvention = CallingConvention.Cdecl)]
    private static extern void* get_data_start();

    [DllImport("baselib", CallingConvention = CallingConvention.Cdecl)]
    private static extern void* get_data_end();

    [DllImport("baselib", CallingConvention = CallingConvention.Cdecl)]
    private static extern void* get_stack_pointer();
}