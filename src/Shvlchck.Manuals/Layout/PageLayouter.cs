// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>Gives every piece of a page its place. The height of a plain line is the measure for all distances.</summary>
/// <param name="letters">Measures the letters.</param>
/// <param name="pictures">Gives the size of a picture in the unit of the page, before it is made to fit.</param>
/// <param name="width">The width of the page.</param>
/// <param name="viewHeight">How much of the page shows at once. No picture is higher.</param>
internal sealed class PageLayouter(
    IManualLetters letters, Func<ManualPage, PictureText, (float Width, float Height)> pictures, float width, float viewHeight)
{
    /// <summary>Lays out blocks from top to bottom.</summary>
    /// <param name="file">The file that they are from, for the paths of pictures.</param>
    /// <param name="blocks">The blocks.</param>
    /// <param name="findGoal">Finds where a link leads, or null for one that players cannot follow. Only its words are shown then.</param>
    public PageLayout Create(ManualPage file, IReadOnlyList<MarkdownBlock> blocks, Func<LinkText, ManualGoal?> findGoal)
    {
        Work work = new(letters, pictures, viewHeight, file, findGoal);
        float height = work.Place(blocks, new Column(0f, width, TextLook.Plain, IsCentered: false), 0f, isTight: false);
        return work.Finish(height);
    }

    /// <summary>The room for blocks, and how their texts look there.</summary>
    private readonly record struct Column(float Left, float Width, TextLook Look, bool IsCentered);

    /// <summary>What is made for one page.</summary>
    private sealed class Work
    {
        private const float ParagraphGap = 0.6f;
        private const float HeadingGap = 1.1f;
        private const float PointGap = 0.2f;
        private const float RowGap = 0.35f;
        private const float ColumnGap = 1f;
        private const float ListIndent = 1.3f;
        private const float DotSize = 0.22f;
        private const float QuoteIndent = 1f;
        private const float QuoteBarWidth = 0.15f;
        private const float CodeMargin = 0.5f;
        private const float LineThickness = 0.06f;

        /// <summary>A column of a table that has to break its lines is at least this wide, or reading it is no fun.</summary>
        private const float NarrowestColumn = 6f;

        private readonly IManualLetters letters;
        private readonly Func<ManualPage, PictureText, (float Width, float Height)> pictures;
        private readonly float viewHeight;
        private readonly ManualPage file;
        private readonly Func<LinkText, ManualGoal?> findGoal;
        private readonly TextFlow flow;
        private readonly float unit;

        private readonly List<PageText> texts = [];
        private readonly List<PageBox> boxes = [];
        private readonly List<PagePicture> placedPictures = [];
        private readonly List<(ManualGoal Goal, List<PageArea> Areas)> links = [];
        private readonly Dictionary<string, float> headingTops = [];

        public Work(
            IManualLetters letters,
            Func<ManualPage, PictureText, (float Width, float Height)> pictures,
            float viewHeight,
            ManualPage file,
            Func<LinkText, ManualGoal?> findGoal)
        {
            this.letters = letters;
            this.pictures = pictures;
            this.viewHeight = viewHeight;
            this.file = file;
            this.findGoal = findGoal;
            flow = new TextFlow(letters, MeasurePicture);
            unit = letters.GetLineHeight(TextLook.Plain);
        }

        public PageLayout Finish(float height)
        {
            // A link around a picture that has no place, or without words, could not be seen when it is selected.
            int[] numbers = new int[links.Count];
            List<PageLink> shown = [];

            for (int index = 0; index < links.Count; index++)
            {
                bool isShown = links[index].Areas.Count > 0;
                numbers[index] = isShown ? shown.Count : -1;

                if (isShown)
                {
                    shown.Add(new PageLink(links[index].Goal, [.. links[index].Areas]));
                }
            }

            return new PageLayout(
                [.. texts.Select(text => text with { Link = text.Link < 0 ? -1 : numbers[text.Link] })],
                [.. boxes],
                [.. placedPictures.Select(picture => picture with { Link = picture.Link < 0 ? -1 : numbers[picture.Link] })],
                [.. shown],
                headingTops,
                height);
        }

        /// <summary>Places blocks below each other.</summary>
        /// <returns>Where the last one ends.</returns>
        public float Place(IReadOnlyList<MarkdownBlock> blocks, Column column, float top, bool isTight)
        {
            float place = top;

            for (int index = 0; index < blocks.Count; index++)
            {
                if (index > 0 && !isTight)
                {
                    // Two tables with a small gap would look like one.
                    bool isApart = blocks[index] is HeadingBlock || (blocks[index] is TableBlock && blocks[index - 1] is TableBlock);
                    place += unit * (isApart ? HeadingGap : ParagraphGap);
                }

                place = Place(blocks[index], column, place);
            }

            return place;
        }

        private float Place(MarkdownBlock block, Column column, float top)
        {
            return block switch
            {
                HeadingBlock heading => PlaceHeading(heading, column, top),
                ParagraphBlock paragraph => PlaceTexts(paragraph.Texts, column, top),
                ListBlock list => PlaceList(list, column, top),
                TableBlock table => PlaceTable(table, column, top),
                CodeBlock code => PlaceCode(code, column, top),
                QuoteBlock quote => PlaceQuote(quote, column, top),
                CenteredBlock centered => Place(centered.Blocks, column with { IsCentered = true }, top, isTight: false),
                RuleBlock => PlaceRule(column.Left, column.Width, top),
                _ => throw new InvalidOperationException($"A page has no place for a {block.GetType().Name}."),
            };
        }

        private float PlaceHeading(HeadingBlock heading, Column column, float top)
        {
            headingTops[heading.Name] = top;
            return PlaceTexts(heading.Texts, column with { Look = heading.Level <= 2 ? TextLook.Title : TextLook.Heading }, top);
        }

        private float PlaceTexts(IReadOnlyList<MarkdownText> content, Column column, float top)
        {
            return PlaceLines(flow.Break(CreateRuns(content, column.Look), column.Width, column.Look), column, top, column.IsCentered ? 0.5f : 0f);
        }

        /// <summary>Puts lines below each other.</summary>
        /// <param name="lines">The lines.</param>
        /// <param name="column">The room.</param>
        /// <param name="top">Where the first line begins.</param>
        /// <param name="shift">0 for lines at the left end, 0.5 for the middle and 1 for the right end.</param>
        private float PlaceLines(IReadOnlyList<FlowLine> lines, Column column, float top, float shift)
        {
            foreach (FlowLine line in lines)
            {
                float left = column.Left + ((column.Width - line.Width) * shift);

                if (line.Picture is TextRun picture)
                {
                    PageArea area = new(left, top, line.Width, line.Height);
                    placedPictures.Add(new PagePicture(file, picture.Picture!, area, picture.Link));
                    AddToLink(picture.Link, area);
                }

                foreach (LinePiece piece in line.Pieces)
                {
                    float height = letters.GetLineHeight(piece.Look);
                    PageArea area = new(left + piece.Left, top + ((line.Height - height) / 2f), piece.Width, height);
                    texts.Add(new PageText(piece.Content, piece.Look, area, piece.Link));
                    AddToLink(piece.Link, area);
                }

                top += line.Height;
            }

            return top;
        }

        private void AddToLink(int link, PageArea area)
        {
            if (link >= 0)
            {
                links[link].Areas.Add(area);
            }
        }

        private float PlaceList(ListBlock list, Column column, float top)
        {
            // Numbers with two digits need more room than a dot.
            float indent = list.FirstNumber is int first
                ? MathF.Max(unit * ListIndent, letters.Measure($"{first + list.Points.Count - 1}. ", TextLook.Plain))
                : unit * ListIndent;
            Column inside = column with { Left = column.Left + indent, Width = column.Width - indent };

            for (int index = 0; index < list.Points.Count; index++)
            {
                top += index > 0 ? unit * (list.IsLoose ? ParagraphGap : PointGap) : 0f;

                if (list.FirstNumber is int number)
                {
                    string mark = $"{number + index}.";
                    float markWidth = letters.Measure(mark, TextLook.Plain);
                    texts.Add(new PageText(mark, TextLook.Plain, new PageArea(column.Left, top, markWidth, unit), -1));
                }
                else
                {
                    float size = unit * DotSize;
                    boxes.Add(new PageBox(
                        BoxKind.Dot, new PageArea(column.Left + (indent * 0.45f), top + ((unit - size) / 2f), size, size)));
                }

                // A point with nothing in it still has its line.
                top = MathF.Max(top + unit, Place(list.Points[index], inside, top, isTight: !list.IsLoose));
            }

            return top;
        }

        private float PlaceCode(CodeBlock code, Column column, float top)
        {
            float margin = unit * CodeMargin;
            float lineHeight = letters.GetLineHeight(TextLook.Code);
            float place = top + margin;

            foreach (string line in code.Code.Replace("\t", "    ", StringComparison.Ordinal).Split('\n'))
            {
                foreach (string part in SplitCode(line, column.Width - (2f * margin)))
                {
                    if (part.Length > 0)
                    {
                        PageArea area = new(column.Left + margin, place, letters.Measure(part, TextLook.Code), lineHeight);
                        texts.Add(new PageText(part, TextLook.Code, area, -1));
                    }

                    place += lineHeight;
                }
            }

            place += margin;
            boxes.Add(new PageBox(BoxKind.CodeBack, new PageArea(column.Left, top, column.Width, place - top)));
            return place;
        }

        /// <summary>Splits a line of code that is too long, at a space if there is one. All spaces at its beginning stay.</summary>
        private List<string> SplitCode(string line, float room)
        {
            List<string> parts = [];

            while (letters.Measure(line, TextLook.Code) > room && line.Length > 1)
            {
                int count = line.Length - 1;

                while (count > 1 && letters.Measure(line.AsSpan(0, count), TextLook.Code) > room)
                {
                    count--;
                }

                int space = line.LastIndexOf(' ', count);
                count = space > 0 && line.AsSpan(0, space).ContainsAnyExcept(' ') ? space : count;
                parts.Add(line[..count]);
                line = line[count..].TrimStart(' ');
            }

            parts.Add(line);
            return parts;
        }

        private float PlaceQuote(QuoteBlock quote, Column column, float top)
        {
            float indent = unit * QuoteIndent;
            float bottom = Place(quote.Blocks, column with { Left = column.Left + indent, Width = column.Width - indent }, top, isTight: false);
            boxes.Add(new PageBox(BoxKind.QuoteBar, new PageArea(column.Left, top, unit * QuoteBarWidth, bottom - top)));
            return bottom;
        }

        private float PlaceRule(float left, float ruleWidth, float top)
        {
            float thickness = unit * LineThickness;
            boxes.Add(new PageBox(BoxKind.Line, new PageArea(left, top, ruleWidth, thickness)));
            return top + thickness;
        }

        private float PlaceTable(TableBlock table, Column column, float top)
        {
            IReadOnlyList<TextRun>[][] rows =
            [
                .. table.Rows.Select((row, index) => row
                    .Select(cell => (IReadOnlyList<TextRun>)CreateRuns(cell, index == 0 ? TextLook.Label : TextLook.Plain))
                    .ToArray()),
            ];
            int firstRow = table.HasEmptyHeading ? 1 : 0;

            // Only a table without any words at all has nothing to show.
            if (firstRow == rows.Length)
            {
                return top;
            }

            return ChooseColumns(rows[firstRow..], column.Width) is float[] widths
                ? PlaceRows(table, rows, firstRow, widths, column, top)
                : PlaceAsLines(rows, column, top);
        }

        /// <summary>Finds a width for each column, or gives null when the table is too wide to be read as one.</summary>
        private float[]? ChooseColumns(IReadOnlyList<TextRun>[][] rows, float room)
        {
            int count = rows[0].Length;
            float[] wanted = new float[count];
            float[] least = new float[count];

            foreach (IReadOnlyList<TextRun>[] row in rows)
            {
                for (int index = 0; index < count; index++)
                {
                    float whole = flow.Break(row[index], float.PositiveInfinity, TextLook.Plain).Select(line => line.Width).DefaultIfEmpty().Max();
                    wanted[index] = MathF.Max(wanted[index], whole);
                    least[index] = MathF.Max(least[index], flow.MeasureLongestWord(row[index]));
                }
            }

            room -= unit * ColumnGap * (count - 1);

            if (wanted.Sum() <= room)
            {
                return wanted;
            }

            for (int index = 0; index < count; index++)
            {
                least[index] = MathF.Min(wanted[index], MathF.Max(least[index], unit * NarrowestColumn));
            }

            float missing = room - least.Sum();

            if (missing < 0f)
            {
                return null;
            }

            // Every column gets its least, and the rest goes to those that want more.
            float more = wanted.Sum() - least.Sum();
            return [.. wanted.Zip(least, (want, need) => need + ((want - need) * missing / more))];
        }

        private float PlaceRows(TableBlock table, IReadOnlyList<TextRun>[][] rows, int firstRow, float[] widths, Column column, float top)
        {
            float gap = unit * ColumnGap;
            float tableWidth = widths.Sum() + (gap * (widths.Length - 1));
            float tableLeft = column.Left + (column.IsCentered ? (column.Width - tableWidth) / 2f : 0f);

            for (int row = firstRow; row < rows.Length; row++)
            {
                if (row > firstRow)
                {
                    top = PlaceRule(tableLeft, tableWidth, top + (unit * RowGap)) + (unit * RowGap);
                }

                float left = tableLeft;
                float bottom = top + unit;

                for (int index = 0; index < widths.Length; index++)
                {
                    float shift = table.Alignments[index] switch
                    {
                        ColumnAlignment.Center => 0.5f,
                        ColumnAlignment.Right => 1f,
                        _ => 0f,
                    };
                    IReadOnlyList<FlowLine> lines = flow.Break(rows[row][index], widths[index], TextLook.Plain);
                    bottom = MathF.Max(bottom, PlaceLines(lines, new Column(left, widths[index], TextLook.Plain, false), top, shift));
                    left += widths[index] + gap;
                }

                top = bottom;
            }

            return top;
        }

        /// <summary>
        /// Shows each row as a small block: its first cell as a title, and below it every other cell behind the heading of its column.
        /// </summary>
        private float PlaceAsLines(IReadOnlyList<TextRun>[][] rows, Column column, float top)
        {
            float indent = unit * ListIndent;
            Column inside = column with { Left = column.Left + indent, Width = column.Width - indent, IsCentered = false };

            for (int row = 1; row < rows.Length; row++)
            {
                top += row > 1 ? unit * ParagraphGap : 0f;
                TextRun[] title = [.. rows[row][0].Select(run => run.Look == TextLook.Plain ? run with { Look = TextLook.Bold } : run)];
                top = PlaceLines(flow.Break(title, column.Width, TextLook.Plain), column, top, 0f);

                for (int index = 1; index < rows[row].Length; index++)
                {
                    if (rows[row][index].Count == 0)
                    {
                        continue;
                    }

                    // The heading is there once for each row, so a link in it would be in many places at the same time.
                    IReadOnlyList<TextRun> heading = [.. rows[0][index].Select(run => run with { Link = -1 })];
                    IReadOnlyList<TextRun> line = heading.Count == 0
                        ? rows[row][index]
                        : [.. heading, new TextRun(": ", TextLook.Label, -1), .. rows[row][index]];
                    top = PlaceLines(flow.Break(line, inside.Width, TextLook.Plain), inside, top, 0f);
                }
            }

            return top;
        }

        private (float Width, float Height) MeasurePicture(PictureText picture, float room)
        {
            (float pictureWidth, float pictureHeight) = pictures(file, picture);
            float share = MathF.Min(1f, MathF.Min(room / pictureWidth, viewHeight / pictureHeight));
            return (pictureWidth * share, pictureHeight * share);
        }

        private List<TextRun> CreateRuns(IReadOnlyList<MarkdownText> content, TextLook look)
        {
            List<TextRun> runs = [];
            AddRuns(runs, content, look, -1);
            return runs;
        }

        private void AddRuns(List<TextRun> runs, IReadOnlyList<MarkdownText> content, TextLook look, int link)
        {
            foreach (MarkdownText text in content)
            {
                switch (text)
                {
                    case PlainText plain:
                        runs.Add(new TextRun(plain.Content, look, link));
                        break;
                    case CodeText code:
                        // Code in a heading is as large as the heading.
                        runs.Add(new TextRun(code.Content, look is TextLook.Title or TextLook.Heading ? look : TextLook.Code, link));
                        break;
                    case BoldText bold:
                        AddRuns(runs, bold.Texts, look == TextLook.Plain ? TextLook.Bold : look, link);
                        break;
                    case ItalicText italic:
                        AddRuns(runs, italic.Texts, look == TextLook.Plain ? TextLook.Bold : look, link);
                        break;
                    case LinkText inner:
                        AddRuns(runs, inner.Texts, look, AddLink(inner));
                        break;
                    case PictureText picture:
                        runs.Add(new TextRun("", look, link, picture));
                        break;
                }
            }
        }

        private int AddLink(LinkText link)
        {
            if (findGoal(link) is not ManualGoal goal)
            {
                return -1;
            }

            links.Add((goal, []));
            return links.Count - 1;
        }
    }
}
