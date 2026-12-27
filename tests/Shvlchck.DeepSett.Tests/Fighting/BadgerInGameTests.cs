// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Animating;
using Shvlchck.Games.DeepSett.Drawing;
using Shvlchck.Games.DeepSett.Fighting;

namespace Shvlchck.DeepSett.Tests.Fighting;

/// <summary>The fight against the badger in the whole game: the key that starts it, the words, the pictures, and what is remembered.</summary>
public sealed class BadgerInGameTests
{
    private static readonly Dictionary<BadgerState, string[]> MotionsOfStates = new()
    {
        [BadgerState.Waiting] = ["stand"],
        [BadgerState.Roaring] = ["roar"],
        [BadgerState.Prowling] = ["stand", "walk"],
        [BadgerState.ChargeWarning] = ["warn"],
        [BadgerState.Charging] = ["attack"],
        [BadgerState.DiggingIn] = ["dig-in"],
        [BadgerState.Bursting] = ["burst-up"],
        [BadgerState.Resting] = ["rest"],
        [BadgerState.Stuck] = ["stuck"],
        [BadgerState.BreakingFree] = ["heave"],
        [BadgerState.Defeated] = ["beaten"],
    };

    /// <summary>Writes what a player chose as the keys of a script. Keys have only eight directions.</summary>
    internal static string WriteKeys(HeroInput input)
    {
        const float LeastPart = 0.38f;
        Vector2 way = input.Steering.LengthSquared() > 0f ? Vector2.Normalize(input.Steering) : Vector2.Zero;
        string[] names =
        [
            .. way.X < -LeastPart ? ["move-left"] : Array.Empty<string>(),
            .. way.X > LeastPart ? ["move-right"] : Array.Empty<string>(),
            .. way.Y > LeastPart ? ["move-up"] : Array.Empty<string>(),
            .. way.Y < -LeastPart ? ["move-down"] : Array.Empty<string>(),
            .. input.IsSwingPressed ? ["swing"] : Array.Empty<string>(),
            .. input.IsRollPressed ? ["roll"] : Array.Empty<string>(),
            .. input.IsUsePressed ? ["use"] : Array.Empty<string>(),
        ];
        return names.Length == 0 ? "wait 1 step" : $"hold {string.Join(" and ", names)} for 1 step";
    }

    /// <summary>
    /// Plays the whole fight with the keys of the real game: F10 starts it, a notice says what to do, the pictures follow what the badger
    /// does, and afterward the game remembers that it is gone.
    /// </summary>
    [Fact]
    public void TheWholeFightCanBePlayedFromTheDevelopmentKey()
    {
        using HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start));
        game.Play("press menu-select\npress fight-badger");
        AreaRun run = game.Game.Run;
        Assert.Equal(BadgerState.Waiting, run.Badger!.State);
        BadgerPlayer player = new(run);
        List<string> notices = [];
        HashSet<BadgerState> seen = [];

        for (int step = 0; step < 4 * 60 * 60 && !run.Badger.IsDrivenOff && run.BeatenCount == 0; step++)
        {
            game.Play(WriteKeys(player.Choose()));
            seen.Add(run.Badger.State);

            if (game.Game.Notice is Notice notice && !notices.Contains(notice.Text))
            {
                notices.Add(notice.Text);
            }

            BadgerAnimator animator = game.Game.AreaAnimator.Badger!;

            if (MotionsOfStates.TryGetValue(run.Badger.State, out string[]? motions))
            {
                Assert.Contains(animator.Motion, motions);
                Assert.StartsWith($"{animator.Motion}-", animator.Body.Animation.Name, StringComparison.Ordinal);
            }
            else if (run.Badger.IsUnderground)
            {
                string motion = run.Badger.State == BadgerState.Tunneling ? "move-" : "shake-";
                Assert.StartsWith(motion, animator.Mound.Animation.Name, StringComparison.Ordinal);
            }
        }

        Assert.True(run.Badger.IsDrivenOff, $"She was beaten {run.BeatenCount} times.");
        Assert.Equal(Enum.GetValues<BadgerState>().ToHashSet(), seen);
        Assert.Contains(notices, notice => notice.Contains("Dig a hole", StringComparison.Ordinal));
        Assert.Contains(Playthrough.BadgerDrivenOff, game.Game.Playthrough!.Memory.Facts);

        // The development key goes to a new beginning, so the fight can be tried again.
        game.Play("press fight-badger");
        Assert.Equal(BadgerState.Waiting, game.Game.Run.Badger!.State);
    }

    /// <summary>It only has to get away once it has lost, so quitting then must not bring the whole fight back.</summary>
    [Fact]
    public void WhoeverQuitsWhileTheBeatenBadgerGetsAwayDoesNotFightItAgain()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start), playerFiles: files))
        {
            game.Play("press menu-select\npress fight-badger");
            AreaRun run = game.Game.Run;
            BadgerPlayer player = new(run);

            for (int step = 0; step < 4 * 60 * 60 && !run.Badger!.HasGivenUp && run.BeatenCount == 0; step++)
            {
                game.Play(WriteKeys(player.Choose()));
            }

            Assert.Equal((true, false), (run.Badger!.HasGivenUp, run.Badger.IsDrivenOff));
        }

        using HeadlessGame<DeepSettGame> next = HeadlessGame.Start(start => new DeepSettGame(start), playerFiles: files);
        next.Play("press menu-select\nwait 5 steps");

        Assert.Equal("Badger's den", next.Game.Area.Name);
        Assert.Null(next.Game.Run.Badger);
        Assert.Contains(Playthrough.BadgerDrivenOff, next.Game.Playthrough!.Memory.Facts);
    }

    /// <summary>The report is all that somebody without a screen can see of the fight.</summary>
    [Fact]
    public void TheReportTellsWhatTheBadgerDoes()
    {
        using HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start));
        game.Play("press menu-select\npress fight-badger\nwait 5 steps");
        string state = game.GetState().ToJson();

        Assert.All(
            ["\"badger\"", "\"state\": \"waiting\"", "\"stage\": 1", "\"canBeHurt\": false", "\"clouds\"", "soft ground"],
            part => Assert.Contains(part, state, StringComparison.Ordinal));
    }

    /// <summary>Its warnings are only fair when they show, wherever the badger is.</summary>
    [Theory]
    [InlineData(10f, 5f, 10f, 5f)]
    [InlineData(10f, 14f, 10f, 9.25f)]
    [InlineData(-6f, 5f, 2f, 5f)]
    [InlineData(30f, -3f, 18f, 2f)]
    public void ASignIsAlwaysInThePicture(float x, float y, float expectedX, float expectedY)
    {
        GroundBox view = new(Vector2.Zero, new Vector2(20f, 11.25f));

        Assert.Equal(new Vector2(expectedX, expectedY), BadgerPainter.MoveIntoView(new Vector2(x, y), view, tilesFromEdge: 2f));
    }

    [Fact]
    public void PlayersCannotStartTheFightWithTheKey()
    {
        using HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start), isExported: true);
        game.Play("press menu-select\npress fight-badger");

        Assert.Null(game.Game.Run.Badger);
    }

    /// <summary>The badger, its signs, the mound, the clouds, the bar and the boxes must not only be right, but also be drawn.</summary>
    [Fact]
    public void TheFightCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using HeadlessGame<DeepSettGame> game = HeadlessGame.Start(start => new DeepSettGame(start), canTakeScreenshots: true);
            game.Play("press menu-select\npress fight-badger");
            AreaRun run = game.Game.Run;
            BadgerPlayer player = new(run);
            HashSet<(BadgerState State, bool HasClouds)> drawn = [];
            HashSet<string> pictures = [];

            for (int step = 0; step < 4 * 60 * 60 && !run.Badger!.IsDrivenOff && run.BeatenCount == 0; step++)
            {
                game.Play(WriteKeys(player.Choose()));

                if (drawn.Add((run.Badger.State, run.Clouds.All.Count > 0)))
                {
                    game.Play(drawn.Count % 2 == 0 ? "press show-boxes" : "wait 1 step");
                    pictures.Add(Convert.ToHexString(game.TakeScreenshot().ToPng()));
                }
            }

            Assert.True(pictures.Count > 12, $"Only {pictures.Count} pictures.");
            Assert.Contains(drawn, moment => moment.HasClouds);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }
}
