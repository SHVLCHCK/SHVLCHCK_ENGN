// 261230_code
// 261230_documentation
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <summary>Divides a sentence into lines of nearly the same length, so that each one can stand in the middle.</summary>
internal sealed class SentenceLines(string sentence)
{
    /// <summary>How much narrower each try is, in units.</summary>
    private const float TryStep = 4f;

    private readonly string[] words = sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    private IReadOnlyList<string> lines = [];
    private float scale;

    /// <summary>Gives the lines. It divides the sentence again only when the scale changed.</summary>
    /// <param name="screen">The screen, which knows the letters.</param>
    /// <param name="width">How wide a line can be, in units.</param>
    public IReadOnlyList<string> Find(ToolScreen screen, float width)
    {
        if (scale != screen.Scale)
        {
            scale = screen.Scale;
            lines = Balance(screen, width);
        }

        return lines;
    }

    /// <summary>Makes the lines narrower as long as no line is added, so that no single word is left at the end.</summary>
    private List<string> Balance(ToolScreen screen, float width)
    {
        List<string> best = Divide(screen, width);

        for (float narrower = width - TryStep; narrower > 0f; narrower -= TryStep)
        {
            List<string> next = Divide(screen, narrower);

            if (next.Count > best.Count || next.Any(line => screen.MeasureText(line).X > width * scale))
            {
                break;
            }

            best = next;
        }

        return best;
    }

    private List<string> Divide(ToolScreen screen, float width)
    {
        List<string> divided = [];
        string line = "";

        foreach (string word in words)
        {
            string longer = line.Length == 0 ? word : $"{line} {word}";

            if (line.Length > 0 && screen.MeasureText(longer).X > width * scale)
            {
                divided.Add(line);
                longer = word;
            }

            line = longer;
        }

        divided.Add(line);
        return divided;
    }
}
