// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Games.Blank.Shared;

namespace Shvlchck.Blank.Tests;

/// <summary>However many places the game gets, the player can choose each of them.</summary>
public sealed class PlaceMenusTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 4)]
    [InlineData(5, 3)]
    [InlineData(20, 3)]
    public void TheTitleScreenHasTheFirstPlacesAndTheOthersAreOnPages(int count, int expectedOnTitle)
    {
        PlaceMenus menus = Create(count);
        Assert.Equal(expectedOnTitle, menus.Title.Items.Count(item => item.Action == MenuAction.Play));
        Assert.Equal(count > expectedOnTitle, menus.Title.Items.Any(item => item.Action == MenuAction.MorePlaces));
        Assert.Equal(count > expectedOnTitle, menus.More is not null);

        List<string> found = [.. Enumerable.Range(0, expectedOnTitle).Select(line => menus.GetPlace(isOnTitle: true, line).Name)];

        while (found.Count < count)
        {
            found.AddRange(menus.More!.Items.Where(item => item.Action == MenuAction.Play).Select((_, line) => menus.GetPlace(isOnTitle: false, line).Name));
            menus.ShowNextPage();
        }

        Assert.Equal(Enumerable.Range(0, count).Select(number => $"place-{number}"), found);
    }

    [Fact]
    public void AfterTheLastPageTheFirstOneShowsAgain()
    {
        PlaceMenus menus = Create(12);
        string first = menus.More!.Items[0].Text;
        menus.ShowNextPage();
        Assert.NotEqual(first, menus.More.Items[0].Text);
        menus.ShowNextPage();
        Assert.Equal(first, menus.More.Items[0].Text);
    }

    private static PlaceMenus Create(int count)
    {
        MenusFile file = GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data")).Read(MenusFile.FileName, MenusFile.Format);
        return new PlaceMenus(file, [.. Enumerable.Range(0, count).Select(number => new SpaceEntry($"place-{number}", $"Place {number}", ""))]);
    }
}
