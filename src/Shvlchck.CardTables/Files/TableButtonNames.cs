// 270102_code
// 270102_documentation
namespace Shvlchck.CardTables;

/// <summary>The names of the buttons that the table of a match has. The file of the table says what each of them says to the player.</summary>
public static class TableButtonNames
{
    /// <summary>Keeps the first hand.</summary>
    public const string KeepHand = "keepHand";

    /// <summary>Puts the first hand back for another one.</summary>
    public const string PutHandBack = "putHandBack";

    /// <summary>Ends the turn.</summary>
    public const string EndTurn = "endTurn";

    /// <summary>Attacks with the cards that were chosen.</summary>
    public const string Attack = "attack";

    /// <summary>Chooses all cards that can attack.</summary>
    public const string AttackWithAll = "attackWithAll";

    /// <summary>Forgets the attackers that were chosen.</summary>
    public const string StopAttack = "stopAttack";

    /// <summary>Lets an attack happen without playing a card.</summary>
    public const string StopReacting = "stopReacting";

    /// <summary>Blocks as it was chosen.</summary>
    public const string Block = "block";

    /// <summary>Lets all attackers through.</summary>
    public const string NoBlock = "noBlock";

    /// <summary>Plays the card beside whose menu it is.</summary>
    public const string Play = "play";

    /// <summary>Puts the card down as a shard.</summary>
    public const string MakeShard = "makeShard";

    /// <summary>Lets the card attack too.</summary>
    public const string JoinAttack = "joinAttack";

    /// <summary>Takes the card out of the attack.</summary>
    public const string LeaveAttack = "leaveAttack";

    /// <summary>Uses an ability of the card. The number of its <see cref="TableSpot"/> says which one.</summary>
    public const string UseAbility = "useAbility";

    /// <summary>Goes back without choosing anything.</summary>
    public const string Cancel = "cancel";

    /// <summary>Closes the page with a graveyard.</summary>
    public const string Close = "close";

    /// <summary>Goes to the next page of a graveyard.</summary>
    public const string NextPage = "nextPage";

    /// <summary>Begins another match.</summary>
    public const string PlayAgain = "playAgain";

    /// <summary>Leaves the table after a match, such as to choose other decks. A game that has nowhere to go leaves its words out, and the button is not there.</summary>
    public const string Leave = "leave";

    /// <summary>Gets the names that a file must have words for.</summary>
    internal static IReadOnlyList<string> Needed { get; } =
    [
        KeepHand, PutHandBack, EndTurn, Attack, AttackWithAll, StopAttack, StopReacting, Block, NoBlock, Play, MakeShard, JoinAttack, LeaveAttack, UseAbility,
        Cancel, Close, NextPage, PlayAgain,
    ];
}
