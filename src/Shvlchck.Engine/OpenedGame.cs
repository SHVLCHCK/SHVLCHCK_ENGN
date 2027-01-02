// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Platform;

namespace Shvlchck.Engine;

/// <summary>A game in its real window, for a test that plays it there as a person would. See <see cref="GameRunner.RunWatched"/>.</summary>
/// <param name="game">The game, which is loaded already.</param>
/// <param name="window">Its window.</param>
/// <param name="host">What the game loop controls.</param>
/// <param name="controls">The keys and buttons of the game.</param>
internal sealed class OpenedGame(Game game, PlatformWindow window, WindowedGame host, ChosenControls controls)
{
    public PlatformWindow Window => window;

    public IGameLoopHost Host => host;

    public ChosenControls Controls => controls;

    /// <summary>Asks the game what is on the screen. It is the same as in a run without a window.</summary>
    public GameState GetState()
    {
        GameState state = new();
        game.ReportState(state);
        return state;
    }

    /// <summary>Shows the game in the window the way the last step left it, and gives back what the window shows.</summary>
    public Image TakePicture()
    {
        return host.DrawAndRead();
    }
}
