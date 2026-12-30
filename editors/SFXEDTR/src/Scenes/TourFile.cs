// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What the tour shows after the scenes, and for how long.</summary>
internal sealed record TourFile
{
    public const string FileName = "tour.json";

    public static DataFormat<TourFile> Format { get; } = new(
        "tour", version: 1, "The tour of SFXEDTR, which shows the scenes and some effects one after another.", EditorJson.Default.TourFile);

    [DataValue("For how many seconds a scene is shown.", Minimum = 1, Maximum = 120)]
    public required float SceneSeconds { get; init; }

    [DataValue("For how many seconds an effect by itself is shown.", Minimum = 1, Maximum = 120)]
    public required float EffectSeconds { get; init; }

    [DataValue("The effects that are shown after the scenes, one of each theme, such as \"effects/hits/damage.json\".", FileExtension = ".json")]
    public required IReadOnlyList<string> Effects { get; init; }
}
