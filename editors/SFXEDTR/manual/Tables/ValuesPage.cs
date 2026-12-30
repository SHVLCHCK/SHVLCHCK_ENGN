// 261229_code
// 261229_documentation
using System.Globalization;
using System.Text;
using Shvlchck.Core.Data;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>Writes the page with every value of an effect. The names, sentences and limits are those of the engine and the editor.</summary>
internal static class ValuesPage
{
    /// <summary>The kinds of parts of which many things fly. They have most of their values in common.</summary>
    private static readonly string[] flyingKinds = ["particles", "puffs", "pieces"];

    public static string Write()
    {
        StringBuilder page = new();
        page.Append(
            """
            # Every value

            This page is for looking something up. [Parts](Parts.md) explains how to work with values.

            - The column "What it can be" has the smallest and the largest number that the editor takes. "By chance" means that the value can also be two numbers, and chance takes one between them. "Over time" means that it can have a [curve](Timeline-and-Curves.md#curves).
            - The column "In the file" has the name that stands in the file of the effect. You need it only when you change a file by hand, or talk about it with an AI agent.

            A program writes this page from what the engine itself knows, so the numbers are always the right ones.

            ## What every part has


            """.ReplaceLineEndings("\n"));
        Dictionary<string, IReadOnlyList<DataProperty>> kinds = PartKind.All.ToDictionary(kind => kind.Name, kind => ListValues(EffectText.FindPartShape(kind.Name)));
        IReadOnlyList<DataProperty> all = FindShared(kinds.Values);
        WriteTable(page, "", all);
        IReadOnlyList<DataProperty> flying = [.. FindShared(flyingKinds.Select(kind => kinds[kind])).Except(all)];
        page.Append("## What everything that flies has\n\nThese are the values of sparks, smoke and pieces. Each of the three has some more, which come after this table.\n\n");
        WriteTable(page, "", flying);

        foreach (PartKind kind in PartKind.All)
        {
            page.Append(CultureInfo.InvariantCulture, $"## {kind.ShownName}\n\n");
            WriteTable(page, "", [.. kinds[kind.Name].Except(all).Except(flyingKinds.Contains(kind.Name) ? flying : [])]);
        }

        page.Append("## Effects without parts\n\nThe sky, water, weather, a sound and some others have no parts. Their values are on the page \"Every number\".\n\n");

        foreach (string group in EffectText.AllGroups)
        {
            page.Append(CultureInfo.InvariantCulture, $"### {ValueNames.MakeReadable(group)}\n\n");
            WriteTable(page, group, FindGroup(group).Properties);
        }

        page.Append("***\n\n❰ [Back to the manual](README.md)\n");
        return page.ToString();
    }

    /// <summary>Lists what the editor calls each value, and each choice that a value can have.</summary>
    public static IEnumerable<string> ListShownNames()
    {
        IEnumerable<(string Group, DataProperty Value)> values =
        [
            .. PartKind.All.SelectMany(kind => EffectText.FindPartShape(kind.Name).Properties).Select(value => ("", value)),
            .. EffectText.AllGroups.SelectMany(group => FindGroup(group).Properties.Select(value => (group, value))),
        ];

        return values.SelectMany(found =>
            (IEnumerable<string>)[ValueNames.DescribeNumber(found.Group, found.Value.Name), .. DescribeChoices(found.Value)]);
    }

    private static IEnumerable<string> DescribeChoices(DataProperty value)
    {
        return value.Shape is ChoiceShape choice ? choice.Names.Select(ValueNames.MakeReadable) : [];
    }

    private static GroupShape FindGroup(string name)
    {
        return (GroupShape)EffectFile.Format.Shape.Contents.Properties.First(property => property.Name == name).Shape;
    }

    private static IReadOnlyList<DataProperty> ListValues(GroupShape shape)
    {
        // The id is the name of the part, and nobody can change the kind.
        return [.. shape.Properties.Where(property => property.Name is not ("id" or EffectPart.KindName))];
    }

    private static IReadOnlyList<DataProperty> FindShared(IEnumerable<IReadOnlyList<DataProperty>> lists)
    {
        IReadOnlyList<DataProperty>[] all = [.. lists];
        return [.. all[0].Where(property => all.All(list => list.Contains(property)))];
    }

    private static void WriteTable(StringBuilder page, string group, IReadOnlyList<DataProperty> values)
    {
        page.Append("| Value | What it does | What it can be | In the file |\n|---|---|---|---|\n");

        foreach (DataProperty value in values)
        {
            string name = group.Length == 0 ? ValueNames.Describe(value.Name) : ValueNames.DescribeNumber(group, value.Name);
            page.Append(CultureInfo.InvariantCulture, $"| {name} | {Escape(ValueNames.Explain(value.Description))} | {Describe(value)} | `{value.Name}` |\n");
        }

        page.Append('\n');
    }

    private static string Escape(string text)
    {
        return text.Replace("|", "\\|", StringComparison.Ordinal).Replace("[", "\\[", StringComparison.Ordinal);
    }

    private static string Describe(DataProperty value)
    {
        return value.Shape switch
        {
            ChoiceShape choice => string.Join(", ", choice.Names.Select(ValueNames.MakeReadable)),
            SwitchShape => "On or off",
            NumberShape number => DescribeLimits(number),
            AmountShape amount => $"{DescribeLimits(amount.Number)}, by chance{(amount.CanUseCurve ? " or over time" : "")}",
            TextShape when value.Description.Contains("name of the color", StringComparison.Ordinal) || value.Description.Contains("name of a", StringComparison.Ordinal)
                || PartValues.IsColor(value.Name) => "A color of the effect",
            TextShape when value.Name is "file" || value.Description.Contains("WAV file", StringComparison.Ordinal) => "A sound of the library",
            TextShape when value.Name == "text" => "A word or a number",
            TextShape => "Another part",
            ListShape when value.Name == "notes" => "Notes, only in the file",
            _ => "Other parts",
        };
    }

    private static string DescribeLimits(NumberShape number)
    {
        string whole = number.IsWhole ? ", whole" : "";
        return (number.Minimum, number.Maximum) switch
        {
            (double least, double most) => $"{Format(least)} to {Format(most)}{whole}",
            (double least, null) => $"{Format(least)} or more{whole}",
            (null, double most) => $"{Format(most)} or less{whole}",
            _ => $"Any number{whole}",
        };
    }

    private static string Format(double number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }
}
