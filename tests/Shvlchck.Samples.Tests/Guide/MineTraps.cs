// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.TileMaps;
using Shvlchck.Traps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A mine with everything that the engine has against enemies besides blows: holes, soft walls, a bell, and walls that close in.</summary>
internal sealed class MineTraps
{
    private readonly DugHoles holes;
    private readonly SoftWalls softWalls;
    private readonly PushingWalls pushingWalls;
    private readonly StruckBell bell;

    public MineTraps(TileMap map, int stepsPerSecond)
    {
        float secondsPerStep = 1f / stepsPerSecond;
        DugHoleSettings hole = new() { Begins = "held", TilesInFront = 0.8f, TilesWide = 0.9f, MostAtOnce = 2, MostHeld = 1, Seconds = 8f };
        StruckBellSettings ringing = new() { Begins = "held", NearTiles = 4f, TilesWide = 1f, SecondsBetween = 15f };
        PushingWallSettings pushing = new() { WarnSeconds = 1f, Tiles = 2, TilesPerSecond = 1.5f, StaysSeconds = 3f, TilesPerSecondBack = 3f };

        holes = new DugHoles(hole, map, secondsPerStep);
        softWalls = new SoftWalls(map, mark: "soft", healthOfEach: 3);
        pushingWalls = new PushingWalls(pushing, map, secondsPerStep);
        bell = new StruckBell(map.FindMarks("bell").First().Middle, ringing, secondsPerStep);
    }

    public int BrokenWalls => softWalls.BrokenCount;

    public bool HasBellDazed { get; private set; }

    public bool Dig(Fighter hero)
    {
        return holes.Dig(hero) is not null;
    }

    public void CloseIn()
    {
        pushingWalls.Begin(pushingWalls.Left);
    }

    /// <summary>Call it after <see cref="Fight.BeginStep"/>.</summary>
    public void Step(ReadOnlySpan<Enemy> enemies)
    {
        holes.Step(enemies);
        softWalls.BeginStep();
        bell.Step();
        pushingWalls.Step();
    }

    /// <summary>A blow of the hero reaches walls and the bell too.</summary>
    public void Strike(in HitArea area, int damage, Fighter? boss)
    {
        softWalls.Strike(area, damage);
        bell.Strike(area, boss);
        HasBellDazed |= bell.HasDazed;
    }

    /// <summary>The walls push whoever is in their way. They wait when somebody has no room left.</summary>
    /// <returns>How far the hero has to move to the side.</returns>
    public float Push(Vector2 hero, float halfWidth, bool hasRoom)
    {
        float push = pushingWalls.FindPush(hero.X, halfWidth);
        pushingWalls.Settle(hasRoom);
        return push;
    }
}
