// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What shapes the screens of the editor. The look of its controls is in <c>panels.json</c>.</summary>
internal sealed record EditorFile
{
    public const string FileName = "editor.json";

    public static DataFormat<EditorFile> Format { get; } = new(
        "editor", version: 4, "The screens of SFXEDTR.", EditorJson.Default.EditorFile);

    [DataValue("The width of the themes and versions on the left at the start, in pixels of a screen at 100 percent.", Minimum = 50, Maximum = 2000)]
    public required float LibraryWidth { get; init; }

    [DataValue("The width of the controls on the right at the start.", Minimum = 50, Maximum = 2000)]
    public required float ControlsWidth { get; init; }

    [DataValue("How narrow these two can be made.", Minimum = 20, Maximum = 2000)]
    public required float LeastAreaWidth { get; init; }

    [DataValue("The height of the buttons for playing below an effect.", Minimum = 20, Maximum = 2000)]
    public required float PlayingHeight { get; init; }

    [DataValue("The height of the timeline below a view with parts, at the start.", Minimum = 20, Maximum = 2000)]
    public required float TimelineHeight { get; init; }

    [DataValue("How low the timeline can be made.", Minimum = 20, Maximum = 2000)]
    public required float LeastTimelineHeight { get; init; }

    [DataValue("The height of the part for undoing and saving below the controls, at the start.", Minimum = 20, Maximum = 2000)]
    public required float SavingHeight { get; init; }

    [DataValue("How narrow a card can get before there are fewer beside each other.", Minimum = 50, Maximum = 1000)]
    public required float LeastCardWidth { get; init; }

    [DataValue("How many pixels the picture on a card is wide.", Minimum = 16, Maximum = 2048)]
    public required int CardPictureWidth { get; init; }

    [DataValue("How many pixels it is high.", Minimum = 16, Maximum = 2048)]
    public required int CardPictureHeight { get; init; }

    [DataValue("How many of these pictures are drawn at once, so that a large library does not stop the program.", Minimum = 1, Maximum = 100)]
    public required int CardPicturesAtOnce { get; init; }

    [DataValue("What is behind everything.")]
    public required Color ViewColor { get; init; }

    [DataValue("The color of the star of a favorite.")]
    public required Color FavoriteColor { get; init; }

    [DataValue("How fast slow motion is. 1 is the usual speed.", Minimum = 0.01, Maximum = 1)]
    public required float SlowMotionSpeed { get; init; }

    [DataValue("How often in one second effects can be redrawn, to choose from. They only change what the editor shows.", Minimum = 1, Maximum = 60)]
    public required IReadOnlyList<float> PicturesPerSecond { get; init; }

    [DataValue("The sizes of everything that can be chosen, in percent. 100 must be one of them.", Minimum = 50, Maximum = 300)]
    public required IReadOnlyList<int> Zooms { get; init; }
}

/// <summary>The code that .NET generates for reading the data files of the editor.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BackdropsFile))]
[JsonSerializable(typeof(EditorFile))]
[JsonSerializable(typeof(EffectSceneFile))]
[JsonSerializable(typeof(TourFile))]
[JsonSerializable(typeof(EditorMemory))]
[JsonSerializable(typeof(UnsavedWork))]
[JsonSerializable(typeof(WeaponPlacesFile))]
internal sealed partial class EditorJson : JsonSerializerContext;
