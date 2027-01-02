// 270102_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Panels;

/// <summary>
/// Where each line of a text begins in a field of a certain width. A line breaks at a line break of the text, after the last space that
/// fits, or in the middle of a word that is wider than the field.
/// </summary>
/// <remarks>It is worked out again only when the text or the width changed, so that a step without changes makes no garbage.</remarks>
internal sealed class TextLines
{
    private readonly List<int> starts = [];
    private readonly List<string> shown = [];
    private string text = "";
    private float width = -1f;
    private ToolLook? look;

    public int Count => starts.Count;

    /// <summary>The words of one line, without the line break at its end.</summary>
    public string this[int line] => shown[line];

    public void Fit(string newText, float newWidth, ToolLook newLook)
    {
        if (newWidth == width && newLook == look && string.Equals(newText, text, StringComparison.Ordinal))
        {
            return;
        }

        text = newText;
        width = newWidth;
        look = newLook;
        starts.Clear();
        shown.Clear();
        int start = 0;

        while (true)
        {
            starts.Add(start);
            int next = FindNextStart(start);
            int end = next > start && text[next - 1] == '\n' ? next - 1 : next;
            shown.Add(text[start..end]);

            // A line break at the very end opens one more line, which is still empty.
            if (next >= text.Length && !(end < next))
            {
                return;
            }

            start = next;
        }
    }

    public int GetStart(int line)
    {
        return starts[line];
    }

    /// <summary>The last place of the cursor that is still in a line.</summary>
    public int GetEnd(int line)
    {
        return line == starts.Count - 1 ? text.Length : TextEditor.FindPrevious(text, starts[line + 1]);
    }

    public int FindLine(int place)
    {
        int line = starts.Count - 1;

        while (line > 0 && starts[line] > place)
        {
            line--;
        }

        return line;
    }

    private int FindNextStart(int start)
    {
        int place = start;
        int afterSpace = 0;
        float used = 0f;

        while (place < text.Length)
        {
            if (text[place] == '\n')
            {
                return place + 1;
            }

            int next = TextEditor.FindNext(text, place);
            used += look!.MeasureWidth(text.AsSpan(place, next - place));

            // A space may stick out on the right, where nobody sees it.
            if (used > width && place > start && text[place] != ' ')
            {
                return afterSpace > start ? afterSpace : place;
            }

            if (text[place] == ' ')
            {
                afterSpace = next;
            }

            place = next;
        }

        return text.Length;
    }
}
