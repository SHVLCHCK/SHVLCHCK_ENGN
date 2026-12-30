// 261229_code
// 261229_documentation
namespace Shvlchck.Menus;

/// <summary>What is in one row of the page for settings.</summary>
/// <param name="Text">What players read at the left end, or for a heading above the lines of its part.</param>
/// <param name="Line">The line, or null for a heading, the row that leaves the page and an answer.</param>
/// <param name="Name">What tests and reports call the row, or null for a heading, which cannot be selected.</param>
internal sealed record SettingsRow(string Text, SettingsLine? Line, string? Name)
{
    public const string BackName = "back";
    public const string YesName = "yes";
    public const string NoName = "no";

    public bool IsHeading => Name is null;

    /// <summary>Puts the parts of a page below each other. A part without lines is left out.</summary>
    public static IReadOnlyList<SettingsRow> CreateList(SettingsScreen screen)
    {
        List<SettingsRow> rows = [];

        foreach (SettingsPart part in screen.Parts.Where(part => part.Lines.Count > 0))
        {
            rows.Add(new SettingsRow(part.Heading, Line: null, Name: null));
            rows.AddRange(part.Lines.Select(line =>
                new SettingsRow(line.Text, line, line.Name ?? SettingsScreenCheck.GetNameInFiles(line.Setting!.Value))));
        }

        rows.Add(new SettingsRow(screen.Texts.Back, Line: null, BackName));
        return rows;
    }

    /// <summary>Lists the answers to a question. The one that changes nothing is first, so that nobody chooses the other one by accident.</summary>
    public static IReadOnlyList<SettingsRow> CreateAnswers(SettingsTexts texts)
    {
        return [new SettingsRow(texts.No, Line: null, NoName), new SettingsRow(texts.Yes, Line: null, YesName)];
    }
}
