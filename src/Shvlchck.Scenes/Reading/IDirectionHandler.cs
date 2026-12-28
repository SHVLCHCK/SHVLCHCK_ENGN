// 261228_code
// 261228_documentation
namespace Shvlchck.Scenes;

/// <summary>
/// Does what a direction means in a game: it plays sounds, and it lets the player do something in the middle of a scene. A game writes a class
/// for it.
/// </summary>
/// <remarks>
/// The <see cref="Stage"/> changes without it. While lines are skipped that were read before, and after going back or loading, nothing here is
/// called. So nothing that the story needs later may happen here: that belongs in <see cref="StageDirection.Change"/>.
/// </remarks>
public interface IDirectionHandler
{
    /// <summary>Does something when a direction happens, such as playing the sound of <see cref="StageDirection.PlaySound"/>.</summary>
    /// <param name="direction">What happens.</param>
    /// <param name="stage">The stage after it.</param>
    void Handle(StageDirection direction, Stage stage);

    /// <summary>
    /// Makes something that the player has to do before a direction happens, such as opening a jar. The story waits until it is done.
    /// </summary>
    /// <param name="direction">What is about to happen.</param>
    /// <param name="stage">The stage before it.</param>
    /// <returns>The task, or null when the direction happens at once. That is the usual answer.</returns>
    ISceneTask? CreateTask(StageDirection direction, Stage stage)
    {
        return null;
    }
}

/// <summary>Something that the player does in the middle of a scene. The game draws it while <see cref="SceneReader.Task"/> has it.</summary>
public interface ISceneTask
{
    /// <summary>Follows the player for one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="isReadingBySelf">Whether the story goes on by itself. Then the task should do so too after a moment.</param>
    /// <returns>True when it is done, so that the direction happens and the story goes on.</returns>
    bool Step(in SceneInput input, bool isReadingBySelf);
}
