// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Engine;

/// <summary>What a new game starts with. <see cref="GameRunner.Run"/> gives it to the code that creates the game.</summary>
public sealed class GameStart
{
    internal GameStart(GameData data, PlayerFiles playerFiles, RandomNumbers random, bool isExported, bool showsBoxes = false)
    {
        Data = data;
        PlayerFiles = playerFiles;
        Random = random;
        IsExported = isExported;
        ShowsBoxes = showsBoxes;
        Controls = new ChosenControls(data.ReadInputFile());
    }

    /// <summary>Gets the game's data files.</summary>
    public GameData Data { get; }

    /// <summary>Gets the player's settings, high scores and saves.</summary>
    /// <remarks>
    /// When a game is recorded, played back or run without a window, there are no files at first, and new ones are forgotten at
    /// the end. The game then repeats exactly, and the player's real files stay as they are. A test that runs a game without a window can
    /// give it files of its own.
    /// </remarks>
    public PlayerFiles PlayerFiles { get; }

    /// <summary>Gets the random numbers for the game's rules. They are different each time someone plays.</summary>
    public RandomNumbers Random { get; }

    /// <summary>Gets the keys and buttons that do each action, which the player can change when the game has a page for it.</summary>
    /// <remarks>A help line asks it for the name of a key. While a recording plays, it has what <c>input.json</c> says.</remarks>
    public ChosenControls Controls { get; }

    /// <summary>Gets whether this is the exported game that players have, and not the one that is still being made.</summary>
    /// <remarks>
    /// Use it to turn off what only helps while making the game, such as a key that reads the data files again. The data of an
    /// exported game is inside the program, and what its player changed counts from the next start on.
    /// </remarks>
    public bool IsExported { get; }

    /// <summary>Gets whether to show the boxes of the rules above the picture, such as with <c>FightView</c>.</summary>
    /// <remarks>
    /// It is true when the game was started with <c>--show-boxes</c>, with or without a window. The players of an exported game cannot turn it on.
    /// Use it only for drawing, so that a recording still plays the same.
    /// </remarks>
    public bool ShowsBoxes { get; }
}
