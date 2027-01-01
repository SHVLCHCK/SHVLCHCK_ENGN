// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Menus;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    /// <summary>The map with all spaces. The game begins here.</summary>
    Map,

    /// <summary>The menu that opens in the middle of the map.</summary>
    Main,

    /// <summary>One of the spaces.</summary>
    Playing,

    Paused,

    /// <summary>The page on which players change their settings, with the one for keys and buttons.</summary>
    Settings,

    /// <summary>The page on which players read the manual.</summary>
    Manual,
}

/// <summary>Leads from the map into a space and back. It knows nothing about pictures or sounds, or about what happens in a space.</summary>
internal sealed class GameFlow : MenuFlow<GameScreen, MenuAction>
{
    private readonly MenusFile menus;

    /// <param name="menus">The texts and places of the menus.</param>
    /// <param name="map">The map with all spaces.</param>
    /// <param name="pages">The pages that every game has.</param>
    /// <param name="firstSpace">The space to begin in, or null for the map.</param>
    /// <exception cref="ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, MapMenu map, PlayerPages pages, SpaceEntry? firstSpace)
        : base(pages)
    {
        this.menus = menus;
        Map = map;
        Begin(GameScreen.Map);

        if (firstSpace is not null)
        {
            Enter(firstSpace);
        }
    }

    public MapMenu Map { get; }

    /// <summary>The space where the player is, or null on the map.</summary>
    public SpaceEntry? Space { get; private set; }

    /// <summary>Whether the keys for the map and the pause belong to the space now. The game says it before each step.</summary>
    public bool DoesSpaceKeepKeys { get; set; }

    /// <summary>How often a space began. With a new number, the space has to be made anew.</summary>
    public int VisitNumber { get; private set; }

    /// <summary>Goes on by one step.</summary>
    /// <returns>Whether the space goes on too. A button press never does something in a menu and in the space.</returns>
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

        if (Screen == GameScreen.Map)
        {
            StepMap(menuInput);
            return false;
        }

        return Screen == GameScreen.Playing && !IsLeavingSpace(input, menuInput);
    }

    /// <summary>Goes back to the map, because the space is over.</summary>
    public void LeaveSpace()
    {
        Do(MenuAction.Map);
    }

    private bool IsLeavingSpace(InputState input, in MenuInput menuInput)
    {
        if (!DoesSpaceKeepKeys && input.WasPressed("back-to-map"))
        {
            Do(MenuAction.Map);
            return true;
        }

        if ((!DoesSpaceKeepKeys && menuInput.IsPausePressed) || menuInput.WasFocusLost)
        {
            Open(GameScreen.Paused);
            return true;
        }

        return false;
    }

    private void StepMap(in MenuInput input)
    {
        if (input.IsBackPressed)
        {
            Open(GameScreen.Main);
            return;
        }

        MapResponse response = Map.Step(input);
        MenuSounds = (response.HasMoved, false);

        if (response.Chosen is not MapPlace chosen)
        {
            return;
        }

        if (chosen.Entry is null)
        {
            Open(GameScreen.Main);
            MenuSounds = (false, true);
        }
        else if (chosen.Entry.Entrance is SpaceEntry entrance)
        {
            Enter(entrance);
            MenuSounds = (false, true);
        }
    }

    private void StepMenus(in MenuInput input)
    {
        if (input.IsBackPressed || (input.IsPausePressed && Screen == GameScreen.Paused))
        {
            Open(Space is null ? GameScreen.Map : GameScreen.Playing);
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
            case MenuAction.Map:
                Space = null;
                Open(GameScreen.Map);
                break;

            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.Again:
                Enter(Space!);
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

    private void Enter(SpaceEntry space)
    {
        Space = space;
        VisitNumber++;

        // The player comes back to the same place on the map.
        Map.Select(space.Name);
        Open(GameScreen.Playing);
    }

    protected override MenuScreen<MenuAction>? FindMenu(GameScreen screen)
    {
        return screen switch
        {
            GameScreen.Main => menus.Main,
            GameScreen.Paused => menus.Paused,
            _ => null,
        };
    }
}
