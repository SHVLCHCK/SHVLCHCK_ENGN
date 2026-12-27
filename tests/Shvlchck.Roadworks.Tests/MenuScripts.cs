// 261227_code
// 261227_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;

namespace Shvlchck.Roadworks.Tests;

/// <summary>The ways through the menus of the real game, as scripts for its keys.</summary>
internal static class MenuScripts
{
    /// <summary>From the title to the choice of a track for a race.</summary>
    public const string OpenRaceTracks = "press menu-select";

    /// <summary>From the title to the choice of a track for a time trial.</summary>
    public const string OpenTimeTrialTracks = "press menu-down\npress menu-select";

    /// <summary>From the title to the choice of a color.</summary>
    public const string OpenColors = "press menu-down\npress menu-down\npress menu-select";

    /// <summary>From driving to the choice of another track, through the fourth line of the pause menu.</summary>
    public const string OpenOtherTracks = "press pause\npress menu-down\npress menu-down\npress menu-down\npress menu-select";

    /// <summary>From driving to the title, through the last line of the pause menu.</summary>
    public const string GoToTitle = "press pause\npress menu-up\nhold menu-select for 1 step";

    /// <summary>Goes from the title to a race on the first track. The countdown has not begun when this returns.</summary>
    public static void GoToRace(HeadlessGame<RoadworksGame> game)
    {
        game.Play(OpenRaceTracks + "\nhold menu-select for 1 step");
        Assert.Equal(GameScreen.Driving, game.Game.Flow.Screen);
        Assert.NotNull(game.Game.Drive.Race);
    }
}
