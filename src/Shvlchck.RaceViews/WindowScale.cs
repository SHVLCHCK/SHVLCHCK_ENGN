// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.RaceViews;

/// <summary>The sizes in the data files are for a window of 1280 by 720, and grow and shrink with the real one.</summary>
internal static class WindowScale
{
    private const float DesignWidth = 1280f;
    private const float DesignHeight = 720f;

    /// <summary>How many pixels one unit of the data files has. A narrow window makes everything smaller, so that nothing overlaps.</summary>
    public static float Get(ScreenSize screen)
    {
        return MathF.Min(screen.Width / DesignWidth, screen.Height / DesignHeight);
    }
}
