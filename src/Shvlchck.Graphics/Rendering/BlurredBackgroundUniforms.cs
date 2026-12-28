// 261228_code
// 261228_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How strong the background blur is, for BackgroundBlur.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct BlurredBackgroundUniforms
{
    /// <summary>How far the strongest blur spreads a point, as a part of the height of the picture. So it looks the same on every screen.</summary>
    private const float MostRadiusForHeight = 0.03f;

    public float SharpUntil;
    public float MostRadius;
    public float RadiusShare;
    public float IsLinear;

    /// <param name="blur">The blur.</param>
    /// <param name="pictureHeight">The height of the picture in pixels.</param>
    /// <param name="isBright">Whether the world is on the linear scale already.</param>
    public static BlurredBackgroundUniforms From(in BackgroundBlurPose blur, int pictureHeight, bool isBright)
    {
        return new BlurredBackgroundUniforms
        {
            SharpUntil = blur.SharpUntil,
            MostRadius = blur.Strength * MostRadiusForHeight * pictureHeight,
            RadiusShare = 1f,
            IsLinear = isBright ? 1f : 0f,
        };
    }
}
