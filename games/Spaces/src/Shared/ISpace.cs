// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>
/// A place that shows how one system of the engine works. It knows nothing about the other spaces and nothing about the menus, so it can be
/// copied into another game. A space that keeps something on the graphics card is also <see cref="IDisposable"/>.
/// </summary>
internal interface ISpace
{
    /// <summary>What the game writes at the top now. Names of actions in braces, such as <c>{jump}</c>, become keys. It can be empty.</summary>
    string TopText { get; }

    /// <summary>What the game writes at the bottom now, such as the keys. It can be empty.</summary>
    string HelpText { get; }

    /// <summary>
    /// Whether all keys belong to the space now, such as while a page is open in it or somebody types. Then Escape closes the page and does
    /// not lead back to the map, and a letter does not pause the game.
    /// </summary>
    bool KeepsAllKeys => false;

    /// <summary>Goes on by one step. Nobody calls it while the game is paused.</summary>
    void Step(InputState input);

    /// <summary>
    /// Called in place of <see cref="Step"/> while the game is paused. Most spaces need nothing here. One with music, voices or sounds that go
    /// on makes them quiet.
    /// </summary>
    void Rest()
    {
    }

    /// <param name="frame">The frame.</param>
    /// <param name="blend">How far the picture is between the last two steps. It is 1 while the game is paused.</param>
    void Draw(Frame frame, float blend);

    /// <summary>Says what is true now, for tests and for the command <c>run</c>.</summary>
    void ReportState(GameState state);
}
