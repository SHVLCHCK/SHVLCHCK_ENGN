// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a <see cref="FlatThing"/> is. Only a flat view shows them.</summary>
internal enum FlatKind : byte
{
    /// <summary>Water seen from the side, which reads the picture behind it.</summary>
    SideWater,

    /// <summary>Fog, or snow on a ledge.</summary>
    Bank,

    /// <summary>Drops that flow into each other.</summary>
    Slime,

    /// <summary>A sprite that wobbles.</summary>
    Jelly,

    /// <summary>Rain, snow or the drops of a splash.</summary>
    Drops,
}

/// <summary>One command for things that only a flat view has.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Index">Its place in the list of its kind. For drops, it is the first one.</param>
/// <param name="Count">How many drops there are, or 1.</param>
internal readonly record struct FlatThing(FlatKind Kind, int Index, int Count = 1)
{
    /// <summary>How near it is, as the Z of a sprite.</summary>
    public float Depth { get; init; }

    /// <summary>How the drops are drawn.</summary>
    public PaintingLook Look { get; init; }

    /// <summary>How much time went by.</summary>
    public float Seconds { get; init; }

    /// <summary>Whether something of it shines by itself.</summary>
    public bool Shines { get; init; }

    /// <summary>Whether it has a soft light around it.</summary>
    public bool HasHalo { get; init; }
}

/// <summary>A sprite that wobbles, as it was when the game drew it.</summary>
/// <param name="Sprite">The sprite.</param>
/// <param name="Texture">Its texture.</param>
/// <param name="Wobble">Its stretch, its lean and its bend.</param>
/// <param name="Glow">How it shines.</param>
/// <param name="PixelSize">How large a pixel of the art is, or 0 for a smooth sprite.</param>
internal readonly record struct JellyInstance(SpriteInstance Sprite, Texture Texture, Vector3 Wobble, Glow Glow, Vector2 PixelSize);
