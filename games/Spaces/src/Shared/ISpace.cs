// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>
/// A place of the game. It knows nothing about the other places and nothing about the menus, so the command <c>add</c> can copy it into
/// another game. A place that keeps something on the graphics card is also <see cref="IDisposable"/>.
/// </summary>
internal interface ISpace
{
    /// <summary>What the game writes at the top now. Names of actions in braces, such as <c>{jump}</c>, become keys. It can be empty.</summary>
    string TopText { get; }

    /// <summary>What the game writes at the bottom now, such as the keys. It can be empty.</summary>
    string HelpText { get; }

    /// <summary>
    /// Whether all keys belong to the place now, such as while a page is open in it or somebody types. Then Escape closes the page and does
    /// not leave the place, and a letter does not pause the game.
    /// </summary>
    bool KeepsAllKeys => false;

    /// <summary>Whether the place is over. The game then goes back to where the player chose it.</summary>
    bool IsOver => false;

    /// <summary>Whether it plays music of its own. The music of the game then stops until the player leaves.</summary>
    bool HasOwnMusic => false;

    /// <summary>Goes on by one step. Nobody calls it while the game is paused.</summary>
    void Step(InputState input);

    /// <summary>
    /// Called in place of <see cref="Step"/> while the game is paused. Most places need nothing here. One with music, voices or sounds that go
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
