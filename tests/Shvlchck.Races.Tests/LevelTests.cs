// 270101_code
// 270101_documentation
namespace Shvlchck.Races.Tests;

/// <summary>Whole races of computer drivers only, on roads like those of Roadworks.</summary>
public sealed class LevelTests
{
    /// <summary>When nobody is in the way, no driver needs any help, and a harder level is faster on every track.</summary>
    [Fact]
    public void AHarderLevelIsFasterAndNobodyIsPutBack()
    {
        string[] tracks = [.. TestTrack.All.Keys];
        string[] levels = [.. RaceLab.UsualSettings.Levels.Select(level => level.Name)];
        double[] averages = new double[tracks.Length * levels.Length];
        RaceSettings twoLaps = RaceLab.WithRules(rules => rules with { Laps = 2 });
        ParallelOptions options = new() { MaxDegreeOfParallelism = Math.Max(Environment.ProcessorCount / 2, 1) };

        Parallel.For(0, averages.Length, options, number =>
        {
            RaceLab lab = new(tracks[number / levels.Length], levels[number % levels.Length], settings: twoLaps);
            lab.Race.IsPlayerDrivenByComputer = true;
            lab.RunToTheEnd();
            Assert.All(lab.Race.Racers, racer =>
                Assert.Equal((0, true, 2), (racer.PutBackCount, racer.HasFinished, racer.Laps.Clock.LapTimes.Count)));
            averages[number] = lab.Race.Racers.Average(racer => racer.FinishSeconds!.Value);
        });

        for (int track = 0; track < tracks.Length; track++)
        {
            double[] ofTrack = averages[(track * levels.Length)..((track + 1) * levels.Length)];
            Assert.True(
                ofTrack[0] > ofTrack[1] + 1.0 && ofTrack[1] > ofTrack[2] + 1.0, $"{tracks[track]}: {string.Join(", ", ofTrack)}");
        }
    }
}
