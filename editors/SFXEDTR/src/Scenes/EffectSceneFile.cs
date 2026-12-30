// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>One effect of a scene: which one, where it is and when it begins.</summary>
internal sealed record SceneEntry
{
    [DataValue("The effect's file, such as \"effects/sounds/cave.json\".", FileExtension = ".json")]
    public required string Effect { get; init; }

    [DataValue("How far to the right of the middle it is, in units.", Minimum = -100, Maximum = 100)]
    public float? X { get; init; }

    [DataValue("How far above the ground it is, in units.", Minimum = -100, Maximum = 100)]
    public float? Y { get; init; }

    [DataValue("How far toward the camera it is, in units. Only places with depth use it.", Minimum = -100, Maximum = 100)]
    public float? Z { get; init; }

    [DataValue("After how many seconds it begins.", Minimum = 0, Maximum = 600)]
    public float? At { get; init; }

    [DataValue("After how many seconds it begins again, or left out to play it once.", Minimum = 0.5, Maximum = 600)]
    public float? Every { get; init; }

    [DataValue("How loud a sound that goes on is, compared with its file.", Minimum = 0, Maximum = 1)]
    public float? Volume { get; init; }

    [DataValue("How far the light of its lamps goes, compared with its file.", Minimum = 0.1, Maximum = 4)]
    public float? Reach { get; init; }
}

/// <summary>People who watch a scene in a flat place. They are seen from behind.</summary>
internal sealed record SceneCrowdEntry
{
    [DataValue("How many there are, besides those who hold up the lamps of the scene.", Minimum = 1, Maximum = 200)]
    public required int People { get; init; }

    [DataValue("How high somebody in the front row is, in units.", Minimum = 0.1, Maximum = 20)]
    public required float Height { get; init; }

    [DataValue("The color of the people.")]
    public required Color Color { get; init; }

    [DataValue("The color of the ground on which they stand.")]
    public required Color Ground { get; init; }
}

/// <summary>A scene: several effects of the library that play together in one place.</summary>
/// <remarks>Only SFXEDTR reads it. The first effect is the one that the place is set up for, such as its weather or its slime.</remarks>
internal sealed record EffectSceneFile
{
    public const string Folder = "scenes/";

    public static DataFormat<EffectSceneFile> Format { get; } = new(
        "effect-scene", version: 1, "A scene of SFXEDTR, in which several effects play together.", EditorJson.Default.EffectSceneFile);

    [DataValue("The name that people read.")]
    public required string Name { get; init; }

    [DataValue("What one sees and hears, in one sentence.")]
    public required string About { get; init; }

    [DataValue("Where it is in the list. A lower number comes first.", Minimum = 0, Maximum = 1000)]
    public required int Order { get; init; }

    [DataValue("The place in which it plays.")]
    public required BackdropKind Backdrop { get; init; }

    [DataValue("How much of a flat place is seen from top to bottom, in units. Places with depth have their own cameras.", Minimum = 1, Maximum = 100)]
    public float? ViewHeight { get; init; }

    [DataValue("Whether it stays evening, although its weather would bring the light of day.")]
    public bool? IsEvening { get; init; }

    [DataValue("Solid things that stand here besides those of the place, such as the post of a lamp. Only places with depth have them.")]
    public IReadOnlyList<SolidEntry>? Things { get; init; }

    [DataValue("People who watch from the ground and hold up the lamps of the scene. Only a dark or a bright wall can have them.")]
    public SceneCrowdEntry? Crowd { get; init; }

    [DataValue("Its effects. The first one sets up the place.")]
    public required IReadOnlyList<SceneEntry> Effects { get; init; }
}
