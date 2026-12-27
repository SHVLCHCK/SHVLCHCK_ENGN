// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.TurnedEarth.Tests.Drawing;

/// <summary>Tests how the light changes over time, without drawing it.</summary>
public sealed class LightClockTests
{
    private const float StepSeconds = 1f / 60f;

    private static readonly LightingFile Lighting = TestFiles.Game.Lighting;

    private static readonly DoneCommand Burst = CreateDone(AnnouncedDeed.Burst);

    private readonly LightClock clock = new();

    [Fact]
    public void TheLightChangesSlowlyAfterAVictory()
    {
        Play(seconds: 1f, hasWon: false);
        Assert.Equal(0f, clock.WonShare);

        Play(Lighting.SecondsToWonLight / 2f, hasWon: true);
        Assert.Equal(0.5f, clock.WonShare, 0.02f);

        Play(Lighting.SecondsToWonLight, hasWon: true);
        Assert.Equal(1f, clock.WonShare);

        clock.BeginBattle();
        Assert.Equal(0f, clock.WonShare);
    }

    [Fact]
    public void ABurstFlashesAndFades()
    {
        Step(Burst);
        Assert.True(clock.FlashShare > 0.9f);

        Play(Lighting.BurstFlash.Seconds, hasWon: false);
        Assert.Equal(0f, clock.FlashShare);
    }

    [Fact]
    public void AChargeDoesNotFlash()
    {
        Step(CreateDone(AnnouncedDeed.Charge));
        Step(Burst with { Actor = null });

        Assert.Equal(0f, clock.FlashShare);
    }

    /// <summary>Whatever the rules do, the picture must be safe. Beginning a new battle does not help either.</summary>
    [Fact]
    public void NothingFlashesMoreThanThreeTimesInOneSecond()
    {
        const int StepsPerSecond = 60;
        List<int> flashes = [];
        float before = 0f;

        for (int step = 0; step < 10 * StepsPerSecond; step++)
        {
            Step(Burst);

            if (clock.FlashShare > before)
            {
                flashes.Add(step);
            }

            before = clock.FlashShare;

            if (step % 7 == 0)
            {
                clock.BeginBattle();
            }
        }

        Assert.True(flashes.Count > 10);
        Assert.All(flashes, first => Assert.InRange(flashes.Count(flash => flash >= first && flash <= first + StepsPerSecond), 1, 3));
    }

    [Fact]
    public void ACalmPictureNeitherFlashesNorFlickers()
    {
        clock.IsCalm = true;
        Step(Burst);

        Assert.Equal(0f, clock.FlashShare);
    }

    [Fact]
    public void ThePauseStopsTheFlames()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, battleName: null));
        game.Play("wait 10 steps\npress pause");
        double seconds = game.Game.Light.Seconds;
        Assert.True(seconds > 0);

        game.Play("wait 30 steps");
        Assert.Equal(seconds, game.Game.Light.Seconds);

        game.Play("press pause\nwait 5 steps");
        Assert.True(game.Game.Light.Seconds > seconds);
    }

    /// <summary>The morning also comes while the menu says who has won, and a new battle begins in the night again.</summary>
    [Fact]
    public void TheMorningComesBehindTheMenuAfterAVictory()
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> game = TurnedEarthGameTests.StartWonBattle(folder);
        Assert.Equal(0f, game.Game.Light.WonShare);

        game.Play("wait 90 steps");
        Assert.Equal(GameScreen.BattleOver, game.Game.Flow.Screen);
        Assert.InRange(game.Game.Light.WonShare, 0.01f, 0.5f);

        game.Play($"wait {(int)(Lighting.SecondsToWonLight * 60f)} steps");
        Assert.Equal(1f, game.Game.Light.WonShare);

        game.Play("press menu-select");
        Assert.Equal(0f, game.Game.Light.WonShare);
    }

    /// <summary>The badger bursts up in its own battle, and everybody sees one flash for each time.</summary>
    [Fact]
    public void TheBadgerBringsAFlashWhenItBurstsUp()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.DenMap));
        int flashes = 0;
        int bursts = 0;
        float before = 0f;

        for (int step = 0; step < 6000 && bursts == 0; step++)
        {
            game.Play(game.Game.Desk.IsWatching ? "wait 1 step" : "press end-turn");
            bursts += game.Game.Desk.Commander.Done.Count(done => done.Deed is { Announced.Deed: AnnouncedDeed.Burst });
            flashes += game.Game.Light.FlashShare > before ? 1 : 0;
            before = game.Game.Light.FlashShare;
        }

        Assert.Equal((1, 1), (bursts, flashes));
    }

    [Theory]
    [InlineData("\"mill\": {", "\"mills\": {", "'mill'")]
    [InlineData("\"lantern-light\": {", "\"lantern\": {", "'lantern-light'")]
    public void APlaceOrALampWithoutLightIsFoundAtTheStart(string right, string wrong, string expected)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("lighting.json", right, wrong);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path));

        Assert.Contains("lighting.json", mistake.Message);
        Assert.Contains(expected, mistake.Message);
    }

    private static DoneCommand CreateDone(AnnouncedDeed deed)
    {
        GridArea area = new(new GridPlace(3, 3), 2);
        SeenPiece badger = new SideView(new Battle(TestFiles.Den.Battle), Side.Raiders).Pieces[0];
        return new DoneCommand(BattleCommand.CarryOut(badger.Number), [], null)
        {
            Actor = badger,
            Deed = new BadgerDeed(new Announcement(deed, Round: 1, area, GridDirection.Right, Steps: 0), area, IsStuck: false, IsStoppedBySomebody: false),
        };
    }

    private void Step(DoneCommand done)
    {
        clock.Step(Lighting, hasWon: false, [done], StepSeconds);
    }

    private void Play(float seconds, bool hasWon)
    {
        for (int step = 0; step <= seconds / StepSeconds; step++)
        {
            clock.Step(Lighting, hasWon, [], StepSeconds);
        }
    }
}
