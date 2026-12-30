// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Graphics;

namespace Shvlchck.FightViews;

/// <summary>
/// Draws what the rules of a fight see above the picture of any game: the boxes of all fighters, what hits right now, whose touch hurts, what a
/// warning will hit, shots and clouds. It is for the time in which a game is made.
/// </summary>
/// <remarks>
/// Start the game with <c>--show-boxes</c>, and draw this only when <c>GameStart.ShowsBoxes</c> is true. It shows everybody where the last step
/// left them, so a smoothly drawn figure can be a little behind its box.
/// </remarks>
public sealed class FightView
{
    /// <summary>The layer that is used when the game chooses none. It is above everything that games usually draw.</summary>
    public const int UsualLayer = 1000;

    private const float Outline = 0f;
    private const float Filled = 1f;
    private static readonly Color PlayerColor = new(1f, 0.88f, 0.3f);
    private static readonly Color EnemyColor = new(0.72f, 0.36f, 1f);
    private static readonly Color SafeColor = new(0.5f, 0.9f, 1f);
    private static readonly Color HittingColor = new(1f, 0.13f, 0.13f, 0.75f);
    private static readonly Color TouchingColor = new(1f, 0.13f, 0.13f, 0.35f);
    private static readonly Color WarnedColor = new(1f, 0.55f, 0.1f, 0.75f);

    private readonly List<HitArea> areas = [];

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; } = UsualLayer;

    /// <summary>Draws a fight whose tiles are the units of the world, seen from above or from the side.</summary>
    /// <param name="frame">The frame, with the camera of the game.</param>
    /// <param name="fight">The fight.</param>
    public void Draw(Frame frame, Fight fight)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(fight);

        foreach (Fighter fighter in fight.Fighters)
        {
            DrawWarnedAreas(frame, fight, fighter);
            DrawFighter(frame, fighter);
        }

        foreach (Cloud cloud in fight.Clouds)
        {
            // A cloud hurts only when it has grown.
            DrawCircle(frame, cloud.Place, cloud.Settings.Tiles, cloud.Growth < 1f ? WarnedColor : HittingColor, cloud.Growth);
        }

        foreach (Shot shot in fight.Shots)
        {
            DrawCircle(frame, shot.Place, shot.Settings.Size / 2f, HittingColor, Filled);
        }
    }

    private void DrawWarnedAreas(Frame frame, Fight fight, Fighter fighter)
    {
        fight.FindWarnedAreas(fighter, areas);

        foreach (HitArea area in areas)
        {
            DrawArea(frame, area, WarnedColor, fighter.PartProgress);
        }
    }

    private void DrawFighter(Frame frame, Fighter fighter)
    {
        if (fighter.IsBeaten)
        {
            return;
        }

        if (Fight.FindHitArea(fighter) is HitArea area)
        {
            DrawArea(frame, area, HittingColor, Filled);
        }
        else if (fighter.HurtsByTouching)
        {
            DrawPainting(frame, CreateBox(fighter), TouchingColor, Filled);
        }

        bool cannotBeHit = fighter.IsSafe || fighter.IsClosed;
        Color color = cannotBeHit ? SafeColor : fighter.Side == FightSide.Players ? PlayerColor : EnemyColor;
        DrawPainting(frame, CreateBox(fighter), color, Outline);
    }

    private static Painting CreateBox(Fighter fighter)
    {
        return new Painting(PaintingPattern.Strip, fighter.Body) { Position = new Vector3(fighter.Middle, 0f) };
    }

    private void DrawArea(Frame frame, in HitArea area, Color color, float fullness)
    {
        DrawPainting(frame, HitAreaPainting.Create(area), color, fullness);
    }

    private void DrawCircle(Frame frame, Vector2 middle, float radius, Color color, float fullness)
    {
        Painting circle = new(PaintingPattern.Circle, new Vector2(2f * radius)) { Position = new Vector3(middle, 0f) };
        DrawPainting(frame, circle, color, fullness);
    }

    /// <summary>Draws a shape in colors that no light of the game changes.</summary>
    private void DrawPainting(Frame frame, in Painting shape, Color color, float fullness)
    {
        frame.Draw(shape with
        {
            Color = color,
            HotColor = color,
            Heat = 1f,
            LightCover = 1f,
            Detail = fullness,
            Layer = Layer,
        });
    }
}
