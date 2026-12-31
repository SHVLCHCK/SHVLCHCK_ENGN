// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.MapViews;

namespace Shvlchck.FightViews;

/// <summary>
/// Draws the warnings on the ground, the shots and the clouds of a fight. A warning is painted with the pattern of the effects for warnings, but with the
/// exact size of the attack, which an effect cannot have when a strip ends at a wall.
/// </summary>
/// <remarks>It is for fights that are seen from above and from the side. The layers are those of <see cref="MapLayers"/>.</remarks>
public sealed class AttackPicture
{
    private const float MiddleShare = 0.68f;
    private const float ShadowHeightShare = 0.55f;
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.33f);

    private readonly AttackLook look;
    private readonly string lookFile;
    private readonly PaintingLook pixels;
    private readonly List<HitArea> areas = [];

    /// <summary>Prepares the pictures.</summary>
    /// <param name="look">How everything looks.</param>
    /// <param name="lookFile">The file with the look, for the message when a shot or a cloud is missing in it.</param>
    public AttackPicture(AttackLook look, string lookFile)
    {
        ArgumentNullException.ThrowIfNull(look);

        this.look = look;
        this.lookFile = lookFile;
        pixels = new PaintingLook(HasHardEdges: true, PixelSize: 1f / look.PixelsPerTile);
    }

    /// <summary>Draws everything that warns, flies or lies in the air.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="fight">The fight.</param>
    /// <param name="blend">How far the picture is between the last two steps, which is <see cref="Frame.Blend"/>.</param>
    /// <exception cref="ShvlchckException">Thrown when the look has no entry for a shot or a cloud.</exception>
    public void Draw(Frame frame, Fight fight, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(fight);

        foreach (Fighter fighter in fight.Fighters)
        {
            fight.FindWarnedAreas(fighter, areas);

            for (int index = 0; index < areas.Count; index++)
            {
                HitArea area = areas[index];

                if (area.IsWayOfJump)
                {
                    DrawDot(frame, area, isReached: index < fighter.PartProgress * areas.Count);
                    continue;
                }

                frame.Draw(HitAreaPainting.Create(area) with
                {
                    Color = look.Warning,
                    HotColor = look.WarningEdge,
                    Heat = 1f,
                    LightCover = 1f,
                    Detail = fighter.PartProgress,
                    Look = pixels,
                    Layer = MapLayers.Warnings,
                });
            }
        }

        foreach (Cloud cloud in fight.Clouds)
        {
            DrawCloud(frame, cloud);
        }

        foreach (Shot shot in fight.Shots)
        {
            DrawShot(frame, shot, Vector2.Lerp(shot.PreviousPlace, shot.Place, blend));
        }
    }

    /// <summary>The way through the air is only a row of dots, one after the other. Whole areas would cover each other and all of the picture.</summary>
    private void DrawDot(Frame frame, in HitArea piece, bool isReached)
    {
        const float DotTiles = 0.28f;
        Vector2 middle = piece.Place + (piece.Direction * (piece.Tiles / 2f));
        DrawBall(frame, middle, new Vector2(DotTiles), look.Warning, MapLayers.Warnings);
        DrawBall(frame, middle, new Vector2(DotTiles * MiddleShare), isReached ? look.Warning : look.WarningEdge, MapLayers.Warnings);
    }

    /// <summary>The edge shows where it hurts. While it grows, it is only an edge, because it hurts nobody yet.</summary>
    private void DrawCloud(Frame frame, Cloud cloud)
    {
        CloudLook cloudLook = FightViewErrorCodes.FindLook(look.Clouds, cloud.Name, lookFile, "the cloud");
        frame.Draw(new Painting(PaintingPattern.Circle, new Vector2(2f * cloud.Settings.Tiles))
        {
            Position = new Vector3(cloud.Place, 0f),
            Color = cloudLook.Middle,
            HotColor = cloudLook.Edge,
            Heat = 1f,
            LightCover = 1f,
            Detail = cloud.Growth,
            Look = pixels,
            Layer = MapLayers.Flying,
        });
    }

    private void DrawShot(Frame frame, Shot shot, Vector2 place)
    {
        ShotLook shotLook = FightViewErrorCodes.FindLook(look.Shots, shot.Name, lookFile, "the shot");
        float size = shot.Settings.Size;
        Vector2 middle = place + new Vector2(0f, shotLook.TilesUp);
        DrawBall(frame, place, new Vector2(size, size * ShadowHeightShare), ShadowColor, MapLayers.Shadows);
        DrawBall(frame, middle, new Vector2(size), shotLook.Edge, MapLayers.Flying);
        DrawBall(frame, middle, new Vector2(size * MiddleShare), shotLook.Middle, MapLayers.Flying);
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
