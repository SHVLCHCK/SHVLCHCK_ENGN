// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What all places that bend the picture of a frame need to know.</summary>
/// <param name="camera">The camera.</param>
/// <param name="size">The size of the picture.</param>
/// <param name="distances">How far away solid things are, or any picture when nobody knows that.</param>
/// <param name="hasDistances">Whether the distances are known.</param>
internal readonly unsafe struct BendSurroundings(in CameraPose camera, ScreenSize size, SdlGpuTexture* distances, bool hasDistances)
{
    public CameraPose Camera { get; } = camera;

    public ScreenSize Size { get; } = size;

    public SdlGpuTexture* Distances { get; } = distances;

    public bool HasDistances { get; } = hasDistances;
}
