// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Title,

    /// <summary>One of the corners.</summary>
    Playing,

    Paused,

    /// <summary>The page on which players change their settings, with the one for keys and buttons.</summary>
    Settings,

    /// <summary>The page on which players read the manual.</summary>
    Manual,

    // Only with the green or the hillside.
    /// <summary>The page with the best results, from the title screen or after a round in a corner.</summary>
    Results,

    // Only with the lane.
    /// <summary>The page with what is open and done in the lane.</summary>
    Quests,
}

/// <summary>Leads from the title screen into a corner and back. It knows nothing about pictures, sounds or what happens in a corner.</summary>
internal sealed partial class GameFlow : MenuFlow<GameScreen, MenuAction>
{
    private readonly MenusFile menus;

    /// <param name="menus">The texts and places of the menus.</param>
    /// <param name="pages">The pages that every game has.</param>
    /// <param name="firstCorner">The corner to begin in, or null for the title screen.</param>
    /// <exception cref="ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, PlayerPages pages, CornerEntry? firstCorner)
        : base(pages)
    {
        this.menus = menus;
        Begin(GameScreen.Title);

        if (firstCorner is not null)
        {
            Enter(firstCorner);
        }
    }

    /// <summary>The corner where the player is, or null on the title screen.</summary>
    public CornerEntry? Corner { get; private set; }

    /// <summary>Whether the corner shows, alone or behind a menu.</summary>
    public bool IsCornerVisible => Corner is not null && Screen is not (GameScreen.Settings or GameScreen.Manual);

    /// <summary>How often a corner began. With a new number, the corner has to be made anew.</summary>
    public int VisitNumber { get; private set; }

    /// <summary>Goes on by one step.</summary>
    /// <returns>Whether the corner goes on too. A button press never does something in a menu and in the corner.</returns>
    public bool Step(StepTime time, InputState input)
    {
        ForgetRequests();

        // Only with the lane.
        IsStoryRestartRequested = false;

        if (SettingsPage is not null)
        {
            StepSettingsPage(time, input);
            return false;
        }

        // Only with the green or the hillside.
        if (ResultsPage is not null)
        {
            StepResultsPage(ResultsPage, input);
            return false;
        }

        // Only with the lane.
        if (QuestsPage is not null)
        {
            StepQuestsPage(QuestsPage, input);
            return false;
        }

        MenuInput menuInput = MenuInput.Read(input);

        if (Menu is not null)
        {
            StepMenus(menuInput);
            return false;
        }

        if (Screen == GameScreen.Playing && (menuInput.IsPausePressed || menuInput.WasFocusLost))
        {
            Open(GameScreen.Paused);
            return false;
        }

        return Screen == GameScreen.Playing;
    }

    private void StepMenus(in MenuInput input)
    {
        if (Screen == GameScreen.Paused && (input.IsPausePressed || input.IsBackPressed))
        {
            Open(GameScreen.Playing);
            return;
        }

        if (StepMenu(input) is MenuAction action)
        {
            Do(action);
        }
    }

    private void Do(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.Again:
                Enter(Corner!);
                break;

            case MenuAction.Title:
                Corner = null;
                Open(GameScreen.Title);
                break;

            case MenuAction.Manual:
                OpenManual(GameScreen.Manual);
                break;

            // Only with the green or the hillside.
            case MenuAction.Results:
                OpenResultsPage();
                break;

            // Only with the lane.
            case MenuAction.Quests:
            case MenuAction.StartStory:
            case MenuAction.BackToLane:
                DoInStory(action);
                break;

            case MenuAction.Settings:
                OpenSettings(GameScreen.Settings);
                break;

            case MenuAction.Licenses:
                AreLicensesRequested = true;
                break;

            case MenuAction.Quit:
                IsQuitRequested = true;
                break;

            default:
                Enter(CornerList.Find(action) ?? throw new InvalidOperationException($"No corner belongs to {action}."));
                break;
        }
    }

    private void Enter(CornerEntry corner)
    {
        Corner = corner;
        VisitNumber++;

        // Only with the lane.
        IsFromLane = false;

        Open(GameScreen.Playing);
    }

    protected override MenuScreen<MenuAction>? FindMenu(GameScreen screen)
    {
        // Only with the lane.
        if (screen == GameScreen.Paused && FindPauseMenuOfStory() is MenuScreen<MenuAction> pausedInStory)
        {
            return pausedInStory;
        }

        return screen switch
        {
            GameScreen.Title => menus.Title,
            GameScreen.Paused => menus.Paused,
            _ => null,
        };
    }
}
