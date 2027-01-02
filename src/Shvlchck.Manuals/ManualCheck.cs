// 270101_code
// 261229_documentation
using System.Text;

namespace Shvlchck.Manuals;

/// <summary>Finds what a page inside a program could not show, although the reader understands the manual.</summary>
internal static class ManualCheck
{
    /// <summary>Lists links that lead nowhere, and pictures that are missing or cannot be drawn.</summary>
    public static IEnumerable<ManualException> FindWrongPlaces(IManualSource source)
    {
        foreach (ManualPage page in source.Manual.Pages)
        {
            foreach (MarkdownText text in MarkdownWalk.FindTexts(page.Blocks))
            {
                ManualException? mistake = text switch
                {
                    LinkText link => FindMistake(() => source.FindGoal(page, link)),
                    PictureText picture => FindMistake(() => source.ReadPicture(page, picture))
                        ?? FindWrongKind(source, page, picture),
                    _ => null,
                };

                if (mistake is not null)
                {
                    yield return mistake;
                }
            }
        }
    }

    /// <summary>Lists the characters that a font does not have, each with the first place that needs it.</summary>
    /// <param name="manual">The manual.</param>
    /// <param name="canDraw">Says whether the font has a character.</param>
    public static IReadOnlyList<ManualException> FindMissingCharacters(Manual manual, Func<Rune, bool> canDraw)
    {
        List<ManualException> missing = [];
        HashSet<Rune> seen = [];

        foreach (ManualPage page in manual.Pages)
        {
            IEnumerable<MarkdownBlock> shown = ScreenPages.LeaveOutWaysOfWebPages(page.Blocks);

            foreach ((string text, int line) in FindShownTexts(shown))
            {
                foreach (Rune character in text.EnumerateRunes())
                {
                    if (!Rune.IsWhiteSpace(character) && !canDraw(character) && seen.Add(character))
                    {
                        missing.Add(ManualException.At(
                            manual.Describe(page),
                            line,
                            $"The font has no '{character}' (U+{character.Value:X4}). Write something else, or add the character to the font."));
                    }
                }
            }
        }

        return missing;
    }

    private static IEnumerable<(string Text, int Line)> FindShownTexts(IEnumerable<MarkdownBlock> blocks)
    {
        List<MarkdownBlock> all = [.. blocks];
        return MarkdownWalk.FindTexts(all)
            .Select(text => text switch
            {
                PlainText plain => (plain.Content, plain.Line),
                CodeText code => (code.Content, code.Line),
                _ => ("", text.Line),
            })
            .Concat(MarkdownWalk.FindBlocks(all).OfType<CodeBlock>().Select(code => (code.Code, code.Line)));
    }

    private static ManualException? FindWrongKind(IManualSource source, ManualPage page, PictureText picture)
    {
        byte[] content = source.ReadPicture(page, picture);
        return PictureFile.ReadSize(content)?.CanBeDrawn == true
            ? null
            : ManualException.At(
                source.Manual.Describe(page),
                picture.Line,
                $"'{picture.Source}' is not a PNG, a GIF or an ordinary JPG, and a page inside a program can show only these. Save the picture as a PNG, or as a JPG that is not progressive.");
    }

    private static ManualException? FindMistake(Action look)
    {
        try
        {
            look();
            return null;
        }
        catch (ManualException exception)
        {
            return exception;
        }
    }
}
