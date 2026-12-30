// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>How warnings and shots look.</summary>
internal sealed record AttackLook
{
    [DataValue("The color of a warning on the ground.")]
    public required Color Warning { get; init; }

    [DataValue("The color of the edge up to which a warning is full.")]
    public required Color WarningEdge { get; init; }

    [DataValue("How many pixels of the pictures are on one tile. Warnings and shots get pixels of the same size.", Minimum = 1, Maximum = 256)]
    public required float PixelsPerTile { get; init; }

    [DataValue("How each shot of the moves looks, by its name.")]
    public required IReadOnlyDictionary<string, ShotLook> Shots { get; init; }
}

/// <summary>How one kind of shot looks: a ball above its shadow.</summary>
internal sealed record ShotLook
{
    [DataValue("The color of its edge.")]
    public required Color Edge { get; init; }

    [DataValue("The color of its middle.")]
    public required Color Middle { get; init; }

    [DataValue("How far above the ground it flies, in tiles.", Minimum = 0, Maximum = 5)]
    public required float TilesUp { get; init; }
}

/// <summary>
/// Draws the warnings on the ground and the shots of a fight. A warning is painted with the pattern of the effects for warnings, but with the
/// exact size of the attack, which an effect cannot have when a strip ends at a wall.
/// </summary>
internal sealed class AttackPicture
{
    private const float MiddleShare = 0.68f;
    private const float ShadowHeightShare = 0.55f;
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.33f);

    private readonly AttackLook look;
    private readonly PaintingLook pixels;
    private readonly List<HitArea> areas = [];

    public AttackPicture(AttackLook look)
    {
        this.look = look;
        pixels = new PaintingLook(HasHardEdges: true, PixelSize: 1f / look.PixelsPerTile);
    }

    public void Draw(Frame frame, Fight fight, float blend)
    {
        foreach (Fighter fighter in fight.Fighters)
        {
            fight.FindWarnedAreas(fighter, areas);

            foreach (HitArea area in areas)
            {
                frame.Draw(HitAreaPainting.Create(area) with
                {
                    Color = look.Warning,
                    HotColor = look.WarningEdge,
                    Heat = 1f,
                    LightCover = 1f,
                    Detail = fighter.PartProgress,
                    Look = pixels,
                    Layer = DrawLayer.Warnings,
                });
            }
        }

        foreach (Shot shot in fight.Shots)
        {
            DrawShot(frame, shot, Vector2.Lerp(shot.PreviousPlace, shot.Place, blend));
        }
    }

    private void DrawShot(Frame frame, Shot shot, Vector2 place)
    {
        ShotLook shotLook = look.Shots[shot.Name];
        float size = shot.Settings.Size;
        Vector2 middle = place + new Vector2(0f, shotLook.TilesUp);
        DrawBall(frame, place, new Vector2(size, size * ShadowHeightShare), ShadowColor, DrawLayer.Shadows);
        DrawBall(frame, middle, new Vector2(size), shotLook.Edge, DrawLayer.Flying);
        DrawBall(frame, middle, new Vector2(size * MiddleShare), shotLook.Middle, DrawLayer.Flying);
    }

    private void DrawBall(Frame frame, Vector2 middle, Vector2 size, Color color, int layer)
    {
        frame.Draw(new Painting(PaintingPattern.Circle, size)
        {
            Position = new Vector3(middle, 0f),
            Color = color,
            HotColor = color,
            Heat = 1f,
            LightCover = 1f,
            Detail = 1f,
            Look = pixels,
            Layer = layer,
        });
    }
}
