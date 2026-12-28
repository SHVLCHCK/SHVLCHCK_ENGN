// 261227_code
// 261227_documentation
using Shvlchck.Conversations;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Telling;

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
            .. story.Scenes.Values.SelectMany(scene => scene.File.Parts.Values).SelectMany(part => part.Sets ?? []).Where(JarForLater.IsSpoken),
        ];

        foreach ((string name, StoryScene scene) in story.Scenes)
        {
            foreach ((string partName, ScenePart part) in scene.File.Parts)
            {
                (string, string) place = (name, partName);
                SortedSet<string> asked = new(StringComparer.Ordinal);
                facts[place] = asked;
                HashSet<(string, string)> next = [];
                AddWays(story, name, part, asked, next);

                // The next story asks for what was said into the jar of this one.
                if (scene.File.Ending is not null)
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
        Story story, string scene, ScenePart part, SortedSet<string> asked, HashSet<(string Scene, string Part)> next)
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

            foreach (SceneWay way in story.Scenes[scene].File.Next ?? [])
            {
                Ask(asked, way.Needs, way.Unless);

                foreach (ConversationWay beginning in story.Scenes[way.Scene].File.Beginnings)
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
