// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>Nights with the real data, without a picture.</summary>
internal static class TestNight
{
    /// <summary>With so many hearts, nobody is beaten. Tests of the ways do not have to be good at fighting.</summary>
    public const int ManyHearts = 1000;

    public static NightRun Create(PlayerFiles? playerFiles = null, int seed = 1, int? health = null, bool isNewGame = false)
    {
        using GameData data = TestRoom.OpenGame();
        return Create(data, playerFiles, seed, health, isNewGame);
    }

    public static NightRun Create(GameData data, PlayerFiles? playerFiles = null, int seed = 1, int? health = null, bool isNewGame = false)
    {
        FightFiles fight = FightFiles.Load(data);

        if (health is int hearts)
        {
            fight = fight with { Fight = fight.Fight with { Heroine = fight.Fight.Heroine with { Health = hearts } } };
        }

        NightSave save = new(playerFiles ?? PlayerFiles.InMemory(), TextWriter.Null);

        // Most tests are about the tunnels, and want every tool and jar, as after most of the village is built.
        if (!isNewGame && save.Read(fight) is null && save.ReadThings(fight.Carrying) is null)
        {
            save.WriteVillage(save.ReadVillage(), fight.Carrying.ListEverything());
        }

        return new NightRun(TestRoom.LoadTunnels(data), fight, save, new RandomNumbers(seed), TestRoom.StepsPerSecond);
    }

    /// <summary>Plays until something is so.</summary>
    public static void PlayUntil(this NightRun run, NightPlayer player, Func<bool> isSo, int mostMinutes = 5)
    {
        for (int step = 0; step < mostMinutes * 60 * TestRoom.StepsPerSecond; step++)
        {
            if (isSo())
            {
                return;
            }

            run.Step(player.Decide(run));
        }

        throw new TimeoutException($"It was not so after {mostMinutes} minutes in night {run.Night.Number}, in {run.Visit.Room.FileName} at {run.Visit.Feet}.");
    }

    /// <summary>Wins the fight in this room, however long it takes, and takes the first card.</summary>
    public static void PlayToQuiet(this NightRun run)
    {
        run.PlayUntil(new NightPlayer(1), () =>
        {
            run.Visit.Heroine.Heal(run.MostHealth);
            return run.CanOpenBag;
        });
    }

    /// <summary>Plays on into the next room.</summary>
    public static void PlayIntoNextRoom(this NightRun run, NightPlayer player)
    {
        RoomVisit visit = run.Visit;
        run.PlayUntil(player, () => run.Visit != visit && run.Cover == 0f);
    }
}
