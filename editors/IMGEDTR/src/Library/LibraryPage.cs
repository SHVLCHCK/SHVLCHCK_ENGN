// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>One tab of the library: kinds and filters on the left, and cards with pictures beside them. Each tab keeps its own search and its own chosen picture.</summary>
/// <param name="shelf">All pictures.</param>
/// <param name="pictures">The pictures on the cards.</param>
/// <param name="painter">Draws them.</param>
/// <param name="file">The sizes of the page.</param>
/// <param name="page">Says when the page that shows all pictures is old.</param>
/// <param name="isReserved">Whether it has our main characters, and only those.</param>
/// <param name="isNew">Whether it has the pictures that somebody still has to look at, and only those.</param>
internal sealed class LibraryPage(
    PictureShelf shelf, CardPictures pictures, PicturePainter painter, EditorFile file, PageCheck page, bool isReserved, bool isNew = false)
{
    private const float KindLineHeight = 26f;

    /// <summary>The frame around the list of kinds.</summary>
    private const float KindsPadding = 8f;

    private static readonly PictureKind[] Kinds = Enum.GetValues<PictureKind>();

    private PictureStyle[] styles = [];
    private readonly PictureView[] views = Enum.GetValues<PictureView>();
    private readonly PictureTheme[] themes = Enum.GetValues<PictureTheme>();
    private readonly Dictionary<string, string> notes = [];
    private string[] kindNames = [];
    private string[] styleNames = [];
    private string[] viewNames = [];
    private string[] themeNames = [];
    private string words = "";
    private int kind;
    private int style;
    private int view;
    private int theme;
    private string countText = "";
    private bool isFound;

    /// <summary>The picture whose card has to come into sight, or null.</summary>
    private LibraryPicture? wantedInSight;

    public PictureSearch Search { get; private set; } = new() { Filter = new PictureFilter { IsForReserved = isReserved, IsForNew = isNew } };

    /// <summary>What the page shows above the kinds, or null for nothing.</summary>
    public Action<ToolScreen>? ShowOnTop { get; init; }

    /// <summary>The pictures whose cards are on the page.</summary>
    public IReadOnlyList<LibraryPicture> Found { get; private set; } = [];

    /// <summary>The picture that is large on the right. It is the first one until somebody chooses another.</summary>
    public LibraryPicture? Chosen { get; private set; }

    /// <summary>Describes the left side and the cards.</summary>
    public void Show(ToolScreen screen)
    {
        FindFirst();
        ShowFilters(screen);
    }

    /// <summary>Goes on with the library as it is now.</summary>
    /// <param name="wanted">The picture to choose, or null for the one that is chosen already.</param>
    public void Refresh(string? wanted)
    {
        FindFirst();

        // A picture of another tab is none to choose here.
        if (wanted is not null && (shelf.Pictures.FindByName(wanted) is not LibraryPicture added || !new PictureFilter { IsForReserved = isReserved, IsForNew = isNew }.Fits(added)))
        {
            wanted = null;
        }

        string? name = wanted ?? Chosen?.Name;
        int before = Math.Max(0, Found.ToList().FindIndex(picture => picture.Name == Chosen?.Name));
        NameFilters();
        DescribeCards();
        FindPictures();
        LibraryPicture? found = Found.FirstOrDefault(picture => picture.Name == name);

        if (found is null && wanted is not null)
        {
            // The words that found the first picture need not find the new one.
            TakeFiltersAway();
            found = Found.FirstOrDefault(picture => picture.Name == name);
        }

        // A search can hide the chosen picture, which stays chosen. One that left this tab gives its place to the next.
        LibraryPicture? hidden = shelf.Pictures.Pictures.FirstOrDefault(
            picture => picture.Name == name && new PictureFilter { IsForReserved = isReserved, IsForNew = isNew }.Fits(picture));
        Chosen = found ?? hidden ?? (Found.Count > 0 ? Found[Math.Min(before, Found.Count - 1)] : null);
        wantedInSight = found ?? wantedInSight;
    }

    private void FindFirst()
    {
        if (isFound)
        {
            return;
        }

        NameFilters();
        DescribeCards();
        FindPictures();
        Chosen = Found.Count > 0 ? Found[0] : null;
        isFound = true;
    }

    /// <summary>Describes the search and the cards, in all the room that is left.</summary>
    public void ShowFound(ToolScreen screen)
    {
        screen.BeginArea("found", AreaSide.Rest, options: AreaOptions.NoPadding);

        // The search stays where it is while the cards scroll.
        screen.BeginArea("search area", AreaSide.Top, file.SearchHeight, options: AreaOptions.FixedSize | AreaOptions.NoLine);

        if (screen.SearchField("search", ref words, "Search, such as tree or chest"))
        {
            FindPictures();
        }

        screen.Note(countText);
        screen.EndArea();
        screen.BeginArea((isNew, isReserved) switch { (true, _) => "new cards", (_, true) => "reserved cards", _ => "cards" }, AreaSide.Rest);

        if (Found.Count == 0 && Search.IsNarrow && screen.Button("Take the filters away##cards"))
        {
            TakeFiltersAway();
        }

        ShowCards(screen);
        screen.EndArea();
        screen.EndArea();
    }

    public void ReportState(GameState state)
    {
        state.Add("search", words);
        state.Add("kind", kindNames.Length > 0 ? kindNames[kind] : "");
        state.Add("found", countText);
        state.Add("pictures", string.Join(", ", Found.Select(picture => picture.Name)));
        state.Add("chosen", Chosen?.Name);
    }

    private void ShowFilters(ToolScreen screen)
    {
        screen.BeginArea("library", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
        ShowOnTop?.Invoke(screen);
        screen.Heading("Kinds");
        bool isChanged = screen.List("kinds", kindNames, ref kind, (kindNames.Length * KindLineHeight) + KindsPadding);
        screen.Heading("Show only");
        isChanged |= screen.Choice("Style", styleNames, ref style);
        screen.Hint("Two styles do not fit into one game, so choose one of them first.");
        isChanged |= screen.Choice("Seen", viewNames, ref view);
        screen.Hint("From where a picture is seen: for maps, for worlds from the side, or for worlds in 3D.");
        isChanged |= screen.Choice("Fits into", themeNames, ref theme);
        screen.Hint("The places for which a picture was made.");

        if (isChanged)
        {
            FindPictures();
        }

        screen.BeginDisabled(!Search.IsNarrow);

        if (screen.Button("Take the filters away"))
        {
            TakeFiltersAway();
        }

        screen.EndDisabled();
        page.Show(screen);
        screen.EndArea();
    }

    private void ShowCards(ToolScreen screen)
    {
        CardSizes sizes = screen.MeasureCards(file.LeastCardWidth, file.CardPictureShape);

        for (int index = 0; index < Found.Count; index++)
        {
            LibraryPicture picture = Found[index];
            ShownCard shown = screen.Card(picture.Card.Name, notes[picture.Name], index, sizes, picture == Chosen);

            if (picture == wantedInSight)
            {
                screen.ScrollTo(shown.Control.Area);
                wantedInSight = null;
            }

            if (shown.Control.WasClicked)
            {
                Chosen = picture;
            }

            if (shown.IsVisible)
            {
                painter.PaintOnCard(screen, picture.Card, pictures.Get(picture), shown.Picture);
            }

            if (shown.Control.IsHovered || shown.Control.HasFocus || picture == Chosen)
            {
                pictures.Move(picture);
            }
        }
    }

    private void DescribeCards()
    {
        foreach (LibraryPicture picture in shelf.Pictures.Pictures)
        {
            notes[picture.Name] = picture.Card.IsNew == true ? $"New. {DescribeLook(picture.Card)}" : DescribeLook(picture.Card);
        }
    }

    private void TakeFiltersAway()
    {
        words = "";
        (kind, style, view, theme) = (0, 0, 0, 0);
        FindPictures();
    }

    private void FindPictures()
    {
        Search = new PictureSearch
        {
            Words = words,
            Filter = new PictureFilter
            {
                IsForReserved = isReserved,
                IsForNew = isNew,
                Kind = kind == 0 ? null : Kinds[kind - 1],
                Style = style == 0 ? null : styles[style - 1],
                View = view == 0 ? null : views[view - 1],
                Theme = theme == 0 ? null : themes[theme - 1],
            },
        };
        Found = Search.Find(shelf.Pictures);
        wantedInSight = Found.Count > 0 ? Found[0] : null;
        NameKinds();
        countText = Found.Count switch
        {
            0 => DescribeNothing(),
            1 => "1 picture.",
            _ => $"{Found.Count} pictures. Click one to see it large.",
        };

        if (isNew && Found.Count > 0 && !shelf.IsPacked)
        {
            countText += " Drag a PNG file onto the window to add one.";
        }
    }

    /// <summary>Writes beside each kind how many pictures of it fit the search and the other filters.</summary>
    private void NameKinds()
    {
        IReadOnlyList<LibraryPicture> all = (Search with { Filter = Search.Filter with { Kind = null } }).Find(shelf.Pictures);
        kindNames = [$"Everything ({all.Count})", .. Kinds.Select(name => $"{PictureWords.DescribeAll(name)} ({all.Count(picture => picture.Card.Kind == name)})")];
    }

    private void NameFilters()
    {
        PictureStyle? chosenStyle = style == 0 ? null : styles[style - 1];
        styles = [.. shelf.Pictures.Pictures.Select(picture => picture.Card.Style).Distinct().Order()];
        style = chosenStyle is PictureStyle wanted ? Array.IndexOf(styles, wanted) + 1 : 0;
        styleNames = ["any style", .. styles.Select(PictureWords.Describe)];
        viewNames = ["from anywhere", .. views.Select(PictureWords.Describe)];
        themeNames = ["any place", .. themes.Select(name => PictureWords.GetCommandWord(name))];
    }

    /// <summary>Says that nothing fits, and also when the other tab has something.</summary>
    private string DescribeNothing()
    {
        if (isNew)
        {
            return "No new picture fits. Take away a word or a filter.";
        }

        bool isInOtherTab = (Search with { Filter = Search.Filter with { IsForReserved = !isReserved } }).Find(shelf.Pictures).Count > 0;
        return (isInOtherTab, isReserved) switch
        {
            (false, _) => "No picture fits. Take away a word or a filter.",
            (true, false) => "No picture fits here, but one in the tab Reserved does.",
            _ => "No picture fits here, but one in the tab All does.",
        };
    }

    private static string DescribeLook(PictureCard card)
    {
        string style = PictureWords.Describe(card.Style);
        return $"{char.ToUpperInvariant(style[0])}{style[1..]}, {PictureWords.Describe(card.View)}";
    }
}
