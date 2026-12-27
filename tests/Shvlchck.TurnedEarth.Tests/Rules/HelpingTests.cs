// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using static Shvlchck.TurnedEarth.Tests.DrawnBattle;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>Honey cakes and the whistle.</summary>
public sealed class HelpingTests
{
    private const int First = 0;
    private const int Second = 1;
    private const int Third = 2;

    [Fact]
    public void ACakeGivesHeartsBackButNeverMoreThanThereWere()
    {
        Battle battle = Create("AB.c", Feeder("A"), Somebody("B", hearts: 5), Somebody("c"));
        Assert.Equal(Refusal.TargetHasAllHearts, Check(battle, BattleCommand.Feed(First, Second)));
        battle.TakeHearts(Second, 1);
        Assert.Equal(1, Specials.ForeseeFeed(battle, First, Second));

        Do(battle, BattleCommand.Feed(First, Second));

        Assert.Equal((5, 1), (battle.GetPiece(Second).Hearts, battle.GetPiece(First).UsesLeft));
        Assert.True(battle.GetPiece(First).IsFinished);
    }

    [Fact]
    public void ThereAreOnlySoManyCakes()
    {
        Battle battle = Create("AB.c", Feeder("A"), Somebody("B", hearts: 9), Somebody("c"));
        battle.TakeHearts(Second, 8);

        for (int cake = 0; cake < 2; cake++)
        {
            Do(battle, BattleCommand.Feed(First, Second));
            EndTurn(EndTurn(battle));
        }

        Assert.Equal(5, battle.GetPiece(Second).Hearts);
        Assert.Equal(Refusal.NothingIsLeft, Check(battle, BattleCommand.Feed(First, Second)));
    }

    [Theory]
    [InlineData("A.Bc", Second, nameof(Refusal.TargetIsNotBeside))]
    [InlineData("BA.c", First, nameof(Refusal.TargetIsNotFriend))]
    [InlineData("BAc.", Third, nameof(Refusal.TargetIsNotFriend))]
    [InlineData("BA.c", 9, nameof(Refusal.NobodyThere))]
    public void ACakeIsForAFriendRightBeside(string drawing, int target, string refusal)
    {
        Battle battle = Create(drawing, Feeder("A"), Somebody("B"), Somebody("c"));

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            battle.TakeHearts(piece, 1);
        }

        Assert.Equal(refusal, Check(battle, BattleCommand.Feed(First, target)).ToString());
    }

    [Fact]
    public void AWhistleGivesAFinishedFriendAnotherTurn()
    {
        Battle battle = Create("A..B...c", Whistler("A"), Somebody("B"), Somebody("c"));
        Assert.Equal(Refusal.TargetIsNotFinished, Check(battle, BattleCommand.Whistle(First, Second)));
        Do(battle, BattleCommand.Go(Second, new GridPlace(6, 0)));
        Do(battle, BattleCommand.Strike(Second, Third));

        Do(battle, BattleCommand.Whistle(First, Second));

        Assert.Equal((false, false), (battle.GetPiece(Second).IsFinished, battle.GetPiece(Second).HasGone));
        Assert.Equal(Refusal.HasNotGone, Check(battle, BattleCommand.TakeBack(Second)));
        Do(battle, BattleCommand.Strike(Second, Third));
        Assert.Equal((1, Side.Raiders), (battle.GetPiece(Third).Hearts, battle.Turn));
    }

    [Fact]
    public void AWhistleNeedsRestForARound()
    {
        Battle battle = Create("AB.c", Whistler("A"), Somebody("B"), Somebody("c"));
        Do(battle, BattleCommand.Finish(Second));
        Do(battle, BattleCommand.Whistle(First, Second));
        EndTurn(EndTurn(battle));
        Do(battle, BattleCommand.Finish(Second));
        Assert.Equal((2, Refusal.NeedsRest), (battle.Round, Check(battle, BattleCommand.Whistle(First, Second))));

        EndTurn(EndTurn(battle));
        Do(battle, BattleCommand.Finish(Second));

        Assert.Equal((3, Refusal.None), (battle.Round, Check(battle, BattleCommand.Whistle(First, Second))));
    }

    /// <summary>A whistle lets a friend strike again out of a ditch, but does not get them out of it.</summary>
    [Fact]
    public void AWhistleDoesNotFreeAnybodyFromADitch()
    {
        Battle battle = EndTurn(Create("-Bc.A", Whistler("A"), Somebody("B"), Somebody("c", pushes: true)));
        Do(battle, BattleCommand.Strike(Third, Second));
        Do(battle, BattleCommand.Finish(Second));

        Do(battle, BattleCommand.Whistle(First, Second));

        Assert.Equal(Refusal.IsHeld, Check(battle, BattleCommand.Go(Second, new GridPlace(1, 0))));
    }

    [Fact]
    public void AWhistleWakesNobodyWhoIsDazed()
    {
        Battle battle = Create("B.^cA", Whistler("A"), Charger("B"), Somebody("c"));
        Do(battle, BattleCommand.Strike(Second, Third));

        Assert.Equal(Refusal.IsDazed, Check(battle, BattleCommand.Whistle(First, Second)));
    }

    [Fact]
    public void NobodyWithoutASpecialHelps()
    {
        Battle battle = Create("AB.c", Somebody("A"), Somebody("B"), Somebody("c"));

        Assert.Equal(Refusal.CannotDoThat, Check(battle, BattleCommand.Feed(First, Second)));
        Assert.Equal(Refusal.CannotDoThat, Check(battle, BattleCommand.Whistle(First, Second)));
    }

    private static Refusal Check(Battle battle, BattleCommand command)
    {
        return new BattleRules(battle.Setup).Check(battle, command);
    }

    private static void Do(Battle battle, BattleCommand command)
    {
        new BattleRules(battle.Setup).Do(battle, command);
    }

    private static Battle EndTurn(Battle battle)
    {
        Do(battle, BattleCommand.EndTurn);
        return battle;
    }
}
