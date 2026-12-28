// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Showing;

namespace Shvlchck.CallASpade.Tests;

/// <summary>When a guest says something during a game, and what.</summary>
public sealed class GuestChatterTests
{
    private static readonly LinesFile Always = TestFiles.Game.Lines with { SharePercent = 100 };
    private static readonly Guest Baker = TestFiles.Game.Guests[0];
    private static readonly GuestLines Lines = TestFiles.Game.Lines.Guests["The baker"];

    [Fact]
    public void ALineSaysWhoTookTheTreasureAndGoesAway()
    {
        GuestChatter chatter = new(Always, Baker, seed: 1);

        chatter.React(Takes(ComputerPlayer.ItsSide), CardKind.Digging);
        Assert.Contains(chatter.Line!, Lines.Takes);
        chatter.Step(Always.Seconds + 0.1f);

        Assert.Null(chatter.Line);
    }

    [Fact]
    public void AfterALineSomeCardsArePlayedBeforeTheNextOne()
    {
        GuestChatter chatter = new(Always, Baker, seed: 1);
        chatter.React(Takes(Side.Near), CardKind.Digging);
        chatter.Stop();

        for (int card = 0; card < Always.CardsBetween; card++)
        {
            chatter.React(Takes(Side.Near), CardKind.Digging);
            Assert.Null(chatter.Line);
        }

        chatter.React(Takes(Side.Near), CardKind.Digging);
        Assert.NotNull(chatter.Line);
    }

    [Fact]
    public void TheSameLineIsNeverSaidTwiceInARow()
    {
        GuestChatter chatter = new(Always with { CardsBetween = 1 }, Baker, seed: 1);
        string? before = null;

        for (int count = 0; count < 40; count++)
        {
            chatter.React(Takes(ComputerPlayer.ItsSide), CardKind.Digging);
            chatter.React(Takes(ComputerPlayer.ItsSide), CardKind.Digging);
            Assert.NotEqual(before, chatter.Line);
            before = chatter.Line;
        }
    }

    [Fact]
    public void AnOrdinaryCardGetsNoWordAndNeitherDoesANeverSpeakingGuest()
    {
        GuestChatter chatter = new(Always, Baker, seed: 1);
        chatter.React(new PlayOutcome { Side = Side.Near }, CardKind.Digging);
        Assert.Null(chatter.Line);

        GuestChatter quiet = new(TestFiles.Game.Lines with { SharePercent = 0 }, Baker, seed: 1);
        quiet.React(Takes(Side.Near), CardKind.Digging);
        Assert.Null(quiet.Line);
    }

    [Fact]
    public void TheJarsAreOnlySpokenOfWhenSomeAreGone()
    {
        Guest badger = TestFiles.Game.Guests[4];
        GuestChatter chatter = new(Always, badger, seed: 1);

        chatter.Begin(jarsLost: 0);
        Assert.Null(chatter.Line);
        chatter.Begin(jarsLost: 2);

        Assert.Contains(chatter.Line!, TestFiles.Game.Lines.Guests[badger.Name].Jars!);
    }

    private static PlayOutcome Takes(Side side)
    {
        HoleChanges holes = default;
        holes[0] = new HoleChange(HoleChangeKind.Takes, Dug: 7, Depth: 7, Worth: 2);
        return new PlayOutcome { Side = side, Holes = holes };
    }
}
