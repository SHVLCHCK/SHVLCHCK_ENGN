// 261226_code
// 261226_documentation
using Shvlchck.Core;
using System.Numerics;

namespace Shvlchck.Games.DeepSett.Talking;

/// <summary>Where the picture that sizes in a data file are for is on a real screen: as large as possible, and in the middle.</summary>
/// <param name="Scale">How many pixels one unit of those sizes has.</param>
/// <param name="Origin">The top left corner of the picture, in pixels.</param>
internal readonly record struct DesignFit(float Scale, Vector2 Origin)
{
    public static DesignFit Create(float designWidth, float designHeight, ScreenSize screen)
    {
        Vector2 design = new(designWidth, designHeight);
        Vector2 pixels = new(screen.Width, screen.Height);
        float scale = MathF.Min(pixels.X / design.X, pixels.Y / design.Y);
        return new DesignFit(scale, (pixels - (design * scale)) / 2f);
    }

    public Vector2 ToScreen(Vector2 place)
    {
        return Origin + (place * Scale);
    }
}
