// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Music;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>Everything that the frame of the game gives to a corner.</summary>
/// <param name="Data">The game's data.</param>
/// <param name="Graphics">The graphics card.</param>
/// <param name="Mixer">What plays the sounds.</param>
/// <param name="Music">The song of all corners. A corner says what is true with the names of <see cref="CornerMusic"/>, and the frame plays it.</param>
/// <param name="Random">Random numbers that are the same when a recording is played.</param>
/// <param name="Help">Writes the texts on the screen.</param>
/// <param name="StepsPerSecond">How many steps make one second.</param>
/// <param name="ShowsBoxes">Whether to show the boxes of the rules, for whoever changes the game.</param>
/// <param name="Story">The saved game of the lane.</param>
/// <param name="FindQuestSentenceMistake">Says what is wrong with a sentence on the page with the quests, or null.</param>
internal sealed record CornerTools(
    GameData Data,
    GraphicsDevice Graphics,
    SoundMixer Mixer,
    GameMusic Music,
    RandomNumbers Random,
    HelpText Help,
    int StepsPerSecond,
    bool ShowsBoxes,
    Story Story,
    Func<string, string?> FindQuestSentenceMistake);
