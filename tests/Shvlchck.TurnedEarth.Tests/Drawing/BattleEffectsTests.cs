// 261227_code
// 261227_documentation
using System.Numerics;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Animating;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TurnedEarth.Tests.Drawing;

/// <summary>What flies, drifts and shakes in the battles of the real game, without drawing it.</summary>
public sealed class BattleEffectsTests
{
    private const string Mill = "battles/mill.json";
    private const string Burrow = "battles/burrow.json";
    private const string Particles = "\"mostAtOnce\": 500";
    private const float StepSeconds = 1f / 60f;

    private static readonly GridPlace Dug = new(14, 3);
    private static readonly GridPlace Heap = new(15, 4);

    /// <summary>The heroine digs at the mill.</summary>
    private static readonly BattleCommand[] Digging = [BattleCommand.Dig(0, Dug, Heap), BattleCommand.EndTurn];

    /// <summary>The badger digs itself in and bursts up.</summary>
    private static readonly BattleCommand[] Bursting =
    [
        BattleCommand.EndTurn, BattleCommand.DigIn(1, new GridPlace(14, 11)), BattleCommand.EndTurn, BattleCommand.CarryOut(1),
    ];

    [Fact]
    public void TheHeapIsThereOnlyWhenTheEarthHasLanded()
    {
        using HeadlessGame<TurnedEarthGame> game = StartDigging();
        BattleEffects effects = game.Game.Effects;
        WaitUntil(game, () => game.Game.Desk.Acts.IsEarthAwaited(Heap));

        WaitUntil(game, () => effects.IsEarthFlyingTo(Heap));
        Assert.False(game.Game.Desk.Acts.IsEarthAwaited(Heap));
        Assert.False(effects.IsEarthFlyingTo(Dug));

        int steps = WaitUntil(game, () => !effects.IsEarthFlyingTo(Heap));
        Assert.InRange(steps * StepSeconds, TestFiles.Game.Effects.ThrowSeconds - (2 * StepSeconds), TestFiles.Game.Effects.ThrowSeconds + (2 * StepSeconds));
    }

    [Fact]
    public void TheNextCommandLandsTheEarthAtOnce()
    {
        using HeadlessGame<TurnedEarthGame> game = HeadlessGame.Start(start => new TurnedEarthGame(start, TestFiles.NightMap));

        // The same way as in the test of the keys: the heroine digs beside the road.
        game.Play("press next\npress next\npress next\npress point-right\npress point-right\npress point-up\npress choose\npress choose");
        game.Play("press special\npress point-right\npress choose\npress point-left\npress point-up\npress choose");
        GridPlace heroine = game.Game.Desk.Commander.Battle.GetPiece(2).Place;
        GridPlace heap = new(heroine.Column, heroine.Row + 1);
        WaitUntil(game, () => game.Game.Effects.IsEarthFlyingTo(heap));

        // The first press only asks, because others can still do something.
        game.Play("press end-turn\npress end-turn");

        Assert.False(game.Game.Effects.IsEarthFlyingTo(heap));
        Assert.False(game.Game.Desk.Acts.IsEarthAwaited(heap));
    }

    [Fact]
    public void TheViewShakesWhenTheBadgerBurstsUp()
    {
        using HeadlessGame<TurnedEarthGame> game = StartBursting();
        WaitUntil(game, () => game.Game.Effects.IsShaking);
        int flying = game.Game.Effects.Cloud.Count;

        Assert.True(flying >= TestFiles.Burrow.Effects.BurstUp.Count, $"Only {flying} are there.");
        game.Play("wait 3 steps");
        Assert.NotEqual(Vector2.Zero, game.Game.Effects.GetShake(blend: 1f));
        WaitUntil(game, () => !game.Game.Effects.IsShaking);
        Assert.Equal(Vector2.Zero, game.Game.Effects.GetShake(blend: 1f));
    }

    [Fact]
    public void ACalmPictureNeverShakesAndHasLessInTheAir()
    {
        using HeadlessGame<TurnedEarthGame> calm = StartBursting();
        using HeadlessGame<TurnedEarthGame> usual = StartBursting();
        calm.Game.Light.IsCalm = true;
        usual.Play("wait 60 steps");
        bool hasShaken = false;
        calm.Play("wait 60 steps", afterStep: () => hasShaken |= calm.Game.Effects.IsShaking);
        Assert.True(calm.Game.Effects.Cloud.Count < usual.Game.Effects.Cloud.Count);

        bool hasBurst = false;
        calm.Play("wait 400 steps", afterStep: () =>
        {
            hasShaken |= calm.Game.Effects.IsShaking;
            hasBurst |= calm.Game.Desk.Acts.Happened.Any(moment => moment.Kind == ActMomentKind.BurstUp);
        });

        Assert.True(hasBurst);
        Assert.False(hasShaken);
    }

    /// <summary>
    /// The picture moves, but the tiles below the mouse are those that it would find without the shake. The shake lasts longer here than
    /// in the game, because the player cannot point at anything until the badger has finished.
    /// </summary>
    [Fact]
    public void TheMouseFindsTheRightTileDuringAShake()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(EffectsFile.FileName, "\"burstUpShake\": { \"strength\": 0.2, \"seconds\": 0.6 }", "\"burstUpShake\": { \"strength\": 1, \"seconds\": 3 }");
        using HeadlessGame<TurnedEarthGame> game = StartBursting(folder);
        GridPlace tile = new(12, 9);
        WaitUntil(game, () => game.Game.Effects.IsShaking);
        WaitUntil(game, () => !game.Game.Desk.IsWatching);

        // The first place of the mouse is not a movement yet.
        game.Play("move mouse to 700 400\nwait 1 step");

        for (int step = 0; step < 10; step++)
        {
            game.Play(TurnedEarthGameTests.MoveMouseTo(tile, game.Game.Desk.View));
            Assert.True(game.Game.Effects.IsShaking);
            Assert.Equal(tile, game.Game.Desk.Pointer.Tile);
        }
    }

    [Fact]
    public void NobodyInTheDarkRaisesDust()
    {
        // The boar goes two tiles. At the left edge nobody sees it, and beside the heroine she does.
        Assert.Equal(ListPlacesAfterAWalk(new GridPlace(1, 1), hasWalk: false), ListPlacesAfterAWalk(new GridPlace(1, 1), hasWalk: true));
        Assert.NotEqual(ListPlacesAfterAWalk(new GridPlace(18, 3), hasWalk: false), ListPlacesAfterAWalk(new GridPlace(18, 3), hasWalk: true));
    }

    [Fact]
    public void ThereAreNeverMoreThanTheFileAllows()
    {
        const int Most = 25;
        using TemporaryGameFolder folder = new();
        folder.Replace(EffectsFile.FileName, Particles, $"\"mostAtOnce\": {Most}");
        using HeadlessGame<TurnedEarthGame> game = StartBursting(folder);
        int highest = 0;

        game.Play("wait 400 steps", afterStep: () => highest = Math.Max(highest, game.Game.Effects.Cloud.Count));

        Assert.Equal(Most, highest);
    }

    /// <summary>Whoever turns the effects off must get the same battle, step by step.</summary>
    [Theory]
    [InlineData(Mill)]
    [InlineData(Burrow)]
    public void ABattleIsTheSameWithoutThem(string battle)
    {
        using TemporaryGameFolder folder = new();
        using HeadlessGame<TurnedEarthGame> with = HeadlessGame.Start(start => new TurnedEarthGame(start, battle), data: folder.Data);
        string expected = PlayTwoTurns(with);
        using TemporaryGameFolder folderWithout = new();
        folderWithout.Replace(EffectsFile.FileName, Particles, "\"mostAtOnce\": 0");
        using HeadlessGame<TurnedEarthGame> without = HeadlessGame.Start(start => new TurnedEarthGame(start, battle), data: folderWithout.Data);

        Assert.Equal(expected, PlayTwoTurns(without));
        Assert.Equal(0, without.Game.Effects.Cloud.Count);
        Assert.NotEqual(0, with.Game.Effects.Cloud.Count);
    }

    [Fact]
    public void NothingFliesOnDuringAPause()
    {
        using HeadlessGame<TurnedEarthGame> game = StartDigging();
        WaitUntil(game, () => game.Game.Effects.IsEarthFlyingTo(Heap));
        game.Play("press pause");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Vector3[] before = ListPlaces(game.Game.Effects);

        game.Play("wait 90 steps");

        Assert.Equal(before, ListPlaces(game.Game.Effects));
        Assert.True(game.Game.Effects.IsEarthFlyingTo(Heap));
    }

    /// <summary>With the morning after a victory, the fireflies go.</summary>
    [Fact]
    public void FirefliesGoWithTheNight()
    {
        using HeadlessGame<TurnedEarthGame> game = StartDigging();
        GameFiles files = TestFiles.Read(TestFiles.GameFolder, Mill);
        LightClock night = new();
        LightClock morning = new();
        morning.Step(files.Lighting, hasWon: true, [], files.Lighting.SecondsToWonLight);
        Assert.Equal(1f, morning.WonShare);

        Assert.True(CountDrifting(files, game.Game.Desk, night) > 5);
        Assert.Equal(0, CountDrifting(files, game.Game.Desk, morning));
    }

    [Fact]
    public void TheyMakeNoGarbage()
    {
        using HeadlessGame<TurnedEarthGame> game = StartBursting();
        WaitUntil(game, () => game.Game.Desk.Acts.Happened.Any(moment => moment.Kind == ActMomentKind.BurstUp));

        // The badger bursts up in every step, which is far more than the game ever shows.
        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 60; step++)
            {
                game.Game.Effects.Step(game.Game.Desk, game.Game.Light, isPlayed: true, StepSeconds);
            }
        });
    }

    [Theory]
    [InlineData("\"gravity\": 20", "\"gravity\": 0", "never lands")]
    [InlineData("\"metal\": [\"heroine\"", "\"metal\": [\"hero\"", "'hero'")]
    [InlineData("\"burrow\": [", "\"cellar\": [", "'cellar'")]
    [InlineData("\"over\": [\"floor\"", "\"over\": [\"stone\"", "'stone'")]
    [InlineData("\"throw\": { ", "\"throw\": { \"part\": { \"x\": 0, \"y\": 0, \"width\": 1, \"height\": 1 }, ", "'part'")]
    public void AMistakeInTheFileIsFoundAtTheStart(string right, string wrong, string expected)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(EffectsFile.FileName, right, wrong);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path));

        Assert.Contains(EffectsFile.FileName, mistake.Message);
        Assert.Contains(expected, mistake.Message);
    }

    private static HeadlessGame<TurnedEarthGame> StartDigging()
    {
        return Start(Mill, Digging, folder: null, ("heroine", new GridPlace(15, 3)), ("boar", new GridPlace(18, 5)));
    }

    private static HeadlessGame<TurnedEarthGame> StartBursting(TemporaryGameFolder? folder = null)
    {
        return Start(Burrow, Bursting, folder, ("heroine", new GridPlace(12, 9)), ("badger", new GridPlace(16, 10)));
    }

    private static Vector3[] ListPlacesAfterAWalk(GridPlace boar, bool hasWalk)
    {
        BattleCommand[] commands = hasWalk
            ? [BattleCommand.EndTurn, BattleCommand.Go(1, new GridPlace(boar.Column, boar.Row + 2)), BattleCommand.EndTurn]
            : [BattleCommand.EndTurn, BattleCommand.EndTurn];
        using HeadlessGame<TurnedEarthGame> game = Start(Mill, commands, folder: null, ("heroine", new GridPlace(15, 3)), ("boar", boar));
        List<Vector3> places = [];
        game.Play("wait 200 steps", afterStep: () => places.AddRange(ListPlaces(game.Game.Effects)));
        return [.. places];
    }

    /// <summary>Starts a battle of the real game with only a few people, who do what the test says.</summary>
    private static HeadlessGame<TurnedEarthGame> Start(
        string battle, IReadOnlyList<BattleCommand> commands, TemporaryGameFolder? folder, params ReadOnlySpan<(string Kind, GridPlace Place)> people)
    {
        BattleSetup setup = TestFiles.Read(TestFiles.GameFolder, battle).Battle;
        List<BattlePiece> pieces = [];

        foreach ((string kind, GridPlace place) in people)
        {
            pieces.Add(setup.Pieces.First(piece => piece.Kind.Key == kind) with { Start = place, ComesInRound = null });
        }

        RecordedBattle recorded = new(setup with { Pieces = pieces }, commands, "It is over.") { BattleFile = battle };
        return HeadlessGame.Start(
            start => new TurnedEarthGame(start, battleName: null, recorded), data: folder?.Data);
    }

    private static string PlayTwoTurns(HeadlessGame<TurnedEarthGame> game)
    {
        List<string> states = [];

        for (int turn = 0; turn < 2; turn++)
        {
            game.Play("press end-turn\nwait 400 steps");
            using JsonDocument state = JsonDocument.Parse(game.GetState().ToJson());
            states.Add(state.RootElement.GetProperty("battle").GetRawText());
        }

        return string.Join('\n', states);
    }

    private static int CountDrifting(GameFiles files, BattleDesk desk, LightClock clock)
    {
        BattleEffects effects = new(files with { Battle = desk.Commander.Battle.Setup });

        for (int step = 0; step < 600; step++)
        {
            effects.Step(desk, clock, isPlayed: false, StepSeconds);
        }

        return effects.Cloud.Count;
    }

    private static Vector3[] ListPlaces(BattleEffects effects)
    {
        return [.. effects.Cloud.Particles.ToArray().Select(particle => particle.Position)];
    }

    /// <summary>Waits for something, and fails when it does not happen.</summary>
    /// <returns>After how many steps it happened.</returns>
    private static int WaitUntil(HeadlessGame<TurnedEarthGame> game, Func<bool> hasHappened)
    {
        const int MostSteps = 900;

        for (int step = 0; step < MostSteps; step++)
        {
            if (hasHappened())
            {
                return step;
            }

            game.Play("wait 1 step");
        }

        Assert.Fail("It did not happen.");
        return MostSteps;
    }
}
