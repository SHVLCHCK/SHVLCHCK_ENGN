// 270101_code
// 261231_documentation
using Shvlchck.Traps;
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.TileMaps;

namespace Shvlchck.ActionRoguelite.Tests.Halls;

/// <summary>Fails when something is not true that must be true in each step of the fight in the hall, whatever the player does.</summary>
/// <param name="visit">The visit.</param>
internal sealed class HallWatcher(RoomVisit visit)
{
    private const float SecondsPerStep = 1f / 60f;

    /// <summary>No warning is made shorter than this.</summary>
    private const float ShortestWarning = 0.4f;
    private const float MostSecondsWithoutMove = 6f;

    /// <summary>In tiles: how far beside a warned area the edge of her body may be when she is hit.</summary>
    private const float Beside = 0.12f;

    private readonly Enemy landlord = visit.Enemies.All.ToArray().Single(enemy => enemy.Name == LandlordFight.LandlordName);
    private readonly List<HitArea> warned = [];
    private float secondsOfWarning;
    private float secondsWithoutMove;
    private bool wasWarning;

    /// <summary>The moves that he began.</summary>
    public HashSet<string> Moves { get; } = [];

    /// <summary>How often he hit her.</summary>
    public int Hits { get; private set; }

    /// <summary>Looks at everybody and at everything that happened. Call it after each step.</summary>
    public void Look()
    {
        if (visit.IsFrozen)
        {
            return;
        }

        AssertNobodyIsInAWall();
        AssertEveryPlaceCanBeReached();
        LookAtWarnings();
        Fighter fighter = landlord.Fighter;
        secondsWithoutMove = fighter.Move is null && !fighter.IsBeaten ? secondsWithoutMove + SecondsPerStep : 0f;
        Assert.True(secondsWithoutMove < MostSecondsWithoutMove, $"The Landlord does nothing in stage {fighter.Stage}, at {fighter.Feet}.");
    }

    private void AssertNobodyIsInAWall()
    {
        AssertIsFree("She", visit.Heroine);

        foreach (Enemy enemy in visit.Enemies.All)
        {
            AssertIsFree(enemy.Name, enemy.Fighter);
        }
    }

    private void AssertIsFree(string name, Fighter fighter)
    {
        PushingWalls walls = visit.Hall!.Walls;
        float half = fighter.Body.X / 2f;
        Assert.True(
            fighter.Feet.X - half >= walls.LeftEdge - 0.01f && fighter.Feet.X + half <= walls.RightEdge + 0.01f,
            $"{name} is at {fighter.Feet}, but there is only room from {walls.LeftEdge} to {walls.RightEdge}.");
        Assert.True(
            visit.Map.GetShape((int)MathF.Floor(fighter.Feet.X), (int)MathF.Floor(fighter.Feet.Y)) == TileShape.Empty, $"{name} is in a wall at {fighter.Feet}.");
    }

    /// <summary>Goes from her over all free tiles, and counts whether that is every one that no wall covers.</summary>
    private void AssertEveryPlaceCanBeReached()
    {
        PushingWalls walls = visit.Hall!.Walls;
        int first = (int)MathF.Ceiling(walls.LeftEdge - 0.001f);
        int last = (int)MathF.Floor(walls.RightEdge + 0.001f) - 1;
        bool[,] reached = new bool[visit.Map.Columns, visit.Map.Rows];
        Stack<(int Column, int Row)> open = new([(Math.Clamp((int)visit.Feet.X, first, last), (int)visit.Feet.Y)]);

        while (open.TryPop(out (int Column, int Row) tile))
        {
            if (tile.Column >= first && tile.Column <= last && !reached[tile.Column, tile.Row] && visit.Map.GetShape(tile.Column, tile.Row) == TileShape.Empty)
            {
                reached[tile.Column, tile.Row] = true;
                open.Push((tile.Column - 1, tile.Row));
                open.Push((tile.Column + 1, tile.Row));
                open.Push((tile.Column, tile.Row - 1));
                open.Push((tile.Column, tile.Row + 1));
            }
        }

        for (int column = first; column <= last; column++)
        {
            for (int row = 0; row < visit.Map.Rows; row++)
            {
                Assert.True(
                    reached[column, row] || visit.Map.GetShape(column, row) != TileShape.Empty, $"She cannot get from {visit.Feet} to column {column} and row {row}.");
            }
        }
    }

    private void LookAtWarnings()
    {
        Fighter fighter = landlord.Fighter;

        foreach (FightEvent happened in visit.Fight.Events)
        {
            if (happened.Kind == FightEventKind.MoveBegan && happened.Fighter == fighter)
            {
                Moves.Add(happened.Move!);
                secondsOfWarning = 0f;
                wasWarning = false;
            }
            else if (happened.Kind == FightEventKind.Hit && happened.Fighter == visit.Heroine && happened.Attacker == fighter)
            {
                Hits++;
                AssertWasWarned(happened);
            }
        }

        if (fighter.Part is WarnPart)
        {
            secondsOfWarning = wasWarning ? secondsOfWarning + SecondsPerStep : SecondsPerStep;
            visit.Fight.FindWarnedAreas(fighter, warned);
        }

        wasWarning = fighter.Part is WarnPart;
    }

    private void AssertWasWarned(in FightEvent happened)
    {
        WarnPart shortest = visit.Files.Moves.GetMove(happened.Move!).OfType<WarnPart>().MinBy(warn => warn.Seconds)!;
        float expected = MathF.Min(shortest.Seconds, MathF.Max(shortest.Seconds / landlord.Fighter.Tempo, ShortestWarning));

        // A shot can still fly while he warns again, and it was warned of before it flew.
        if (happened.Thing is null)
        {
            Assert.True(secondsOfWarning >= expected - (1.5f * SecondsPerStep), $"{happened.Move} hurt after {secondsOfWarning} s of warning instead of {expected}.");
            float nearest = warned.Min(area => FindDistance(area, visit.Heroine.Center));
            float most = (MathF.Max(visit.Heroine.Body.X, visit.Heroine.Body.Y) / 2f) + Beside;
            Assert.True(nearest <= most, $"{happened.Move} hit her {nearest} tiles beside its sign, at {visit.Heroine.Center}.");
        }
    }

    /// <summary>How far a place is from an area, or 0 inside of it.</summary>
    private static float FindDistance(in HitArea area, Vector2 place)
    {
        if (area.Shape != HitAreaShape.Strip)
        {
            return MathF.Max(Vector2.Distance(area.Place, place) - area.Tiles, 0f);
        }

        float along = Math.Clamp(Vector2.Dot(place - area.Place, area.Direction), 0f, area.Tiles);
        return MathF.Max(Vector2.Distance(area.Place + (area.Direction * along), place) - (area.TilesWide / 2f), 0f);
    }
}
