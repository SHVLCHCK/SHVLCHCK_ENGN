// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Conversations.Tests;

/// <summary>Short ways to write a conversation, and a box and a font for it.</summary>
internal static class TestConversations
{
    private static readonly Lazy<Font> LoadedFont = new(LoadFont);

    /// <summary>Gets the folder with the data of these tests.</summary>
    public static string DataFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Data");

    public static ConversationStyle Style { get; } = new()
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
            LettersPerSecond = 45f, SecondsAfterSentence = 0.2f, SecondsPerScrolledLine = 0.08f, SecondsBeforeChoosing = 0.25f,
        },
    };

    /// <summary>Gets a font that can only measure.</summary>
    public static Font Font => LoadedFont.Value;

    /// <summary>Makes a file with one beginning for each part that is named, without any conditions.</summary>
    public static ConversationFile Create(string beginning, params (string Name, ConversationPart Part)[] parts)
    {
        return Create([new ConversationWay { GoTo = beginning }], parts);
    }

    public static ConversationFile Create(ConversationWay[] beginnings, params (string Name, ConversationPart Part)[] parts)
    {
        return new ConversationFile { Beginnings = beginnings, Parts = parts.ToDictionary(part => part.Name, part => part.Part) };
    }

    /// <summary>Makes a part whose lines nobody says.</summary>
    public static ConversationPart Say(string goTo, params string[] lines)
    {
        return new ConversationPart { Lines = [.. lines.Select(line => new ConversationLine { Says = line })], GoTo = goTo };
    }

    public static ConversationPart Ask(string line, params ConversationChoice[] choices)
    {
        return new ConversationPart { Lines = [new ConversationLine { Says = line }], Choices = choices };
    }

    public static ConversationChoice Answer(string text, string goTo, string[]? needs = null, string[]? unless = null)
    {
        return new ConversationChoice { Text = text, GoTo = goTo, Needs = needs, Unless = unless };
    }

    /// <summary>Begins a conversation that uses a set of facts.</summary>
    public static Conversation Begin(ConversationFile file, HashSet<string>? facts = null)
    {
        HashSet<string> known = facts ?? [];
        return new Conversation(file, known.Contains, fact => known.Add(fact));
    }

    private static Font LoadFont()
    {
        using GameData data = GameData.OpenFolder(DataFolder);
        return Font.Load(data, Style.Font, graphics: null);
    }
}
