// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Grids;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Fights.OnAGrid;

/// <summary>Draws the battle as blocks and lines. It only watches the rules and never changes them.</summary>
internal sealed class GridFightPainter(BlockPainter blocks)
{
    private static readonly Vector2 Body = new(0.7f);

    /// <param name="frame">The frame.</param>
    /// <param name="turns">The battle.</param>
    /// <param name="share">How much of the last command is shown, from 0 to 1.</param>
    public void Draw(Frame frame, BattleTurns turns, float share)
    {
        DrawMap(frame, turns.Battle);

        if (share >= 1f && turns.Chooser.IsTurn)
        {
            DrawChoice(frame, turns);
        }

        foreach (BattleFighter fighter in turns.Battle.Fighters)
        {
            DrawFighter(frame, turns, fighter, share);
        }

        foreach (BattleEvent one in turns.Events)
        {
            if (one.Kind == BattleEventKind.Acted && share < 1f)
            {
                (Vector2 from, Vector2 to) = (GetMiddle(turns.Battle.Fighters[one.Fighter].Area.Place), GetMiddle(turns.Battle.Fighters[one.Target].Area.Place));
                blocks.DrawLine(frame, from, to, blocks.Look.Weapon);
            }
        }
    }

    private void DrawMap(Frame frame, Battle battle)
    {
        TileShape[,] shapes = new TileShape[battle.Columns, battle.Rows];

        for (int column = 0; column < battle.Columns; column++)
        {
            for (int row = 0; row < battle.Rows; row++)
            {
                shapes[column, row] = battle.GetTile(new GridPlace(column, row)).IsClosed == true ? TileShape.Solid : TileShape.Empty;
            }
        }

        blocks.DrawMap(frame, new TileMap(shapes));

        blocks.DrawGridLines(frame, battle.Columns, battle.Rows);
    }

    /// <summary>Where the chosen block can go, whom it can reach, and the tile that is pointed at.</summary>
    private void DrawChoice(Frame frame, BattleTurns turns)
    {
        foreach (BattlePlace place in turns.Chooser.Places)
        {
            DrawTile(frame, place.Place, blocks.Look.Player with { Alpha = 0.3f }, 0.9f);
        }

        foreach (int target in turns.Chooser.Targets)
        {
            DrawTile(frame, turns.Battle.Fighters[target].Area.Place, blocks.Look.Warning, 1f);
        }

        if (turns.Chooser.Fighter is BattleFighter chosen)
        {
            DrawTile(frame, chosen.Area.Place, blocks.Look.Player with { Alpha = 0.6f }, 1f);
        }

        if (turns.Chooser.Tile is GridPlace tile)
        {
            blocks.DrawFrame(frame, new Vector2(tile.Column, tile.Row), Vector2.One, blocks.Look.Mark);
        }
    }

    private void DrawTile(Frame frame, GridPlace tile, Color color, float share)
    {
        blocks.DrawThing(frame, new TileMark("", tile.Column, tile.Row), color, share);
    }

    private void DrawFighter(Frame frame, BattleTurns turns, BattleFighter fighter, float share)
    {
        bool leaves = share < 1f && turns.Events.Any(one => one.Kind == BattleEventKind.WentOut && one.Fighter == fighter.Number);

        if (!fighter.IsHere && !leaves)
        {
            return;
        }

        // Whoever is beaten gets smaller until nothing is left.
        Vector2 size = leaves ? Body * (1f - share) : Body;
        Vector2 feet = FindShownMiddle(turns, fighter, share) - new Vector2(0f, size.Y / 2f);
        bool isHit = share < 0.5f && turns.Events.Any(one => one.Kind == BattleEventKind.LostHealth && one.Fighter == fighter.Number);
        Color color = fighter.Side == BattleSide.Heroes ? blocks.Look.Player : blocks.Look.Enemy;
        blocks.DrawBlock(frame, feet, size, isHit ? blocks.Look.Hit : color, Vector2.Zero);

        if (!leaves)
        {
            // While the player chooses, the line already shows what would be left.
            BattleEffect? effect = turns.Chooser.Forecast?.Effects.FirstOrDefault(one => one.Fighter == fighter.Number);
            blocks.DrawHealth(frame, feet, size, (float)(effect?.HealthAfter ?? fighter.Health) / fighter.Kind.Health);
        }
    }

    /// <summary>The rules move somebody at once. The picture goes along the way.</summary>
    private static Vector2 FindShownMiddle(BattleTurns turns, BattleFighter fighter, float share)
    {
        foreach (BattleEvent one in turns.Events)
        {
            if (one.Fighter != fighter.Number)
            {
                continue;
            }

            if (one.Kind == BattleEventKind.Went && turns.Way.Count > 1)
            {
                float along = share * (turns.Way.Count - 1);
                int tile = Math.Min((int)along, turns.Way.Count - 2);
                return Vector2.Lerp(GetMiddle(turns.Way[tile]), GetMiddle(turns.Way[tile + 1]), along - tile);
            }

            if (one.Kind is BattleEventKind.WasPushed or BattleEventKind.WentBack)
            {
                return Vector2.Lerp(GetMiddle(one.From), GetMiddle(one.To), share);
            }
        }

        return GetMiddle(fighter.Area.Place);
    }

    private static Vector2 GetMiddle(GridPlace tile)
    {
        return new Vector2(tile.Column + 0.5f, tile.Row + 0.5f);
    }
}
