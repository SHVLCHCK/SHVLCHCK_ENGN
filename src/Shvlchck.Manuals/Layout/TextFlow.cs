// 261229_code
// 261229_documentation
using System.Text;

namespace Shvlchck.Manuals;

/// <summary>A text with one look, or a picture, before it has a place.</summary>
/// <param name="Content">The words, which are empty for a picture.</param>
/// <param name="Look">How they look.</param>
/// <param name="Link">The number of the link that it belongs to, or -1.</param>
/// <param name="Picture">The picture, or null.</param>
internal readonly record struct TextRun(string Content, TextLook Look, int Link, PictureText? Picture = null);

/// <summary>A piece of a line.</summary>
internal readonly record struct LinePiece(string Content, TextLook Look, int Link, float Left, float Width);

/// <summary>A line of words, or a picture that has a line for itself.</summary>
internal sealed record FlowLine(IReadOnlyList<LinePiece> Pieces, TextRun? Picture, float Width, float Height);

/// <summary>Breaks texts into lines. One word can have several looks, such as a bold one with a comma behind it.</summary>
/// <param name="letters">Measures the letters.</param>
/// <param name="measurePicture">Gives the size of a picture in a line of the given width.</param>
internal sealed class TextFlow(IManualLetters letters, Func<PictureText, float, (float Width, float Height)> measurePicture)
{
    /// <summary>Breaks texts into lines that are no wider than they may be.</summary>
    /// <param name="runs">The texts.</param>
    /// <param name="width">The room for a line.</param>
    /// <param name="usualLook">The look that gives a line without words its height.</param>
    public IReadOnlyList<FlowLine> Break(IReadOnlyList<TextRun> runs, float width, TextLook usualLook)
    {
        LineWriter writer = new(letters, width, usualLook);

        foreach (Word word in SplitIntoWords(runs))
        {
            if (word.Picture is TextRun picture)
            {
                writer.EndLine();
                (float pictureWidth, float pictureHeight) = measurePicture(picture.Picture!, width);
                writer.Lines.Add(new FlowLine([], picture, pictureWidth, pictureHeight));
            }
            else
            {
                writer.Add(word);
            }
        }

        writer.EndLine();
        return writer.Lines;
    }

    /// <summary>Gives the width of the longest word, below which no line can get without splitting it.</summary>
    public float MeasureLongestWord(IReadOnlyList<TextRun> runs)
    {
        return SplitIntoWords(runs).Select(word => word.Pieces.Sum(piece => letters.Measure(piece.Content, piece.Look))).DefaultIfEmpty().Max();
    }

    /// <summary>Splits at spaces and line breaks. A new look alone does not end a word.</summary>
    private static IEnumerable<Word> SplitIntoWords(IReadOnlyList<TextRun> runs)
    {
        List<TextRun> pieces = [];

        foreach (TextRun run in runs)
        {
            if (run.Picture is not null)
            {
                if (pieces.Count > 0)
                {
                    yield return new Word(pieces, null);
                    pieces = [];
                }

                yield return new Word([], run);
                continue;
            }

            int start = 0;

            for (int place = 0; place <= run.Content.Length; place++)
            {
                bool isEnd = place == run.Content.Length;

                if (!isEnd && !char.IsWhiteSpace(run.Content[place]))
                {
                    continue;
                }

                if (place > start)
                {
                    pieces.Add(run with { Content = run.Content[start..place] });
                }

                if (!isEnd && pieces.Count > 0)
                {
                    yield return new Word(pieces, null);
                    pieces = [];
                }

                start = place + 1;
            }
        }

        if (pieces.Count > 0)
        {
            yield return new Word(pieces, null);
        }
    }

    private readonly record struct Word(IReadOnlyList<TextRun> Pieces, TextRun? Picture);

    /// <summary>Puts words behind each other and begins new lines.</summary>
    private sealed class LineWriter(IManualLetters letters, float width, TextLook usualLook)
    {
        /// <summary>Sums of many widths differ a little from the width of everything together.</summary>
        private const float Tolerance = 0.01f;

        private readonly List<LinePiece> pieces = [];
        private readonly StringBuilder open = new();
        private TextRun openRun;
        private float openLeft;
        private float right;

        public List<FlowLine> Lines { get; } = [];

        public void Add(Word word)
        {
            float wordWidth = word.Pieces.Sum(piece => letters.Measure(piece.Content, piece.Look));
            float space = right > 0f ? letters.Measure(" ", word.Pieces[0].Look) : 0f;

            if (right > 0f && right + space + wordWidth > width + Tolerance)
            {
                EndLine();
                space = 0f;
            }

            if (space > 0f)
            {
                AddSpace(word.Pieces[0], space);
            }

            foreach (TextRun piece in word.Pieces)
            {
                AddLetters(piece);
            }
        }

        public void EndLine()
        {
            ClosePiece();

            if (pieces.Count > 0)
            {
                float height = pieces.Max(piece => letters.GetLineHeight(piece.Look));
                Lines.Add(new FlowLine([.. pieces], null, right, MathF.Max(height, letters.GetLineHeight(usualLook))));
                pieces.Clear();
            }

            right = 0f;
        }

        /// <summary>A space between two words of a link belongs to it, and any other one only keeps a distance.</summary>
        private void AddSpace(TextRun next, float space)
        {
            if (open.Length > 0 && IsSame(openRun, next))
            {
                open.Append(' ');
            }
            else
            {
                ClosePiece();
            }

            right += space;
        }

        /// <summary>Adds a part of a word. Only one that is wider than a whole line is split.</summary>
        private void AddLetters(TextRun piece)
        {
            string content = piece.Content;

            while (content.Length > 0)
            {
                int count = CountFitting(content, piece.Look);

                if (count == 0)
                {
                    EndLine();
                    count = Math.Max(CountFitting(content, piece.Look), char.IsSurrogatePair(content, 0) ? 2 : 1);
                }

                Append(piece with { Content = content[..count] });
                content = content[count..];
            }
        }

        private int CountFitting(string content, TextLook look)
        {
            if (right + letters.Measure(content, look) <= width + Tolerance)
            {
                return content.Length;
            }

            int count = 0;

            for (int next = 0; next < content.Length;)
            {
                next += char.IsSurrogatePair(content, next) ? 2 : 1;

                if (right + letters.Measure(content.AsSpan(0, next), look) > width + Tolerance)
                {
                    break;
                }

                count = next;
            }

            return count;
        }

        private void Append(TextRun piece)
        {
            if (open.Length == 0 || !IsSame(openRun, piece))
            {
                ClosePiece();
                openRun = piece;
                openLeft = right;
            }

            open.Append(piece.Content);
            right += letters.Measure(piece.Content, piece.Look);
        }

        private void ClosePiece()
        {
            if (open.Length > 0)
            {
                pieces.Add(new LinePiece(open.ToString(), openRun.Look, openRun.Link, openLeft, right - openLeft));
                open.Clear();
            }
        }

        private static bool IsSame(TextRun first, TextRun second)
        {
            return first.Look == second.Look && first.Link == second.Link;
        }
    }
}
