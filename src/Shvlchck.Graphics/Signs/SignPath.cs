// 270102_code
// 270102_documentation
using System.Globalization;
using System.Numerics;

namespace Shvlchck.Graphics.Signs;

/// <summary>Reads an outline that is written like the path of an SVG file.</summary>
internal static class SignPath
{
    private const int LinesPerCurve = 16;

    /// <summary>Gives the corners of each closed outline of a path. Curves become short lines.</summary>
    /// <exception cref="FormatException">Thrown when something in it cannot be read. The message says what.</exception>
    public static List<List<Vector2>> Read(string path)
    {
        List<List<Vector2>> outlines = [];
        List<Vector2> current = [];
        Words words = new(path);

        while (words.TryReadLetter(out char letter))
        {
            if (letter == 'M')
            {
                current = [words.ReadPlace()];
                outlines.Add(current);
                AddLines(words, current);
            }
            else if (current.Count == 0)
            {
                throw new FormatException($"It begins with '{letter}', but an outline begins with M and a place, such as M 50 0.");
            }
            else if (letter != 'Z')
            {
                AddPart(words, current, letter);
            }
        }

        return outlines.Count > 0 ? outlines : throw new FormatException("It is empty. An outline is at least M 0 0 L 100 0 L 50 100 Z.");
    }

    private static void AddPart(Words words, List<Vector2> outline, char letter)
    {
        do
        {
            Vector2 last = outline[^1];

            switch (letter)
            {
                case 'L':
                    outline.Add(words.ReadPlace());
                    break;
                case 'H':
                    outline.Add(last with { X = words.ReadNumber() });
                    break;
                case 'V':
                    outline.Add(last with { Y = words.ReadNumber() });
                    break;
                case 'Q':
                    Vector2 middle = words.ReadPlace();
                    Vector2 end = words.ReadPlace();
                    AddCurve(outline, last, last + ((middle - last) * 2f / 3f), end + ((middle - end) * 2f / 3f), end);
                    break;
                case 'C':
                    AddCurve(outline, last, words.ReadPlace(), words.ReadPlace(), words.ReadPlace());
                    break;
                default:
                    throw new FormatException($"It has the letter '{letter}', but only M, L, H, V, Q, C and Z are possible, as capital letters.");
            }
        }
        while (words.IsNumberNext);
    }

    /// <summary>More places after the first one are lines, as in an SVG file.</summary>
    private static void AddLines(Words words, List<Vector2> outline)
    {
        while (words.IsNumberNext)
        {
            outline.Add(words.ReadPlace());
        }
    }

    private static void AddCurve(List<Vector2> outline, Vector2 start, Vector2 first, Vector2 second, Vector2 end)
    {
        for (int line = 1; line <= LinesPerCurve; line++)
        {
            float done = line / (float)LinesPerCurve;
            float left = 1f - done;
            outline.Add(
                (left * left * left * start) + (3f * left * left * done * first) + (3f * left * done * done * second) + (done * done * done * end));
        }
    }

    /// <summary>Goes through the letters and numbers of a path.</summary>
    private sealed class Words(string path)
    {
        private int place;

        public bool IsNumberNext
        {
            get
            {
                SkipGaps();
                return place < path.Length && !char.IsLetter(path[place]);
            }
        }

        public bool TryReadLetter(out char letter)
        {
            SkipGaps();
            letter = place < path.Length ? path[place] : default;

            if (place < path.Length && !char.IsLetter(letter))
            {
                throw new FormatException($"There is a number too many at the letter {place + 1} of the text.");
            }

            place++;
            return letter != default;
        }

        public Vector2 ReadPlace()
        {
            float x = ReadNumber();
            return new Vector2(x, ReadNumber());
        }

        public float ReadNumber()
        {
            SkipGaps();
            int start = place;

            while (place < path.Length && (char.IsAsciiDigit(path[place]) || path[place] == '.' || (path[place] == '-' && place == start)))
            {
                place++;
            }

            if (!float.TryParse(path.AsSpan(start, place - start), NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
            {
                throw new FormatException($"A number is missing at the letter {start + 1} of the text.");
            }

            return number;
        }

        private void SkipGaps()
        {
            while (place < path.Length && (char.IsWhiteSpace(path[place]) || path[place] == ','))
            {
                place++;
            }
        }
    }
}
