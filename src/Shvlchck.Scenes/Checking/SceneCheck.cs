// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Scenes;

/// <summary>
/// Finds the mistakes in scenes that neither a schema nor the check of conversations can find, such as an unknown name or a text that is too
/// long. It looks at each line on its own. <see cref="StoryExplorer"/> finds what depends on the way there.
/// </summary>
/// <param name="data">The data of the game, for finding the line of a mistake.</param>
/// <param name="story">What was read from it.</param>
/// <param name="storyFileName">The file with the list of scenes.</param>
/// <param name="settings">What exists in the game.</param>
/// <param name="facts">All facts that anything can set.</param>
internal sealed class SceneCheck(GameData data, Story story, string storyFileName, StorySettings settings, HashSet<string> facts)
{
    private readonly (SceneLook Look, Font Font)[] looks =
    [
        // These fonts only measure, and do not need the graphics card.
        .. settings.Looks.Select(look => (look, Font.Load(data, look.Box.Font, graphics: null))),
    ];

    /// <exception cref="ShvlchckException">Thrown when a scene has mistakes. The message lists all of the first such scene.</exception>
    public void ThrowIfWrong()
    {
        foreach (StoryScene scene in story.Scenes.Values)
        {
            byte[] contents = data.ReadBytes(scene.Name);
            string[] mistakes =
            [
                .. FindMistakesInWays(scene).Concat(FindMistakesInLines(scene))
                    .Where(mistake => mistake.Problem is not null)
                    .Select(mistake => $"{scene.Name}: {JsonPlaceFinder.FindValue(contents, mistake.Path)}: {mistake.Problem}"),
            ];

            if (mistakes.Length > 0)
            {
                throw new ShvlchckException(SceneErrorCodes.WrongScene, string.Join(Environment.NewLine, mistakes));
            }
        }
    }

    private static string? FindUnknown(string? name, IEnumerable<string>? names, string kind)
    {
        return name is null || names is null || names.Contains(name, StringComparer.Ordinal)
            ? null
            : $"There is no {kind} '{name}'. Correct the name, or add it. These exist: {string.Join(", ", names.Order(StringComparer.Ordinal))}.";
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInWays(StoryScene scene)
    {
        if (scene.Next is null == scene.Ending is null)
        {
            yield return ("title", "The scene needs either 'next' or 'ending', and not both. Give it the scenes that follow, or the name of "
                + "the ending when the story is over.");
        }

        IReadOnlyList<SceneWay> ways = scene.Next ?? [];

        if (scene.Next is not null && !ways.Any(way => way.IsOpenAlways()))
        {
            yield return ("next", "The last way needs neither 'needs' nor 'unless', so that the story always goes on. Add such a way.");
        }

        foreach ((int index, SceneWay way) in ways.Index())
        {
            string path = $"next[{index}]";
            yield return ($"{path}.scene", FindUnknown(way.Scene, story.Scenes.Keys, $"scene in {storyFileName} with the name"));

            if (way.Scene == scene.Name)
            {
                yield return ($"{path}.scene", "A scene cannot lead to itself. Lead to a part of it with 'goTo' instead.");
            }

            if (way.IsOpenAlways() && index < ways.Count - 1)
            {
                yield return (path, "This way is always open, so the ones after it are never taken. Make it the last one, or give it a fact.");
            }

            foreach (string fact in (way.Needs ?? []).Concat(way.Unless ?? []).Where(fact => !facts.Contains(fact)))
            {
                yield return (path, $"Nothing ever sets the fact '{fact}'. Correct its name, or let a part of a scene set it with 'sets'.");
            }
        }
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInLines(StoryScene scene)
    {
        foreach (string part in scene.Conversation.Parts.Keys)
        {
            foreach ((int index, StoryLine line) in scene.GetLines(part).Index())
            {
                string path = $"parts.{part}.lines[{index}]";
                yield return ($"{path}.who", FindUnknown(line.Who, story.Cast.Keys, "person"));
                yield return ($"{path}.voice", FindUnknown(line.Voice, settings.Voices, "voice"));
                yield return ($"{path}.feeling", FindUnknown(line.Feeling, settings.Feelings, "feeling"));
                yield return ($"{path}.says", FindTooLong(line.Says));

                foreach ((int number, StageDirection direction) in line.Directions.Index())
                {
                    foreach ((string key, string? problem) in FindMistakes(direction))
                    {
                        yield return ($"{path}.before[{number}]{key}", problem);
                    }
                }
            }
        }
    }

    private string? FindTooLong(string says)
    {
        foreach ((SceneLook look, Font font) in looks)
        {
            int lines = look.Box.SplitIntoLines(font, says).Count;
            int most = Math.Min(look.Box.VisibleLines, look.SaidPage?.TextLines ?? int.MaxValue);

            if (lines > most)
            {
                string name = look.Name is null ? string.Empty : $" with {look.Name}";
                return $"The text needs {lines} lines{name}, but only {most} fit into the box. Make it shorter, or make two lines out of it.";
            }
        }

        return null;
    }

    private string? FindUnknownPlace(string? place)
    {
        return place is not null && settings.Places is null
            ? $"The place '{place}' is unknown, because the program names no places. List them in 'Places' of StorySettings, or remove this."
            : FindUnknown(place, settings.Places, "place");
    }

    private IEnumerable<(string Key, string? Problem)> FindMistakes(StageDirection direction)
    {
        IReadOnlyList<StageAction> actions = direction.ListActions();

        if (actions.Count(action => action.Value is not null) != 1)
        {
            yield return ("", $"A direction needs exactly one of {string.Join(", ", actions.Select(action => $"'{action.Name}'"))}. Make one direction "
                + "for each thing that happens.");
        }

        if (direction.At is not null && direction.Enter is null)
        {
            yield return (".at", "'at' says where somebody stands who comes in, so it needs 'enter'. Add it, or remove 'at'.");
        }

        if (direction.Who is null != (direction.LookAt ?? direction.Feels) is null)
        {
            yield return ("", "'who' needs 'lookAt' or 'feels', and both of them need 'who': who looks at whom, or who feels what. Add what is "
                + "missing, or remove the other.");
        }

        if (direction.Who is not null && direction.Who == direction.LookAt)
        {
            yield return (".lookAt", "Nobody can look at themselves. Name somebody else.");
        }

        yield return (".enter", FindUnknown(direction.Enter, story.Cast.Keys, "person"));
        yield return (".leave", FindUnknown(direction.Leave, story.Cast.Keys, "person"));
        yield return (".who", FindUnknown(direction.Who, story.Cast.Keys, "person"));
        yield return (".lookAt", FindUnknown(direction.LookAt, story.Cast.Keys, "person"));
        yield return (".feels", FindUnknown(direction.Feels, settings.Faces, "face for the feeling"));
        yield return (".changePlace", FindUnknownPlace(direction.ChangePlace));
        yield return (".playSound", FindUnknown(direction.PlaySound, settings.Sounds, "sound"));

        foreach (StageAction person in direction.ListPeople())
        {
            yield return ($".{person.Name}", FindUnknown(person.Value as string, story.Cast.Keys, "person"));
        }
    }
}
