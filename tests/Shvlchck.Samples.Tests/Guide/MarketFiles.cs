// 270101_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Scenes;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>market.json</c>.</summary>
internal sealed record MarketFile
{
    public static DataFormat<MarketFile> Format { get; } = new(
        "market", version: 1, "How people talk at the market.", MarketJson.Default.MarketFile);

    [DataValue("The box with the words.")]
    public required ConversationStyle Box { get; init; }

    [DataValue("How long a line stays when a scene goes on by itself.")]
    public required SelfReadingSettings SelfReading { get; init; }
}

/// <summary>What can happen in a scene of this game: everything that the engine knows, and somebody gets the bucket.</summary>
internal sealed record MarketDirection : StageDirection
{
    private const string BucketMark = "bucket";

    [DataValue("Who has the bucket from now on, by the name in the cast.")]
    public string? BucketTo { get; init; }

    public static bool HasBucket(Stage stage, string name)
    {
        return stage.HasMark(name, BucketMark);
    }

    // The engine now knows that this is something that happens, like entering or leaving.
    protected override IReadOnlyList<StageAction> ListActions()
    {
        return [.. base.ListActions(), new("bucketTo", BucketTo)];
    }

    // It checks that this person exists and is there.
    protected override IReadOnlyList<StageAction> ListPeople()
    {
        return [new("bucketTo", BucketTo)];
    }

    // This is all that the story remembers of it, also after going back and loading.
    protected override Stage Change(Stage stage)
    {
        if (BucketTo is null)
        {
            return stage;
        }

        foreach (StagePerson person in stage.People)
        {
            stage = stage.Unmark(person.Name, BucketMark);
        }

        return stage.Mark(BucketTo, BucketMark);
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MarketFile))]
[JsonSerializable(typeof(SceneFile<MarketDirection>), TypeInfoPropertyName = "SceneFile")]
internal sealed partial class MarketJson : JsonSerializerContext;
