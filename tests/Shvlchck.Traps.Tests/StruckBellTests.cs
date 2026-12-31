// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Fights;

namespace Shvlchck.Traps.Tests;

public sealed class StruckBellTests
{
    private const string Dazed = "dazed";
    private const float SecondsPerStep = 0.1f;

    private static readonly StruckBellSettings Settings = new() { NearTiles = 2f, TilesWide = 1f, SecondsBetween = 1f, Begins = Dazed };
    private static readonly HitArea Blow = new(HitAreaShape.Slice, new Vector2(-1f, 0f), Vector2.UnitX, 0.8f, 0f, 90f);

    [Fact]
    public void WhoeverIsNearIsDazedAndThenTheBellNeedsAPause()
    {
        StruckBell bell = new(Vector2.Zero, Settings, SecondsPerStep);
        Fight fight = new(10, null);
        Fighter boss = AddBoss(fight, new Vector2(1f, 0f));

        bell.Step();
        bell.Strike(Blow, boss);

        Assert.Equal((true, true, false), (bell.WasStruck, bell.HasDazed, bell.IsReady));
        fight.BeginStep();
        Assert.Equal(Dazed, boss.Move);
        Assert.Equal(0f, bell.SecondsSinceStruck);
        Assert.Equal(0f, bell.ReadyShare);

        for (int step = 0; step < 5; step++)
        {
            bell.Step();
        }

        Assert.Equal((false, false, false), (bell.WasStruck, bell.HasDazed, bell.IsReady));
        Assert.Equal(0.5f, bell.ReadyShare, 0.01f);
    }

    [Fact]
    public void StrikingItCostsNothingWhileNobodyIsNear()
    {
        StruckBell bell = new(Vector2.Zero, Settings, SecondsPerStep);

        bell.Strike(Blow, AddBoss(new Fight(10, null), new Vector2(5f, 0f)));

        Assert.Equal((true, false, true), (bell.WasStruck, bell.HasDazed, bell.IsReady));
    }

    [Fact]
    public void ABlowMustReachTheBellAndPointToIt()
    {
        StruckBell bell = new(Vector2.Zero, Settings, SecondsPerStep);

        bell.Strike(Blow with { Place = new Vector2(-1.6f, 0f) }, null);
        bell.Strike(Blow with { Direction = -Vector2.UnitX }, null);
        Assert.False(bell.WasStruck);
        Assert.Equal(float.PositiveInfinity, bell.SecondsSinceStruck);

        bell.Strike(Blow, null);
        Assert.True(bell.WasStruck);
    }

    private static Fighter AddBoss(Fight fight, Vector2 feet)
    {
        MovesFile moves = new() { Moves = new Dictionary<string, IReadOnlyList<MovePart>> { [Dazed] = [new RestPart { Seconds = 1f }] } };
        return fight.Add(FightSide.Enemies, TestTraps.Settings, moves, new Vector2(0.4f), feet);
    }
}
