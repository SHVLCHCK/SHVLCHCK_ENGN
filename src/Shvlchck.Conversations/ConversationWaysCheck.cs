// 261227_code
// 261227_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Conversations;

/// <summary>Finds ways through a conversation that lead nowhere, never end or can be closed for good.</summary>
/// <param name="file">The conversation. The names of its parts must be possible.</param>
internal sealed class ConversationWaysCheck(ConversationFile file)
{
    /// <summary>Says whether a part can have a name.</summary>
    public static bool IsPossibleName(string name)
    {
        return name != ConversationFile.End && !name.EndsWith('\n') && Regex.IsMatch(name, ConversationFile.NamePattern);
    }

    /// <summary>Lists the ways that can ask for facts, with the path to each.</summary>
    public static IEnumerable<(string Path, ConversationWay Way)> ListConditionalWays(ConversationFile file)
    {
        return file.Beginnings.Select((way, index) => ($"{ConversationFile.BeginningsPath}[{index}]", way))
            .Concat(file.Parts.SelectMany(part => (part.Value.Choices ?? [])
                .Select((choice, index) => ($"{GetPath(part.Key)}.choices[{index}]", (ConversationWay)choice))))
            .Concat(file.Parts.SelectMany(part => (part.Value.Ways ?? [])
                .Select((way, index) => ($"{GetPath(part.Key)}.ways[{index}]", way))));
    }

    public static string ListNames(IEnumerable<string> names)
    {
        return string.Join(", ", names.Order(StringComparer.Ordinal));
    }

    /// <summary>Gives the path of a part.</summary>
    public static string GetPath(string part)
    {
        return $"{ConversationFile.PartsPath}.{part}";
    }

    public IEnumerable<ConversationProblem> FindProblems()
    {
        ConversationProblem[] problems = [.. FindWrongBeginnings(), .. file.Parts.SelectMany(part => FindWrongPart(part.Key, part.Value)), .. FindWrongTargets()];

        // With a way that leads nowhere, these would only repeat the same mistake in other words.
        return problems.Length > 0 ? problems : FindUnusedParts().Concat(FindEndlessParts());
    }

    private IEnumerable<ConversationProblem> FindWrongBeginnings()
    {
        if (file.Beginnings.Count == 0)
        {
            yield return new ConversationProblem(
                ConversationFile.BeginningsPath, "The conversation has no beginning. Add one, such as { \"goTo\": \"hello\" }.");
        }

        foreach ((int index, ConversationWay beginning) in file.Beginnings.Index())
        {
            string path = $"{ConversationFile.BeginningsPath}[{index}]";

            if (beginning.GoTo == ConversationFile.End)
            {
                yield return new ConversationProblem($"{path}.goTo", "The conversation would be over before it begins. Name a part.");
            }

        }

        foreach (ConversationProblem problem in FindWrongOrder(ConversationFile.BeginningsPath, file.Beginnings, "beginning"))
        {
            yield return problem;
        }
    }

    /// <summary>Of ways of which the first open one counts, only the last may be open whatever the facts are, and it must be.</summary>
    private static IEnumerable<ConversationProblem> FindWrongOrder(string listPath, IReadOnlyList<ConversationWay> ways, string kind)
    {
        foreach ((int index, ConversationWay way) in ways.Index())
        {
            bool isLast = index == ways.Count - 1;

            if (isLast && !way.IsOpenAlways())
            {
                yield return new ConversationProblem(
                    $"{listPath}[{index}]",
                    $"The last {kind} must have no 'needs' and no 'unless', or there could be nothing to say. Add one without them below it.");
            }
            else if (!isLast && way.IsOpenAlways())
            {
                yield return new ConversationProblem(
                    $"{listPath}[{index}]",
                    $"This {kind} has no 'needs' and no 'unless', so the ones below it are never used. Move it to the end of the list.");
            }
        }
    }

    private static IEnumerable<ConversationProblem> FindWrongPart(string name, ConversationPart part)
    {
        string path = GetPath(name);

        if (part.Lines.Count == 0)
        {
            yield return new ConversationProblem($"{path}.lines", $"Nobody says anything in the part '{name}'. Add a line.");
        }

        if (new object?[] { part.Choices, part.GoTo, part.Ways }.Count(way => way is not null) != 1)
        {
            yield return new ConversationProblem(
                path,
                $"The part '{name}' needs exactly one of 'choices', 'goTo' and 'ways'. To stop talking there, write "
                    + $"\"goTo\": \"{ConversationFile.End}\".");
        }

        if (part.Ways is { Count: 0 })
        {
            yield return new ConversationProblem($"{path}.ways", $"The part '{name}' has no way in 'ways'. Add one, or use 'goTo'.");
        }

        foreach (ConversationProblem problem in FindWrongOrder($"{path}.ways", part.Ways ?? [], "way"))
        {
            yield return problem;
        }

        if (part.Choices is not IReadOnlyList<ConversationChoice> choices)
        {
            yield break;
        }

        if (choices.Count is 0 or > ConversationFile.MostChoices)
        {
            yield return new ConversationProblem(
                $"{path}.choices",
                $"The part '{name}' has {choices.Count} choices, but there must be 1 to {ConversationFile.MostChoices}. Without choices, use 'goTo'.");
        }
        else if (!choices.Any(choice => choice.IsOpenAlways()))
        {
            yield return new ConversationProblem(
                $"{path}.choices",
                $"Every choice of the part '{name}' asks for facts, so there could be none left. Add one without 'needs' and 'unless'.");
        }
    }

    private IEnumerable<ConversationProblem> FindWrongTargets()
    {
        return ListAllWays()
            .Where(way => way.GoTo != ConversationFile.End && !file.Parts.ContainsKey(way.GoTo))
            .Select(way => new ConversationProblem(
                $"{way.Path}.goTo",
                $"This leads to the part '{way.GoTo}', which the conversation does not have. Its parts are {ListNames(file.Parts.Keys)}. "
                    + $"To stop talking, write '{ConversationFile.End}'."));
    }

    private IEnumerable<ConversationProblem> FindUnusedParts()
    {
        HashSet<string> reached = [.. file.Beginnings.Select(beginning => beginning.GoTo)];
        Queue<string> toFollow = new(reached);

        while (toFollow.TryDequeue(out string? name))
        {
            foreach (string next in ListTargets(file.Parts[name]).Where(next => next != ConversationFile.End && reached.Add(next)))
            {
                toFollow.Enqueue(next);
            }
        }

        return file.Parts.Keys.Where(name => !reached.Contains(name)).Select(name => new ConversationProblem(
            GetPath(name), $"Nothing leads to the part '{name}', so nobody ever hears it. Lead a 'goTo' there, or remove it."));
    }

    /// <summary>A player must always be able to stop talking, whatever the facts are.</summary>
    private IEnumerable<ConversationProblem> FindEndlessParts()
    {
        HashSet<string> ending = [ConversationFile.End];

        // Each round adds the parts that lead to one that is already known to end.
        while (file.Parts.Keys.Where(name => !ending.Contains(name) && AlwaysLeadsTo(ending, file.Parts[name])).ToArray()
            is { Length: > 0 } found)
        {
            ending.UnionWith(found);
        }

        return file.Parts.Keys.Where(name => !ending.Contains(name)).Select(name => new ConversationProblem(
            GetPath(name),
            $"From the part '{name}', the conversation might never end. Lead a 'goTo' or a choice without 'needs' and 'unless' to "
                + $"'{ConversationFile.End}'."));
    }

    /// <summary>
    /// Says whether the player can get from a part to one of others, whatever the facts are. One choice is enough for that. Between ways
    /// the player cannot choose, so all of them have to lead there.
    /// </summary>
    private static bool AlwaysLeadsTo(HashSet<string> targets, ConversationPart part)
    {
        return (part.Choices ?? []).Any(choice => choice.IsOpenAlways() && targets.Contains(choice.GoTo))
            || (part.GoTo is string next && targets.Contains(next))
            || (part.Ways is IReadOnlyList<ConversationWay> ways && ways.All(way => targets.Contains(way.GoTo)));
    }

    private static IEnumerable<string> ListTargets(ConversationPart part)
    {
        IEnumerable<string> withFacts = (part.Choices ?? []).Concat(part.Ways ?? []).Select(way => way.GoTo);
        return part.GoTo is string next ? withFacts.Append(next) : withFacts;
    }

    private IEnumerable<(string Path, string GoTo)> ListAllWays()
    {
        return ListConditionalWays(file).Select(way => (way.Path, way.Way.GoTo))
            .Concat(file.Parts.Where(part => part.Value.GoTo is not null).Select(part => (GetPath(part.Key), part.Value.GoTo!)));
    }
}
