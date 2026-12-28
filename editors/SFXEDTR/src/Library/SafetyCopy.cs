// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The text of one effect with changes that are not saved.</summary>
internal sealed record UnsavedEffect
{
    [DataValue("The file of the effect in the library.")]
    public required string Name { get; init; }

    [DataValue("All of its text, with the changes.")]
    public required string Text { get; init; }
}

/// <summary>What nobody saved yet. It is in the player's folder, for the case that the program stops unexpectedly.</summary>
internal sealed record UnsavedWork
{
    public const string FileName = "unsaved.json";

    public static DataFormat<UnsavedWork> Format { get; } = new(
        "unsaved", version: 1, "What nobody saved yet in SFXEDTR.", EditorJson.Default.UnsavedWork);

    [DataValue("The effects with changes.")]
    public IReadOnlyList<UnsavedEffect> Effects { get; init; } = [];
}

/// <summary>Keeps a copy of everything that is not saved, a moment after the last change.</summary>
internal sealed class SafetyCopy
{
    private readonly PlayerFiles files;
    private readonly int stepsToWait;
    private int stepsLeft;
    private bool isEmpty;

    /// <summary>What somebody wants to be asked about again.</summary>
    private IReadOnlyList<UnsavedEffect> left = [];

    /// <param name="files">The files of the player.</param>
    /// <param name="stepsToWait">How many steps to wait after a change, because a drag would write a file in every step.</param>
    public SafetyCopy(PlayerFiles files, int stepsToWait)
    {
        this.files = files;
        this.stepsToWait = stepsToWait;
        Found = Read();
        isEmpty = Found.Count == 0;
    }

    /// <summary>What was left when the program stopped the last time. It is empty after somebody closed it in the usual way.</summary>
    public IReadOnlyList<UnsavedEffect> Found { get; private set; }

    /// <summary>Gives what was left, after somebody took it back or did not want it, and forgets it.</summary>
    public IReadOnlyList<UnsavedEffect> TakeFound()
    {
        IReadOnlyList<UnsavedEffect> found = Found;
        Found = [];
        return found;
    }

    /// <summary>Keeps what was left for the next time, beside everything that is new until then.</summary>
    public void Leave()
    {
        left = Found;
        Found = [];
    }

    /// <summary>Says that something changed.</summary>
    public void NoteChange()
    {
        stepsLeft = stepsToWait;
    }

    /// <summary>Lets time pass, and writes the copy when it is time.</summary>
    /// <param name="hasUnsaved">Whether there is something to keep.</param>
    /// <param name="find">Gives it.</param>
    public void Step(bool hasUnsaved, Func<IReadOnlyList<UnsavedEffect>> find)
    {
        // While the question about the last time is open, its answer needs the old copy.
        if (Found.Count > 0)
        {
            return;
        }

        if (!hasUnsaved)
        {
            Clear();
        }
        else if (stepsLeft > 0 && --stepsLeft == 0)
        {
            Write(find());
        }
    }

    /// <summary>Empties the copy, because everything is saved or nobody wants it.</summary>
    public void Clear()
    {
        stepsLeft = 0;

        if (!isEmpty)
        {
            Write([]);
        }
    }

    private void Write(IReadOnlyList<UnsavedEffect> effects)
    {
        try
        {
            IReadOnlyList<UnsavedEffect> all = [.. effects, .. left.Where(old => effects.All(effect => effect.Name != old.Name))];
            files.Write(UnsavedWork.FileName, new UnsavedWork { Effects = all }, UnsavedWork.Format);
            isEmpty = effects.Count == 0;
        }
        catch (ShvlchckException exception)
        {
            // Work goes on without a copy. Trying again in every step would only make it slow.
            isEmpty = true;
            Console.Error.WriteLine($"Warning: {exception.Message}");
        }
    }

    private IReadOnlyList<UnsavedEffect> Read()
    {
        try
        {
            return files.Read(UnsavedWork.FileName, UnsavedWork.Format)?.Effects ?? [];
        }
        catch (ShvlchckException exception)
        {
            Console.Error.WriteLine($"Warning: {exception.Message}");
            return [];
        }
    }
}
