// 261226_code
// 261226_documentation
using System.Text;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.DeepSett.Talking;

/// <summary>Finds words that the font cannot draw, and names and choices that do not fit into their line.</summary>
/// <param name="font">The font of the box.</param>
/// <param name="style">The sizes of the box.</param>
internal sealed class ConversationTextCheck(Font font, TalkBoxStyle style)
{
    public IEnumerable<ConversationProblem> FindProblems(ConversationFile file)
    {
        return file.Parts.SelectMany(part => FindProblems(ConversationWaysCheck.GetPath(part.Key), part.Value));
    }

    private IEnumerable<ConversationProblem> FindProblems(string path, ConversationPart part)
    {
        IEnumerable<ConversationProblem?> ofLines = part.Lines.SelectMany((line, index) => new[]
        {
            line.Who is null ? null : FindProblemOfOneLine($"{path}.lines[{index}].who", line.Who, style.Name, style.GetTextWidth()),
            FindMissingLetter($"{path}.lines[{index}].says", line.Says),
        });
        IEnumerable<ConversationProblem?> ofChoices = (part.Choices ?? []).Select((choice, index) =>
            FindProblemOfOneLine($"{path}.choices[{index}].text", choice.Text, style.Choices.Text, style.GetChoiceWidth()));
        return ofLines.Concat(ofChoices).OfType<ConversationProblem>();
    }

    private ConversationProblem? FindMissingLetter(string path, string words)
    {
        string[] missing = [.. words.EnumerateRunes().Select(letter => letter.ToString()).Where(letter => !font.CanDraw(letter)).Distinct()];
        return missing.Length == 0 ? null : new ConversationProblem(
            path,
            $"The font {style.Font} cannot draw {string.Join(", ", missing.Select(Describe))}. Use another character, or add it to the font.");
    }

    private ConversationProblem? FindProblemOfOneLine(string path, string words, TextStyle textStyle, float width)
    {
        if (FindMissingLetter(path, words) is ConversationProblem missingLetter)
        {
            return missingLetter;
        }

        Text text = new(font, words) { LineHeight = textStyle.LineHeight, WrapWidth = width };
        return text.SplitIntoLines().Count == 1 ? null : new ConversationProblem(
            path, $"\"{words}\" does not fit into one line. Make it shorter.");
    }

    /// <summary>Some characters cannot be seen, so their number is there too.</summary>
    private static string Describe(string letter)
    {
        Rune rune = Rune.GetRuneAt(letter, 0);
        return Rune.IsControl(rune) ? $"U+{rune.Value:X4}" : $"'{letter}' (U+{rune.Value:X4})";
    }
}
