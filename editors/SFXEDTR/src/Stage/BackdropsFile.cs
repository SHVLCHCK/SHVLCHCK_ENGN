// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What is behind an effect while somebody looks at it.</summary>
internal enum BackdropKind
{
    Dark,
    Bright,
    Place,
    Floor,
}

/// <summary>The places in which effects are shown.</summary>
internal sealed record BackdropsFile
{
    public const string FileName = "backdrops.json";

    public static DataFormat<BackdropsFile> Format { get; } = new(
        "backdrops", version: 1, "The places in which SFXEDTR shows effects.", EditorJson.Default.BackdropsFile);

    [DataValue("How much of a flat world is seen from top to bottom, in units.", Minimum = 1, Maximum = 100)]
    public required float ViewHeight { get; init; }

    [DataValue("The same for the small pictures of the library, which show less so that it is larger.", Minimum = 1, Maximum = 100)]
    public required float CardViewHeight { get; init; }

    [DataValue("How far above the middle of a flat view an effect is.", Minimum = -50, Maximum = 50)]
    public required float EffectHeight { get; init; }

    [DataValue("A plain dark wall.")]
    public required WallEntry Dark { get; init; }

    [DataValue("A plain bright wall.")]
    public required WallEntry Bright { get; init; }

    [DataValue("A place in pixel art with a figure.")]
    public required PlaceEntry Place { get; init; }

    [DataValue("A floor with depth, around which the camera turns.")]
    public required FloorEntry Floor { get; init; }
}

/// <summary>A plain wall.</summary>
internal sealed record WallEntry
{
    [DataValue("The color of the wall in full light. A lamp brings it out.")]
    public required Color Wall { get; init; }

    [DataValue("The light that is everywhere.")]
    public required Color Light { get; init; }
}

/// <summary>A place seen from above, from the art of a finished game.</summary>
internal sealed record PlaceEntry
{
    [DataValue("How many pixels of the art fit into a unit.", Minimum = 1, Maximum = 256)]
    public required float PixelsPerUnit { get; init; }

    [DataValue("Where the ground is in its picture: left, top, width and height in pixels.")]
    public required IReadOnlyList<int> Ground { get; init; }

    [DataValue("Where the path is in the same picture.")]
    public required IReadOnlyList<int> Path { get; init; }

    [DataValue("The light for effects with lamps, which nobody would see by day.")]
    public required Color DuskLight { get; init; }

    [DataValue("Where the feet of the figure are.")]
    public required SpotEntry Figure { get; init; }

    [DataValue("Where the effect is.")]
    public required SpotEntry Effect { get; init; }

    [DataValue("A lamp that shows what a dark mood does.")]
    public required LampEntry Lamp { get; init; }

    [DataValue("What stands around.")]
    public required IReadOnlyList<ThingEntry> Things { get; init; }
}

/// <summary>A spot on the ground.</summary>
internal sealed record SpotEntry
{
    [DataValue("How far it is to the right of the middle.")]
    public required float X { get; init; }

    [DataValue("How far it is up the picture.")]
    public required float Y { get; init; }

    [DataValue("How high above the ground it is.")]
    public float? Height { get; init; }
}

/// <summary>A lamp of a backdrop.</summary>
internal sealed record LampEntry
{
    [DataValue("How far it is to the right of the middle.")]
    public required float X { get; init; }

    [DataValue("How far it is up the picture.")]
    public required float Y { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How bright it is.", Minimum = 0, Maximum = 10)]
    public required float Strength { get; init; }

    [DataValue("How far it reaches.", Minimum = 0.1, Maximum = 100)]
    public required float Reach { get; init; }
}

/// <summary>Something that stands on the ground.</summary>
internal sealed record ThingEntry
{
    [DataValue("Where it is in its picture: left, top, width and height in pixels.")]
    public required IReadOnlyList<int> Area { get; init; }

    [DataValue("How far it is to the right of the middle.")]
    public required float X { get; init; }

    [DataValue("Where its lower edge is.")]
    public required float Y { get; init; }
}

/// <summary>A floor with depth.</summary>
internal sealed record FloorEntry
{
    [DataValue("The color behind everything, when the effect brings no sky.")]
    public required Color Background { get; init; }

    [DataValue("The color of every other tile.")]
    public required Color LightTile { get; init; }

    [DataValue("The color of the tiles between them.")]
    public required Color DarkTile { get; init; }

    [DataValue("How long each side is.", Minimum = 1, Maximum = 2000)]
    public required float Size { get; init; }

    [DataValue("How many tiles each side has.", Minimum = 2, Maximum = 512)]
    public required int TilesPerSide { get; init; }

    [DataValue("How far the camera is from the middle.", Minimum = 1, Maximum = 100)]
    public required float CameraDistance { get; init; }

    [DataValue("How high the camera is.", Minimum = 0.1, Maximum = 100)]
    public required float CameraHeight { get; init; }

    [DataValue("How high the point is at which it looks.", Minimum = 0, Maximum = 100)]
    public required float TargetHeight { get; init; }

    [DataValue("How far it turns around the middle in one second.", Minimum = -360, Maximum = 360)]
    public required float TurnDegreesPerSecond { get; init; }

    [DataValue("How high above the floor the effect is.", Minimum = 0, Maximum = 100)]
    public required float EffectHeight { get; init; }

    [DataValue("Boxes on the floor. Those far away show what haze does.")]
    public required IReadOnlyList<BoxEntry> Boxes { get; init; }
}

/// <summary>A box on the floor.</summary>
internal sealed record BoxEntry
{
    [DataValue("How far it is to the right.")]
    public required float X { get; init; }

    [DataValue("How far it is to the front.")]
    public required float Z { get; init; }

    [DataValue("How wide and deep it is.", Minimum = 0.1, Maximum = 100)]
    public required float Width { get; init; }

    [DataValue("How high it is.", Minimum = 0.1, Maximum = 100)]
    public required float Height { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }
}
