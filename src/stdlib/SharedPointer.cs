using System;
using System.Diagnostics;

namespace NoteOS.stdlib;

public unsafe struct SharedPointer<T> : IDisposable
{
    private Holder holder;

    private SharedPointer(Holder holder) {
        this.holder = holder;
    }

    public static SharedPointer<T> Create(T obj) 
    {
        return new SharedPointer<T>(
            new Holder
            {
                Pointer = obj,
                RefCount = 1
            }
        );
    }

    public SharedPointer<T> Clone() {
        if (holder == null)
            Debug.Fail("SharedPointer: Holder is null.");

        holder.RefCount++;
        return new SharedPointer<T>(this.holder);
    }

    public T Value
    {
        get
        {
            if (holder == null)
                Debug.Fail("SharedPointer: Holder is null.");

            if(holder.Pointer == null)
                Debug.Fail("SharedPointer: NullPointerException: Attempted to access a null Value.");

            return holder.Pointer;
        }
    }
        

    public static bool operator true(SharedPointer<T> sp)
    {
        if (sp.holder == null)
            Debug.Fail("SharedPointer: Holder is null.");
        return sp.holder.Pointer != null;
    }

    public static bool operator false(SharedPointer<T> sp)
    {
        if (sp.holder == null)
            Debug.Fail("SharedPointer: Holder is null.");
        return sp.holder.Pointer == null;
    }

    public void Dispose()
    {
        if (holder == null)
            Debug.Fail("SharedPointer: Holder is null.");

        holder.RefCount--;
        
        if (holder.RefCount == 0)
        {
            if (holder.Pointer != null)
                object.Free(holder.Pointer);

            object.Free(holder);
            holder = null;
        }
    }

    private class Holder {
        public T Pointer { get; set; }
        public uint RefCount { get; set; }
    }
}