// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Menus.ButtonsForEditors;

/// <summary>The contents of <c>placeholder_lists.json</c>. The colors, sizes and fonts are in <c>placeholder_panels.json</c>.</summary>
internal sealed record ListsFile
{
    public const string FileName = "menus/buttons-for-editors/placeholder_lists.json";
    public const string PanelsFileName = "menus/buttons-for-editors/placeholder_panels.json";

    public static DataFormat<ListsFile> Format { get; } = new(
        "editor-lists", version: 1, "What can be chosen on a page with every control.", ListsJson.Default.ListsFile);

    [DataValue("What can be chosen in a short list.")]
    public required IReadOnlyList<string> Styles { get; init; }

    [DataValue("What can be chosen and searched in a long list.")]
    public required IReadOnlyList<string> Themes { get; init; }

    [DataValue("The names of the tabs.")]
    public required IReadOnlyList<string> Tabs { get; init; }

    [DataValue("What stands below each of the tabs.")]
    public required IReadOnlyList<string> TabTexts { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {back-to-map}, become keys.")]
    public required string HelpText { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ListsFile))]
internal sealed partial class ListsJson : JsonSerializerContext;
