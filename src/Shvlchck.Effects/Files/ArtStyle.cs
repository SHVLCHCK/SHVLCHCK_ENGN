// 261228_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>How all effects are drawn, as a small file of its own.</summary>
/// <remarks>
/// The library has one for each <see cref="ArtStyleName"/>. A game that wants another one, for example because its art has 24 pixels in a
/// unit, puts a file into its data folder, reads it with <see cref="GameData.Read"/> and gives it to <see cref="Effect.Load"/>.
/// </remarks>
public sealed record ArtStyle
{
    /// <summary>Gets the format of the file.</summary>
    public static DataFormat<ArtStyle> Format { get; } = new(
        "art-style", version: 1, "How all effects of a game are drawn.", EffectsJson.Default.ArtStyle);

    /// <summary>Gets the usual values of <see cref="ArtStyleName.Realistic"/>.</summary>
    public static ArtStyle Realistic { get; } = LibraryValues.Read("realistic.json", Format);

    /// <summary>Gets the usual values of <see cref="ArtStyleName.Cartoon"/>.</summary>
    public static ArtStyle Cartoon { get; } = LibraryValues.Read("cartoon.json", Format);

    /// <summary>Gets the usual values of <see cref="ArtStyleName.PixelArt"/>.</summary>
    public static ArtStyle PixelArt { get; } = LibraryValues.Read("pixel-art.json", Format);

    /// <summary>Gets what edges look like. It also decides which of the three styles this is.</summary>
    [DataValue("What edges look like: 'soft' for the realistic style, 'hard' for the cartoon style, or 'pixels' for pixel art.")]
    public required StyleEdges Edges { get; init; }

    /// <summary>Gets in how many steps colors and fading change, or null for smoothly.</summary>
    [DataValue("In how many steps a color changes and fades. Without it, both are smooth.", Minimum = 1, Maximum = 32)]
    public int? ColorSteps { get; init; }

    /// <summary>Gets how often everything moves in one second, or null for in every picture.</summary>
    [DataValue("How often everything moves in one second, as if somebody had drawn each picture. Without it, it moves all the time.", Minimum = 1, Maximum = 60)]
    public float? PicturesPerSecond { get; init; }

    /// <summary>Gets how wide the dark outline is as a part of the width, or null for none.</summary>
    [DataValue("How wide the dark outline around each thing is, as a part of its width. Only hard edges can have one.", Minimum = 0, Maximum = 0.4)]
    public float? Outline { get; init; }

    /// <summary>Gets how many pixels of the art fit into a unit of the world, or null for 16.</summary>
    [DataValue("How many pixels of the art fit into a unit of the world. Only pixel art uses it. Without it, this is 16.", Minimum = 1, Maximum = 256)]
    public float? PixelsPerUnit { get; init; }

    /// <summary>Gets which of the three styles this is.</summary>
    [JsonIgnore]
    public ArtStyleName Name => Edges switch
    {
        StyleEdges.Hard => ArtStyleName.Cartoon,
        StyleEdges.Pixels => ArtStyleName.PixelArt,
        _ => ArtStyleName.Realistic,
    };

    /// <summary>Gives the usual values of a style.</summary>
    /// <param name="name">The style.</param>
    /// <returns>The values.</returns>
    public static ArtStyle Get(ArtStyleName name)
    {
        return name switch
        {
            ArtStyleName.Cartoon => Cartoon,
            ArtStyleName.PixelArt => PixelArt,
            _ => Realistic,
        };
    }
}

/// <summary>What the edges of things look like in an art style.</summary>
[JsonConverter(typeof(DataEnumConverter<StyleEdges>))]
public enum StyleEdges
{
    /// <summary>They fade.</summary>
    Soft,

    /// <summary>They are sharp, and can have an outline.</summary>
    Hard,

    /// <summary>They are made of whole pixels.</summary>
    Pixels,
}
