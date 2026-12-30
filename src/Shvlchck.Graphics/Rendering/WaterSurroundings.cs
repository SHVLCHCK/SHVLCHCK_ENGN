// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What all waters of a frame need to know.</summary>
internal readonly unsafe struct WaterSurroundings
{
    /// <param name="frame">The frame.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="distances">How far away solid things are.</param>
    public WaterSurroundings(Frame frame, ScreenSize size, SdlGpuTexture* distances)
    {
        Camera = frame.CameraPose;
        Size = size;
        Distances = distances;
        Sky = frame.SkyPose;
        Background = frame.BackgroundColor;
        HasLight = frame.LightPose is not null;
    }

    public CameraPose Camera { get; }

    public ScreenSize Size { get; }

    public SdlGpuTexture* Distances { get; }

    /// <summary>The sky, or null when there is only a color behind everything.</summary>
    public SkyPose? Sky { get; }

    public Color Background { get; }

    public bool HasLight { get; }
}
