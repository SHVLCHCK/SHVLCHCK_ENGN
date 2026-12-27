// 261226_code
// 261226_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.Games.DeepSett.Talking;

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
                .Select((choice, index) => ($"{GetPath(part.Key)}.choices[{index}]", (ConversationWay)choice))));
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
            bool isLast = index == file.Beginnings.Count - 1;

            if (beginning.GoTo == ConversationFile.End)
            {
                yield return new ConversationProblem($"{path}.goTo", "The conversation would be over before it begins. Name a part.");
            }

            if (isLast && !beginning.IsOpenAlways())
            {
                yield return new ConversationProblem(
                    path, "The last beginning must have no 'needs' and no 'unless', or there could be nothing to say. Add one without them below it.");
            }
            else if (!isLast && beginning.IsOpenAlways())
            {
                yield return new ConversationProblem(
                    path, "This beginning has no 'needs' and no 'unless', so the ones below it are never used. Move it to the end of the list.");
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

        if (part.Choices is null == part.GoTo is null)
        {
            yield return new ConversationProblem(
                path,
                $"The part '{name}' needs either 'choices' or 'goTo', and not both. To stop talking there, write \"goTo\": \"{ConversationFile.End}\".");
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
            foreach (string next in ListTargets(name, isOnlyAlwaysOpen: false).Where(next => next != ConversationFile.End && reached.Add(next)))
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
        while (file.Parts.Keys.Where(name => !ending.Contains(name) && ListTargets(name, isOnlyAlwaysOpen: true).Any(ending.Contains)).ToArray()
            is { Length: > 0 } found)
        {
            ending.UnionWith(found);
        }

        return file.Parts.Keys.Where(name => !ending.Contains(name)).Select(name => new ConversationProblem(
            GetPath(name),
            $"From the part '{name}', the conversation might never end. Lead a 'goTo' or a choice without 'needs' and 'unless' to "
                + $"'{ConversationFile.End}'."));
    }

    private IEnumerable<string> ListTargets(string name, bool isOnlyAlwaysOpen)
    {
        ConversationPart part = file.Parts[name];
        IEnumerable<string> ofChoices = (part.Choices ?? [])
            .Where(choice => !isOnlyAlwaysOpen || choice.IsOpenAlways())
            .Select(choice => choice.GoTo);
        return part.GoTo is string next ? ofChoices.Append(next) : ofChoices;
    }

    private IEnumerable<(string Path, string GoTo)> ListAllWays()
    {
        return ListConditionalWays(file).Select(way => (way.Path, way.Way.GoTo))
            .Concat(file.Parts.Where(part => part.Value.GoTo is not null).Select(part => (GetPath(part.Key), part.Value.GoTo!)));
    }
}
