// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Blank.Shared;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    /// <summary>The title screen. The game begins here.</summary>
    Title,

    /// <summary>The menu with the places for which the title screen has no room.</summary>
    MorePlaces,

    /// <summary>One of the places in SpaceList.</summary>
    Playing,

    Paused,

    /// <summary>The page on which players change their settings, with the one for keys and buttons.</summary>
    Settings,

    /// <summary>The page on which players read the manual.</summary>
    Manual,
}

/// <summary>Leads from the title screen into a place and back. It knows nothing about pictures or sounds, or about what happens in a place.</summary>
internal sealed class GameFlow : MenuFlow<GameScreen, MenuAction>
{
    private readonly MenusFile menus;
    private readonly PlaceMenus placeMenus;

    /// <param name="menus">The texts and places of the menus.</param>
    /// <param name="places">All places that the player can choose.</param>
    /// <param name="pages">The pages that every game has.</param>
    /// <param name="firstSpace">The place to begin in, or null for the title screen.</param>
    /// <exception cref="ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, IReadOnlyList<SpaceEntry> places, PlayerPages pages, SpaceEntry? firstSpace)
        : base(pages)
    {
        this.menus = menus;
        placeMenus = new PlaceMenus(menus, places);
        Begin(GameScreen.Title);

        if (firstSpace is not null)
        {
            Enter(firstSpace);
        }
    }

    /// <summary>The place where the player is, or null on the title screen.</summary>
    public SpaceEntry? Space { get; private set; }

    /// <summary>Whether the key for the pause belongs to the place now. The game says it before each step.</summary>
    public bool DoesSpaceKeepKeys { get; set; }

    /// <summary>How often a place began. With a new number, the place has to be made anew.</summary>
    public int VisitNumber { get; private set; }

    /// <summary>Goes on by one step.</summary>
    /// <returns>Whether the place goes on too. A button press never does something in a menu and in the place.</returns>
    public bool Step(StepTime time, InputState input)
    {
        ForgetRequests();

        if (SettingsPage is not null)
        {
            StepSettingsPage(time, input);
            return false;
        }

        MenuInput menuInput = MenuInput.Read(input);

        if (Menu is not null)
        {
            StepMenus(menuInput);
            return false;
        }

        if (Screen != GameScreen.Playing)
        {
            return false;
        }

        if ((menuInput.IsPausePressed && !DoesSpaceKeepKeys) || menuInput.WasFocusLost)
        {
            Open(GameScreen.Paused);
            return false;
        }

        return true;
    }

    /// <summary>Goes back to the title screen, because the place is over.</summary>
    public void LeaveSpace()
    {
        Do(MenuAction.Title);
    }

    protected override MenuScreen<MenuAction>? FindMenu(GameScreen screen)
    {
        return screen switch
        {
            GameScreen.Title => placeMenus.Title,
            GameScreen.MorePlaces => placeMenus.More,
            GameScreen.Paused => menus.Paused,
            _ => null,
        };
    }

    private void StepMenus(in MenuInput input)
    {
        if (Screen == GameScreen.Paused && (input.IsBackPressed || input.IsPausePressed))
        {
            Do(MenuAction.Continue);
        }
        else if (Screen == GameScreen.MorePlaces && input.IsBackPressed)
        {
            Do(MenuAction.Title);
        }
        else if (StepMenu(input) is MenuAction action)
        {
            Do(action);
        }
    }

    private void Do(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.Play:
                Enter(placeMenus.GetPlace(Screen == GameScreen.Title, Menu!.SelectedIndex));
                break;

            case MenuAction.MorePlaces:
                ShowMorePlaces();
                break;

            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.Again:
                Enter(Space!);
                break;

            case MenuAction.Title:
                Space = null;
                Open(GameScreen.Title);
                break;

            case MenuAction.Manual:
                OpenManual(GameScreen.Manual);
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
                throw new InvalidOperationException($"No code does {action}.");
        }
    }

    private void ShowMorePlaces()
    {
        if (Screen == GameScreen.Title)
        {
            placeMenus.ShowFirstPage();
        }
        else
        {
            placeMenus.ShowNextPage();
        }

        Open(GameScreen.MorePlaces);
    }

    private void Enter(SpaceEntry space)
    {
        Space = space;
        VisitNumber++;
        Open(GameScreen.Playing);
    }
}
