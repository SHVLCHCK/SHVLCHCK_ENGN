// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Quests;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>Walks through a story of one area in thought, so that a mistake in it shows at once and not when the player is stuck.</summary>
internal static class StoryCheck
{
    /// <summary>Throws with the file and the line when a chest, a key, a fact or a step of a quest can never be reached.</summary>
    /// <param name="area">The map before anything was opened, under the name of its file.</param>
    /// <param name="startMark">The mark where the player begins.</param>
    /// <param name="finds">The chests, doors and things.</param>
    /// <param name="quests">The quests.</param>
    /// <param name="people">Who says what.</param>
    /// <param name="wayFacts">
    /// The facts that only the code of the game sets, by the mark where it happens, such as a win in the place to which a way leads.
    /// </param>
    /// <param name="findSentenceMistake">Says what is wrong with a sentence of a quest on its page, or null.</param>
    public static void ThrowIfWrong(
        WalkArea area,
        string startMark,
        FindsRules finds,
        QuestRules quests,
        IEnumerable<StoryPerson> people,
        IEnumerable<KeyValuePair<string, string>> wayFacts,
        Func<string, string?> findSentenceMistake)
    {
        List<FactSource> sources = [.. quests.ListFactRules().Select(rule => new FactSource(rule))];

        foreach (StoryPerson person in people)
        {
            MarkInArea at = new(area.FileName, person.Name);
            sources.AddRange(person.Conversation.ListFactRules().Select(rule => new FactSource(rule) { At = at }));
        }

        // Whoever can get to the mark can bring the fact about.
        sources.AddRange(wayFacts.Select(
            way => new FactSource(new FactRule([], [way.Value])) { At = new MarkInArea(area.FileName, way.Key) }));

        FindsCheckResult result = FindsCheck.Walk(finds, new FindsWorld([area], new MarkInArea(area.FileName, startMark))
        {
            Sources = sources,
            Goals = [.. quests.Quests.Select(quest => QuestRules.GetFinishedFact(quest.Id))],
        });
        result.ThrowIfWrong();
        quests.ThrowIfWrong(result.Facts, findSentenceMistake);
    }
}
