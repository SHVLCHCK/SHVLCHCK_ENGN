// 261227_code
// 261227_documentation
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Menus;

namespace Shvlchck.Games.Roadworks;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Driving,
    Paused,

    /// <summary>The choice of a track for a race.</summary>
    RaceTracks,

    /// <summary>The choice of a track for driving alone against the clock.</summary>
    TimeTrialTracks,
}

/// <summary>Leads from driving into the menus and back. It knows nothing about cars, keys or pictures.</summary>
internal sealed class GameFlow
{
    private MenusFile menus;
    private IReadOnlyList<TrackEntry> tracks;

    /// <param name="menus">The texts and lines of the menus.</param>
    /// <param name="tracks">The tracks, in the order of the menu.</param>
    /// <param name="settings">The player's settings.</param>
    /// <param name="bestTimes">The player's best times.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, IReadOnlyList<TrackEntry> tracks, SettingsKeeper settings, BestTimes bestTimes)
    {
        this.menus = menus;
        this.tracks = tracks;
        Settings = settings;
        BestTimes = bestTimes;

        // A mistake in a menu stops the game at the start, and not when the player gets there.
        Check(menus);
    }

    public SettingsKeeper Settings { get; }

    public BestTimes BestTimes { get; }

    /// <summary>
    /// The number of the track that is driven, counted from 0. The test area is the one after the last track.
    /// </summary>
    public int PlaceIndex { get; private set; }

    /// <summary>Whether the player races against others there, and does not drive alone. The game begins with a race.</summary>
    public bool IsRace { get; private set; } = true;

    /// <summary>The menu on the screen, or null while driving.</summary>
    public Menu<MenuAction>? Menu { get; private set; }

    public GameScreen Screen { get; private set; }

    /// <summary>True when the player chose a track or the test area in the last step. It is in <see cref="PlaceIndex"/>.</summary>
    public bool IsPlaceRequested { get; private set; }

    /// <summary>True when the player asked in the menu for the car to be put back.</summary>
    public bool IsPutBackRequested { get; private set; }

    /// <summary>True when the player asked in the menu to begin again at the start.</summary>
    public bool IsStartAgainRequested { get; private set; }

    /// <summary>True when the player asked for the licenses in the last step.</summary>
    public bool AreLicensesRequested { get; private set; }

    public bool IsQuitRequested { get; private set; }

    /// <summary>
    /// Uses menus and tracks that were read again. An open menu begins at its first line. The player stays on the same track, or
    /// goes to the first one if it is gone.
    /// </summary>
    /// <exception cref="Core.ShvlchckException">Thrown when a menu has a mistake.</exception>
    public void UseFiles(MenusFile newMenus, IReadOnlyList<TrackEntry> newTracks)
    {
        Check(newMenus);
        PlaceIndex = FindPlace(newTracks);
        menus = newMenus;
        tracks = newTracks;
        Open(Screen);
    }

    /// <summary>Finds where the player's track is in a new list of tracks.</summary>
    public int FindPlace(IReadOnlyList<TrackEntry> newTracks)
    {
        if (PlaceIndex == tracks.Count)
        {
            return newTracks.Count;
        }

        string fileName = tracks[PlaceIndex].FileName;
        return newTracks.Index().FirstOrDefault(track => track.Item.FileName == fileName).Index;
    }

    /// <summary>Plays one step of the menu, or opens it.</summary>
    /// <returns>True when the car drives in this step. A button that closes the menu does nothing else.</returns>
    public bool Step(in MenuInput input)
    {
        IsPlaceRequested = false;
        IsPutBackRequested = false;
        IsStartAgainRequested = false;
        AreLicensesRequested = false;

        if (Menu is not null)
        {
            StepMenu(Menu, input);
            return false;
        }

        if (input.IsPausePressed || input.WasFocusLost)
        {
            Open(GameScreen.Paused);
            return false;
        }

        return true;
    }

    private void StepMenu(Menu<MenuAction> menu, in MenuInput input)
    {
        if (input.IsPausePressed || input.IsBackPressed)
        {
            GoBack();
            return;
        }

        if (menu.Step(input).Chosen is MenuAction action)
        {
            Do(action, menu.SelectedIndex);
        }
    }

    private void Do(MenuAction action, int line)
    {
        switch (action)
        {
            case MenuAction.Continue:
                Open(GameScreen.Driving);
                break;

            case MenuAction.PutBack:
                IsPutBackRequested = true;
                Open(GameScreen.Driving);
                break;

            case MenuAction.StartAgain:
                IsStartAgainRequested = true;
                Open(GameScreen.Driving);
                break;

            case MenuAction.Race:
                Open(GameScreen.RaceTracks);
                break;

            case MenuAction.TimeTrial:
                Open(GameScreen.TimeTrialTracks);
                break;

            case MenuAction.StartTrack:
                IsRace = Screen == GameScreen.RaceTracks;
                PlaceIndex = line;
                IsPlaceRequested = true;
                Open(GameScreen.Driving);
                break;

            case MenuAction.Back:
                GoBack();
                break;

            case MenuAction.Licenses:
                AreLicensesRequested = true;
                break;

            case MenuAction.Quit:
                IsQuitRequested = true;
                break;
        }
    }

    private void GoBack()
    {
        Open(Screen is GameScreen.RaceTracks or GameScreen.TimeTrialTracks ? GameScreen.Paused : GameScreen.Driving);
    }

    private void Open(GameScreen screen)
    {
        if (Screen == GameScreen.Paused)
        {
            // A menu saves while nothing is held down, so a change can still be waiting when the player leaves it.
            Settings.Save();
        }

        Screen = screen;
        Menu = screen switch
        {
            GameScreen.Paused => CreateMenu(menus, menus.Paused),
            GameScreen.RaceTracks => CreateMenu(menus, AddTracks(menus.RaceTracks)),
            GameScreen.TimeTrialTracks => CreateMenu(menus, AddTracks(menus.TimeTrialTracks, CreateTestAreaLine())),
            _ => null,
        };

        if (screen == GameScreen.TimeTrialTracks || (screen == GameScreen.RaceTracks && PlaceIndex < tracks.Count))
        {
            Menu?.Select(PlaceIndex);
        }
    }

    /// <summary>Puts a line for each track, with its best time, above the lines from the file.</summary>
    /// <param name="screen">The choice of a track from the file.</param>
    /// <param name="linesBelow">More lines to put below the tracks.</param>
    private MenuScreen<MenuAction> AddTracks(MenuScreen<MenuAction> screen, params IEnumerable<MenuItem<MenuAction>> linesBelow)
    {
        IEnumerable<MenuItem<MenuAction>> lines = tracks.Select(track => new MenuItem<MenuAction>
        {
            Text = track.File.Name,
            Action = MenuAction.StartTrack,
            Value = BestTimes.Get(track.FileName) is double seconds ? ClockText.Format(seconds) : menus.NoBestTime,
        });
        return screen with { Items = [.. lines, .. linesBelow, .. screen.Items] };
    }

    private MenuItem<MenuAction> CreateTestAreaLine()
    {
        // The empty value puts the line below the others, and not into the middle.
        return new MenuItem<MenuAction> { Text = menus.TestArea, Action = MenuAction.StartTrack, Value = string.Empty };
    }

    private void Check(MenusFile file)
    {
        foreach (MenuScreen<MenuAction> screen in new[] { file.Paused, file.RaceTracks, file.TimeTrialTracks })
        {
            _ = CreateMenu(file, screen);

            if (screen.Items.Any(item => item.Action == MenuAction.StartTrack))
            {
                throw DataMistake.In(
                    MenusFile.FileName,
                    $"The screen \"{screen.Heading}\" uses 'startTrack', but the game adds those lines by itself. Use 'race' or "
                        + "'timeTrial' to open the choice of a track.");
            }
        }
    }

    private Menu<MenuAction> CreateMenu(MenusFile file, MenuScreen<MenuAction> screen)
    {
        return new Menu<MenuAction>(screen, file.Style, Settings);
    }
}
