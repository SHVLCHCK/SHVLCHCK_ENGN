// 261227_code
// 261227_documentation
using System.Text;
using System.Text.Json.Serialization;
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Tests.Data;

/// <summary>Marks in a schema that say which texts a voice speaks, so that check can find them without the game's types.</summary>
public sealed partial class SpokenTextTests
{
    private static readonly DataFormat<Talk> Format = new("talk", version: 1, "What somebody says.", TalkJson.Default.Talk);

    [Fact]
    public void TheSchemaSaysWhatIsSpokenAndByWhom()
    {
        GroupShape group = Assert.IsType<GroupShape>(SchemaReader.Read(Encoding.UTF8.GetBytes(Format.CreateSchema())).Contents);

        TextShape voice = FindText(group, "voice");
        TextShape says = FindText(group, "says");
        TextShape note = FindText(group, "note");
        Assert.Equal((true, false), (voice.IsVoiceName, voice.IsSpoken));
        Assert.Equal((false, true), (says.IsVoiceName, says.IsSpoken));
        Assert.Equal((false, false), (note.IsVoiceName, note.IsSpoken));
    }

    private static TextShape FindText(GroupShape group, string name)
    {
        return Assert.IsType<TextShape>(group.Properties.Single(property => property.Name == name).Shape);
    }

    internal sealed record Talk
    {
        [DataValue("Who speaks.", IsVoiceName = true)]
        public required string Voice { get; init; }

        [DataValue("What they say.", IsSpoken = true)]
        public required string Says { get; init; }

        [DataValue("A note.")]
        public required string Note { get; init; }
    }

    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    [JsonSerializable(typeof(Talk))]
    private sealed partial class TalkJson : JsonSerializerContext;
}
