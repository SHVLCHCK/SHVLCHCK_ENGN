// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Pieces;

/// <summary>The kind of a piece of a model.</summary>
[JsonConverter(typeof(DataEnumConverter<PieceShape>))]
internal enum PieceShape
{
    Box,
    Ball,

    /// <summary>A roof with two sides that slope to the front and the back.</summary>
    Roof,

    /// <summary>A pillar, a barrel or a root: round, and thinner at its upper end when it says so.</summary>
    Round,
}

/// <summary>A thing that is made of simple shapes. Use it as the type of a property in a data file. A unit of the world is one tile.</summary>
internal sealed record PieceModel
{
    [DataValue("Its pieces.")]
    public required IReadOnlyList<ModelPiece> Pieces { get; init; }

    [DataValue("How wide the dark line around each piece is, in tiles. Leave it out for the usual line, and 0 is none.", Minimum = 0, Maximum = 0.2)]
    public float? Line { get; init; }
}

/// <summary>A simple shape of a model.</summary>
internal sealed record ModelPiece
{
    [DataValue("What it is.")]
    public required PieceShape Shape { get; init; }

    [DataValue("The middle of its lower side: to the right, up, and to the back, in tiles.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("Its width, height and depth, in tiles.")]
    public required IReadOnlyList<float> Size { get; init; }

    [DataValue("Its color. A picture is multiplied by it, so white leaves the picture as it is.")]
    public required Color Color { get; init; }

    [DataValue("The picture on it, which repeats. Leave it out for a plain color.", FileExtension = ".png")]
    public string? Picture { get; init; }

    [DataValue(
        "How a box or something round changes to its upper end: 1 stays as wide, 0.5 is half as wide there, and 0 is a tip. Leave it out for 1.",
        Minimum = 0,
        Maximum = 3)]
    public float? TopShare { get; init; }

    [DataValue("How it is turned around the middle of its lower side, in degrees: it leans to the back, turns to the left, and leans to the left. Leave it out for upright.")]
    public IReadOnlyList<float>? Turned { get; init; }

    [DataValue("Whether it shines by itself, such as a window at night. Leave it out for a usual piece.")]
    public bool? Glows { get; init; }
}
