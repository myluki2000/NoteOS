namespace NoteOS.stdlib;

public unsafe struct UniquePointer<T> : IDisposable
{
    private T pointer;

    private UniquePointer(T obj)
    {
        pointer = obj;
    }

    public static UniquePointer<T> Create(T obj)
    {
        return new UniquePointer<T>(obj);
    }

    public T Value
    {
        get
        {
            if (holder == null)
                Debug.Fail("UniquePointer: Holder is null.");

            if(holder.Pointer == null)
                Debug.Fail("UniquePointer: NullPointerException: Attempted to access a null Value.");

            return holder.Pointer;
        }
    }

    /// <summary>
    /// Converts the UniquePointer into a SharedPointer. After calling this method, the UniquePointer will no longer own the object.
    /// </summary>
    public SharedPointer<T> MakeShared() {
        if (pointer == null)
            Debug.Fail("UniquePointer: NullPointerException: Attempted to access a null Value while MakeShared()");

        var sp = SharedPointer<T>.Create(pointer);
        pointer = null;
        return sp;
    }

    public static bool operator true(UniquePointer<T> sp)
    {
        if (sp.holder == null)
            Debug.Fail("UniquePointer: Holder is null.");
        return sp.holder.Pointer != null;
    }

    public static bool operator false(UniquePointer<T> sp)
    {
        if (sp.holder == null)
            Debug.Fail("UniquePointer: Holder is null.");
        return sp.holder.Pointer == null;
    }

    public void Dispose()
    {
        if (pointer != null)
        {
            object.Free(pointer);
            pointer = null;
        }
    }
}