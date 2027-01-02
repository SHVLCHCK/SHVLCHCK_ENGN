// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.PaintedPlaces;

/// <summary>The contents of a file with one painting that lives, such as <c>title-view.json</c>.</summary>
/// <remarks>
/// Places go from 0, 0 for the upper left corner of the painting to 1, 1 for the lower right one, and all sizes are parts of its height. So another
/// painting with more pixels needs no other numbers.
/// </remarks>
internal sealed record PaintedViewFile
{
    public static DataFormat<PaintedViewFile> Format { get; } = new(
        "painted-view",
        version: 1,
        "One painting with depth that lives and fills a window of any shape, such as behind a title.",
        PaintedPlacesJson.Default.PaintedViewFile);

    [DataValue("The painting.", FileExtension = ".png")]
    public required string Painting { get; init; }

    [DataValue(
        "What the engine has to know about each place of the painting. Red says how near it is, green how much clouds drift there, and blue where water falls. It can be half as large as the painting.",
        FileExtension = ".png")]
    public required string Guide { get; init; }

    [DataValue("The part of the painting that is in sight in a window of every shape, or its middle where not all of it fits.")]
    public required ViewArea Focus { get; init; }

    [DataValue("How the view moves.")]
    public required ViewMotion Motion { get; init; }

    [DataValue("What moves in the painting itself: clouds, water, fog, lights and parts that float.")]
    public DeepPictureLook? Look { get; init; }

    [DataValue("How long one round is, in seconds. All moments of 'breaks' and 'opens' are in this round, and then it begins anew. Without it, 60.", Minimum = 1, Maximum = 3600)]
    public float? SecondsOfRound { get; init; }

    [DataValue("The things that are not in the painting, such as a moon, from the back to the front.")]
    public IReadOnlyList<ViewThing>? Things { get; init; }

    [DataValue("What flies through the air, such as sparks.")]
    public IReadOnlyList<ViewAir>? Air { get; init; }

    [DataValue("Which part of the usual sparks flies for players who want calm pictures. Without it, a third.", Minimum = 0, Maximum = 1)]
    public float? CalmAir { get; init; }

    [DataValue("How strong the soft light around everything is that shines. Without it, there is none.", Minimum = 0, Maximum = 10)]
    public float? HaloStrength { get; init; }

    [DataValue("How far that light reaches, as a part of the height of the painting. Without it, 0.04.", Minimum = 0.001, Maximum = 1)]
    public float? HaloReach { get; init; }

    [DataValue("How dark the corners of the window are. Without it, they are as bright as the rest.", Minimum = 0, Maximum = 1)]
    public float? DarkCorners { get; init; }
}

/// <summary>A part of the painting.</summary>
internal sealed record ViewArea
{
    [DataValue("The left side, as a part of the width of the painting. It can be beside it, such as where sparks begin.", Minimum = -1, Maximum = 2)]
    public required float Left { get; init; }

    [DataValue("The upper side, as a part of the height of the painting. It can be beside it, such as where sparks begin.", Minimum = -1, Maximum = 2)]
    public required float Top { get; init; }

    [DataValue("The right side, as a part of the width of the painting. It can be beside it, such as where sparks begin.", Minimum = -1, Maximum = 2)]
    public required float Right { get; init; }

    [DataValue("The lower side, as a part of the height of the painting. It can be beside it, such as where sparks begin.", Minimum = -1, Maximum = 2)]
    public required float Bottom { get; init; }
}

/// <summary>How the view of a painting moves.</summary>
internal sealed record ViewMotion
{
    [DataValue("How much larger the painting is than the window needs. What is over at the edges is the room in which the view can move. 1.1 leaves a twentieth on each side.", Minimum = 1, Maximum = 4)]
    public required float Zoom { get; init; }

    [DataValue("How far the view goes by itself at most, as a part of the height of the painting.", Minimum = 0, Maximum = 0.5)]
    public required float Way { get; init; }

    [DataValue("How long it takes there and back, in seconds.", Minimum = 2, Maximum = 600)]
    public required float Seconds { get; init; }

    [DataValue("How far the view follows the mouse at most, in the same way. 0 is not at all.", Minimum = 0, Maximum = 0.5)]
    public required float Follow { get; init; }

    [DataValue("How far it stays behind the mouse, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsOfFollow { get; init; }

    [DataValue("How much farther the nearest things move than the farthest ones. 1 is twice as far, and 0 makes the painting flat.", Minimum = 0, Maximum = 5)]
    public required float Depth { get; init; }
}

/// <summary>A thing that is put into the painting, such as a moon behind a tower.</summary>
internal sealed record ViewThing
{
    [DataValue("The file with its picture.", FileExtension = ".png")]
    public required string File { get; init; }

    [DataValue("Where it is in the file. Several parts of the same size are its way from shut to open, and need 'opens'. Without it, it is the whole file.")]
    public IReadOnlyList<PicturePart>? Frames { get; init; }

    [DataValue("How far its middle is from the left side, as a part of the width of the painting.", Minimum = -1, Maximum = 2)]
    public required float X { get; init; }

    [DataValue("How far its middle is from the top, as a part of the height of the painting.", Minimum = -1, Maximum = 2)]
    public required float Y { get; init; }

    [DataValue("How high it is, as a part of the height of the painting.", Minimum = 0.001, Maximum = 4)]
    public required float Height { get; init; }

    [DataValue(
        "How near it is, from 0 to 1, as red in the guide. What is nearer in the painting covers it. Each different depth below 1 takes time on the graphics card, so there can be 4.",
        Minimum = 0,
        Maximum = 1)]
    public required float Depth { get; init; }

    [DataValue("A color that it is multiplied by. An alpha below ff makes it see-through. Without it, it is as in the file.")]
    public Color? Tint { get; init; }

    [DataValue("How far it is turned to the left, in degrees.", Minimum = -360, Maximum = 360)]
    public float? Turn { get; init; }

    [DataValue("How far it floats up and down, as a part of the height of the painting. Without it, it stays where it is.", Minimum = 0, Maximum = 0.5)]
    public float? Way { get; init; }

    [DataValue("How long it takes up and down again, in seconds. Without it, 10.", Minimum = 1, Maximum = 600)]
    public float? Seconds { get; init; }

    [DataValue("How strong the soft light around it is. It needs 'haloStrength'.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    [DataValue("How it is in pieces and puts itself together. Without it, it is always whole.")]
    public ViewBreaks? Breaks { get; init; }

    [DataValue("The moments of the round in which it is there, such as an eye that is open. Without it, it is always there.")]
    public IReadOnlyList<ViewMoment>? Opens { get; init; }
}

/// <summary>A time in the round of a painting.</summary>
internal sealed record ViewMoment
{
    [DataValue("When it begins, in seconds after the round began.", Minimum = 0, Maximum = 3600)]
    public required float From { get; init; }

    [DataValue("When it is over, in seconds after the round began. It is before the end of the round.", Minimum = 0, Maximum = 3600)]
    public required float Until { get; init; }

    [DataValue("How long it takes to get there, and as long again to go, in seconds. Both are between 'from' and 'until'.", Minimum = 0.05, Maximum = 60)]
    public required float Seconds { get; init; }
}

/// <summary>How a thing is in pieces that float, and puts itself together for a while.</summary>
internal sealed record ViewBreaks
{
    [DataValue("What it is made of, which decides the shape of its pieces.")]
    public required BreakMaterial Material { get; init; }

    [DataValue("How many pieces there are at most.", Minimum = 2, Maximum = BreakPattern.MostPieces)]
    public required int Pieces { get; init; }

    [DataValue("Another number gives other pieces.", Minimum = 0, Maximum = 1)]
    public float? Seed { get; init; }

    [DataValue("How far the pieces float from their places, as a part of the height of the thing.", Minimum = 0, Maximum = 5)]
    public required float Reach { get; init; }

    [DataValue("How far they are turned at most, in degrees.", Minimum = 0, Maximum = 360)]
    public required float Turn { get; init; }

    [DataValue("The times of the round in which it is whole. At other times, it is in pieces.")]
    public required IReadOnlyList<ViewMoment> Whole { get; init; }

    [DataValue("The color of the edges of the pieces.")]
    public required Color SideColor { get; init; }

    [DataValue("How much the edges glow, from 0 to 1. Without it, they do not.", Minimum = 0, Maximum = 1)]
    public float? SideHeat { get; init; }
}

/// <summary>Something that flies through the air of a painting, such as sparks.</summary>
internal sealed record ViewAir
{
    [DataValue("How it looks and moves. All lengths are parts of the height of the painting, so they are small, such as 0.004 for a spark.")]
    public required ParticleStream Look { get; init; }

    [DataValue("The picture of each one. Without it, it is a square.", FileExtension = ".png")]
    public string? File { get; init; }

    [DataValue("Where it begins, in the painting.")]
    public required ViewArea From { get; init; }

    [DataValue("How near it is, from 0 to 1. It moves with the view like everything that is as near, but the painting never covers it.", Minimum = 0, Maximum = 1)]
    public required float Depth { get; init; }

    [DataValue("How fast all of it moves to the right, in heights of the painting each second. Below 0 it goes left.", Minimum = -2, Maximum = 2)]
    public float? Wind { get; init; }
}
