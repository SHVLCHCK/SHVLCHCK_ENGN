// 270101_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Figures;
using Shvlchck.Scenes;

namespace Shvlchck.Games.Spaces.Story.LargePeople;

/// <summary>
/// The contents of <c>placeholder_people.json</c>. What they say and do is in <c>placeholder_scene.json</c>, what feelings look like is in
/// <c>placeholder_faces.json</c>, and how they move is in <c>placeholder_movement.json</c>.
/// </summary>
internal sealed record PeopleFile
{
    public const string FileName = "story/large-people/placeholder_people.json";
    public const string StoryFileName = "story/large-people/placeholder_story.json";
    public const string FacesFileName = "story/large-people/placeholder_faces.json";
    public const string MovementFileName = "story/large-people/placeholder_movement.json";

    public static DataFormat<PeopleFile> Format { get; } = new(
        "people", version: 1, "Large people who talk to each other.", PeopleJson.Default.PeopleFile);

    [DataValue("The people, by their names in the scene.")]
    public required IReadOnlyDictionary<string, LargePerson> People { get; init; }

    [DataValue("How large one pixel of their pictures is, in the size of the box.", Minimum = 0.1, Maximum = 50)]
    public required float UnitsPerPixel { get; init; }

    [DataValue("The box with the words.")]
    public required ConversationStyle Box { get; init; }

    [DataValue("How long a line stays when the scene goes on by itself.")]
    public required SelfReadingSettings SelfReading { get; init; }

    [DataValue("The line at the top.")]
    public required string TopText { get; init; }

    [DataValue("The line at the top after the end. Names of actions in braces, such as {use}, become keys.")]
    public required string AgainText { get; init; }
}

/// <summary>Somebody in the scene.</summary>
internal sealed record LargePerson
{
    [DataValue("The name that the player reads above the words.")]
    public required string Name { get; init; }

    [DataValue("The file of the figure, which says where its parts are in the picture.", FileExtension = ".json")]
    public required string Figure { get; init; }

    [DataValue("The color that the picture gets. White leaves it as it is.")]
    public required Color Color { get; init; }

    [DataValue("Where the person stands, from the left edge of the picture, in the size of the box.", Minimum = 0, Maximum = 10000)]
    public required float Place { get; init; }

    [DataValue("How much room the person needs to both sides, in the same size.", Minimum = 0, Maximum = 10000)]
    public required float Room { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PeopleFile))]
internal sealed partial class PeopleJson : JsonSerializerContext;
