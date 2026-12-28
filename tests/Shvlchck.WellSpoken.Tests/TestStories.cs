// 261227_code
// 261227_documentation
using Shvlchck.Conversations;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Telling;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Makes small stories in a few words. The people are those of the real cast.</summary>
internal static class TestStories
{
    /// <summary>The directions that every scene needs at its beginning.</summary>
    public static readonly StageDirection[] Arrive =
    [
        new StageDirection { ChangePlace = "well" }, new StageDirection { Enter = "heroine" }, new StageDirection { Enter = "smith" },
    ];

    public static Story Create(params (string Name, SceneFile File)[] scenes)
    {
        return Create([], scenes);
    }

    public static Story Create(IReadOnlyList<StoryRule> rules, params (string Name, SceneFile File)[] scenes)
    {
        CastFile cast = TestFiles.Game.Cast;
        return new Story(
            scenes[0].Name,
            scenes.ToDictionary(scene => scene.Name, scene => Story.CreateScene(scene.Name, scene.File, cast)),
            cast,
            rules);
    }

    /// <summary>Makes a scene that is the end of the story. It begins with its first part.</summary>
    public static SceneFile LastScene(string ending, params (string Name, ScenePart Part)[] parts)
    {
        return CreateScene(parts) with { Ending = ending };
    }

    /// <summary>Makes a scene that leads to others. It begins with its first part.</summary>
    public static SceneFile Scene(SceneWay[] next, params (string Name, ScenePart Part)[] parts)
    {
        return CreateScene(parts) with { Next = next };
    }

    public static SceneWay To(string scene, string? needs = null)
    {
        return new SceneWay { Scene = scene, Needs = needs is null ? null : [needs] };
    }

    public static ScenePart Say(string goTo, params SceneLine[] lines)
    {
        return new ScenePart { Lines = lines, GoTo = goTo };
    }

    public static ScenePart Ask(SceneLine line, params ConversationChoice[] choices)
    {
        return new ScenePart { Lines = [line], Choices = choices };
    }

    public static ConversationChoice Answer(string text, string goTo, string? needs = null)
    {
        return new ConversationChoice { Text = text, GoTo = goTo, Needs = needs is null ? null : [needs] };
    }

    public static SceneLine Line(string? who, string says, params StageDirection[] before)
    {
        return new SceneLine { Who = who, Says = says, Before = before };
    }

    private static SceneFile CreateScene((string Name, ScenePart Part)[] parts)
    {
        return new SceneFile
        {
            Title = "Test",
            Beginnings = [new ConversationWay { GoTo = parts[0].Name }],
            Parts = parts.ToDictionary(part => part.Name, part => part.Part),
        };
    }
}
