// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>
/// Something that happens on the stage between two lines. It has exactly one of <see cref="Enter"/>, <see cref="Leave"/>,
/// <see cref="LookAt"/>, <see cref="Feels"/>, <see cref="ChangePlace"/>, <see cref="Wait"/> and <see cref="PlaySound"/>, or something that a
/// game added.
/// </summary>
/// <remarks>
/// A game can add directions of its own, such as opening a jar, in a record that inherits this one. It overrides the methods here for them, so
/// that skipping, going back, saved games and <see cref="StoryExplorer"/> know them like those of the engine. What the player sees and hears
/// of them is done by an <see cref="IDirectionHandler"/>.
/// </remarks>
public record StageDirection
{
    /// <summary>Gets who comes in, by the name in the cast.</summary>
    [DataValue("Who comes in, by the name in the cast.")]
    public string? Enter { get; init; }

    /// <summary>Gets where somebody who comes in stands. Only with 'enter'. Without it, they stand where the cast says.</summary>
    [DataValue("Where somebody who comes in stands. Only with 'enter'. Without it, they stand where the cast says.")]
    public StageSpot? At { get; init; }

    /// <summary>Gets who goes away.</summary>
    [DataValue("Who goes away.")]
    public string? Leave { get; init; }

    /// <summary>Gets who looks at somebody or feels something. Only with 'lookAt' or 'feels', and needed there.</summary>
    [DataValue("Who looks at somebody or feels something. Only with 'lookAt' or 'feels', and needed there.")]
    public string? Who { get; init; }

    /// <summary>Gets at whom they look, until the next line begins. Without a direction, everybody looks at whoever speaks.</summary>
    [DataValue("At whom they look, until the next line begins. Without a direction, everybody looks at whoever speaks.")]
    public string? LookAt { get; init; }

    /// <summary>
    /// Gets what their face shows, by the name of the face, until the next line begins and a moment longer. The voice stays as it is. The
    /// feeling of a line shows on the face of who speaks without a direction.
    /// </summary>
    [DataValue(
        "What their face shows, by the name of the face, until the next line begins and a moment longer. The voice stays as it is. The "
            + "feeling of a line shows on the face of who speaks without a direction.")]
    public string? Feels { get; init; }

    /// <summary>Gets the place that is seen from now on, by its name. Everybody who is there comes along.</summary>
    [DataValue("The place that is seen from now on, by its name. Everybody who is there comes along.")]
    public string? ChangePlace { get; init; }

    /// <summary>Gets how long nothing else happens, in seconds. The button ends it.</summary>
    [DataValue("How long nothing else happens, in seconds. The button ends it.", Minimum = 0.05, Maximum = 10)]
    public float? Wait { get; init; }

    /// <summary>Gets the sound that is heard, by its name.</summary>
    [DataValue("The sound that is heard, by its name.")]
    public string? PlaySound { get; init; }

    /// <summary>
    /// Lists everything that can happen in a direction, of which exactly one must be there. A game adds its own to those of the engine, such as
    /// <c>[.. base.ListActions(), new("open", Open)]</c>.
    /// </summary>
    /// <returns>The names of the properties in the file, each with its value or null.</returns>
    protected internal virtual IReadOnlyList<StageAction> ListActions()
    {
        return
        [
            new("enter", Enter), new("leave", Leave), new("lookAt", LookAt), new("feels", Feels), new("changePlace", ChangePlace),
            new("wait", Wait), new("playSound", PlaySound),
        ];
    }

    /// <summary>
    /// Lists the people that a direction of the game's own is about. Each has to be in the cast, and on the stage when it happens. The engine
    /// knows those of its own directions.
    /// </summary>
    /// <returns>The names of the properties in the file, each with a name from the cast or null.</returns>
    protected internal virtual IReadOnlyList<StageAction> ListPeople()
    {
        return [];
    }

    /// <summary>
    /// Makes the stage as it is after a direction of the game's own, such as with <see cref="Stage.Mark"/>. The engine does it for its own
    /// directions. It must follow only from the direction and the stage, because it is done again after loading and going back.
    /// </summary>
    /// <param name="stage">The stage before.</param>
    /// <returns>The stage after it.</returns>
    protected internal virtual Stage Change(Stage stage)
    {
        return stage;
    }

    /// <summary>Says why a direction of the game's own cannot happen on a stage, such as opening what is open already.</summary>
    /// <param name="stage">The stage before.</param>
    /// <returns>What is wrong and how to correct it, or null when it can happen.</returns>
    protected internal virtual string? FindMistake(Stage stage)
    {
        return null;
    }
}

/// <summary>Something in a direction, such as <c>enter</c> with the name of who comes in.</summary>
/// <param name="Name">The name of the property in the file.</param>
/// <param name="Value">Its value, or null when the direction does not have it.</param>
public readonly record struct StageAction(string Name, object? Value);
