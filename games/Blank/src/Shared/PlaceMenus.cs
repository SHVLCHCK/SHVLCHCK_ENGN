// 270101_code
// 270101_documentation
using Shvlchck.Menus;

namespace Shvlchck.Games.Blank.Shared;

/// <summary>Writes the lines for the places into the title screen, and those without room there into a menu with pages.</summary>
internal sealed class PlaceMenus
{
    private const int MostOnTitle = 4;
    private const int MostOnPage = 6;

    private readonly MenusFile menus;
    private readonly SpaceEntry[] onTitle;
    private readonly SpaceEntry[][] pages;
    private int page;

    /// <param name="menus">The menus, as they are in the file.</param>
    /// <param name="places">All places that the player can choose.</param>
    public PlaceMenus(MenusFile menus, IReadOnlyList<SpaceEntry> places)
    {
        this.menus = menus;

        // With too many places, one line is for the menu with the others.
        onTitle = [.. places.Take(places.Count > MostOnTitle ? MostOnTitle - 1 : MostOnTitle)];
        pages = [.. places.Skip(onTitle.Length).Chunk(MostOnPage)];
    }

    /// <summary>The title screen with its places.</summary>
    public MenuScreen<MenuAction> Title => AddLines(menus.Title, onTitle, pages.Length > 0);

    /// <summary>The page with more places that shows now, or null when the title screen has all of them.</summary>
    public MenuScreen<MenuAction>? More => pages.Length == 0 ? null : AddLines(menus.MorePlaces, pages[page], pages.Length > 1);

    /// <summary>Gives the place of a line.</summary>
    public SpaceEntry GetPlace(bool isOnTitle, int line)
    {
        return (isOnTitle ? onTitle : pages[page])[line];
    }

    public void ShowFirstPage()
    {
        page = 0;
    }

    /// <summary>After the last page, the first one shows again.</summary>
    public void ShowNextPage()
    {
        page = (page + 1) % pages.Length;
    }

    private MenuScreen<MenuAction> AddLines(MenuScreen<MenuAction> menu, SpaceEntry[] places, bool hasMore)
    {
        IEnumerable<MenuItem<MenuAction>> lines = places.Select(place => new MenuItem<MenuAction> { Text = place.Title, Action = MenuAction.Play });

        if (hasMore)
        {
            lines = lines.Append(new MenuItem<MenuAction> { Text = menus.MorePlacesText, Action = MenuAction.MorePlaces });
        }

        return menu with { Items = [.. lines, .. menu.Items] };
    }
}
