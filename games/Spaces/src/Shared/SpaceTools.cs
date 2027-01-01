// 261231_code
// 261231_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Everything that the frame of the game gives to a space.</summary>
/// <param name="Data">The game's data.</param>
/// <param name="Graphics">The graphics card.</param>
/// <param name="Blocks">Draws the blocks and lines.</param>
/// <param name="Rooms">Makes rooms in 3D and draws the blocks in them.</param>
/// <param name="Worlds">Draws blocks and balls in open worlds in 3D.</param>
/// <param name="Mixer">What plays the sounds.</param>
/// <param name="Random">Random numbers that are the same when a recording is played.</param>
/// <param name="StepsPerSecond">How many steps make one second.</param>
/// <param name="ShowsBoxes">Whether to show the boxes of the rules, for whoever changes the game.</param>
/// <param name="NameControls">Turns the names of actions in braces, such as <c>{jump}</c>, into the keys that the player has now.</param>
internal sealed record SpaceTools(
    GameData Data,
    GraphicsDevice Graphics,
    BlockPainter Blocks,
    RoomPainter Rooms,
    WorldPainter Worlds,
    SoundMixer Mixer,
    RandomNumbers Random,
    int StepsPerSecond,
    bool ShowsBoxes,
    Func<string, string> NameControls);
