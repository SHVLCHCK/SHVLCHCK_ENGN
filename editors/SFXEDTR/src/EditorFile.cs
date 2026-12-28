// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What shapes the screens of the editor. The look of its controls is in <c>panels.json</c>.</summary>
internal sealed record EditorFile
{
    public const string FileName = "editor.json";

    public static DataFormat<EditorFile> Format { get; } = new(
        "editor", version: 1, "The screens of SFXEDTR.", EditorJson.Default.EditorFile);

    [DataValue("The width of the library on the left at the start, in pixels of a screen at 100 percent.", Minimum = 50, Maximum = 2000)]
    public required float LibraryWidth { get; init; }

    [DataValue("The width of the controls on the right at the start.", Minimum = 50, Maximum = 2000)]
    public required float ControlsWidth { get; init; }

    [DataValue("How narrow these two can be made.", Minimum = 20, Maximum = 2000)]
    public required float LeastAreaWidth { get; init; }

    [DataValue("What is behind an effect.")]
    public required Color ViewColor { get; init; }

    [DataValue("The sizes of everything that can be chosen, in percent. 100 must be one of them.", Minimum = 50, Maximum = 300)]
    public required IReadOnlyList<int> Zooms { get; init; }
}

/// <summary>The code that .NET generates for reading the data files of the editor.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EditorFile))]
internal sealed partial class EditorJson : JsonSerializerContext;
