// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Enemies;

/// <summary>Leads enemies home, each to a place of its own.</summary>
/// <remarks>
/// To find a way around walls, the whole map has to be counted for each home. So only those get a way finder who cannot go straight, only a
/// few in each step, and others use it again later.
/// </remarks>
/// <param name="map">The map, or null on open ground.</param>
/// <param name="waysToGoal">The way finders to the hero, one for each size of box.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
internal sealed class WaysHome(TileMap? map, Dictionary<BoxSize, WayFinder> waysToGoal, int stepsPerSecond)
{
    /// <summary>Near enough to its home, in tiles. Somebody else can stand exactly there.</summary>
    private const float TilesOfHome = 0.4f;

    /// <summary>So near to its home it may also stay where it is when others are in the way.</summary>
    private const float TilesNearHome = 3f;
    private const float SecondsOfTrying = 1.5f;
    private const float SecondsBetweenLooks = 0.1f;
    private const int MostSearchesInStep = 2;

    private readonly Dictionary<BoxSize, Stack<WayFinder>> unused = [];
    private readonly int stepsBetweenLooks = Math.Max((int)MathF.Round(SecondsBetweenLooks * stepsPerSecond), 1);
    private int searchesLeft;
    private int stepCount;

    public void BeginStep()
    {
        searchesLeft = MostSearchesInStep;
        stepCount++;
    }

    public bool IsStraightWayFree(Enemy enemy, Vector2 feet)
    {
        if (map is null)
        {
            return true;
        }

        if (!enemy.FindsWays)
        {
            Vector2 toMiddle = enemy.Fighter.Middle - enemy.Fighter.Feet;
            return map.IsLineFree(enemy.Fighter.Middle, feet + toMiddle);
        }

        return waysToGoal[enemy.Settings.Box].IsStraightWayFree(enemy.Fighter.Feet, feet);
    }

    /// <param name="enemy">Who wants to dash.</param>
    /// <param name="goal">To whom.</param>
    public bool IsWayToGoalFree(Enemy enemy, Fighter goal)
    {
        return map is null || IsStraightWayFree(enemy, enemy.FindsWays ? waysToGoal[enemy.Settings.Box].GoalFeet : goal.Feet);
    }

    public bool HasArrived(Enemy enemy)
    {
        Vector2 way = enemy.Home - enemy.Fighter.Feet;

        if (Lengths.IsWithin(way, TilesOfHome))
        {
            return true;
        }

        // Somebody who shares a home with others would never get there.
        enemy.StepsOfStanding = Lengths.IsWithin(enemy.Velocity, enemy.TilesPerSecond / 4f) ? enemy.StepsOfStanding + 1 : 0;
        return enemy.StepsOfStanding >= SecondsOfTrying * stepsPerSecond && Lengths.IsWithin(way, TilesNearHome);
    }

    /// <summary>Gives the direction to the next place on the way home, or zero while it has to wait for its turn.</summary>
    public Vector2 FindDirection(Enemy enemy)
    {
        Vector2 feet = enemy.Fighter.Feet;
        bool isThere = enemy.NextFeet is Vector2 next && Lengths.IsWithin(next - feet, enemy.TilesPerSecond / stepsPerSecond);

        if (enemy.NextFeet is null || isThere || (stepCount + enemy.Fighter.Number) % stepsBetweenLooks == 0)
        {
            enemy.NextFeet = FindNextFeet(enemy);
        }

        return enemy.NextFeet is Vector2 place ? Lengths.GetDirection(place - feet) : Vector2.Zero;
    }

    /// <summary>Lets others use the way finder of somebody who needs it no longer.</summary>
    public void GiveBack(Enemy enemy)
    {
        enemy.StepsOfStanding = 0;
        enemy.NextFeet = null;

        if (enemy.WayHome is WayFinder way)
        {
            GetUnused(enemy.Settings.Box).Push(way);
            enemy.WayHome = null;
        }
    }

    private Vector2? FindNextFeet(Enemy enemy)
    {
        // One that is wider than a tile only knows the straight way.
        if (!enemy.FindsWays || IsStraightWayFree(enemy, enemy.Home))
        {
            return enemy.Home;
        }

        if (enemy.WayHome is null)
        {
            if (searchesLeft == 0)
            {
                return null;
            }

            searchesLeft--;
            Stack<WayFinder> ready = GetUnused(enemy.Settings.Box);
            enemy.WayHome = ready.Count > 0 ? ready.Pop() : new WayFinder(map!, enemy.Settings.Box);

            // The map can have changed since somebody else used it.
            enemy.WayHome.SetGoal(enemy.Home + new Vector2(0f, enemy.Settings.Box.TilesHigh / 2f));
            enemy.WayHome.UpdateAfterMapChange();
        }

        return enemy.WayHome.FindNextFeet(enemy.Fighter.Feet);
    }

    private Stack<WayFinder> GetUnused(BoxSize box)
    {
        if (!unused.TryGetValue(box, out Stack<WayFinder>? ready))
        {
            ready = [];
            unused.Add(box, ready);
        }

        return ready;
    }
}
