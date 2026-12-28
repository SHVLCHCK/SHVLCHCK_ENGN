// 261228_code
// 261227_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Scenes.Tests;

/// <summary>Makes small stories in a few words, for four people who are in every one of them.</summary>
internal static class TestStories
{
    private static readonly Lazy<Font> LoadedFont = new(LoadFont);

    /// <summary>Gets the folder with the story of these tests in files.</summary>
    public static string DataFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Data");

    public static IReadOnlyDictionary<string, SceneCastMember> Cast { get; } = new Dictionary<string, SceneCastMember>
    {
        ["heroine"] = new("Daughter", StageSpot.Left),
        ["smith"] = new("Smith", StageSpot.Right, new Color(200, 80, 40)),
        ["well digger"] = new("Old well digger", StageSpot.Middle),
        ["baker"] = new("Baker"),
    };

    public static ConversationStyle Box { get; } = new()
    {
        Font = "fonts/plain.json",
        DesignWidth = 1280f,
        DesignHeight = 720f,
        Width = 960f,
        SpaceBelow = 24f,
        Margin = 20f,
        VisibleLines = 3,
        Panel = Color.Black,
        Name = new TextStyle { LineHeight = 38f, Color = Color.White },
        Text = new TextStyle { LineHeight = 38f, Color = Color.White },
        Choices = new ChoicesStyle
        {
            Width = 560f,
            SpaceBelow = 12f,
            RowHeight = 46f,
            Text = new TextStyle { LineHeight = 36f, Color = Color.White },
            SelectedColor = Color.Black,
            SelectedRowColor = Color.White,
        },
        GoOnSign = new GoOnSignStyle { Width = 24f, Color = Color.White, SecondsOfBlink = 0.4f },
        Typing = new TypingSpeed
        {
            LettersPerSecond = 30f, SecondsAfterSentence = 0.2f, SecondsPerScrolledLine = 0.08f, SecondsBeforeChoosing = 0.1f,
        },
    };

    /// <summary>Gets a font that can only measure.</summary>
    public static Font Font => LoadedFont.Value;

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
        return Create(new StorySettings { Cast = Cast, Rules = rules, Places = ["well", "shaft"] }, scenes);
    }

    public static Story Create(StorySettings settings, params (string Name, SceneFile File)[] scenes)
    {
        return new Story([.. scenes.Select(scene => StoryScene.Create(scene.Name, scene.File, settings.Cast))], settings);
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

    private static Font LoadFont()
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        return Font.Load(data, "fonts/plain.json", graphics: null);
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
