// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

/// <summary>Visits of the real room with its real data, without a picture.</summary>
internal static class TestRoom
{
    public const int StepsPerSecond = 60;

    /// <summary>A place with much room around it, away from walls, the pit and the pillar.</summary>
    public static Vector2 OpenPlace { get; } = new(7.5f, 4.5f);

    public static Room Load(GameData data)
    {
        return Room.Load(data, "first", data.Read(RoomLookFile.FileName, RoomLookFile.Format));
    }

    /// <summary>Reads all rooms with their waves, and what makes the plans.</summary>
    public static Tunnels LoadTunnels(GameData data)
    {
        return Tunnels.Load(data, data.Read(RoomLookFile.FileName, RoomLookFile.Format), FightFiles.Load(data).Enemies);
    }

    public static GameData OpenGame()
    {
        return GameData.Open(typeof(ActionRogueliteGame).Assembly);
    }

    /// <summary>Begins a visit in which everything is as in the game, on the deepest level.</summary>
    public static RoomVisit Begin(int seed = 1)
    {
        using GameData data = OpenGame();
        Room room = Load(data);
        FightFiles files = FightFiles.Load(data);
        return new RoomVisit(room, LoadWaves(data, room, files), files, new RandomNumbers(seed), StepsPerSecond, WithEverything(files));
    }

    /// <summary>Begins a visit of any room.</summary>
    public static RoomVisit BeginIn(Tunnels tunnels, FightFiles files, Room room, int level = 0, int seed = 1, VisitBeginning beginning = default)
    {
        VisitBeginning equipped = beginning.Belongings is null ? beginning with { Belongings = WithEverything(files).Belongings } : beginning;
        return new RoomVisit(room, tunnels.GetWaves(room, level), files, new RandomNumbers(seed), StepsPerSecond, equipped);
    }

    /// <summary>Begins a visit in which nobody comes by themselves.</summary>
    public static RoomVisit BeginAlone(int seed = 1, Func<FightFiles, FightFiles>? change = null, int? health = null)
    {
        using GameData data = OpenGame();
        Room room = Load(data);
        FightFiles files = FightFiles.Load(data);
        WavesFile waves = LoadWaves(data, room, files);
        waves = waves with { Waves = [waves.Waves[0] with { Begins = new BeginsAfterSeconds { Seconds = 1000f } }] };
        return new RoomVisit(
            room, waves, change?.Invoke(files) ?? files, new RandomNumbers(seed), StepsPerSecond, WithEverything(files) with { Health = health });
    }

    /// <summary>A visit with every tool and jar, as a new game gave them before there was a village.</summary>
    public static VisitBeginning WithEverything(FightFiles files)
    {
        return new VisitBeginning(Ways: 0, Belongings: new Belongings(files.Carrying, files.Carrying.ListEverything()));
    }

    private static WavesFile LoadWaves(GameData data, Room room, FightFiles files)
    {
        return WavesFile.Load(data, room.File.Waves![^1], files.Enemies, room.CreateMap());
    }

    /// <summary>Lets her walk to a place, which has to be free.</summary>
    public static void WalkTo(this RoomVisit visit, Vector2 place)
    {
        AutomaticPlayer player = new();

        for (int step = 0; Vector2.Distance(visit.Feet, place) > 0.06f; step++)
        {
            Xunit.Assert.True(step < 600, $"She does not get to {place} from {visit.Feet}.");
            Vector2 way = place - visit.Feet;
            visit.Step(new RoomWish(way.Length() > 0.8f ? player.FindWay(visit, place) : way * 2f));
        }

        visit.Wait(10);
    }

    /// <summary>Lets the player do nothing for some steps.</summary>
    public static void Wait(this RoomVisit visit, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            visit.Step(default);
        }
    }

    /// <summary>Lets the player do nothing until something is so.</summary>
    /// <returns>After how many steps it was.</returns>
    public static int WaitUntil(this RoomVisit visit, Func<bool> isSo, int mostSteps = 600)
    {
        for (int step = 0; step < mostSteps; step++)
        {
            if (isSo())
            {
                return step;
            }

            visit.Step(default);
        }

        throw new TimeoutException($"It was not so after {mostSteps} steps.");
    }

    /// <summary>Counts what happened in the last step.</summary>
    public static int Count(this Fight fight, FightEventKind kind, Fighter? fighter = null)
    {
        int count = 0;

        foreach (FightEvent happened in fight.Events)
        {
            count += happened.Kind == kind && (fighter is null || happened.Fighter == fighter) ? 1 : 0;
        }

        return count;
    }
}
