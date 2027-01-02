// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>What covers what in a painted place. The layers of the picture come first, then the people, and then what is in front of them.</summary>
internal static class PlaceLayers
{
    public const int People = 100;
    public const int Air = 110;
    public const int Pieces = 120;

    /// <summary>After each layer of a picture there is room for its things and for the air before it.</summary>
    private const int PerLayer = 3;
    private const int InFront = 130;

    /// <summary>Finds the <see cref="Sprite.Layer"/> of a layer of a picture.</summary>
    public static int FindPicture(PaintedPicture picture, int index)
    {
        return (picture.Layers[index].IsInFront == true ? InFront : 0) + (index * PerLayer);
    }

    /// <summary>Finds that of the things on a layer.</summary>
    public static int FindThing(PaintedPicture picture, int index)
    {
        return FindPicture(picture, index) + 1;
    }

    /// <summary>Finds that of the air right before a layer, or in front of the people.</summary>
    public static int FindAir(PaintedPicture picture, int? index)
    {
        return index is int layer ? FindPicture(picture, layer) + 2 : Air;
    }

    /// <summary>Finds where the middle of the lower edge of a layer is in the world. What moves along with the view seems to be far away.</summary>
    /// <param name="layer">The layer.</param>
    /// <param name="view">The middle of the lower edge of the view.</param>
    public static Vector2 FindOrigin(PaintedLayer layer, Vector2 view)
    {
        return view * (1f - layer.Speed);
    }
}
