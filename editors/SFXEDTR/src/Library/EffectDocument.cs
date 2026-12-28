// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Effects;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>An effect that somebody opened, with every change since then. What is changed is the text of its file.</summary>
internal sealed class EffectDocument
{
    public EffectDocument(ShelfEffect effect)
    {
        Name = effect.Name;
        SavedText = EffectEdits.ToText(effect.Contents);
        History = new ChangeHistory<string>(SavedText);
    }

    /// <summary>The name of the file.</summary>
    public string Name { get; }

    public ChangeHistory<string> History { get; }

    /// <summary>The text that is in the file.</summary>
    public string SavedText { get; private set; }

    /// <summary>Whether the saved version is shown, to compare it with the changed one.</summary>
    public bool ShowsSaved { get; set; }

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

    public void MarkSaved()
    {
        SavedText = History.Current;
        History.MarkSaved();
    }

    /// <summary>
    /// Takes over what somebody else wrote into the file. Changes that are not saved stay, as one change that can be undone to see the
    /// file.
    /// </summary>
    public void TakeOver(ShelfEffect effect)
    {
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
