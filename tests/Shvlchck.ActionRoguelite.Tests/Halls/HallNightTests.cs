// 261231_code
// 261231_documentation
using System.Collections.Concurrent;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.ActionRoguelite.Tests.Village;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Village;

namespace Shvlchck.ActionRoguelite.Tests.Halls;

/// <summary>Whole nights down to the Landlord, with an empty village and with a finished one.</summary>
public sealed class HallNightTests(ITestOutputHelper output)
{
    private const int Nights = 30;
    private const int MostMinutes = 40;

    /// <summary>
    /// The player is slower in the hall, like a person who does not know him well. He shall be neither sure nor hopeless, so both ends are checked, with
    /// much room for chance. In 60 nights each, the player beat him in 80 of 100 visits with an empty village, and in 90 of 100 with a finished one.
    /// </summary>
    [Theory]
    [InlineData(false, 0.55f)]
    [InlineData(true, 0.65f)]
    public void HeIsNeitherSureNorHopeless(bool isVillageFinished, float leastShare)
    {
        ConcurrentBag<bool> ends = [];

        Parallel.For(1, Nights + 1, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount / 2, 1) }, number =>
        {
            NightRun run = TestNight.Create(isVillageFinished ? SaveFinishedVillage() : null, seed: number, isNewGame: true);
            run.BeginNew();
            NightPlayer player = new(number, usesEverything: true, hesitatesInHall: true);

            for (int step = 0; step < MostMinutes * 3600 && !run.IsOver; step++)
            {
                run.Step(player.Decide(run));
            }

            Assert.True(run.IsOver, $"Night {run.Night.Number} did not end.");

            if (run.Visit.Hall is not null)
            {
                ends.Add(!run.WasBeaten);
            }
        });

        int won = ends.Count(end => end);
        output.WriteLine($"Finished village: {isVillageFinished}. She came to the hall in {ends.Count} of {Nights} nights, and won in {won} of them.");
        Assert.True(ends.Count >= Nights / 2);
        Assert.InRange(won, (int)(ends.Count * leastShare), ends.Count - 1);
    }

    private static PlayerFiles SaveFinishedVillage()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        VillageStay stay = TestVillage.Create(files, bricks: 5000);
        TestVillage.BuildAll(stay);
        stay.Store();
        return files;
    }
}
