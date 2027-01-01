// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Fights.InA3dRoom;

/// <summary>Draws the fight with blocks in a room. It only watches the rules and never changes them.</summary>
internal sealed class RoomFightPainter(RoomFightFile file, BlocksLook look, ShownRoom room)
{
    private const float ShotLineTiles = 0.7f;

    /// <summary>How exactly a line of lightning finds the wall that stops it, in tiles.</summary>
    private const float WallStep = 0.1f;

    /// <summary>The engine draws the warnings. It only needs to know where a place of the flat rules is in the world.</summary>
    private readonly AttackSigns signs = new(file.Signs, RoomShapes.ToWorld);

    /// <summary>Call it after each step of the fight.</summary>
    public void Step(Fight fight, EnemyGroup enemies, TileMap map)
    {
        signs.Step(fight, enemies.All, map.IsLineFree);
    }

    public void Draw(Frame frame, TileMap map, Fight fight, Fighter player, EnemyGroup enemies, float blend)
    {
        frame.Clear(look.Outside);
        room.Begin(frame, Vector2.Lerp(player.PreviousFeet, player.Feet, blend), blend);
        signs.Draw(frame);

        foreach (Enemy enemy in enemies.All)
        {
            DrawFighter(frame, enemy.Fighter, enemy.Activity == EnemyActivity.Following ? look.Enemy : look.CalmEnemy, blend);
        }

        DrawFighter(frame, player, look.Player, blend);
        DrawStrike(frame, map, player);

        foreach (Enemy enemy in enemies.All)
        {
            DrawStrike(frame, map, enemy.Fighter);
        }

        foreach (Shot shot in fight.Shots)
        {
            bool isFire = shot.Settings.Leaves is not null;
            Vector2 tip = Vector2.Lerp(shot.PreviousPlace, shot.Place, blend);
            DrawLine(frame, tip - (shot.Direction * ShotLineTiles), tip, isFire ? look.Fire : look.Weapon, isFire ? 0.3f : 0.1f);
        }

        foreach (Cloud explosion in fight.Clouds)
        {
            DrawExplosion(frame, explosion);
        }
    }

    private void DrawFighter(Frame frame, Fighter fighter, Color color, float blend)
    {
        // Whoever is beaten gets smaller until nothing is left.
        Vector3 size = new Vector3(fighter.Body.X, file.TilesHigh, fighter.Body.Y) * (1f - fighter.BeatenProgress);

        if (size.X <= 0f)
        {
            return;
        }

        // The box of the rules lies on the ground, and the block stands on its middle.
        Vector2 middle = Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, blend) + new Vector2(0f, fighter.Body.Y / 2f);
        room.DrawSomebody(frame, middle, size, fighter.IsDazed ? look.Hit : color, look.Mark, fighter.Aim);

        if (!fighter.IsBeaten && fighter.Health < fighter.MostHealth)
        {
            float share = (float)fighter.Health / fighter.MostHealth;
            const float Thin = 0.1f;
            Vector2 left = middle - new Vector2(size.X / 2f, 0f);
            room.DrawBox(frame, left + new Vector2(size.X * share / 2f, 0f), new Vector3(size.X * share, Thin, Thin), look.Health, tilesUp: size.Y + 0.25f, glows: true);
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
            DrawLine(frame, area.Place, area.Place + (way * area.Tiles), look.Weapon, 0.12f);
        }
        else
        {
            DrawLine(frame, area.Place, FindEnd(map, area), look.Lightning, 0.15f);
        }
    }

    /// <summary>An explosion is a glowing block that grows, and a lamp for a moment.</summary>
    private void DrawExplosion(Frame frame, Cloud explosion)
    {
        float tiles = explosion.Settings.Tiles * explosion.Growth;
        Color color = look.Fire with { Alpha = explosion.TimeLeft };
        room.DrawBox(frame, explosion.Place, new Vector3(tiles * 2f, 0.3f, tiles * 2f), color, glows: true);
        frame.Draw(new Lamp(tiles * 3f)
        {
            Position = RoomShapes.ToWorld(explosion.Place, 1f),
            Color = look.Fire,
            Strength = 3f * explosion.TimeLeft,
        });
    }

    private void DrawLine(Frame frame, Vector2 from, Vector2 to, Color color, float thickness)
    {
        Vector2 way = to - from;

        if (way != Vector2.Zero)
        {
            Vector3 size = new(way.Length(), thickness, thickness);
            room.DrawBox(frame, (from + to) / 2f, size, color, way, file.ShotTilesUp, glows: true);
        }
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
