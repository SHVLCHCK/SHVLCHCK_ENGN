// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Balance.Playing;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Balance;

public sealed class StartVariationTests
{
    private const int MostSteps = 2;

    [Fact]
    public void EveryNumberGivesABattleWithoutMistakes()
    {
        foreach (MeasuredBattle battle in SmallBattles.Real.Battles.Append(SmallBattles.Real.Mirror))
        {
            for (int number = 1; number <= 200; number++)
            {
                BattleSetup varied = StartVariation.Vary(battle, MostSteps, new RandomNumbers(number));

                Assert.Empty(varied.FindMistakes());
                Assert.All(battle.Setup.Pieces.Zip(varied.Pieces), pair => Assert.InRange(pair.First.Start.GetStepsTo(pair.Second.Start), 0, MostSteps));
            }
        }
    }

    [Fact]
    public void AMirroredBattleStaysMirrored()
    {
        for (int number = 1; number <= 200; number++)
        {
            Assert.Empty(StartVariation.FindMistakesInMirror(StartVariation.Vary(SmallBattles.Real.Mirror, MostSteps, new RandomNumbers(number))));
        }
    }

    [Fact]
    public void DifferentNumbersBeginDifferently()
    {
        MeasuredBattle battle = SmallBattles.Real.Battles[0];

        int count = Enumerable.Range(1, 100)
            .Select(number => string.Join(' ', StartVariation.Vary(battle, MostSteps, new RandomNumbers(number)).Pieces.Select(piece => piece.Start)))
            .Distinct()
            .Count();

        Assert.InRange(count, 99, 100);
    }

    [Fact]
    public void WhoeverWaitsInAHoleStaysThere()
    {
        MeasuredBattle night = new("night", TestFiles.Night.Battle, LastRound: 60, IsMirrored: false);

        BattleSetup varied = StartVariation.Vary(night, MostSteps, new RandomNumbers(1));

        Assert.Equal(
            night.Setup.Pieces.Where(piece => piece.ComesInRound is not null),
            varied.Pieces.Where(piece => piece.ComesInRound is not null));
    }

    [Fact]
    public void AMapThatIsNotMirroredIsFound()
    {
        BattleSetup setup = SmallBattles.Mirror.Setup;
        BattlePiece[] pieces = [.. setup.Pieces];
        pieces[0] = pieces[0] with { Start = new(0, 0) };

        Assert.Empty(StartVariation.FindMistakesInMirror(setup));
        Assert.Equal(2, StartVariation.FindMistakesInMirror(setup with { Pieces = pieces }).Count());
        Assert.Contains("hidesAreas", Assert.Single(StartVariation.FindMistakesInMirror(setup with { HasHiddenAreas = true })));
        Assert.Contains(
            StartVariation.FindMistakesInMirror(TestFiles.Night.Battle), mistake => mistake.StartsWith("The ground of line", StringComparison.Ordinal));
    }
}
