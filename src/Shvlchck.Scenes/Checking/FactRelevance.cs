// 261228_code
// 261228_documentation
using Shvlchck.Conversations;

namespace Shvlchck.Scenes;

/// <summary>
/// Knows for every part which facts something asks for from there on. All others cannot change anything any more, so two ways that differ only
/// in them are the same.
/// </summary>
internal sealed class FactRelevance
{
    private readonly Dictionary<(string Scene, string Part), SortedSet<string>> facts = [];

    public FactRelevance(Story story)
    {
        Dictionary<(string Scene, string Part), List<(string Scene, string Part)>> before = [];

        string[] spoken =
        [
            .. story.Scenes.Values.SelectMany(scene => scene.Conversation.Parts.Values).SelectMany(part => part.Sets ?? []).Where(story.IsForNextStory),
        ];

        foreach ((string name, StoryScene scene) in story.Scenes)
        {
            foreach ((string partName, ConversationPart part) in scene.Conversation.Parts)
            {
                (string, string) place = (name, partName);
                SortedSet<string> asked = new(StringComparer.Ordinal);
                facts[place] = asked;
                HashSet<(string, string)> next = [];
                AddWays(story, name, part, asked, next);

                // The next story asks for what this one leaves behind.
                if (scene.Ending is not null)
                {
                    asked.UnionWith(spoken);
                }

                asked.UnionWith(FindFactsForRules(story.Rules, asked));

                foreach ((string, string) goal in next)
                {
                    if (!before.TryGetValue(goal, out List<(string, string)>? places))
                    {
                        before.Add(goal, places = []);
                    }

                    places.Add(place);
                }
            }
        }

        SpreadBackwards(before);
    }

    /// <summary>Gives the facts that matter from a part on, in a fixed order.</summary>
    public IReadOnlyCollection<string> Find(string scene, string part)
    {
        return facts[(scene, part)];
    }

    private static void AddWays(
        Story story, string scene, ConversationPart part, SortedSet<string> asked, HashSet<(string Scene, string Part)> next)
    {
        IReadOnlyList<ConversationWay> ways = [.. part.Choices ?? [], .. part.Ways ?? []];

        foreach (ConversationWay way in ways)
        {
            Ask(asked, way.Needs, way.Unless);
        }

        foreach (string goal in ways.Select(way => way.GoTo).Append(part.GoTo).OfType<string>())
        {
            if (goal != ConversationFile.End)
            {
                next.Add((scene, goal));
                continue;
            }

            foreach (SceneWay way in story.Scenes[scene].Next ?? [])
            {
                Ask(asked, way.Needs, way.Unless);

                foreach (ConversationWay beginning in story.Scenes[way.Scene].Conversation.Beginnings)
                {
                    Ask(asked, beginning.Needs, beginning.Unless);
                    next.Add((way.Scene, beginning.GoTo));
                }
            }
        }
    }

    private static void Ask(SortedSet<string> asked, IReadOnlyList<string>? needs, IReadOnlyList<string>? unless)
    {
        asked.UnionWith(needs ?? []);
        asked.UnionWith(unless ?? []);
    }

    /// <summary>Adds what a rule reads, when the fact that it sets matters, also over several rules.</summary>
    private static HashSet<string> FindFactsForRules(IReadOnlyList<StoryRule> rules, IEnumerable<string> asked)
    {
        HashSet<string> found = new(asked, StringComparer.Ordinal);
        int countBefore;

        do
        {
            countBefore = found.Count;

            foreach (StoryRule rule in rules.Where(rule => found.Contains(rule.Sets)))
            {
                found.UnionWith(rule.Reads);
            }
        }
        while (found.Count > countBefore);

        return found;
    }

    private void SpreadBackwards(Dictionary<(string Scene, string Part), List<(string Scene, string Part)>> before)
    {
        Queue<(string Scene, string Part)> changed = new(facts.Keys);

        while (changed.TryDequeue(out (string Scene, string Part) place))
        {
            foreach ((string Scene, string Part) earlier in before.GetValueOrDefault(place) ?? [])
            {
                int countBefore = facts[earlier].Count;
                facts[earlier].UnionWith(facts[place]);

                if (facts[earlier].Count > countBefore)
                {
                    changed.Enqueue(earlier);
                }
            }
        }
    }
}
