// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.DeepSett.Talking;

/// <summary>A mistake in the file of a conversation.</summary>
/// <param name="FileName">The file.</param>
/// <param name="Message">Where it is, what is wrong and how to correct it.</param>
internal readonly record struct ConversationMistake(string FileName, string Message);

/// <summary>Something that is wrong at a place in a file.</summary>
/// <param name="Path">The names that lead to it, as <see cref="JsonPlaceFinder.FindValue"/> takes them.</param>
/// <param name="Message">What is wrong and how to correct it.</param>
internal readonly record struct ConversationProblem(string Path, string Message);

/// <summary>
/// Finds mistakes in conversations that no schema can find, so that nobody has to play through every answer to notice them.
/// </summary>
/// <param name="data">The game's data.</param>
/// <param name="font">The font of the box.</param>
/// <param name="style">The sizes of the box.</param>
internal sealed class ConversationCheck(GameData data, Font font, TalkBoxStyle style)
{
    /// <summary>Looks at all conversations of a game together, because one can ask for a fact that another one sets.</summary>
    /// <param name="fileNames">The files.</param>
    /// <param name="otherFacts">The facts that the code of the game sets.</param>
    /// <returns>All mistakes. It is empty when everything is right.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is not there, or is not what the schema says.</exception>
    public IReadOnlyList<ConversationMistake> FindMistakes(IEnumerable<string> fileNames, IEnumerable<string> otherFacts)
    {
        (string Name, ConversationFile File)[] conversations =
            [.. fileNames.Distinct().Select(name => (name, data.Read(name, ConversationFile.Format)))];
        IEnumerable<string> factsOfConversations = conversations
            .SelectMany(conversation => conversation.File.Parts.Values)
            .SelectMany(part => part.Sets ?? []);
        HashSet<string> facts = [.. otherFacts, .. factsOfConversations];
        ConversationTextCheck textCheck = new(font, style);

        return [.. conversations.SelectMany(conversation => FindMistakes(conversation.Name, conversation.File, facts, textCheck))];
    }

    private IEnumerable<ConversationMistake> FindMistakes(
        string fileName, ConversationFile file, HashSet<string> facts, ConversationTextCheck textCheck)
    {
        byte[] contents = data.ReadBytes(fileName);
        string[] wrongNames = [.. file.Parts.Keys.Where(name => !ConversationWaysCheck.IsPossibleName(name))];

        if (wrongNames.Length > 0)
        {
            // Such a name cannot be a part of a path, so the place of any other mistake could not be found.
            return wrongNames.Select(name => new ConversationMistake(
                fileName,
                $"{JsonPlaceFinder.FindName(contents, ConversationFile.PartsPath, name)}: A part cannot have the name '{name}'. "
                    + $"It must be {ConversationFile.NamePatternMeaning}, and not '{ConversationFile.End}', which stops the conversation."));
        }

        return new ConversationWaysCheck(file).FindProblems()
            .Concat(FindFactsThatNobodySets(file, facts))
            .Concat(textCheck.FindProblems(file))
            .Select(problem => new ConversationMistake(fileName, $"{JsonPlaceFinder.FindValue(contents, problem.Path)}: {problem.Message}"));
    }

    private static IEnumerable<ConversationProblem> FindFactsThatNobodySets(ConversationFile file, HashSet<string> facts)
    {
        foreach ((string path, ConversationWay way) in ConversationWaysCheck.ListConditionalWays(file))
        {
            foreach ((string list, int index, string fact) in ListFacts(way).Where(asked => !facts.Contains(asked.Fact)))
            {
                yield return new ConversationProblem(
                    $"{path}.{list}[{index}]",
                    $"Nothing ever sets the fact '{fact}'. Correct its name, or let a part of a conversation set it with 'sets'. "
                        + $"The facts are {ConversationWaysCheck.ListNames(facts)}.");
            }
        }
    }

    private static IEnumerable<(string List, int Index, string Fact)> ListFacts(ConversationWay way)
    {
        return (way.Needs ?? []).Select((fact, index) => ("needs", index, fact))
            .Concat((way.Unless ?? []).Select((fact, index) => ("unless", index, fact)));
    }
}
