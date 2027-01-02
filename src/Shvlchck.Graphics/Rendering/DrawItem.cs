// 270102_code
// 270102_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What a <see cref="DrawItem"/> or a <see cref="DrawBatch"/> draws.</summary>
internal enum DrawKind : byte
{
    Sprite,

    /// <summary>A mesh without see-through parts, which hides what is behind it.</summary>
    SolidMesh,

    /// <summary>A mesh with see-through parts, which is mixed with what is behind it.</summary>
    SeeThroughMesh,

    /// <summary>Something that bends the picture behind it.</summary>
    Bend,

    /// <summary>Something that the graphics card paints with a formula, such as a cloud.</summary>
    Painting,

    /// <summary>The shape of a sprite or a mesh in one color, or the edge around it.</summary>
    Silhouette,

    /// <summary>Something with a mixed pattern, such as a shield or a beam.</summary>
    Pattern,

    /// <summary>A sprite or a mesh in a guise, or a piece of a broken sprite.</summary>
    Guise,

    /// <summary>A sprite or a mesh that only bends the picture behind it.</summary>
    Shimmer,

    /// <summary>The surface of water, which mirrors the world and shows what is below it.</summary>
    Water,

    /// <summary>A mesh of glass, which shows the bent picture behind it.</summary>
    Glass,

    /// <summary>Many copies of a mesh, a meadow or a flag. All of them are solid.</summary>
    Foliage,

    /// <summary>All rain, hail, snow or ash of a frame.</summary>
    Falling,

    /// <summary>Water seen from the side, which reads the picture behind it.</summary>
    SideWater,

    /// <summary>Fog, snow on a ledge, slime, jelly, or drops in a flat view.</summary>
    FlatThing,

    /// <summary>A painted picture that moves a little by itself.</summary>
    LivingPicture,

    /// <summary>A painting with depth.</summary>
    DeepPicture,

    /// <summary>A sprite that is turned in any direction or has sharp edges, in <see cref="DrawList.FreeSprites"/>.</summary>
    FreeSprite,

    /// <summary>Something with a raised edge, in <see cref="DrawList.Reliefs"/>.</summary>
    Relief,
}

/// <summary>One thing that the game asked to draw.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Index">Its place among the sprites, the meshes or the other things of its kind on the frame.</param>
/// <param name="Layer">Its draw layer.</param>
/// <param name="IsLit">Whether it is a sprite or a painting that takes the light of the world. A mesh knows that itself.</param>
/// <param name="IsOnSurface">Whether it is a painting that lies on what is solid there, or a pattern on a ball. The shader finds out what hides it.</param>
internal readonly record struct DrawItem(DrawKind Kind, int Index, int Layer, bool IsLit = false, bool IsOnSurface = false)
{
    /// <summary>
    /// Gets the number of the figure in <see cref="DrawList.FigurePlaces"/> that a sprite is a part of, counted from 1, or 0 when it is a whole thing.
    /// </summary>
    public int FigureNumber { get; init; }

    /// <summary>
    /// Gets the number of the place in <see cref="DrawList.SharedPlaces"/> that it shares with the things it belongs to, counted from 1, or 0 when it has
    /// its own.
    /// </summary>
    public int SharedPlaceNumber { get; init; }

    /// <summary>Gets whether it comes before the other see-through things of its layer.</summary>
    public bool IsBelowOthers { get; init; }
}
