// 261230_code
// 261230_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What the shaders need to know about the figure that a sprite is a part of. A sprite that is a whole thing has only zeros.</summary>
/// <remarks>Numbers of half the usual size are exact enough here, and keep the sprites of games without such figures small.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct PartOfFigure
{
    /// <summary>How far it is from the middle of the sprite to where the figure stands, along the X of the world.</summary>
    public Half ToFigureX;

    /// <summary>The same along the Z of the world.</summary>
    public Half ToFigureZ;

    /// <summary>Half of how wide the whole figure is.</summary>
    public Half HalfWidth;

    /// <summary>How much higher the picture becomes after it was turned, as a part of its height. 0 changes nothing.</summary>
    public Half ExtraHeight;

    /// <summary>Whether the sprite is a part of something. A figure always has a width.</summary>
    public readonly bool IsPart => HalfWidth > Half.Zero;

    /// <summary>How many times as high the picture becomes after it was turned.</summary>
    public readonly float Stretch => 1f + (float)ExtraHeight;

    public static PartOfFigure From(in SpriteFigure figure, Vector3 middleOfSprite)
    {
        Vector3 toFigure = figure.StandsAt - middleOfSprite;

        return new PartOfFigure
        {
            ToFigureX = (Half)toFigure.X,
            ToFigureZ = (Half)toFigure.Z,
            HalfWidth = (Half)MathF.Max(figure.Width / 2f, 0.001f),
            ExtraHeight = (Half)(figure.Stretch - 1f),
        };
    }
}
