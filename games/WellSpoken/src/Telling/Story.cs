// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>A scene, with the engine's conversation that was made from it.</summary>
/// <param name="FileName">The file, which is also the name of the scene.</param>
/// <param name="File">What the file says.</param>
/// <param name="Conversation">The same parts, choices and facts for the engine. It has the names from <c>cast.json</c>.</param>
internal sealed record StoryScene(string FileName, SceneFile File, ConversationFile Conversation)
{
    /// <summary>Gets the line of a place, with everything the engine does not know about it.</summary>
    public SceneLine GetLine(ConversationPlace place)
    {
        return File.Parts[place.Part].Lines[place.Line];
    }
}

/// <summary>Everything that can happen in the story: all scenes, who is in them, and the rules.</summary>
internal sealed class Story
{
    public Story(string firstScene, IReadOnlyDictionary<string, StoryScene> scenes, CastFile cast, IReadOnlyList<StoryRule>? rules = null)
    {
        FirstScene = firstScene;
        Scenes = scenes;
        Cast = cast;
        Rules = rules ?? [];
    }

    /// <summary>The name of the scene where the story begins.</summary>
    public string FirstScene { get; }

    /// <summary>All scenes by their names, which are their files.</summary>
    public IReadOnlyDictionary<string, StoryScene> Scenes { get; }

    public CastFile Cast { get; }

    public IReadOnlyList<StoryRule> Rules { get; }

    /// <summary>Reads the scenes and finds the mistakes that the engine finds in conversations.</summary>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static Story Read(GameData data, CastFile cast, IReadOnlyList<ConversationStyle> styles, IReadOnlyList<StoryRule> rules)
    {
        StoryFile file = data.Read(StoryFile.FileName, StoryFile.Format);

        if (file.Scenes.Count == 0 || file.Scenes.Distinct(StringComparer.Ordinal).Count() != file.Scenes.Count)
        {
            throw DataMistake.In(StoryFile.FileName, ["'scenes' needs at least one scene, and each one only once. Correct the list."]);
        }

        Dictionary<string, StoryScene> scenes = file.Scenes.ToDictionary(
            name => name, name => CreateScene(name, data.Read(name, SceneFile.Format), cast), StringComparer.Ordinal);

        // A scene can ask for facts that only a rule sets, or that come from the jar of the story before.
        IEnumerable<string> spoken = scenes.Values.SelectMany(scene => scene.File.Parts.Values).SelectMany(part => part.Sets ?? []);
        string[] facts = [.. rules.Select(rule => rule.Sets).Concat(JarForLater.GetFoundFacts(spoken)).Distinct(StringComparer.Ordinal)];

        // The choices have to fit with words of every size.
        foreach (ConversationStyle style in styles)
        {
            ConversationFile.ThrowIfWrong(
                data, scenes.ToDictionary(scene => scene.Key, scene => scene.Value.Conversation, StringComparer.Ordinal), style, facts);
        }

        return new Story(file.Scenes[0], scenes, cast, rules);
    }

    /// <summary>Makes the engine's conversation out of a scene.</summary>
    public static StoryScene CreateScene(string name, SceneFile file, CastFile cast)
    {
        ConversationFile conversation = new()
        {
            Beginnings = file.Beginnings,
            Parts = file.Parts.ToDictionary(part => part.Key, part => CreatePart(part.Value, cast), StringComparer.Ordinal),
        };
        return new StoryScene(name, file, conversation);
    }

    private static ConversationPart CreatePart(ScenePart part, CastFile cast)
    {
        return new ConversationPart
        {
            Sets = part.Sets,
            Lines = [.. part.Lines.Select(line => new ConversationLine { Who = FindName(line.Who, cast), Says = line.Says })],
            Choices = part.Choices,
            GoTo = part.GoTo,
            Ways = part.Ways,
        };
    }

    /// <summary>Gets the name that the player reads. An unknown one stays, because <see cref="StoryCheck"/> reports it.</summary>
    private static string? FindName(string? who, CastFile cast)
    {
        return who is not null && cast.People.TryGetValue(who, out CastMember? member) ? member.Name : who;
    }
}
