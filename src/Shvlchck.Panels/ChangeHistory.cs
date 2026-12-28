// 261228_code
// 261228_documentation
namespace Shvlchck.Panels;

/// <summary>Undo and redo for a program, and whether something is not saved yet.</summary>
/// <remarks>
/// It keeps whole versions of what the program edits. So the type must be one that nobody changes afterwards, such as a record. Two
/// versions share everything that did not change between them, so they need little memory.<br/>
/// <c>history.Change("Smoke", effect with { Smoke = 2f })</c> says what changed. While a slider is dragged, the changes with the same name
/// count as one. Call <see cref="Settle"/> in every step in which <see cref="ToolScreen.IsChanging"/> is false, so that the next drag is a
/// change of its own.
/// </remarks>
/// <typeparam name="T">What the program edits.</typeparam>
public sealed class ChangeHistory<T>
    where T : class
{
    private readonly int most;
    private readonly List<Version> undoable = [];
    private readonly List<Version> redoable = [];
    private T saved;

    /// <summary>The name of the change that can still grow, or null.</summary>
    private string? growing;

    /// <summary>Creates a history for something that is saved as it is.</summary>
    /// <param name="start">What the program edits.</param>
    /// <param name="most">How many changes can be undone, from 1. The oldest ones are forgotten.</param>
    public ChangeHistory(T start, int most = 200)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentOutOfRangeException.ThrowIfLessThan(most, 1);
        this.most = most;
        Current = saved = start;
    }

    /// <summary>Gets what the program edits, as it is now.</summary>
    public T Current { get; private set; }

    /// <summary>Gets whether something can be undone.</summary>
    public bool CanUndo => undoable.Count > 0;

    /// <summary>Gets whether something can be done again.</summary>
    public bool CanRedo => redoable.Count > 0;

    /// <summary>Gets the name of the change that <see cref="Undo"/> takes back, or null.</summary>
    public string? UndoName => CanUndo ? undoable[^1].Name : null;

    /// <summary>Gets the name of the change that <see cref="Redo"/> does again, or null.</summary>
    public string? RedoName => CanRedo ? redoable[^1].Name : null;

    /// <summary>Gets whether something is not saved yet. Going back to what was saved counts as saved.</summary>
    public bool HasUnsavedChanges => !ReferenceEquals(Current, saved) && !EqualityComparer<T>.Default.Equals(Current, saved);

    /// <summary>Says what changed.</summary>
    /// <param name="name">What the player did, such as "Smoke". Changes with the same name count as one until <see cref="Settle"/>.</param>
    /// <param name="changed">The new version. Nothing happens when it equals the current one.</param>
    public void Change(string name, T changed)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(changed);

        if (EqualityComparer<T>.Default.Equals(Current, changed))
        {
            return;
        }

        if (growing != name)
        {
            undoable.Add(new Version(name, Current));

            if (undoable.Count > most)
            {
                undoable.RemoveAt(0);
            }
        }

        redoable.Clear();
        growing = name;
        Current = changed;
    }

    /// <summary>Ends the change that could still grow. The next one can then be undone on its own, even with the same name.</summary>
    public void Settle()
    {
        growing = null;
    }

    /// <summary>Takes the last change back. Nothing happens when there is none.</summary>
    /// <returns>True when something was taken back.</returns>
    public bool Undo()
    {
        return Go(undoable, redoable);
    }

    /// <summary>Does the change again that was taken back last. Nothing happens when there is none.</summary>
    /// <returns>True when something was done again.</returns>
    public bool Redo()
    {
        return Go(redoable, undoable);
    }

    /// <summary>Says that the program saved what it edits.</summary>
    public void MarkSaved()
    {
        saved = Current;
        Settle();
    }

    /// <summary>Begins with something else, such as another file. Nothing can be undone then, and it counts as saved.</summary>
    /// <param name="start">What the program edits now.</param>
    public void Restart(T start)
    {
        ArgumentNullException.ThrowIfNull(start);
        undoable.Clear();
        redoable.Clear();
        Current = saved = start;
        Settle();
    }

    private bool Go(List<Version> from, List<Version> to)
    {
        Settle();

        if (from.Count == 0)
        {
            return false;
        }

        Version version = from[^1];
        from.RemoveAt(from.Count - 1);
        to.Add(version with { Other = Current });
        Current = version.Other;
        return true;
    }

    /// <param name="Name">What the player did.</param>
    /// <param name="Other">The version on the other side of the change.</param>
    private readonly record struct Version(string Name, T Other);
}
