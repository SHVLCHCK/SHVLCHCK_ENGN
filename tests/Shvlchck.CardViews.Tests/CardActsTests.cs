// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardViews.Tests;

/// <summary>Lets cards rush, land, step aside and appear.</summary>
public sealed class CardActsTests
{
    private const int StepsPerSecond = 60;
    private const int Card = 7;
    private const float Tolerance = 0.001f;

    private static readonly Pose Home = new(new Vector3(1f, 0.1f, 2f), Quaternion.Identity, Scale: 1f);

    private static readonly CardActSettings Settings = new()
    {
        LungeSeconds = 0.2f,
        LungeBackSeconds = 0.25f,
        LungeGap = 1f,
        LungeLift = 0.5f,
        LandSeconds = 0.3f,
        LandLift = 1f,
        RecoilSeconds = 0.25f,
        RecoilDistance = 0.2f,
        AppearSeconds = 0.3f,
        StepSeconds = 0.05f,
        CalmShare = 0.3f,
    };

    private readonly CardActs acts = new(Settings, StepsPerSecond);

    [Fact]
    public void ACardThatRushesHitsAtTheRightMomentAndComesBack()
    {
        acts.Lunge(Card, Home.Position, Home.Position + new Vector3(0f, 0f, -4f));
        StepFor(Settings.LungeSeconds);

        // It stops before the middle of its target, so that both can still be read.
        Vector3 hit = Change().Position;
        Assert.Equal(Home.Position.Z - 3f, hit.Z, Tolerance);
        Assert.True(hit.Y > Home.Position.Y + 0.2f, "A card that rushes is above the others.");
        Assert.True(acts.IsCardActing(Card));

        StepFor(Settings.LungeBackSeconds + 0.05f);
        Assert.False(acts.IsActing);
        Assert.Equal(Home, Change());
    }

    [Fact]
    public void ACardPullsBackBeforeItRushes()
    {
        acts.Lunge(Card, Home.Position, Home.Position + new Vector3(0f, 0f, -4f));
        StepFor(Settings.LungeSeconds * 0.3f);

        Assert.True(Change().Position.Z > Home.Position.Z + 0.1f);
    }

    [Fact]
    public void ACardFallsFromAboveAndLiesStillAfterwards()
    {
        acts.Land(Card);
        StepFor(Settings.LandSeconds * 0.6f);
        Assert.Equal(Home.Position.Y + Settings.LandLift, Change().Position.Y, 0.05f);

        StepFor(Settings.LandSeconds * 0.4f);
        Assert.Equal(Home.Position.Y, Change().Position.Y, 0.05f);

        StepFor(0.3f);
        Assert.Equal(Home, Change());
    }

    [Fact]
    public void AHitPushesACardAwayFromWhereItCameFrom()
    {
        acts.Recoil(Card, Home.Position, Home.Position + new Vector3(0f, 0f, -3f));
        StepFor(Settings.RecoilSeconds * 0.2f);

        Assert.Equal(Home.Position.Z + Settings.RecoilDistance, Change().Position.Z, 0.02f);

        StepFor(Settings.RecoilSeconds);
        Assert.Equal(Home, Change());
    }

    [Fact]
    public void ACardGrowsOutOfNothing()
    {
        acts.Appear(Card);
        acts.Step();
        Assert.InRange(Change().Scale, 0.3f, 0.6f);

        StepFor(Settings.AppearSeconds + 0.05f);
        Assert.Equal(Home, Change());
    }

    [Fact]
    public void ACardThatStepsAsideStaysThereUntilItIsCalledBack()
    {
        Vector3 offset = new(0.5f, 0f, -0.4f);
        acts.StepAside(Card, offset);
        StepFor(1f);

        Assert.True(Vector3.Distance(Home.Position + offset, Change().Position) < Tolerance);
        Assert.False(acts.IsActing, "Nobody has to wait for a card that only stands somewhere.");

        acts.CallBack();
        StepFor(1f);
        Assert.Equal(Home, Change());
    }

    [Fact]
    public void ACardOnItsWayBackStillActsAndOneThatStandsDoesNot()
    {
        Assert.False(acts.IsAside(Card));
        acts.StepAside(Card, new Vector3(1f, 0f, 0f));
        StepFor(0.1f);
        Assert.True(acts.IsAside(Card));
        Assert.False(acts.IsActing);

        acts.CallBack();
        Assert.True(acts.IsActing);
        StepFor(1f);
        Assert.False(acts.IsAside(Card));
        Assert.False(acts.IsActing);
    }

    [Fact]
    public void EverythingCanGoFaster()
    {
        acts.Speed = 2f;
        acts.Lunge(Card, Home.Position, Home.Position + new Vector3(0f, 0f, -4f));
        StepFor(Settings.LungeSeconds / 2f);

        Assert.Equal(Home.Position.Z - 3f, Change().Position.Z, Tolerance);
        Assert.Throws<ArgumentOutOfRangeException>(() => acts.Speed = 0f);
    }

    [Fact]
    public void CalmCardsGoOnlyAShortWay()
    {
        acts.IsCalm = true;
        acts.Lunge(Card, Home.Position, Home.Position + new Vector3(0f, 0f, -4f));
        StepFor(Settings.LungeSeconds);

        Assert.Equal(Home.Position.Z - (3f * Settings.CalmShare), Change().Position.Z, Tolerance);
    }

    [Fact]
    public void EverythingCanEndAtOnce()
    {
        acts.Lunge(Card, Home.Position, default);
        acts.StepAside(Card, Vector3.One);
        StepFor(0.1f);

        acts.Clear();

        Assert.Equal(Home, Change());
    }

    [Fact]
    public void ActingMakesNoGarbage()
    {
        GarbageCheck.AssertMakesNone(() =>
        {
            acts.Lunge(Card, Home.Position, default);
            acts.Recoil(Card, Home.Position, default);
            acts.Step();
            _ = Change();
        });
    }

    private void StepFor(float seconds)
    {
        for (int step = 0; step < MathF.Round(seconds * StepsPerSecond); step++)
        {
            acts.Step();
        }
    }

    private Pose Change()
    {
        return acts.Change(Card, Home, blend: 1f);
    }
}
