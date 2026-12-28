// 261227_code
// 261227_documentation
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Menus;

namespace Shvlchck.Games.WellSpoken;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Title,
    Reading,

    /// <summary>The page with everything that was said so far.</summary>
    Said,
    Paused,

    /// <summary>The story is over.</summary>
    Ended,
}

/// <summary>Leads from the title screen into the story and back. It knows nothing about scenes, pictures or sounds.</summary>
internal sealed class GameFlow
{
    private readonly MenusFile menus;
    private readonly Func<bool> hasStory;

    /// <summary>The name of the last ending, or null before the first one.</summary>
    private string? ending;

    /// <param name="menus">The menus.</param>
    /// <param name="settings">What the player can change.</param>
    /// <param name="hasStory">Says whether a story was saved that can go on.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, SettingsKeeper settings, Func<bool> hasStory)
    {
        this.menus = menus;
        this.hasStory = hasStory;
        Settings = settings;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        _ = CreateMenu(GameScreen.Paused);

        foreach (MenuScreen<MenuAction> ended in menus.Ended.Values)
        {
            _ = CreateMenu(ended);
        }

        Open(GameScreen.Title);
    }

    public SettingsKeeper Settings { get; }

    public GameScreen Screen { get; private set; }

    /// <summary>The menu on the screen, or null while there is none.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    /// <summary>
    /// What the player chose in the last step that the story has to do, or null. It is <see cref="MenuAction.NewStory"/>,
    /// <see cref="MenuAction.ContinueStory"/> or <see cref="MenuAction.GoBack"/>.
    /// </summary>
    public MenuAction? StoryRequest { get; private set; }

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>Steps the menu, or opens the pause when the player wants it.</summary>
    /// <returns>True when the story or the page goes on in this step, so that one button press never does two things.</returns>
    public bool Step(in MenuInput input)
    {
        StoryRequest = null;
        AreLicensesRequested = false;

        if (Menu is not null)
        {
            StepMenu(Menu, input);
            return false;
        }

        if (Screen == GameScreen.Said && (input.IsBackPressed || input.IsPausePressed))
        {
            Open(GameScreen.Reading);
            return false;
        }

        if (Screen == GameScreen.Reading && (input.IsPausePressed || input.WasFocusLost))
        {
            Open(GameScreen.Paused);
            return false;
        }

        return true;
    }

    /// <summary>Opens the page with everything that was said, or leaves it.</summary>
    public void ShowSaid(bool isShown)
    {
        Open(isShown ? GameScreen.Said : GameScreen.Reading);
    }

    /// <summary>Opens the screen after the story.</summary>
    /// <param name="ending">The name of the ending, which has a screen of its own.</param>
    public void End(string ending)
    {
        this.ending = ending;
        Open(GameScreen.Ended);
    }

    private void StepMenu(Menu<MenuAction> menu, in MenuInput input)
    {
        if (Screen == GameScreen.Paused && (input.IsPausePressed || input.IsBackPressed))
        {
            Open(GameScreen.Reading);
            return;
        }

        if (menu.Step(input).Chosen is MenuAction action)
        {
            Do(action);
        }
    }

    private void Do(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.NewStory:
            case MenuAction.ContinueStory:
            case MenuAction.GoBack:
                StoryRequest = action;
                Open(GameScreen.Reading);
                break;

            case MenuAction.GoOn:
                Open(GameScreen.Reading);
                break;

            case MenuAction.Title:
                Open(GameScreen.Title);
                break;

            case MenuAction.Licenses:
                AreLicensesRequested = true;
                break;

            case MenuAction.Quit:
                IsQuitRequested = true;
                break;
        }
    }

    private void Open(GameScreen screen)
    {
        // A menu saves while nothing is held down, so a change can still be waiting when the player leaves it.
        Settings.Save();
        Screen = screen;
        Menu = CreateMenu(screen);
    }

    private Menu<MenuAction>? CreateMenu(GameScreen screen)
    {
        MenuScreen<MenuAction>? menuScreen = screen switch
        {
            GameScreen.Title => hasStory() ? menus.Title : WithoutContinue(menus.Title),
            GameScreen.Paused => menus.Paused,
            GameScreen.Ended => menus.Ended[ending!],
            _ => null,
        };
        return menuScreen is null ? null : CreateMenu(menuScreen);
    }

    private Menu<MenuAction> CreateMenu(MenuScreen<MenuAction> screen)
    {
        return new Menu<MenuAction>(screen, menus.Style, Settings);
    }

    private static MenuScreen<MenuAction> WithoutContinue(MenuScreen<MenuAction> screen)
    {
        return screen with { Items = [.. screen.Items.Where(item => item.Action != MenuAction.ContinueStory)] };
    }
}
