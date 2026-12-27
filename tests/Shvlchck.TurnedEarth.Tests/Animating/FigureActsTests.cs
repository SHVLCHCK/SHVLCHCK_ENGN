// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Games.TurnedEarth.Animating;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using Shvlchck.Tests.Shared;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Animating;

/// <summary>What everybody does in the picture, with the movements of the real game.</summary>
public sealed class FigureActsTests
{
    private const int First = 0;
    private const int Second = 1;
    private const int Third = 2;
    private const float OneStep = 1f / 60f;

    private static readonly GameFiles Files = TestFiles.Den;

    [Fact]
    public void WhoeverIsStruckFeelsItOnlyWhenTheBlowLands()
    {
        Scene scene = new(Draw("Ar...", Named(Somebody("A", pushes: true), "smith"), Named(Somebody("r"), "boar")));

        scene.Do(BattleCommand.Strike(First, Second));
        Assert.StartsWith("strike-right", scene.GetMovement(First));
        Assert.StartsWith("stand", scene.GetMovement(Second));
        Assert.Equal(2, scene.Acts.GetHeartsStillThere(Second));
        Assert.Equal(new Vector2(1f, 0f), scene.Places.GetPlace(Second, 1f));

        Assert.True(scene.WaitUntil(() => scene.GetMovement(Second) == "hit-left") > 5);
        Assert.Equal(0, scene.Acts.GetHeartsStillThere(Second));

        scene.WaitUntil(() => !scene.Acts.IsAnybodyActing);
        Assert.Equal(new Vector2(2f, 0f), scene.Places.GetPlace(Second, 1f));
        Assert.StartsWith("stand", scene.GetMovement(Second));
    }

    [Fact]
    public void SomethingThrownFliesFirst()
    {
        Scene scene = new(Draw("A..r", Named(Thrower("A"), "beekeeper"), Named(Somebody("r"), "rat")));

        scene.Do(BattleCommand.Strike(First, Second));
        scene.WaitUntil(() => scene.Acts.Flying.Count > 0);

        Assert.StartsWith("stand", scene.GetMovement(Second));
        Assert.Equal("bees", scene.Acts.Flying[0].Thrown);
        scene.WaitUntil(() => scene.GetMovement(Second) == "hit-left");
        Assert.Empty(scene.Acts.Flying);
    }

    [Theory]
    [InlineData("rat", "leave-left", 0f)]
    [InlineData("baker", "leave-right", 0.9f)]
    public void WhoeverIsOutIsSeenUntilTheyAreGone(string struck, string movement, float tilesHome)
    {
        bool isVillager = struck == "baker";
        PieceKind weak = Named(Somebody(isVillager ? "B" : "b", hearts: 1), struck);
        PieceKind strong = Named(Somebody(isVillager ? "a" : "A"), "rat");
        Battle battle = Draw(isVillager ? "aB...C" : "Ab...C", strong, weak, Somebody("C"));

        if (isVillager)
        {
            new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);
        }

        Scene scene = new(battle);
        scene.Do(BattleCommand.Strike(First, Second));
        Assert.False(scene.View.FindPiece(Second) is { State.IsHere: true });
        Assert.NotNull(scene.Acts.FindWhoeverGoes(Second));

        scene.WaitUntil(() => scene.GetMovement(Second) == movement);
        float farthest = 0f;
        float palest = 1f;

        while (scene.Acts.FindWhoeverGoes(Second) is not null)
        {
            farthest = Math.Max(farthest, MathF.Abs(scene.Acts.GetPose(Second).Offset.X));
            palest = Math.Min(palest, scene.Acts.GetPose(Second).Opacity);
            scene.Wait();
        }

        Assert.InRange(farthest, tilesHome * 0.8f, tilesHome);
        Assert.InRange(palest, 0f, 0.3f);
        Assert.False(scene.Acts.IsAnybodyActing);
    }

    [Fact]
    public void TheNextCommandAndASkipEndEverythingAtOnce()
    {
        Battle battle = Draw(
            "Ar..B.s", Named(Somebody("A"), "smith"), Named(Somebody("r", hearts: 1), "rat"), Named(Somebody("B"), "baker"), Named(Somebody("s"), "toad"));
        Scene scene = new(battle);
        scene.Do(BattleCommand.Strike(First, Second));

        scene.Do(BattleCommand.Go(Third, new GridPlace(3, 0)));

        Assert.StartsWith("stand", scene.GetMovement(First));
        Assert.Null(scene.Acts.FindWhoeverGoes(Second));
        Assert.StartsWith("walk-left", scene.GetMovement(Third));

        scene.Acts.Step(scene.View, [], float.PositiveInfinity);
        Assert.False(scene.Acts.IsAnybodyActing);
    }

    /// <summary>A blow from the dark shows only whoever it hits, and a blow into the dark only whoever strikes.</summary>
    [Fact]
    public void NobodyInTheDarkDoesAnythingInThePicture()
    {
        Battle battle = Draw(isHidden: true, "A...b", Named(Somebody("A", sight: 2), "smith"), Named(Thrower("b", reach: 4, sight: 5), "toad"));
        new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);
        Scene scene = new(battle);

        // A rule says that nobody may strike who was unseen at the beginning of the turn, but the picture must not rely on it.
        scene.Show(BattleCommand.Strike(Second, First));

        Assert.StartsWith("hit", scene.GetMovement(First));
        Assert.StartsWith("stand", scene.GetMovement(Second));
        Assert.Null(scene.Acts.FindWhoeverGoes(Second));
        Assert.Empty(scene.Acts.Flying);
    }

    [Fact]
    public void AChargeIsARunAndEndsWithTheBlow()
    {
        Scene scene = new(Draw("A....r", Named(Charger("A", steps: 0), "boar"), Named(Somebody("r"), "rat")));

        scene.Do(BattleCommand.Strike(First, Second));
        Assert.Equal("charge-right", scene.GetMovement(First));

        scene.WaitUntil(() => scene.GetMovement(First) == "strike-right");
        Assert.Equal(new Vector2(4f, 0f), scene.Places.GetPlace(First, 1f));
        scene.WaitUntil(() => scene.GetMovement(Second) == "hit-left");
    }

    [Fact]
    public void TheBadgerShowsWhatIsNext()
    {
        Scene scene = StartWithBadger("..........\nb...-A....\n..........");
        scene.Do(BattleCommand.AnnounceCharge(First, new GridPlace(6, 1)));
        scene.Wait();
        Assert.Equal("aim-right", scene.GetMovement(First));
        scene.Do(BattleCommand.EndTurn);
        scene.EndTurnOfVillagers();

        scene.Do(BattleCommand.CarryOut(First));
        Assert.Equal("charge-right", scene.GetMovement(First));
        scene.WaitUntil(() => !scene.Acts.IsAnybodyActing && !scene.Places.IsAnybodyGoing);
        Assert.Equal("stuck-right", scene.GetMovement(First));
        Assert.StartsWith("stand", scene.GetMovement(Second));

        // It climbs out at the end of a turn. Until then it stays stuck in the picture.
        scene.Do(BattleCommand.EndTurn);

        while (scene.View.FindPiece(First)!.Value.State.IsStuck)
        {
            scene.Do(BattleCommand.EndTurn);
        }

        scene.WaitUntil(() => scene.GetMovement(First) == "climb-out-right");
        scene.WaitUntil(() => !scene.Acts.IsAnybodyActing);
        Assert.Equal("stand-right", scene.GetMovement(First));
    }

    [Fact]
    public void TheBadgerRunsSomebodyOverWhenItReachesThem()
    {
        Scene scene = StartWithBadger("..........\nb.....A...\n..........");
        scene.Do(BattleCommand.AnnounceCharge(First, new GridPlace(6, 1)));
        scene.Do(BattleCommand.EndTurn);
        scene.EndTurnOfVillagers();

        scene.Do(BattleCommand.CarryOut(First));
        Assert.StartsWith("stand", scene.GetMovement(Second));
        scene.WaitUntil(() => scene.GetMovement(Second) == "hit-left");

        Assert.InRange(scene.Places.GetPlace(First, 1f).X, 3f, 6f);
    }

    [Fact]
    public void TheBadgerDigsItselfInAndBurstsUp()
    {
        Scene scene = StartWithBadger("..........\nb.....A...\n..........");
        scene.Do(BattleCommand.DigIn(First, new GridPlace(5, 1)));
        Assert.StartsWith("dig-in", scene.GetMovement(First));
        Assert.NotNull(scene.Acts.FindWhoeverGoes(First));
        scene.WaitUntil(() => scene.Acts.FindWhoeverGoes(First) is null);
        scene.Do(BattleCommand.EndTurn);
        scene.EndTurnOfVillagers();

        scene.Do(BattleCommand.CarryOut(First));

        scene.Wait();
        Assert.StartsWith("burst-up", scene.GetMovement(First));
        Assert.StartsWith("hit", scene.GetMovement(Second));
        Assert.Equal(new Vector2(5f, 1f), scene.Places.GetPlace(First, 1f));
    }

    /// <summary>
    /// In the turn of the computer, the next thing happens after the times in watching.json. Every blow must be over by then, however
    /// far away somebody is whom it throws at. The battle is over when the badger goes, so nothing waits for it.
    /// </summary>
    [Fact]
    public void EveryBlowIsOverBeforeTheNextCommandOfTheComputer()
    {
        foreach ((string key, PieceLook look) in Files.Look.Pieces.Where(piece => piece.Key != BadgerFile.Key))
        {
            PieceKind striker = Files.Battle.Pieces.FirstOrDefault(piece => piece.Kind.Key == key)?.Kind ?? Named(Somebody("x"), key);
            AnimationSheet sheet = Files.Figures.Get(striker);
            float flying = look.Throws is null ? 0f : 3f * MathF.Sqrt(2f) / Files.Look.Figure.ThrownTilesPerSecond;

            foreach (GridDirection side in Enum.GetValues<GridDirection>())
            {
                SpriteAnimation strike = sheet[MovementNames.Get(MovementNames.Strike, side)];
                float lands = strike.FindFrame(MovementNames.HitMoment)!.Value / strike.FramesPerSecond!.Value;
                float longest = Files.Look.Pieces.Values
                    .Where(other => other.Movements != "badger")
                    .Select(other => Files.Figures.All[other.Movements])
                    .SelectMany(other => new[] { MovementNames.Hit, MovementNames.Leave }.Select(name => GetSeconds(other[MovementNames.Get(name, side)])))
                    .Max();

                Assert.InRange(GetSeconds(strike), 0.1f, Files.Watching.SecondsAfterBlow);
                Assert.InRange(lands + flying + longest, 0.1f, Files.Watching.SecondsAfterBlow);
            }
        }
    }

    [Fact]
    public void ABlowSaysWhenItLandsAndWhoStruckWhom()
    {
        Scene scene = new(Draw("Ar...", Named(Somebody("A"), "smith"), Named(Somebody("r"), "boar")));

        scene.Do(BattleCommand.Strike(First, Second));
        Assert.Empty(scene.Moments);
        scene.WaitUntil(() => !scene.Acts.IsAnybodyActing);

        ActMoment blow = Assert.Single(scene.Moments);
        Assert.Equal((ActMomentKind.Struck, First, Second), (blow.Kind, blow.Piece, blow.Struck));
        Assert.Equal((new Vector2(1.5f, 0.5f), new Vector2(0.5f, 0.5f)), (blow.Place, blow.OtherPlace));
    }

    /// <summary>The skin of a badger that is not stuck is too thick, but the hammer still hits it.</summary>
    [Fact]
    public void ABlowThatIsShruggedOffLandsToo()
    {
        Scene scene = new(Draw("..........\n....Ab....\n..........", Named(Badger(), "badger"), Named(Somebody("A"), "smith")));

        scene.Do(BattleCommand.Strike(Second, First));
        scene.WaitUntil(() => !scene.Acts.IsAnybodyActing);

        Assert.Equal(ActMomentKind.Struck, Assert.Single(scene.Moments).Kind);
        Assert.StartsWith("stand", scene.GetMovement(First));
    }

    [Fact]
    public void ABlowFromTheDarkSaysNothing()
    {
        Battle battle = Draw(isHidden: true, "A...b", Named(Somebody("A", sight: 2), "smith"), Named(Thrower("b", reach: 4, sight: 5), "toad"));
        new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);
        Scene scene = new(battle);

        scene.Show(BattleCommand.Strike(Second, First));
        scene.WaitUntil(() => !scene.Acts.IsAnybodyActing);

        Assert.Empty(scene.Moments);
    }

    [Fact]
    public void DiggingLoosensTheEarthAndThenThrowsIt()
    {
        Scene scene = new(Draw(".A..r", Named(Digger("A"), "heroine"), Named(Somebody("r"), "rat")));
        GridPlace dug = new(2, 0);
        GridPlace onto = new(0, 0);

        scene.Do(BattleCommand.Dig(First, dug, onto));
        Assert.True(scene.Acts.IsEarthAwaited(onto));
        Assert.False(scene.Acts.IsEarthAwaited(dug));
        scene.WaitUntil(() => !scene.Acts.IsAnybodyActing);

        Assert.Equal([ActMomentKind.EarthLoosened, ActMomentKind.EarthThrown], scene.Moments.Select(moment => moment.Kind));
        Assert.Equal((new Vector2(2.5f, 0.5f), new Vector2(0.5f, 0.5f)), (scene.Moments[1].Place, scene.Moments[1].OtherPlace));
        Assert.False(scene.Acts.IsEarthAwaited(onto));
    }

    [Fact]
    public void WhatIsSkippedSaysNothing()
    {
        Scene scene = new(Draw(".A..r", Named(Digger("A"), "heroine"), Named(Somebody("r"), "rat")));
        scene.Do(BattleCommand.Dig(First, new GridPlace(2, 0), new GridPlace(0, 0)));

        scene.Acts.Step(scene.View, [], float.PositiveInfinity);

        Assert.Empty(scene.Acts.Happened);
        Assert.False(scene.Acts.IsEarthAwaited(new GridPlace(0, 0)));
    }

    [Fact]
    public void TheBadgerSaysWhenItIsStuckAndWhenItClimbsOut()
    {
        Scene scene = StartWithBadger("..........\nb...-A....\n..........");
        scene.Do(BattleCommand.AnnounceCharge(First, new GridPlace(6, 1)));
        scene.Do(BattleCommand.EndTurn);
        scene.EndTurnOfVillagers();

        scene.Do(BattleCommand.CarryOut(First));
        Assert.Empty(scene.Moments);
        scene.WaitUntil(() => scene.Moments.Count > 0);
        Assert.False(scene.Places.IsAnybodyGoing);
        Assert.Equal(ActMomentKind.GotStuck, Assert.Single(scene.Moments).Kind);

        while (scene.View.FindPiece(First)!.Value.State.IsStuck)
        {
            scene.Do(BattleCommand.EndTurn);
        }

        scene.WaitUntil(() => scene.Moments.Count > 1);
        Assert.Equal(ActMomentKind.ClimbsOut, scene.Moments[1].Kind);
    }

    [Fact]
    public void TheBadgerSaysWhenItDigsItselfInAndBurstsUp()
    {
        Scene scene = StartWithBadger("..........\nb.....A...\n..........");
        scene.Do(BattleCommand.DigIn(First, new GridPlace(5, 1)));
        scene.WaitUntil(() => scene.Acts.FindWhoeverGoes(First) is null);
        scene.Do(BattleCommand.EndTurn);
        scene.EndTurnOfVillagers();
        scene.Do(BattleCommand.CarryOut(First));
        scene.WaitUntil(() => !scene.Acts.IsAnybodyActing);

        Assert.Equal([ActMomentKind.DigsIn, ActMomentKind.BurstUp], scene.Moments.Where(moment => moment.Kind != ActMomentKind.Struck).Select(moment => moment.Kind));
    }

    [Fact]
    public void StandingAndWalkingMakeNoGarbage()
    {
        Scene scene = new(Draw("A....r", Named(Somebody("A"), "smith"), Named(Somebody("r"), "rat")));
        scene.Do(BattleCommand.Go(First, new GridPlace(2, 0)));

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 10; step++)
            {
                scene.Wait();
            }
        });
    }

    private static Scene StartWithBadger(string drawing)
    {
        Battle battle = Draw(drawing, Named(Badger(), "badger"), Named(Somebody("A"), "smith"));
        new BattleRules(battle.Setup).Do(battle, BattleCommand.EndTurn);
        return new Scene(battle);
    }

    private static float GetSeconds(SpriteAnimation animation)
    {
        return animation.FrameCount / animation.FramesPerSecond!.Value;
    }

    /// <summary>Lets somebody from a drawing look like somebody of the game.</summary>
    private static PieceKind Named(PieceKind kind, string look)
    {
        return kind with { Name = look };
    }

    private static Battle Draw(string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        return Draw(isHidden: false, drawing, kinds);
    }

    /// <summary>The key of a kind is its letter in the drawing, and afterwards it says which pictures it has.</summary>
    private static Battle Draw(bool isHidden, string drawing, params ReadOnlySpan<PieceKind> kinds)
    {
        BattleSetup setup = CreateSetup(drawing, kinds);
        BattlePiece[] pieces = [.. setup.Pieces.Select(piece => piece with { Kind = piece.Kind with { Key = piece.Kind.Name } })];
        return Begin(drawing, setup with { Pieces = pieces, HasHiddenAreas = isHidden });
    }

    /// <summary>A battle, and what the villagers see of it.</summary>
    private sealed class Scene
    {
        private readonly Battle battle;
        private readonly BattleRules rules;

        public Scene(Battle battle)
        {
            this.battle = battle;
            rules = new BattleRules(battle.Setup);
            View = new SideView(battle, Side.Villagers);
            Places = new FigurePlaces(battle);
            Acts = new FigureActs(battle, Places, Files.Figures, Files.Look.Figure);
        }

        public SideView View { get; private set; }

        public FigurePlaces Places { get; }

        public FigureActs Acts { get; }

        /// <summary>Everything that has happened in the picture since the beginning.</summary>
        public List<ActMoment> Moments { get; } = [];

        public string GetMovement(int piece)
        {
            return Acts.GetPose(piece).Movement;
        }

        public void Do(BattleCommand command)
        {
            DoneCommand done = Witness.Describe(battle, rules, command, Side.Villagers);
            rules.Do(battle, command);
            View = new SideView(battle, Side.Villagers);
            Step([done]);
        }

        /// <summary>The badger carries out what it has announced only in the turn after that.</summary>
        public void EndTurnOfVillagers()
        {
            if (battle.Turn == Side.Villagers)
            {
                Do(BattleCommand.EndTurn);
            }
        }

        /// <summary>Shows a command that the rules do not allow, without doing it.</summary>
        public void Show(BattleCommand command)
        {
            Step([Witness.Describe(battle, rules, command, Side.Villagers)]);
        }

        public void Wait()
        {
            Step([]);
        }

        /// <summary>Waits for something, and fails when it does not happen.</summary>
        /// <returns>After how many steps it happened.</returns>
        public int WaitUntil(Func<bool> hasHappened)
        {
            const int MostSteps = 300;

            for (int step = 0; step < MostSteps; step++)
            {
                if (hasHappened())
                {
                    return step;
                }

                Wait();
            }

            Assert.Fail("It did not happen.");
            return MostSteps;
        }

        private void Step(IReadOnlyList<DoneCommand> done)
        {
            Places.Step(battle, done, Files.Look.Figure.TilesPerSecond * OneStep);
            Acts.Step(View, done, OneStep);
            Moments.AddRange(Acts.Happened);
        }
    }
}
