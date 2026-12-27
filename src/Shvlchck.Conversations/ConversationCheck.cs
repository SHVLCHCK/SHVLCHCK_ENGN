// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Conversations;

/// <summary>
/// Finds mistakes in conversations that no schema can find, so that nobody has to play through every answer to notice them.
/// </summary>
/// <param name="data">The game's data, for finding the line of a mistake.</param>
/// <param name="font">The font of the box.</param>
/// <param name="style">The sizes of the box.</param>
internal sealed class ConversationCheck(GameData data, Font font, ConversationStyle style)
{
    /// <summary>Looks at all conversations of a game together, because one can ask for a fact that another one sets.</summary>
    /// <param name="conversations">The conversations, by the names of their files.</param>
    /// <param name="otherFacts">The facts that the code of the game sets.</param>
    /// <returns>All mistakes with their files and places. It is empty when everything is right.</returns>
    public IReadOnlyList<string> FindMistakes(IReadOnlyDictionary<string, ConversationFile> conversations, IEnumerable<string> otherFacts)
    {
        IEnumerable<string> factsOfConversations = conversations.Values
            .SelectMany(conversation => conversation.Parts.Values)
            .SelectMany(part => part.Sets ?? []);
        HashSet<string> facts = [.. otherFacts, .. factsOfConversations];
        ConversationTextCheck textCheck = new(font, style);

        return
        [
            .. conversations.SelectMany(conversation => FindMistakes(conversation.Key, conversation.Value, facts, textCheck)
                .Select(mistake => $"{conversation.Key}, {mistake}")),
        ];
    }

    private IEnumerable<string> FindMistakes(string fileName, ConversationFile file, HashSet<string> facts, ConversationTextCheck textCheck)
    {
        byte[] contents = data.ReadBytes(fileName);
        string[] wrongNames = [.. file.Parts.Keys.Where(name => !ConversationWaysCheck.IsPossibleName(name))];

        if (wrongNames.Length > 0)
        {
            // Such a name cannot be a part of a path, so the place of any other mistake could not be found.
            return wrongNames.Select(name =>
                $"{JsonPlaceFinder.FindName(contents, ConversationFile.PartsPath, name)}: A part cannot have the name '{name}'. "
                    + $"It must be {ConversationFile.NamePatternMeaning}, and not '{ConversationFile.End}', which stops the conversation.");
        }

        return new ConversationWaysCheck(file).FindProblems()
            .Concat(FindFactsThatNobodySets(file, facts))
            .Concat(textCheck.FindProblems(file))
            .Select(problem => $"{JsonPlaceFinder.FindValue(contents, problem.Path)}: {problem.Message}");
    }

    private static IEnumerable<ConversationProblem> FindFactsThatNobodySets(ConversationFile file, HashSet<string> facts)
    {
        foreach ((string path, ConversationWay way) in ConversationWaysCheck.ListConditionalWays(file))
        {
            foreach ((string list, int index, string fact) in ListFacts(way).Where(asked => !facts.Contains(asked.Fact)))
            {
                yield return new ConversationProblem(
                    $"{path}.{list}[{index}]",
                    $"Nothing ever sets the fact '{fact}'. Correct its name, let a part of a conversation set it with 'sets', or name it in "
                        + $"'otherFacts' when the code sets it. The facts are {ConversationWaysCheck.ListNames(facts)}.");
            }
        }
    }

    private static IEnumerable<(string List, int Index, string Fact)> ListFacts(ConversationWay way)
    {
        return (way.Needs ?? []).Select((fact, index) => ("needs", index, fact))
            .Concat((way.Unless ?? []).Select((fact, index) => ("unless", index, fact)));
    }
}
