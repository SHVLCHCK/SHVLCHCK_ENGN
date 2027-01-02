// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Placeholders;

/// <summary>
/// Draws a fight as blocks and lines, seen from above or from the side. It only watches the rules and never changes them.
/// </summary>
public sealed class FightPainter(BlockPainter blocks, float shotLineTiles, bool showsBoxes = false)
{
    /// <summary>How exactly a line of lightning finds the wall that stops it, in tiles.</summary>
    private const float WallStep = 0.1f;

    private readonly FightView? boxes = showsBoxes ? new FightView() : null;
    private readonly List<HitArea> warnedAreas = [];

    /// <summary>
    /// Gets what draws those who have a real picture already, or null while everybody is a block. It gets the frame, the fighter and how far
    /// the picture is between two steps, and says whether it drew the fighter. Everybody else stays a block.
    /// </summary>
    public Func<Frame, Fighter, float, bool>? DrawPicture { get; init; }

    /// <param name="frame">The frame.</param>
    /// <param name="map">The map.</param>
    /// <param name="fight">The fight.</param>
    /// <param name="player">Who the player is in it.</param>
    /// <param name="enemies">Everybody else.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, TileMap map, Fight fight, Fighter player, EnemyGroup enemies, float blend)
    {
        blocks.DrawMap(frame, map);

        foreach (Enemy enemy in enemies.All)
        {
            DrawWarning(frame, fight, enemy.Fighter);
            Color color = enemy.Activity == EnemyActivity.Following ? blocks.Look.Enemy : blocks.Look.CalmEnemy;
            DrawFighter(frame, enemy.Fighter, color, blend);
        }

        DrawFighter(frame, player, blocks.Look.Player, blend);

        foreach (Fighter fighter in fight.Fighters)
        {
            DrawStrike(frame, map, fighter);
        }

        foreach (Shot shot in fight.Shots)
        {
            DrawShot(frame, shot, blend);
        }

        foreach (Cloud explosion in fight.Clouds)
        {
            DrawExplosion(frame, explosion);
        }

        boxes?.Draw(frame, fight);
    }

    private void DrawFighter(Frame frame, Fighter fighter, Color color, float blend)
    {
        bool hasPicture = DrawPicture?.Invoke(frame, fighter, blend) == true;
        Vector2 feet = Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, blend);

        // Whoever is beaten gets smaller until nothing is left.
        Vector2 size = fighter.Body * (1f - fighter.BeatenProgress);

        if (!hasPicture)
        {
            blocks.DrawBlock(frame, feet, size, fighter.IsDazed ? blocks.Look.Hit : color, fighter.Aim);
        }

        if (!fighter.IsBeaten && fighter.Health < fighter.MostHealth)
        {
            blocks.DrawHealth(frame, feet, size, (float)fighter.Health / fighter.MostHealth);
        }
    }

    /// <summary>Shows the area that an attack is going to hit. It fills until the attack begins.</summary>
    private void DrawWarning(Frame frame, Fight fight, Fighter fighter)
    {
        // The list is empty when the fighter does not warn.
        fight.FindWarnedAreas(fighter, warnedAreas);

        foreach (HitArea area in warnedAreas)
        {
            Color color = blocks.Look.Warning;
            frame.Draw(HitAreaPainting.Create(area) with
            {
                Color = color,
                HotColor = color,
                Heat = 1f,
                Detail = fighter.PartProgress,
                Layer = BlockPainter.GroundLayer,
            });
        }
    }

    /// <summary>A sword is a line that sweeps through its slice. Lightning is a line that is there at once.</summary>
    private void DrawStrike(Frame frame, TileMap map, Fighter fighter)
    {
        if (Fight.FindHitArea(fighter) is not HitArea area)
        {
            return;
        }

        if (area.Shape == HitAreaShape.Slice)
        {
            float turn = float.DegreesToRadians(area.Degrees) * (0.5f - fighter.PartProgress);
            Vector2 way = Vector2.Transform(area.Direction, Matrix3x2.CreateRotation(turn));
            blocks.DrawLine(frame, area.Place, area.Place + (way * area.Tiles), blocks.Look.Weapon);
        }
        else
        {
            blocks.DrawLine(frame, area.Place, FindEnd(map, area), blocks.Look.Lightning);
        }
    }

    /// <summary>An arrow and a fireball are lines behind the place where the shot is.</summary>
    private void DrawShot(Frame frame, Shot shot, float blend)
    {
        Vector2 tip = Vector2.Lerp(shot.PreviousPlace, shot.Place, blend);
        bool isFire = shot.Settings.Leaves is not null;
        blocks.DrawLine(
            frame, tip - (shot.Direction * shotLineTiles), tip, isFire ? blocks.Look.Fire : blocks.Look.Weapon, isFire ? 2f : 1f);
    }

    private void DrawExplosion(Frame frame, Cloud explosion)
    {
        Color color = blocks.Look.Fire with { Alpha = explosion.TimeLeft };
        frame.Draw(new Painting(PaintingPattern.Circle, new Vector2(2f * explosion.Settings.Tiles * explosion.Growth))
        {
            Position = new Vector3(explosion.Place, 0f),
            Color = color,
            HotColor = color,
            Heat = 1f,
            Detail = 1f,
            Layer = BlockPainter.LineLayer,
        });
    }

    /// <summary>Lightning ends at the first wall, like the strike in the rules.</summary>
    private static Vector2 FindEnd(TileMap map, HitArea area)
    {
        float tiles = 0f;

        while (tiles < area.Tiles && map.IsLineFree(area.Place, area.Place + (area.Direction * (tiles + WallStep))))
        {
            tiles += WallStep;
        }

        return area.Place + (area.Direction * tiles);
    }
}
