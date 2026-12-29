// 261229_code
// 261229_documentation
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics.Rendering;

/// <summary>
/// Draws the world in a mirror as another painter does. It leaves out water and glass, and what needs the finished picture or the distances of the
/// player's view.
/// </summary>
/// <typeparam name="TPainter">The other painter.</typeparam>
/// <param name="painter">What draws everything else.</param>
internal readonly unsafe struct MirrorPainter<TPainter>(TPainter painter) : IBatchPainter
    where TPainter : struct, IBatchPainter
{
    public BendRenderer? Bends => null;

    public bool ShowsPictureBehind => false;

    public bool ShowsMaterials => painter.ShowsMaterials;

    public LightRenderer? Light => painter.Light;

    public bool IsBright => painter.IsBright;

    public bool ShowsWeather => painter.ShowsWeather;

    public bool HasShadowMap => painter.HasShadowMap;

    public void StartPass(SdlGpuRenderPass* renderPass)
    {
        painter.StartPass(renderPass);
    }

    public SdlGpuPipeline* GetPipeline(in DrawBatch batch, in Scene scene)
    {
        bool isLeftOut = batch.IsOnSurface || batch.Kind is DrawKind.Water or DrawKind.Glass or DrawKind.Bend or DrawKind.Shimmer or DrawKind.Falling
                or DrawKind.SideWater or DrawKind.FlatThing
            || (batch.Kind == DrawKind.Silhouette && scene.List.Silhouettes[batch.First].ShowsOnlyWhatIsHidden);
        return isLeftOut ? null : painter.GetPipeline(batch, scene);
    }
}
