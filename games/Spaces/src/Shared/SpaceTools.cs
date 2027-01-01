// 270101_code
// 270101_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Everything that the frame of the game gives to a place.</summary>
/// <param name="Data">The game's data.</param>
/// <param name="Window">The window, for typing, for copying, and for asking for files.</param>
/// <param name="PlayerFiles">Where the player's files are, such as saved games.</param>
/// <param name="Graphics">The graphics card.</param>
/// <param name="Placeholders">What draws the stand-ins. Each part reads its file when somebody uses it for the first time.</param>
/// <param name="Mixer">What plays the sounds.</param>
/// <param name="Random">Random numbers that are the same when a recording is played.</param>
/// <param name="StepsPerSecond">How many steps make one second.</param>
/// <param name="ShowsBoxes">Whether to show the boxes of the rules, for whoever changes the game.</param>
/// <param name="NameControls">Turns the names of actions in braces, such as <c>{jump}</c>, into the keys that the player has now.</param>
/// <param name="Keys">What keeps the keys and buttons that the player chose.</param>
internal sealed record SpaceTools(
    GameData Data,
    GameWindow Window,
    PlayerFiles PlayerFiles,
    GraphicsDevice Graphics,
    PlaceholderPainters Placeholders,
    SoundMixer Mixer,
    RandomNumbers Random,
    int StepsPerSecond,
    bool ShowsBoxes,
    Func<string, string> NameControls,
    ControlsKeeper Keys)
{
    /// <summary>Draws the blocks and lines.</summary>
    public BlockPainter Blocks => Placeholders.Blocks;

    /// <summary>Makes rooms in 3D and draws the blocks in them.</summary>
    public RoomPainter Rooms => Placeholders.Rooms;

    /// <summary>Draws blocks and balls in open worlds in 3D.</summary>
    public WorldPainter Worlds => Placeholders.Worlds;
}
