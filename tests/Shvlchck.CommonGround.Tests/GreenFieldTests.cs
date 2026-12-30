// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Green;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The rules of the green, with its real data.</summary>
public sealed class GreenFieldTests : IDisposable
{
    private const int StepsPerSecond = 60;
    private readonly GameData data = GameData.Open(typeof(CommonGroundGame).Assembly);

    public void Dispose()
    {
        data.Dispose();
    }

    [Fact]
    public void AllRatsReachTheHeroineAndNobodyStandsInAWall()
    {
        GreenField field = Create();
        Assert.Equal(300, field.Rats.All.Length);

        for (int second = 0; second < 25; second++)
        {
            Step(field, StepsPerSecond);

            foreach (Enemy rat in field.Rats.All)
            {
                Vector2 feet = rat.Fighter.Feet;
                Assert.Equal(TileShape.Empty, field.Map.GetShape((int)feet.X, (int)feet.Y));
            }
        }

        Assert.All(field.Rats.All.ToArray(), rat => Assert.InRange(Vector2.Distance(rat.Fighter.Feet, field.Heroine.Feet), 0f, 12f));
    }

    [Fact]
    public void ASwingDrivesRatsOffAndOthersCome()
    {
        GreenField field = Create();
        Step(field, 10 * StepsPerSecond);

        for (int swing = 0; swing < 30; swing++)
        {
            field.Step(new GreenWish(Vector2.UnitX, IsSwinging: true));
            Step(field, 29);
        }

        Assert.InRange(field.BeatenCount, 20, 300);
        Assert.Equal(field.Heroine.MostHealth, field.Heroine.Health);

        Step(field, 5 * StepsPerSecond);
        Assert.Equal(300, field.Rats.All.Length);
    }

    [Fact]
    public void ThePlayerChoosesHowManyRatsThereAre()
    {
        GreenField field = Create();
        field.Step(new GreenWish(Vector2.Zero, ChangeOfCrowd: 1));
        Step(field, 10 * StepsPerSecond);
        Assert.Equal((500, 500), (field.WantedCount, field.Rats.All.Length));

        for (int press = 0; press < 20; press++)
        {
            field.Step(new GreenWish(Vector2.Zero, ChangeOfCrowd: -1));
        }

        Step(field, 10 * StepsPerSecond);
        Assert.Equal((20, 20), (field.WantedCount, field.Rats.All.Length));
        Assert.Equal(0, field.BeatenCount);
    }

    [Fact]
    public void ARollCarriesHerAsFarAsItsFileSays()
    {
        GreenField field = Create();
        float before = field.Heroine.Feet.X;
        float tiles = Assert.IsType<DashPart>(field.Moves.GetMove(GreenField.Roll)[0]).Tiles;
        field.Step(new GreenWish(Vector2.UnitX, IsRolling: true));
        Step(field, StepsPerSecond);

        // At the end of the roll she still slides a little before she stands.
        Assert.InRange(field.Heroine.Feet.X, before + tiles, before + tiles + 0.3f);
    }

    [Fact]
    public void TheSameSeedGivesTheSameGreen()
    {
        Assert.Equal(Play(3), Play(3));
        Assert.NotEqual(Play(3), Play(4));

        string Play(int seed)
        {
            GreenField field = Create(seed);

            for (int swing = 0; swing < 10; swing++)
            {
                field.Step(new GreenWish(Vector2.UnitY, IsSwinging: true, IsRolling: swing % 3 == 0));
                Step(field, 40);
            }

            return string.Join(' ', field.Rats.All.ToArray().Select(rat => rat.Fighter.Feet));
        }
    }

    [Fact]
    public void TheGreenMakesNoGarbage()
    {
        GreenField field = Create();
        Step(field, 8 * StepsPerSecond);

        GarbageCheck.AssertMakesNone(() =>
        {
            field.Step(new GreenWish(Vector2.UnitX, IsSwinging: true));
            Step(field, 45);
        });
    }

    private GreenField Create(int seed = 1)
    {
        return new GreenField(data, new RandomNumbers(seed), StepsPerSecond);
    }

    private static void Step(GreenField field, int count)
    {
        for (int step = 0; step < count; step++)
        {
            field.Step(default);
        }
    }
}
