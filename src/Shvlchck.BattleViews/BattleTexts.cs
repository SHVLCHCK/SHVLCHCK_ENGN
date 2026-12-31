// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.BattleViews;

/// <summary>The texts of a battle, for data files. Actions of the player in braces, such as <c>{choose}</c>, become their keys.</summary>
public sealed record BattleTexts
{
    /// <summary>Gets the text before the first battle.</summary>
    [DataValue("Before the first battle.")]
    public required string Welcome { get; init; }

    /// <summary>Gets the texts after a battle, by how it ended.</summary>
    [DataValue("After a battle, by how it ended.")]
    public required IReadOnlyDictionary<string, string> Ends { get; init; }

    /// <summary>Gets the text that says how to choose a level.</summary>
    [DataValue("How to choose a level. {level} is its name.")]
    public required string Choice { get; init; }

    /// <summary>Gets the names of the levels.</summary>
    [DataValue("The names of the levels.")]
    public required IReadOnlyDictionary<string, string> Levels { get; init; }

    /// <summary>Gets the line at the top.</summary>
    [DataValue("The line at the top. {round} and {last} are numbers, and {turn} is one of the next two.")]
    public required string Top { get; init; }

    /// <summary>Gets the words for the turn of the player.</summary>
    [DataValue("When it is the player's turn.")]
    public required string OwnTurn { get; init; }

    /// <summary>Gets the words for the turn of the others.</summary>
    [DataValue("When it is the turn of the others.")]
    public required string OtherTurn { get; init; }

    /// <summary>Gets the text with the keys.</summary>
    [DataValue("The keys, below everything.")]
    public required string Help { get; init; }

    /// <summary>Gets the names of the actions.</summary>
    [DataValue("The names of the actions.")]
    public required IReadOnlyDictionary<string, string> Actions { get; init; }

    /// <summary>Gets the text after the name of an action that can be used only a few times.</summary>
    [DataValue("After the name of an action that can be used only a few times. {count} is how often.")]
    public required string UsesLeft { get; init; }

    /// <summary>Gets the texts for what a confirmation would do.</summary>
    [DataValue(
        "What a confirmation would do: 'go', 'finish', 'choose', 'nobody' when nobody is chosen, and for each effect 'loses', 'gets', 'out', "
            + "'pushed' and 'nothing'. {name} is who, and {count} how much.")]
    public required IReadOnlyDictionary<string, string> Foreseen { get; init; }

    /// <summary>Gets the texts for why something cannot be done, by the name of the reason.</summary>
    [DataValue("Why something cannot be done, by the name of the reason, such as 'outOfReach'.")]
    public required IReadOnlyDictionary<string, string> Refusals { get; init; }
}
