// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.PaintedPlaces;

/// <summary>The contents of a file with painted places, such as <c>places.json</c>.</summary>
/// <remarks>All sizes and places are in pixels of the pictures. X goes right from the middle, and Y goes up from the lower edge.</remarks>
internal sealed record PaintedPlacesFile
{
    public static DataFormat<PaintedPlacesFile> Format { get; } = new(
        "painted-places",
        version: 1,
        "Places that are painted pictures, with their light, their things and what flies through the air.",
        PaintedPlacesJson.Default.PaintedPlacesFile);

    [DataValue("How much of a picture shows, and how the view, the light and the things change.")]
    public required PlaceMotion View { get; init; }

    [DataValue("The painted pictures, by names of your own. Several places can share one, such as by day and by night.")]
    public required IReadOnlyDictionary<string, PaintedPicture> Pictures { get; init; }

    [DataValue("The things that a place can have, by names of your own, such as moon. What is always there belongs in the picture.")]
    public IReadOnlyDictionary<string, PaintedThing>? Things { get; init; }

    [DataValue("The lights by names of your own, such as evening.")]
    public required IReadOnlyDictionary<string, PlaceLight> Lights { get; init; }

    [DataValue("What flies and falls through the air, by names of your own, such as snow.")]
    public IReadOnlyDictionary<string, AirStream>? Air { get; init; }

    [DataValue("The places, by the names that the game uses.")]
    public required IReadOnlyDictionary<string, PaintedPlace> Places { get; init; }
}

/// <summary>How much of a place shows, and how everything in it changes.</summary>
internal sealed record PlaceMotion
{
    [DataValue("How many pixels from left to right are in sight in every window. A wider window shows more.", Minimum = 1, Maximum = 8192)]
    public required float Width { get; init; }

    [DataValue("How many pixels from top to bottom are in sight in every window. A higher window shows more.", Minimum = 1, Maximum = 8192)]
    public required float Height { get; init; }

    [DataValue("How long it takes to get dark, and as long again to get bright, when another picture comes, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsOfDark { get; init; }

    [DataValue("How far the light stays behind when it changes, in seconds. It is there after about three times as long.", Minimum = 0, Maximum = 10)]
    public required float SecondsOfLight { get; init; }

    [DataValue("The same for things that appear, go away or are somewhere else.", Minimum = 0, Maximum = 10)]
    public required float SecondsOfThings { get; init; }

    [DataValue("The same for the view on its way up or down.", Minimum = 0, Maximum = 10)]
    public required float SecondsOfTravel { get; init; }

    [DataValue("How far the view goes to the side at most, such as toward whoever speaks, in pixels.", Minimum = 0, Maximum = 4096)]
    public required float Sway { get; init; }

    [DataValue("How far the view stays behind on its way to the side, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsOfSway { get; init; }

    [DataValue("How fast people move when the view moves. 1 is as fast as the nearest pictures, and less seems farther away.", Minimum = 0, Maximum = 1)]
    public required float SpeedOfPeople { get; init; }

    [DataValue("Which part of the light is left while the game wants the place dimmed, such as while somebody tells a secret.", Minimum = 0, Maximum = 1)]
    public required float DimmedLight { get; init; }

    [DataValue("How much darker the corners are then.", Minimum = 0, Maximum = 1)]
    public required float DimmedCorners { get; init; }

    [DataValue("How far the light stays behind on its way there and back, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsOfDimming { get; init; }

    [DataValue("Which part of the usual snow or dust flies for players who want calm movements.", Minimum = 0, Maximum = 1)]
    public required float CalmAir { get; init; }

    [DataValue("How strong the soft light around things is that shine. Without it, there is none.", Minimum = 0, Maximum = 10)]
    public float? HaloStrength { get; init; }

    [DataValue("How far that light reaches, in pixels. Without it, 24.", Minimum = 0.01, Maximum = 1000)]
    public float? HaloReach { get; init; }
}

/// <summary>A picture made of layers that move against each other when the view moves.</summary>
internal sealed record PaintedPicture
{
    /// <summary>The layers of a place are drawn below its people, so there cannot be any number of them.</summary>
    public const int MostLayers = 20;

    [DataValue("The layers, from the back to the front. One is enough, and 20 are the most.")]
    public required IReadOnlyList<PaintedLayer> Layers { get; init; }
}

/// <summary>One layer of a picture.</summary>
internal sealed record PaintedLayer
{
    [DataValue("The picture. It is repeated to the sides, so its left and right edge have to fit together. The left edge is in the middle of the view.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How fast it moves when the view moves: near 0 when it is far away, and 1 when it is as near as anything can be.", Minimum = 0, Maximum = 1)]
    public required float Speed { get; init; }

    [DataValue("Whether it is in front of the people, such as a branch. Without it, it is behind them.")]
    public bool? IsInFront { get; init; }
}

/// <summary>A thing that a place can have.</summary>
internal sealed record PaintedThing
{
    [DataValue("The name of the painted picture to which it belongs.")]
    public required string Picture { get; init; }

    [DataValue("The number of the layer on which it is, from 0 for the one in the back.", Minimum = 0, Maximum = PaintedPicture.MostLayers - 1)]
    public required int Layer { get; init; }

    [DataValue("Where its middle is, from the middle of the layer.", Minimum = -8192, Maximum = 8192)]
    public required float X { get; init; }

    [DataValue("Where its lower edge is, from that of the layer.", Minimum = -8192, Maximum = 8192)]
    public required float Y { get; init; }

    [DataValue("The file with its picture.", FileExtension = ".png")]
    public required string File { get; init; }

    [DataValue("Where it is in the file. Several parts of the same size follow each other all the time. Without it, it is the whole file.")]
    public IReadOnlyList<PicturePart>? Frames { get; init; }

    [DataValue("How long each of its parts shows, in seconds. It is needed when there is more than one.", Minimum = 0.02, Maximum = 60)]
    public float? SecondsPerFrame { get; init; }
}

/// <summary>The light of a place, which falls on everything and everybody there.</summary>
internal sealed record PlaceLight
{
    [DataValue("The light that is everywhere. White leaves the pictures as they were painted. Lamps add to it.")]
    public required Color Light { get; init; }

    [DataValue("A color over the finished picture, such as a little blue for the night. White changes nothing.")]
    public Color? Tint { get; init; }

    [DataValue("How strong the colors are. 1 leaves them as they are, and 0 makes them gray.", Minimum = 0, Maximum = 2)]
    public float? Colorfulness { get; init; }

    [DataValue("How far bright and dark are apart. 1 leaves them as they are.", Minimum = 0, Maximum = 2)]
    public float? Contrast { get; init; }

    [DataValue("How dark the corners of the picture are.", Minimum = 0, Maximum = 1)]
    public float? DarkCorners { get; init; }
}

/// <summary>Something that flies or falls through the air all the time.</summary>
internal sealed record AirStream
{
    [DataValue("How it looks and moves.")]
    public required ParticleStream Look { get; init; }

    [DataValue("Where it begins, in the view.")]
    public required AirArea From { get; init; }

    [DataValue("How many times it is as high as it is wide, such as 8 for rain. Without it, it is a square.", Minimum = 1, Maximum = 100)]
    public float? Length { get; init; }

    [DataValue("How fast all of it moves to the side, in pixels each second. Below 0 it goes left.", Minimum = -1000, Maximum = 1000)]
    public float? Wind { get; init; }

    [DataValue(
        "The number of the layer right before which it flies, such as 0 for rain behind the window of a room. Without it, it is in front of the people.",
        Minimum = 0,
        Maximum = PaintedPicture.MostLayers - 1)]
    public int? Layer { get; init; }
}

/// <summary>A part of the view, from the middle of its lower edge.</summary>
internal sealed record AirArea
{
    [DataValue("The left side.", Minimum = -8192, Maximum = 8192)]
    public required float Left { get; init; }

    [DataValue("The lower side.", Minimum = -8192, Maximum = 8192)]
    public required float Bottom { get; init; }

    [DataValue("The width.", Minimum = 0, Maximum = 16384)]
    public required float Width { get; init; }

    [DataValue("The height.", Minimum = 0, Maximum = 16384)]
    public required float Height { get; init; }
}

/// <summary>A place at one time of the day and of the story.</summary>
internal sealed record PaintedPlace
{
    [DataValue("The name of its painted picture. Between two places with the same one nothing gets dark: only the light and the things change.")]
    public required string Picture { get; init; }

    [DataValue("The name of its light.")]
    public required string Light { get; init; }

    [DataValue("How high the lower edge of the view is, in pixels of a layer with the speed 1. Without it, it is at the lower edge.", Minimum = 0, Maximum = 8192)]
    public float? Up { get; init; }

    [DataValue("Where the view begins when it comes from another picture, before it moves to 'up'. Without it, it stands still.", Minimum = 0, Maximum = 8192)]
    public float? UpAtFirst { get; init; }

    [DataValue("The things that are there.")]
    public IReadOnlyList<ThingInPlace>? Things { get; init; }

    [DataValue("The names of what flies and falls through the air.")]
    public IReadOnlyList<string>? Air { get; init; }

    [DataValue("What happens in the moment when somebody comes here, such as a stone that falls.")]
    public PlaceArrival? Arrival { get; init; }

    [DataValue("Other places that show in place of this one, depending on what happened. The first one whose facts are all set counts.")]
    public IReadOnlyList<PlaceInstead>? Instead { get; init; }
}

/// <summary>A thing that is in a place.</summary>
internal sealed record ThingInPlace
{
    [DataValue("The name of the thing.")]
    public required string Thing { get; init; }

    [DataValue("Where its middle is, when it is somewhere else than usual. It glides there when it was in sight before.", Minimum = -8192, Maximum = 8192)]
    public float? X { get; init; }

    [DataValue("Where its lower edge is, when it is somewhere else than usual.", Minimum = -8192, Maximum = 8192)]
    public float? Y { get; init; }

    [DataValue("How much of its brightness it keeps in the dark. 1 is all of it. Without it, it is as dark as the place.", Minimum = 0, Maximum = 1)]
    public float? Shine { get; init; }

    [DataValue("How strong the soft light around it is. It needs 'haloStrength' in 'view'.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    [DataValue("The light that comes from it and falls on everything.")]
    public ThingLamp? Lamp { get; init; }
}

/// <summary>The light of a thing.</summary>
internal sealed record ThingLamp
{
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How far it reaches, in pixels.", Minimum = 1, Maximum = 8192)]
    public required float Reach { get; init; }

    [DataValue("How bright it is.", Minimum = 0, Maximum = 10)]
    public required float Strength { get; init; }

    [DataValue("Which part of the brightness comes and goes, such as 0.2 for a fire. Without it, the light is steady.", Minimum = 0, Maximum = 1)]
    public float? Flicker { get; init; }
}

/// <summary>What happens when somebody comes to a place.</summary>
internal sealed record PlaceArrival
{
    [DataValue("How far the view shakes at most, in pixels.", Minimum = 0, Maximum = 100)]
    public required float Shake { get; init; }

    [DataValue("How long it shakes, in seconds.", Minimum = 0.05, Maximum = 5)]
    public required float SecondsOfShake { get; init; }

    [DataValue("What flies up. Without it, nothing does.")]
    public ParticleBurst? Burst { get; init; }

    [DataValue("Where it flies up, in the view. It is needed with 'burst'.")]
    public AirArea? From { get; init; }
}

/// <summary>Another place that shows in place of one, when something happened.</summary>
internal sealed record PlaceInstead
{
    [DataValue("The facts that must all be set, at least one.")]
    public required IReadOnlyList<string> Needs { get; init; }

    [DataValue("The name of the place that shows then.")]
    public required string Place { get; init; }
}
