// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Talking;
using Shvlchck.Graphics;

namespace Shvlchck.DeepSett.Tests.Talking;

/// <summary>Short ways to write a conversation, and the box and the font of the real game.</summary>
internal static class TestConversations
{
    private static readonly Lazy<(TalkBoxStyle Style, Font Font)> RealBox = new(ReadRealBox);

    public static TalkBoxStyle Style => RealBox.Value.Style;

    /// <summary>Gets a font that can only measure.</summary>
    public static Font Font => RealBox.Value.Font;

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

    private static (TalkBoxStyle Style, Font Font) ReadRealBox()
    {
        using GameData data = GameData.Open(typeof(DeepSettGame).Assembly);
        TalkBoxStyle style = data.Read(TalkFile.FileName, TalkFile.Format).Box;
        return (style, Font.Load(data, style.Font, graphics: null));
    }
}
