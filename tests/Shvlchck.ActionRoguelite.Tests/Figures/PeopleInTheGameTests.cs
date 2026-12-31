// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Drawing;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Figures;

/// <summary>Checks that the figures show what the rules say: what she wears, eats and throws, and who talks.</summary>
public sealed class PeopleInTheGameTests
{
    private const float StepSeconds = 1f / TestRoom.StepsPerSecond;
    private const string OwnBoots = "own-boots";

    [Theory]
    [InlineData("candle-helmet")]
    [InlineData("cooking-pot")]
    [InlineData("beekeeper-hat")]
    [InlineData("red-hat")]
    public void AHatShowsOnlyWhileSheWearsIt(string hat)
    {
        RoomVisit visit = BeginWithoutClothes();
        HeroineFigure figure = CreateHeroine(visit);
        Assert.False(figure.Shows(hat));

        visit.Belongings.Grids.Add(Belongings.Worn, new ThingStack(hat));
        figure.Step(visit, StepSeconds);
        Assert.True(figure.Shows(hat));

        visit.Belongings.Grids.Remove(Belongings.Worn, hat, 1);
        figure.Step(visit, StepSeconds);
        Assert.False(figure.Shows(hat));
    }

    [Theory]
    [InlineData("rolling-boots")]
    [InlineData("felt-slippers")]
    [InlineData("hobnailed-boots")]
    [InlineData("badger-boots")]
    public void OtherBootsTakeThePlaceOfHerOwn(string boots)
    {
        RoomVisit visit = BeginWithoutClothes();
        HeroineFigure figure = CreateHeroine(visit);
        Assert.Equal((true, false), (figure.Shows(OwnBoots), figure.Shows(boots)));

        visit.Belongings.Grids.Add(Belongings.Worn, new ThingStack(boots));
        figure.Step(visit, StepSeconds);
        Assert.Equal((false, true), (figure.Shows(OwnBoots), figure.Shows(boots)));

        visit.Belongings.Grids.Remove(Belongings.Worn, boots, 1);
        figure.Step(visit, StepSeconds);
        Assert.Equal((true, false), (figure.Shows(OwnBoots), figure.Shows(boots)));
    }

    [Fact]
    public void ACakeIsInHerHandForAsLongAsSheEats()
    {
        RoomVisit visit = TestRoom.BeginAlone(health: 1);
        HeroineFigure figure = CreateHeroine(visit);

        visit.Step(new RoomWish(Vector2.Zero, IsEating: true));
        figure.Step(visit, StepSeconds);
        Assert.Equal(CarryingNewsKind.Ate, visit.News.Kind);
        Assert.True(figure.Shows(CarryingRules.Cake));

        Play(visit, figure, seconds: 1f);
        Assert.False(figure.Shows(CarryingRules.Cake));
    }

    [Fact]
    public void AJarIsInHerHandUntilItFlies()
    {
        RoomVisit visit = TestRoom.BeginAlone();
        HeroineFigure figure = CreateHeroine(visit);
        string jar = visit.Jar.Move;

        visit.Step(new RoomWish(Vector2.Zero, IsThrowing: true));
        Play(visit, figure, seconds: 0.05f);
        Assert.Equal(jar, visit.Heroine.Move);
        Assert.True(figure.Shows(jar));

        Play(visit, figure, seconds: 1f);
        Assert.False(figure.Shows(jar));
    }

    [Fact]
    public void WhoeverIsNearIsLookedAt()
    {
        Vector2 toViewer = -Vector2.UnitY;

        Assert.Equal(Vector2.UnitX, PersonFigure.FindHeading(Vector2.One, Vector2.One + (Vector2.UnitX * 2f), toViewer));
        Assert.Equal(toViewer, PersonFigure.FindHeading(Vector2.One, Vector2.One + (Vector2.UnitX * 9f), toViewer));
        Assert.Equal(toViewer, PersonFigure.FindHeading(Vector2.One, Vector2.One, toViewer));
    }

    [Fact]
    public void AMouthOnlyMovesWhileSomebodyTalks()
    {
        using GameData data = TestRoom.OpenGame();
        PersonFigure baker = CreateBaker(data);

        Assert.All(PlayMouth(baker, isTalking: false), isOpen => Assert.False(isOpen));
        Assert.False(baker.IsTalking);

        IReadOnlyList<bool> talk = PlayMouth(baker, isTalking: true);
        Assert.True(baker.IsTalking);
        Assert.Contains(true, talk);
        Assert.Contains(false, talk);
        Assert.DoesNotContain(true, PlayMouth(baker, isTalking: false));
    }

    /// <summary>Everybody moves at the same time, and nothing may be made in a step.</summary>
    [Fact]
    public void NobodyMakesGarbage()
    {
        using GameData data = TestRoom.OpenGame();
        FightLookFile look = data.Read(FightLookFile.FileName, FightLookFile.Format);
        RoomVisit visit = TestRoom.BeginAlone();
        visit.Belongings.Grids.Add(Belongings.Worn, new ThingStack("red-hat"));
        HeroineFigure heroine = CreateHeroine(visit);
        PersonFigure baker = CreateBaker(data);
        List<(Enemy Enemy, EnemyFigure Figure)> enemies = [];

        foreach ((string name, FigureEntry entry) in look.Enemies)
        {
            Enemy enemy = visit.Enemies.Add(name, TestRoom.OpenPlace);
            EnemyFigure figure = new(Load(data, entry), entry);
            figure.Begin(enemy.Fighter, Color.White, visit.Files.Moves);
            enemies.Add((enemy, figure));
        }

        string holds = visit.Files.Fight.Holes.Begins;

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 120; step++)
            {
                heroine.Step(visit, StepSeconds);
                baker.Step(Vector2.One, visit.Feet, -Vector2.UnitY, isTalking: step > 60, StepSeconds);

                foreach ((Enemy enemy, EnemyFigure figure) in enemies)
                {
                    figure.Step(enemy, Color.White, canCall: step > 60, holds, StepSeconds);
                }
            }
        });
    }

    private static List<bool> PlayMouth(PersonFigure person, bool isTalking)
    {
        List<bool> mouth = [];

        for (int step = 0; step < TestRoom.StepsPerSecond; step++)
        {
            person.Step(Vector2.One, Vector2.Zero, -Vector2.UnitY, isTalking, StepSeconds);
            mouth.Add(person.IsMouthOpen);
        }

        return mouth;
    }

    private static void Play(RoomVisit visit, HeroineFigure figure, float seconds)
    {
        for (float time = 0f; time < seconds; time += StepSeconds)
        {
            visit.Step(default);
            figure.Step(visit, StepSeconds);
        }
    }

    private static RoomVisit BeginWithoutClothes()
    {
        RoomVisit visit = TestRoom.BeginAlone();

        foreach (string? thing in new[] { visit.Belongings.Hat, visit.Belongings.Boots })
        {
            if (thing is not null)
            {
                visit.Belongings.Grids.Remove(Belongings.Worn, thing, 1);
            }
        }

        return visit;
    }

    private static HeroineFigure CreateHeroine(RoomVisit visit)
    {
        using GameData data = TestRoom.OpenGame();
        LookFile look = data.Read(LookFile.FileName, LookFile.Format);
        HeroineFigure figure = new(look, Load(data, look.Heroine));
        figure.Begin(visit);
        return figure;
    }

    private static PersonFigure CreateBaker(GameData data)
    {
        FigureEntry entry = data.Read(VillageFile.FileName, VillageFile.Format).Villagers[0].Look;
        return new PersonFigure(entry, Load(data, entry), startsAt: 0f);
    }

    private static FigureModel Load(GameData data, FigureEntry entry)
    {
        return new FigureModel(
            data.Read(entry.Figure, FigureFile.Format), data.Read(entry.Movements, MovementsFile.Format), entry.Figure, entry.Movements, sheet: null);
    }
}
