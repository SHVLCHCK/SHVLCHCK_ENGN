// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Effects;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>An effect that somebody opened, with every change since then. What is changed is the text of its file.</summary>
internal sealed class EffectDocument
{
    private readonly HashSet<string> kept = new(StringComparer.Ordinal);

    /// <param name="effect">The effect.</param>
    /// <param name="isNew">Whether no file has it yet.</param>
    public EffectDocument(ShelfEffect effect, bool isNew = false)
    {
        Effect = effect;
        IsNew = isNew;
        Name = effect.Name;
        SavedText = EffectEdits.ToText(effect.Contents);
        History = new ChangeHistory<string>(SavedText);
    }

    /// <summary>The name of the file.</summary>
    public string Name { get; }

    /// <summary>The effect as it was opened or saved last.</summary>
    public ShelfEffect Effect { get; private set; }

    /// <summary>Whether no file has it yet.</summary>
    public bool IsNew { get; private set; }

    public ChangeHistory<string> History { get; }

    /// <summary>The text that is in the file.</summary>
    public string SavedText { get; private set; }

    /// <summary>Whether the saved version is shown, to compare it with the changed one.</summary>
    public bool ShowsSaved { get; set; }

    /// <summary>The part whose numbers are shown, or null for the first one.</summary>
    public string? ChosenPart { get; set; }

    /// <summary>The only part that the view shows, or null for all of them. No file has this.</summary>
    public string? ShownAlone { get; set; }

    /// <summary>What variations leave as it is: ids of parts, places of numbers such as smoke.size, and names of colors after a #.</summary>
    public IReadOnlySet<string> Kept => kept;

    public string ShownText => ShowsSaved ? SavedText : History.Current;

    /// <summary>Gives the effect of a text as it is written, for the names and values of the controls.</summary>
    public static EffectFile Read(string text)
    {
        return EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Gives the effect of a text as it plays in a style.</summary>
    public static EffectFile Adjust(string text, ArtStyleName style)
    {
        return EffectText.Adjust(Encoding.UTF8.GetBytes(text), style);
    }

    /// <summary>Gives an effect in which only one part is on, with what it cannot be without: what it follows or bursts out of.</summary>
    public static EffectFile ShowOnly(EffectFile file, string id)
    {
        IReadOnlyList<EffectPart> parts = file.Parts ?? [];
        List<string> shown = [id];

        for (int index = 0; index < shown.Count; index++)
        {
            string wanted = shown[index];
            IEnumerable<string> needed = parts
                .Where(part => part is FlyingPart { BurstInto: { } targets } && targets.Contains(wanted))
                .Select(part => part.Id)
                .Concat(parts.OfType<RibbonPart>().Where(ribbon => ribbon.Id == wanted && ribbon.Behind is not null).Select(ribbon => ribbon.Behind!));
            shown.AddRange(needed.Where(other => !shown.Contains(other)));
        }

        return parts.Any(part => part.Id == id)
            ? file with { Parts = [.. parts.Select(part => part with { IsOff = !shown.Contains(part.Id) })] }
            : file;
    }

    /// <summary>Says whether variations leave something as it is.</summary>
    public void Keep(string name, bool isKept)
    {
        if (isKept)
        {
            kept.Add(name);
        }
        else
        {
            kept.Remove(name);
        }
    }

    public void MarkSaved()
    {
        SavedText = History.Current;
        IsNew = false;
        History.MarkSaved();
    }

    /// <summary>
    /// Takes over what somebody else wrote into the file. Changes that are not saved stay, as one change that can be undone to see the
    /// file.
    /// </summary>
    public void TakeOver(ShelfEffect effect)
    {
        Effect = effect;
        string text = EffectEdits.ToText(effect.Contents);

        if (text == SavedText)
        {
            return;
        }

        string changed = History.Current;
        bool wasChanged = History.HasUnsavedChanges;
        SavedText = text;
        History.Restart(text);

        if (wasChanged)
        {
            History.Change("your changes", changed);
            History.Settle();
        }
    }
}
