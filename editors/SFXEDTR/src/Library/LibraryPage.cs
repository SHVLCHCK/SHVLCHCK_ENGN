// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The library: themes and filters on the left, and cards with pictures beside them.</summary>
internal sealed class LibraryPage(EffectLibrary library, CardPictures pictures, EditorFile file)
{
    /// <summary>The height of the two lines below a picture, in units.</summary>
    private const float CardTextHeight = 56f;

    private const float CardPadding = 8f;
    private const float ThemeLineHeight = 26f;
    private const float FavoriteMarkSize = 10f;

    private static readonly string[] WorldNames = ["2D and 3D", "2D", "3D"];
    private static readonly string[] StyleNames =
        ["Any style", .. Enum.GetValues<ArtStyleName>().Select(EffectNames.Describe)];

    private EffectTheme?[] themes = [];
    private string[] themeNames = [];
    private string[] gameNames = [];
    private int theme;
    private int world;
    private int style;
    private int game;
    private bool onlyOwn;
    private bool onlyFavorites;
    private string words = "";
    private string countText = "";
    private string problemText = "";
    private bool isFound;
    private readonly NewEffectForm form = new(library);
    private bool isMaking;
    private IReadOnlyList<ShelfEffect> unsaved = [];
    private string[] unsavedNames = [];

    public LibraryFilter Filter { get; private set; } = new();

    public IReadOnlyList<EffectCard> Cards { get; private set; } = [];

    public ShelfEffect? Hovered { get; private set; }

    /// <summary>Finds everything again after the files or what is remembered changed.</summary>
    public void Refresh()
    {
        isFound = false;
    }

    /// <summary>Describes the page.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="page">The page for one effect, which knows what is not saved.</param>
    /// <returns>Whether an effect was opened in this step.</returns>
    public bool Show(ToolScreen screen, EffectPage page)
    {
        if (!isFound)
        {
            FindThemesAndGames();
            FindCards();
        }

        ShelfEffect? opened = ShowFilters(screen, page.Unsaved);

        if (isMaking)
        {
            Hovered = null;
            screen.BeginArea("new effect", AreaSide.Rest);
            NewEffect? made = form.Show(screen, page.IsBegun, out bool wasCancelled);
            screen.EndArea();
            isMaking = made is null && !wasCancelled;

            if (made is not null)
            {
                page.OpenNew(made);
                return true;
            }
        }
        else
        {
            opened = ShowFoundCards(screen) ?? opened;
        }

        if (opened is not null)
        {
            page.Open(opened);
        }

        return opened is not null;
    }

    private ShelfEffect? ShowFoundCards(ToolScreen screen)
    {
        screen.BeginArea("cards", AreaSide.Rest);

        if (screen.SearchField("search", ref words, "Search, such as boom or night"))
        {
            FindCards();
        }

        screen.Note(countText);
        ShelfEffect? opened = ShowCards(screen);
        screen.EndArea();
        return opened;
    }

    public void ReportState(GameState state)
    {
        state.Add("search", words);
        state.Add("theme", themeNames.Length > theme ? themeNames[theme] : "");
        state.Add("found", countText);
        state.Add("problems", problemText);

        for (int index = 0; index < Cards.Count; index++)
        {
            GameState card = state.AddGroup($"card {index + 1}");
            card.Add("group", Cards[index].Group);
            card.Add("versions", string.Join(", ", Cards[index].Versions.Select(version => version.File.Name)));
        }
    }

    /// <summary>Lists what is not saved, because an effect without a file has no card yet.</summary>
    private ShelfEffect? ShowUnsaved(ToolScreen screen, IReadOnlyList<ShelfEffect> found)
    {
        if (!ReferenceEquals(found, unsaved))
        {
            unsaved = found;
            unsavedNames = [.. found.Select(effect => $"{effect.File.Name}##{effect.Name}")];
        }

        if (unsaved.Count == 0)
        {
            return null;
        }

        ShelfEffect? opened = null;
        screen.Heading("Not saved yet");

        for (int index = 0; index < unsaved.Count; index++)
        {
            opened = screen.Button(unsavedNames[index]) ? unsaved[index] : opened;
        }

        return opened;
    }

    /// <summary>Describes the left side.</summary>
    /// <returns>An effect that somebody wants to go on with, or null.</returns>
    private ShelfEffect? ShowFilters(ToolScreen screen, IReadOnlyList<ShelfEffect> unsaved)
    {
        screen.BeginArea("library", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
        screen.ToggleButton("New effect", ref isMaking);
        screen.Hint("Begins an effect of your own, with nothing, with a part that is ready, or with a copy.");
        ShelfEffect? opened = ShowUnsaved(screen, unsaved);
        screen.Heading("Themes");
        bool isChanged = screen.List("themes", themeNames, ref theme, (themeNames.Length * ThemeLineHeight) + CardPadding);
        screen.Heading("Show only");
        isChanged |= screen.Choice("For", WorldNames, ref world);
        screen.Hint("Where an effect works: in flat games, or in games with depth.");
        isChanged |= screen.Choice("Style", StyleNames, ref style);
        screen.Hint("The art style that an effect was made for. All of them can be drawn in the other two as well.");
        isChanged |= screen.Choice("Used by", gameNames, ref game);
        screen.Hint("What a game has a copy of.");
        isChanged |= screen.CheckBox("My own", ref onlyOwn);
        screen.Hint("What you saved as a new effect.");
        isChanged |= screen.CheckBox("Favorites", ref onlyFavorites);

        if (problemText.Length > 0)
        {
            screen.Heading("Files with mistakes");
            screen.Note(problemText);
        }

        screen.EndArea();

        if (isChanged)
        {
            FindCards();
            isMaking = false;
        }

        return opened;
    }

    private ShelfEffect? ShowCards(ToolScreen screen)
    {
        float spacing = screen.Style.Sizes.Spacing;
        float free = screen.GetFreeWidth();
        int columns = Math.Max(1, (int)((free + spacing) / (file.LeastCardWidth + spacing)));
        float width = MathF.Max(1f, MathF.Floor((free - (spacing * (columns - 1))) / columns));
        float pictureHeight = (width - (2f * CardPadding)) * file.CardPictureHeight / file.CardPictureWidth;
        ShelfEffect? opened = null;
        Hovered = null;

        for (int index = 0; index < Cards.Count; index++)
        {
            if (index % columns != 0)
            {
                screen.SameLine();
            }

            EffectCard card = Cards[index];

            // Cards of two themes can have the same name.
            screen.BeginNames((int)card.Cover.File.Theme);
            OwnControl control = screen.AddOwnControl(card.Group, width, MathF.Max(0f, pictureHeight) + CardTextHeight + (2f * CardPadding));
            screen.EndNames();
            PaintCard(screen, card, control);

            if (control.IsHovered || control.HasFocus)
            {
                Hovered = card.Cover;
            }

            if (control.WasClicked)
            {
                opened = card.Cover;
            }
        }

        return opened;
    }

    private void PaintCard(ToolScreen screen, EffectCard card, OwnControl control)
    {
        PanelColors colors = screen.Style.Colors;
        screen.PaintBox(control.Area, control.IsHeld ? colors.Pressed : control.IsHovered ? colors.Hovered : colors.Button, hasRoundCorners: true);
        ScreenArea inner = control.Area.Shrink(CardPadding * screen.Scale);

        if (inner.IsEmpty)
        {
            return;
        }

        SpriteSheet picture = pictures.GetPicture(card.Cover);
        Vector2 size = new(inner.Width, inner.Width * file.CardPictureHeight / file.CardPictureWidth);
        Vector2 corner = new(inner.Left, inner.Top);
        screen.PaintSprite(new Sprite(picture) { Position = new Vector3(corner + (size / 2f), 0f), Size = size });
        Vector2 textPlace = corner + new Vector2(0f, size.Y + (CardPadding * screen.Scale));
        screen.PaintText(card.Group, textPlace);
        screen.PaintText(card.CountText, textPlace + new Vector2(0f, CardTextHeight / 2f * screen.Scale), colors.FaintText);

        if (card.Versions.Any(version => library.Memory.Favorites.Contains(version.Name)))
        {
            float mark = FavoriteMarkSize * screen.Scale;
            screen.PaintBox(new ScreenArea(inner.Right - mark, textPlace.Y + (mark / 2f), mark, mark), file.FavoriteColor, hasRoundCorners: true);
        }
    }

    private void FindThemesAndGames()
    {
        EffectTheme? chosenTheme = themes.ElementAtOrDefault(theme);
        string? chosenGame = gameNames.ElementAtOrDefault(game);

        // A theme without effects would only be a dead end.
        themes = [null, .. library.Effects.Select(effect => (EffectTheme?)effect.File.Theme).Distinct().Order()];
        themeNames = [.. themes.Select(found => found is EffectTheme name ? EffectNames.Describe(name) : "Everything")];
        gameNames = ["Any game, or none", .. library.Games.Select(found => found.Title)];
        theme = Math.Max(0, Array.IndexOf(themes, chosenTheme));
        game = Math.Max(0, Array.IndexOf(gameNames, chosenGame));
        problemText = string.Join("\n", library.Problems);
    }

    private void FindCards()
    {
        Filter = new LibraryFilter
        {
            Words = words,
            Theme = themes[theme],
            World = world == 0 ? null : (EffectWorld)(world - 1),
            Style = style == 0 ? null : (ArtStyleName)(style - 1),
            OnlyOwn = onlyOwn,
            OnlyFavorites = onlyFavorites,
            Game = game == 0 ? null : library.Games[game - 1],
        };
        Cards = Filter.FindCards(library);
        int versions = Cards.Sum(card => card.Versions.Count);
        countText = Cards.Count == 0
            ? "Nothing fits. Take away a word or a filter."
            : $"{Cards.Count} {(Cards.Count == 1 ? "effect" : "effects")} with {versions} {(versions == 1 ? "version" : "versions")}. Click one to open it.";
        isFound = true;
    }
}
