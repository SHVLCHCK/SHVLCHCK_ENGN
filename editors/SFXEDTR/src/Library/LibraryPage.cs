// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>One half of the library, with filters on the left and cards with pictures beside them: what can be seen, or what is only heard.</summary>
/// <param name="library">All effects.</param>
/// <param name="pictures">The pictures on the cards.</param>
/// <param name="file">The sizes of the page.</param>
/// <param name="hasSounds">Whether it has the effects that are only heard. An effect says itself what it is, so no list has to be kept.</param>
internal sealed class LibraryPage(EffectLibrary library, CardPictures pictures, EditorFile file, bool hasSounds)
{
    /// <summary>The height of the two lines below a picture, in units.</summary>
    private const float CardTextHeight = 56f;

    private const float CardPadding = 8f;
    private const float ThemeLineHeight = 26f;
    private const float FavoriteMarkSize = 10f;

    /// <summary>"Everything" and one theme. Then there is nothing to choose.</summary>
    private const int NamesWithOneTheme = 2;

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
    private readonly NewEffectForm form = new(library, hasSounds);
    private bool isMaking;
    private IReadOnlyList<ShelfEffect> allUnsaved = [];
    private ShelfEffect[] unsaved = [];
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
            screen.BeginArea(hasSounds ? "new sound" : "new effect", AreaSide.Rest);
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
        screen.BeginArea(hasSounds ? "sound cards" : "cards", AreaSide.Rest);

        if (screen.SearchField("search", ref words, hasSounds ? "Search, such as rain or metal" : "Search, such as boom or night"))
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
        if (!ReferenceEquals(found, allUnsaved))
        {
            allUnsaved = found;
            unsaved = [.. found.Where(effect => effect.File.IsOnlyHeard == hasSounds)];
            unsavedNames = [.. unsaved.Select(effect => $"{effect.File.Name}##{effect.Name}")];
        }

        if (unsaved.Length == 0)
        {
            return null;
        }

        ShelfEffect? opened = null;
        screen.Heading("Not saved yet");

        for (int index = 0; index < unsaved.Length; index++)
        {
            opened = screen.Button(unsavedNames[index]) ? unsaved[index] : opened;
        }

        return opened;
    }

    /// <summary>Describes the left side.</summary>
    /// <returns>An effect that somebody wants to go on with, or null.</returns>
    private ShelfEffect? ShowFilters(ToolScreen screen, IReadOnlyList<ShelfEffect> unsaved)
    {
        screen.BeginArea(hasSounds ? "sounds" : "library", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
        ShowNewButton(screen);
        ShelfEffect? opened = ShowUnsaved(screen, unsaved);
        bool isChanged = false;

        if (!hasSounds || themeNames.Length > NamesWithOneTheme)
        {
            screen.Heading("Themes");
            isChanged = screen.List("themes", themeNames, ref theme, (themeNames.Length * ThemeLineHeight) + CardPadding);
        }

        if (hasSounds)
        {
            ShowSoundSwitch(screen);
        }

        screen.Heading("Show only");

        if (!hasSounds)
        {
            isChanged |= ShowLookFilters(screen);
        }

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

    private void ShowNewButton(ToolScreen screen)
    {
        if (hasSounds)
        {
            screen.ToggleButton("New sound", ref isMaking);
            screen.Hint("Begins a sound of your own with a copy of another one.");
        }
        else
        {
            screen.ToggleButton("New effect", ref isMaking);
            screen.Hint("Begins an effect of your own, with nothing, with a part that is ready, or with a copy.");
        }
    }

    /// <summary>Describes the filters that say nothing about a sound, because it works everywhere and has no look.</summary>
    private bool ShowLookFilters(ToolScreen screen)
    {
        bool isChanged = screen.Choice("For", WorldNames, ref world);
        screen.Hint("Where an effect works: in flat games, or in games with depth.");
        isChanged |= screen.Choice("Style", StyleNames, ref style);
        screen.Hint("The art style that an effect was made for. All of them can be drawn in the other two as well.");
        return isChanged;
    }

    /// <summary>Describes the same switch that is below an effect, for somebody who wants to look around in silence.</summary>
    private void ShowSoundSwitch(ToolScreen screen)
    {
        bool isOn = library.Memory.HasSound;

        if (screen.CheckBox("Sound", ref isOn))
        {
            library.Remember(library.Memory with { HasSound = isOn });
        }

        screen.Hint("Lets a card be heard while the mouse rests on it.");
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
        themes = [null, .. library.Effects.Where(effect => effect.File.IsOnlyHeard == hasSounds).Select(effect => (EffectTheme?)effect.File.Theme).Distinct().Order()];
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
            OnlyHeard = hasSounds,
            Words = words,
            Theme = themes[theme],
            World = world == 0 ? null : (EffectWorld)(world - 1),
            Style = style == 0 ? null : (ArtStyleName)(style - 1),
            OnlyOwn = onlyOwn,
            OnlyFavorites = onlyFavorites,
            Game = game == 0 ? null : library.Games[game - 1],
        };
        Cards = Filter.FindCards(library);
        countText = Cards.Count == 0 ? DescribeNothing() : DescribeCount();
        isFound = true;
    }

    private string DescribeCount()
    {
        int versions = Cards.Sum(card => card.Versions.Count);
        string kind = (hasSounds, Cards.Count) switch
        {
            (true, 1) => "sound",
            (true, _) => "sounds",
            (false, 1) => "effect",
            _ => "effects",
        };
        string whatToDo = hasSounds ? "Rest the mouse on one to hear it, and click it to open it." : "Click one to open it.";
        return $"{Cards.Count} {kind} with {versions} {(versions == 1 ? "version" : "versions")}. {whatToDo}";
    }

    /// <summary>Says that nothing fits, and also when the words fit something on the other page.</summary>
    private string DescribeNothing()
    {
        bool isOnOtherPage = new LibraryFilter { OnlyHeard = !hasSounds, Words = words }.FindCards(library).Count > 0;
        return (isOnOtherPage, hasSounds) switch
        {
            (false, _) => "Nothing fits. Take away a word or a filter.",
            (true, false) => "Nothing fits here, but something on the page Sounds does.",
            _ => "Nothing fits here, but something on the page Library does.",
        };
    }
}
