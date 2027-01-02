// 270102_code
// 270102_documentation
using System.Globalization;
using System.Text;

namespace Shvlchck.Core;

/// <summary>A text that somebody types, such as the name of a deck: where the cursor is, what is marked, and what can be undone.</summary>
/// <remarks>
/// Set <c>Typing</c> of the window to <see cref="TypingMode.Text"/>, and give it every one of <see cref="InputState.Keystrokes"/>. It draws
/// nothing: the game writes <see cref="Text"/> with its own letters. Buttons with letters on the screen, for a gamepad, can give it keystrokes too.
/// </remarks>
public sealed class TextEditor
{
    /// <summary>More than anybody goes back by hand.</summary>
    private const int MostUndoSteps = 200;

    private readonly List<(string Text, int Cursor)> undone = [];
    private readonly List<(string Text, int Cursor)> done = [];

    /// <summary>True while letters are typed one after another, which are taken back together.</summary>
    private bool isTypingWord;

    /// <summary>Gets the text.</summary>
    public string Text { get; private set; } = "";

    /// <summary>Gets how many characters are before the cursor.</summary>
    public int Cursor { get; private set; }

    /// <summary>Gets where the marked part begins or ends, on the other side of the cursor.</summary>
    public int MarkEnd { get; private set; }

    /// <summary>Gets or sets the most characters that the text can have.</summary>
    public int MostCharacters { get; set; } = int.MaxValue;

    /// <summary>Gets or sets whether the text can have several lines. Otherwise line breaks become spaces.</summary>
    public bool HasLines { get; set; }

    /// <summary>Gets whether a part is marked.</summary>
    public bool HasMarked => Cursor != MarkEnd;

    /// <summary>Gets how many characters are before the marked part.</summary>
    public int MarkedStart => Math.Min(Cursor, MarkEnd);

    /// <summary>Gets how many characters are marked.</summary>
    public int MarkedLength => Math.Abs(Cursor - MarkEnd);

    /// <summary>Gets whether something typed can be taken back.</summary>
    public bool CanUndo => done.Count > 0;

    /// <summary>Gets whether something that was taken back can come again.</summary>
    public bool CanRedo => undone.Count > 0;

    /// <summary>Begins with another text. Nothing can be undone then.</summary>
    /// <param name="text">The text. The cursor is at its end.</param>
    public void Start(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
        Cursor = MarkEnd = text.Length;
        ForgetSteps();
    }

    /// <summary>Forgets what could be undone, such as when the player is done with the field.</summary>
    public void ForgetSteps()
    {
        done.Clear();
        undone.Clear();
        isTypingWord = false;
    }

    /// <summary>Marks the whole text, so that the next letter replaces it.</summary>
    public void MarkAll()
    {
        MarkEnd = 0;
        Cursor = Text.Length;
        isTypingWord = false;
    }

    /// <summary>Puts the cursor somewhere.</summary>
    /// <param name="place">How many characters are before it.</param>
    /// <param name="isMarking">Whether everything on the way there is marked.</param>
    public void MoveTo(int place, bool isMarking)
    {
        Cursor = Math.Clamp(place, 0, Text.Length);
        MarkEnd = isMarking ? MarkEnd : Cursor;
        isTypingWord = false;
    }

    /// <summary>Marks the word at a place, as a double click does.</summary>
    /// <param name="place">How many characters are before the click.</param>
    public void MarkWord(int place)
    {
        int start = Math.Clamp(place, 0, Text.Length);
        int end = start;

        while (start > 0 && IsWordPart(Text[start - 1]))
        {
            start--;
        }

        while (end < Text.Length && IsWordPart(Text[end]))
        {
            end++;
        }

        MarkEnd = start;
        Cursor = end;
        isTypingWord = false;
    }

    /// <summary>Puts a new line at the cursor, as the Enter key does in a text of several lines.</summary>
    public void InsertLineBreak()
    {
        Insert("\n", isTyped: false);
    }

    /// <summary>Does what a keystroke says.</summary>
    /// <param name="keystroke">The keystroke.</param>
    /// <param name="copied">The text that has to go to the clipboard, or null.</param>
    /// <returns>False when the field has no use for it, such as for Tab.</returns>
    public bool Take(in Keystroke keystroke, out string? copied)
    {
        copied = null;

        return keystroke.Kind switch
        {
            KeystrokeKind.Text => Insert(keystroke.Text, isTyped: true),
            KeystrokeKind.Paste => Insert(keystroke.Text, isTyped: false),
            KeystrokeKind.Shortcut => TakeShortcut(keystroke, out copied),
            _ => TakeKey(keystroke),
        };
    }

    /// <summary>Finds the end of the character that begins at a place. An emoji or a letter with a sign of its own can be several.</summary>
    /// <param name="text">The text.</param>
    /// <param name="place">How many characters are before it.</param>
    /// <returns>How many characters are before its end.</returns>
    public static int FindNext(string text, int place)
    {
        ArgumentNullException.ThrowIfNull(text);
        return place >= text.Length ? text.Length : place + StringInfo.GetNextTextElementLength(text, place);
    }

    /// <summary>Finds the start of the character that ends at a place.</summary>
    /// <param name="text">The text.</param>
    /// <param name="place">How many characters are before its end.</param>
    /// <returns>How many characters are before it.</returns>
    public static int FindPrevious(string text, int place)
    {
        ArgumentNullException.ThrowIfNull(text);
        int end = Math.Min(place, text.Length);
        int start = 0;

        for (int next = FindNext(text, 0); next < end; next = FindNext(text, next))
        {
            start = next;
        }

        return start;
    }

    private static bool IsWordPart(char character)
    {
        return char.IsLetterOrDigit(character) || character == '_' || char.IsSurrogate(character)
            || char.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark;
    }

    /// <summary>In a field of one line, line breaks become spaces. Other signs that nobody can see are left out.</summary>
    private string Clean(string text)
    {
        StringBuilder clean = new(text.Length);

        foreach (Rune character in text.ReplaceLineEndings(HasLines ? "\n" : " ").EnumerateRunes())
        {
            if (character.Value == '\t')
            {
                clean.Append(' ');
            }
            else if (!Rune.IsControl(character) || (HasLines && character.Value == '\n'))
            {
                clean.Append(character);
            }
        }

        return clean.ToString();
    }

    private bool Insert(string typed, bool isTyped)
    {
        string text = Clean(typed);
        int room = MostCharacters - (Text.Length - MarkedLength);

        if (text.Length > room)
        {
            int length = 0;

            // Cutting a character in two would make a broken one.
            for (int next = FindNext(text, 0); next <= room && next > length; next = FindNext(text, next))
            {
                length = next;
            }

            text = text[..length];
        }

        if (text.Length == 0)
        {
            return true;
        }

        bool goesOn = isTyped && isTypingWord && !HasMarked && text != " ";
        Replace(MarkedStart, MarkedLength, text, goesOn);
        isTypingWord = isTyped;
        return true;
    }

    private bool TakeShortcut(in Keystroke keystroke, out string? copied)
    {
        copied = null;

        switch (keystroke.Letter)
        {
            case 'a':
                MarkAll();
                return true;
            case 'c':
                copied = HasMarked ? Text.Substring(MarkedStart, MarkedLength) : null;
                return true;
            case 'x':
                copied = HasMarked ? Text.Substring(MarkedStart, MarkedLength) : null;
                RemoveMarked();
                return true;
            case 'z' when !keystroke.HasShift:
                return GoTo(done, undone);
            case 'z' or 'y':
                return GoTo(undone, done);
            default:
                return false;
        }
    }

    private bool TakeKey(in Keystroke keystroke)
    {
        switch (keystroke.Key)
        {
            case EditingKey.Left:
                MoveTo(FindLeft(keystroke), keystroke.HasShift);
                return true;
            case EditingKey.Right:
                MoveTo(FindRight(keystroke), keystroke.HasShift);
                return true;
            case EditingKey.Home:
                MoveTo(0, keystroke.HasShift);
                return true;
            case EditingKey.End:
                MoveTo(Text.Length, keystroke.HasShift);
                return true;
            case EditingKey.Backspace:
                Remove(keystroke.HasControl ? FindWordStart() : FindPrevious(Text, Cursor));
                return true;
            case EditingKey.Delete:
                Remove(keystroke.HasControl ? FindWordEnd() : FindNext(Text, Cursor));
                return true;
            default:
                return false;
        }
    }

    /// <summary>The arrow keys first go to the side of what is marked.</summary>
    private int FindLeft(in Keystroke keystroke)
    {
        if (HasMarked && !keystroke.HasShift && !keystroke.HasControl)
        {
            return MarkedStart;
        }

        return keystroke.HasControl ? FindWordStart() : FindPrevious(Text, Cursor);
    }

    private int FindRight(in Keystroke keystroke)
    {
        if (HasMarked && !keystroke.HasShift && !keystroke.HasControl)
        {
            return MarkedStart + MarkedLength;
        }

        return keystroke.HasControl ? FindWordEnd() : FindNext(Text, Cursor);
    }

    private int FindWordStart()
    {
        int place = Cursor;

        while (place > 0 && !IsWordPart(Text[place - 1]))
        {
            place--;
        }

        while (place > 0 && IsWordPart(Text[place - 1]))
        {
            place--;
        }

        return place;
    }

    private int FindWordEnd()
    {
        int place = Cursor;

        while (place < Text.Length && IsWordPart(Text[place]))
        {
            place++;
        }

        while (place < Text.Length && !IsWordPart(Text[place]))
        {
            place++;
        }

        return place;
    }

    /// <summary>Removes what is marked, or else what is between the cursor and another place.</summary>
    private void Remove(int otherPlace)
    {
        if (HasMarked)
        {
            RemoveMarked();
        }
        else if (otherPlace != Cursor)
        {
            Replace(Math.Min(otherPlace, Cursor), Math.Abs(otherPlace - Cursor), "", goesOn: false);
        }
    }

    private void RemoveMarked()
    {
        if (HasMarked)
        {
            Replace(MarkedStart, MarkedLength, "", goesOn: false);
        }
    }

    private void Replace(int start, int length, string text, bool goesOn)
    {
        if (!goesOn)
        {
            done.Add((Text, Cursor));

            if (done.Count > MostUndoSteps)
            {
                done.RemoveAt(0);
            }
        }

        undone.Clear();
        Text = string.Concat(Text.AsSpan(0, start), text, Text.AsSpan(start + length));
        Cursor = MarkEnd = start + text.Length;
        isTypingWord = false;
    }

    private bool GoTo(List<(string Text, int Cursor)> from, List<(string Text, int Cursor)> to)
    {
        isTypingWord = false;

        if (from.Count == 0)
        {
            return false;
        }

        to.Add((Text, Cursor));
        (Text, Cursor) = from[^1];
        MarkEnd = Cursor;
        from.RemoveAt(from.Count - 1);
        return true;
    }
}
