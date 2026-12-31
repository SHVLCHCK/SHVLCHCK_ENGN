// 261231_code
// 261231_documentation
using Shvlchck.Audio;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Everything that the frame of the game gives to a space.</summary>
/// <param name="Data">The game's data.</param>
/// <param name="Blocks">Draws the blocks and lines.</param>
/// <param name="Mixer">What plays the sounds.</param>
/// <param name="Random">Random numbers that are the same when a recording is played.</param>
/// <param name="StepsPerSecond">How many steps make one second.</param>
/// <param name="ShowsBoxes">Whether to show the boxes of the rules, for whoever changes the game.</param>
internal sealed record SpaceTools(
    GameData Data, BlockPainter Blocks, SoundMixer Mixer, RandomNumbers Random, int StepsPerSecond, bool ShowsBoxes);
