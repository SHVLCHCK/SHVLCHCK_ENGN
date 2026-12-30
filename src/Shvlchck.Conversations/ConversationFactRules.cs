// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>Finds which facts a conversation can set, and what has to be set before.</summary>
internal static class ConversationFactRules
{
    public static IReadOnlyList<FactRule> List(ConversationFile file)
    {
        Dictionary<string, List<Path>> paths = [];
        Queue<(string Part, Path Path)> next = new();

        foreach (ConversationWay beginning in file.Beginnings)
        {
            Follow(paths, next, beginning.GoTo, new Path([], []), beginning.Needs);
        }

        while (next.TryDequeue(out (string Part, Path Path) here))
        {
            ConversationPart part = file.Parts[here.Part];
            Path after = here.Path with { Given = [.. here.Path.Given, .. part.Sets ?? []] };

            if (part.GoTo is string goTo)
            {
                Follow(paths, next, goTo, after, needs: null);
            }

            foreach (ConversationWay way in (part.Choices ?? []).Concat(part.Ways ?? []))
            {
                Follow(paths, next, way.GoTo, after, way.Needs);
            }
        }

        return
        [
            .. file.Parts
                .Where(part => part.Value.Sets is { Count: > 0 })
                .SelectMany(part => paths.GetValueOrDefault(part.Key, [])
                    .Select(path => new FactRule([.. path.Needs.Order(StringComparer.Ordinal)], part.Value.Sets!))),
        ];
    }

    /// <summary>Remembers a way to a part, unless a way is known already that asks for no more.</summary>
    private static void Follow(
        Dictionary<string, List<Path>> paths, Queue<(string Part, Path Path)> next, string part, Path before, IReadOnlyList<string>? needs)
    {
        if (part == ConversationFile.End)
        {
            return;
        }

        // A fact that the talk has set on its way here does not have to be there before.
        Path path = before with { Needs = [.. before.Needs, .. (needs ?? []).Where(fact => !before.Given.Contains(fact))] };

        if (!paths.TryGetValue(part, out List<Path>? known))
        {
            paths[part] = known = [];
        }

        if (known.Any(other => other.Needs.IsSubsetOf(path.Needs) && other.Given.IsSupersetOf(path.Given)))
        {
            return;
        }

        known.RemoveAll(other => path.Needs.IsSubsetOf(other.Needs) && path.Given.IsSupersetOf(other.Given));
        known.Add(path);
        next.Enqueue((part, path));
    }

    /// <summary>What one way through a conversation asks for, and what it has set itself.</summary>
    private sealed record Path(HashSet<string> Needs, HashSet<string> Given);
}
