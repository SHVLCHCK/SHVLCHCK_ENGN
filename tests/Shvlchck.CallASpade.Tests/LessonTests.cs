// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.CallASpade.Tests;

public sealed class LessonTests
{
    [Fact]
    public void ThePreparedDealIsAsItsFileSays()
    {
        Duel duel = PreparedDeal.Deal(TestFiles.Game.Setups[0], TestFiles.Game.Lesson);

        Card[] expected =
        [
            new(CardKind.Digging, 4, Tool.Shovel), new(CardKind.Digging, 3, Tool.Shovel), new(CardKind.Heap), new(CardKind.HoneyCake),
        ];
        Assert.Equal(expected, duel.GetHand(Side.Near).ToArray().Select(card => duel.Setup.Cards[card]));
        Assert.Equal((Side.Near, 7), (duel.Turn, duel.GetHole(0).Depth));
        Assert.Equal(TestFiles.Game.Lesson.Treasures[0], duel.Setup.Treasures[duel.GetHole(0).Treasure].Name);
        Assert.True(duel.IsSameAs(PreparedDeal.Deal(TestFiles.Game.Setups[0], TestFiles.Game.Lesson)));
    }

    /// <summary>In a whole game, each rule is told once, one at a time, and only in a turn of the player.</summary>
    [Fact]
    public void EveryRuleIsToldOnce()
    {
        Duel duel = PreparedDeal.Deal(TestFiles.Game.Setups[0], TestFiles.Game.Lesson);
        Lessons lessons = new(TestFiles.Game.Lesson.Sentences);
        SideView view = new(duel.Setup, Side.Near);
        List<Lesson> told = [];

        while (!duel.IsOver)
        {
            view.Update(duel);
            lessons.Update(view);

            if (duel.Turn == Side.Far)
            {
                Assert.Null(lessons.Sentence);
            }
            else if (lessons.Current is Lesson lesson)
            {
                Assert.DoesNotContain(lesson, told);
                told.Add(lesson);

                // Asking again before a card is played keeps the same sentence.
                lessons.Update(view);
                Assert.Equal(lesson, lessons.Current);
            }

            DuelRules.Play(duel, AutomaticPlayer.Choose(duel));
        }

        Assert.Equal(Lesson.Turn, told[0]);
        Assert.Equal(Enum.GetValues<Lesson>().Order(), told.Order());
    }

    [Fact]
    public void ACardThatTheDeckDoesNotHaveIsExplained()
    {
        LessonFile wrong = TestFiles.Game.Lesson with { YourHand = ["shovel 9"] };

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => PreparedDeal.Deal(TestFiles.Game.Setups[0], wrong));

        Assert.Contains("shovel 9", exception.Message);
    }

    [Fact]
    public void AnOrderWithACardTwiceIsRefused()
    {
        DuelSetup setup = TestFiles.Game.Setups[0];
        byte[] cards = new byte[setup.Cards.Count];
        byte[] treasures = [.. Enumerable.Range(0, setup.Treasures.Count).Select(number => (byte)number)];

        Assert.Throws<ArgumentException>(() => Duel.DealPrepared(setup, cards, treasures, Side.Near));
    }
}
