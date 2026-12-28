// 261228_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Saving;
using Shvlchck.SavedGames;

namespace Shvlchck.CallASpade.Tests.Saving;

/// <summary>Counts the honey jars on grandmother's shelf.</summary>
public sealed class JarTests
{
    private const int JarsAtFirst = 3;
    private static readonly Guest Badger = TestFiles.Game.Guests.Single(guest => guest.TakesJar);

    [Fact]
    public void OnlyTheBadgerTakesJars()
    {
        Assert.Equal("The badger", Badger.Name);
    }

    [Fact]
    public void AJarIsGoneForEachLostGameOfTheEveningAgainstTheBadger()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        EveningBook book = new(files);
        Guest baker = TestFiles.Game.Guests[0];

        book.Finish(Match(isEvening: true), baker, isWon: false);
        book.Finish(Match(isEvening: false), Badger, isWon: false);
        book.Finish(Match(isEvening: true), Badger, isWon: true);
        Assert.Equal(JarsAtFirst, book.CountJars(JarsAtFirst));

        book.Finish(Match(isEvening: true), Badger, isWon: false);
        book.Finish(Match(isEvening: true), Badger, isWon: false);
        Assert.Equal(1, book.CountJars(JarsAtFirst));
        Assert.Equal(1, new EveningBook(files).CountJars(JarsAtFirst));
    }

    [Fact]
    public void AnEmptyShelfStaysEmptyAndANewEveningFillsIt()
    {
        EveningBook book = new(PlayerFiles.InMemory());

        for (int game = 0; game < JarsAtFirst + 2; game++)
        {
            book.Finish(Match(isEvening: true), Badger, isWon: false);
        }

        Assert.Equal(0, book.CountJars(JarsAtFirst));

        book.BeginEveningAgain();

        Assert.Equal(JarsAtFirst, book.CountJars(JarsAtFirst));
    }

    [Fact]
    public void ADamagedNumberNeverPutsMoreJarsOnTheShelfThanThereAre()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        GameMemory memory = new();
        memory.SetNumber("jars-lost", -5);
        new SaveSlots(files, count: 1).Save(0, memory, new SavedPlace("Call a Spade", "table", 0f, 0f, "none"));
        EveningBook book = new(files);
        Assert.Equal(JarsAtFirst, book.CountJars(JarsAtFirst));

        book.Finish(Match(isEvening: true), Badger, isWon: false);

        Assert.Equal(JarsAtFirst - 1, book.CountJars(JarsAtFirst));
    }

    private static MatchSetup Match(bool isEvening)
    {
        return new MatchSetup(Opponent: 4, Cards: 4, Lender: null, isEvening, IsLesson: false);
    }
}
