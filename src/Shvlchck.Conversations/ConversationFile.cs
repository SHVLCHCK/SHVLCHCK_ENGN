// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Conversations;

/// <summary>What somebody says and what the player can answer. It comes from a file in the game's data, such as <c>conversations/baker.json</c>.</summary>
/// <remarks>
/// The format of the file is <c>schemas/conversation.schema.json</c>. It only asks whether facts are set, and sets facts. A fact is a name
/// such as <c>met-the-baker</c>. Whatever needs more than that is done in C#, which can set a fact for the conversation to ask for, and look
/// for the facts that a conversation sets.
/// </remarks>
public sealed record ConversationFile
{
    /// <summary>What a way says when it leads out of the conversation. No part can have this name.</summary>
    public const string End = "end";

    /// <summary>The most answers that a player can choose from at once.</summary>
    public const int MostChoices = 3;

    /// <summary>The names of the properties, for finding the place of a mistake.</summary>
    internal const string BeginningsPath = "beginnings";
    internal const string PartsPath = "parts";

    internal const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";
    internal const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words, such as met-the-baker";
    internal const string TextPattern = @"\S";
    internal const string TextPatternMeaning = "text that is not blank";

    /// <summary>Gets where the conversation can begin. The first way that is open counts.</summary>
    [DataValue("Where the conversation can begin. The first one whose facts are right counts. The last one has no 'needs' and no 'unless'.")]
    public required IReadOnlyList<ConversationWay> Beginnings { get; init; }

    /// <summary>Gets the parts of the conversation, by their names.</summary>
    [DataValue(
        "The parts of the conversation, by names of your own, such as 'hello'. A name has only lowercase letters, digits and hyphens. "
            + "'end' is no part, but where a conversation is over.")]
    public required IReadOnlyDictionary<string, ConversationPart> Parts { get; init; }

    internal static DataFormat<ConversationFile> Format { get; } = new(
        "conversation", version: 1, "What somebody says, and what the player can answer.", ConversationsJson.Default.ConversationFile);

    /// <summary>
    /// Gives which facts this conversation can set, and what has to be set before, so that a check of what a player can reach knows it.
    /// It looks at every way through the conversation and at the facts that the ways need. It does not look at <c>unless</c> and at the
    /// order of the beginnings, so it can say that something is reachable when one of these closes it.
    /// </summary>
    /// <returns>The ways in which facts are set. A part that several ways lead to can be in the list several times.</returns>
    public IReadOnlyList<FactRule> ListFactRules()
    {
        return ConversationFactRules.List(this);
    }

    /// <summary>
    /// Reads all conversations of a game and checks them together, because one can ask for a fact that another one sets. It finds ways that
    /// lead nowhere, conversations that could never end, facts that nothing sets, and words that do not fit or that the font cannot draw.
    /// </summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileNames">The files. The same one can be named more than once.</param>
    /// <param name="style">How the box looks, which decides what fits into it.</param>
    /// <param name="otherFacts">The facts that the code of the game sets, or null for none.</param>
    /// <returns>The conversations, by the names of their files.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when a file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct
    /// them. A file that cannot be read stops it before the conversations are checked together.
    /// </exception>
    public static IReadOnlyDictionary<string, ConversationFile> LoadAll(
        GameData data, IEnumerable<string> fileNames, ConversationStyle style, IEnumerable<string>? otherFacts = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(fileNames);
        ArgumentNullException.ThrowIfNull(style);

        Dictionary<string, ConversationFile> conversations = fileNames.Distinct(StringComparer.Ordinal)
            .ToDictionary(fileName => fileName, fileName => data.Read(fileName, Format), StringComparer.Ordinal);

        ThrowIfWrong(data, conversations, style, otherFacts);
        return conversations;
    }

    /// <summary>
    /// Checks conversations that the game made from files of its own, the way <see cref="LoadAll"/> does it. So a game can write more
    /// for each line than a conversation knows, such as who comes in.
    /// </summary>
    /// <param name="data">The game's data.</param>
    /// <param name="conversations">
    /// The conversations, by the names of their files. For the place of a mistake, the file must have the same lists and names as the
    /// conversation, such as <c>parts.hello.lines</c>. It can have others beside them.
    /// </param>
    /// <param name="style">How the box looks, which decides what fits into it.</param>
    /// <param name="otherFacts">The facts that the code of the game sets, or null for none.</param>
    /// <exception cref="ShvlchckException">Thrown when there is a mistake. The message lists all of them.</exception>
    public static void ThrowIfWrong(
        GameData data,
        IReadOnlyDictionary<string, ConversationFile> conversations,
        ConversationStyle style,
        IEnumerable<string>? otherFacts = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(conversations);
        ArgumentNullException.ThrowIfNull(style);

        // This font only measures, and does not need the graphics card.
        Font font = Font.Load(data, style.Font, graphics: null);
        IReadOnlyList<string> mistakes = new ConversationCheck(data, font, style).FindMistakes(conversations, otherFacts ?? []);

        if (mistakes.Count > 0)
        {
            throw new ShvlchckException(ConversationErrorCodes.WrongConversation, string.Join(Environment.NewLine, mistakes));
        }
    }
}
