// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapViews;

/// <summary>A picture far behind a map that is seen from the side, for data files.</summary>
public sealed record FarPicture
{
    /// <summary>Gets the name of the picture.</summary>
    [DataValue("The picture. It repeats to both sides.", FileExtension = ".png")]
    public required string Picture { get; init; }

    /// <summary>Gets how fast it moves compared to the map.</summary>
    [DataValue("How fast it moves compared to the map. 0 stands still, and 1 moves with it.", Minimum = 0, Maximum = 1)]
    public required float Speed { get; init; }

    /// <summary>Loads all pictures behind a map. Draw them on <see cref="MapLayers.FarPictures"/>.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="pictures">The pictures, from the farthest to the nearest.</param>
    /// <param name="pixelsPerTile">How many of their pixels are on one tile.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when a picture is missing or damaged.</exception>
    public static ScrollingBackground LoadAll(GameData data, IEnumerable<FarPicture> pictures, float pixelsPerTile, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(pictures);
        ArgumentNullException.ThrowIfNull(graphics);

        return new ScrollingBackground(
            [.. pictures.Select(far => new BackgroundLayer(Image.Load(data, far.Picture), far.Speed))], pixelsPerTile, graphics);
    }
}
