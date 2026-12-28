// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Speaking;

/// <summary>A list that keeps its room when it is emptied, so that filling it again makes no garbage.</summary>
internal sealed class ReusableList<T>(int capacity)
    where T : struct
{
    private T[] items = new T[capacity];

    public int Count { get; private set; }

    public ref T this[int index] => ref items.AsSpan(0, Count)[index];

    public ReadOnlySpan<T> Items => items.AsSpan(0, Count);

    public void Clear()
    {
        Count = 0;
    }

    public void Add(T item)
    {
        if (Count == items.Length)
        {
            Array.Resize(ref items, items.Length * 2);
        }

        items[Count] = item;
        Count++;
    }
}
