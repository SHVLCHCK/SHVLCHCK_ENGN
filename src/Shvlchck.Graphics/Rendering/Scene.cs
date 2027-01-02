// 270102_code
// 270102_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What belongs together: the things to draw, their order, and what of them is on the graphics card.</summary>
/// <param name="List">The things.</param>
/// <param name="Plan">Their order.</param>
/// <param name="Sprites">The sprites on the graphics card.</param>
/// <param name="Paintings">What draws paintings, or null when there are none.</param>
/// <param name="Silhouettes">What draws the shapes of things in one color, or null when there are none.</param>
/// <param name="Patterns">What draws mixed patterns, or null when there are none.</param>
/// <param name="Guises">What draws things in a guise, or null when there are none.</param>
/// <param name="Water">What draws water, or null when there is none.</param>
/// <param name="Materials">What draws meshes with a material, or null when there are none.</param>
/// <param name="Foliage">What draws copied meshes, grass and flags, or null when there are none.</param>
/// <param name="Weather">What draws rain, snow and what they do to the world, or null when there is no weather and nothing else needs it.</param>
/// <param name="Memory">What shows marks in the ground, trodden grass and opened fog, or null when there is no memory of the ground.</param>
/// <param name="Flat">What draws the things that only a flat view shows, or null when there are none.</param>
/// <param name="LivingPictures">What draws pictures that move a little by themselves, or null when there are none.</param>
/// <param name="DeepPictures">What draws paintings with depth, or null when there are none.</param>
/// <param name="FreeSprites">What draws sprites that are turned in any direction or have sharp edges, or null when there are none.</param>
/// <param name="Reliefs">What draws things with a raised edge, or null when there are none.</param>
internal readonly record struct Scene(
    DrawList List,
    DrawPlan Plan,
    SpriteBuffer Sprites,
    PaintingRenderer? Paintings,
    SilhouetteRenderer? Silhouettes,
    PatternRenderer? Patterns,
    GuiseRenderer? Guises,
    WaterRenderer? Water,
    MaterialRenderer? Materials,
    FoliageRenderer? Foliage,
    WeatherRenderer? Weather,
    GroundMemoryRenderer? Memory,
    FlatRenderer? Flat,
    LivingPictureRenderer? LivingPictures,
    DeepPictureRenderer? DeepPictures,
    FreeSpriteRenderer? FreeSprites,
    ReliefRenderer? Reliefs)
{
    /// <summary>Whether a mesh is ground that shows marks on this frame.</summary>
    public bool ShowsMarks(in MeshInstance mesh)
    {
        return Memory is not null && mesh.IsLit
            && (mesh.Marks == GroundMarks.InGround || (mesh.Marks == GroundMarks.InSnow && Weather is { Cover: > 0f }));
    }
}
