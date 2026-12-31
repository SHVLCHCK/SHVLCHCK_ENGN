// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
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
        return Room.Load(data, "rooms/first.json", data.Read(RoomLookFile.FileName, RoomLookFile.Format));
    }

    public static GameData OpenGame()
    {
        return GameData.Open(typeof(ActionRogueliteGame).Assembly);
    }

    /// <summary>Begins a visit in which everything is as in the game.</summary>
    public static RoomVisit Begin(int seed = 1)
    {
        using GameData data = OpenGame();
        Room room = Load(data);
        return new RoomVisit(room, FightFiles.Load(data, room), new RandomNumbers(seed), StepsPerSecond);
    }

    /// <summary>Begins a visit in which nobody comes by themselves.</summary>
    public static RoomVisit BeginAlone(int seed = 1, Func<FightFiles, FightFiles>? change = null)
    {
        using GameData data = OpenGame();
        Room room = Load(data);
        FightFiles files = FightFiles.Load(data, room);
        files = files with { Waves = files.Waves with { Waves = [files.Waves.Waves[0] with { Begins = new BeginsAfterSeconds { Seconds = 1000f } }] } };
        return new RoomVisit(room, change?.Invoke(files) ?? files, new RandomNumbers(seed), StepsPerSecond);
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
