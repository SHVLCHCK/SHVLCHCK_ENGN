// 261230_code
// 261230_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Where a video is in the window, for Video.frag.hlsl. The fields are in the same order there.</summary>
/// <param name="WindowSize">How large the window is, where the video in it is 1 by 1.</param>
/// <param name="Unused">The graphics card wants each group of four numbers to be complete.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct VideoUniforms(Vector2 WindowSize, Vector2 Unused = default)
{
    /// <summary>Makes the video as large as it can be with all of it in the window. The rest stays black.</summary>
    public static VideoUniforms Fit(ScreenSize video, ScreenSize window)
    {
        float across = (float)window.Width / video.Width;
        float down = (float)window.Height / video.Height;
        float scale = Math.Min(across, down);
        return new VideoUniforms(new Vector2(across / scale, down / scale));
    }
}
