// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>story.json</c>: the pages that tell the story, the letters of the Landlord, and what he says in his hall.</summary>
internal sealed record StoryFile
{
    public const string FileName = "story.json";

    public static DataFormat<StoryFile> Format { get; } = new(
        "story", version: 1, "The story: the beginning, the end, the letters of the Landlord and what he says.", GameJson.Default.StoryFile);

    [DataValue("The pages of the beginning, which come once for each new game.")]
    public required IReadOnlyList<StoryPage> Beginning { get; init; }

    [DataValue("The pages of the end, which come once after the bell hangs in its tower.")]
    public required IReadOnlyList<StoryPage> Ending { get; init; }

    [DataValue("His letters after a night, one for each night, in their order.")]
    public required IReadOnlyList<StoryPage> LettersAfterNights { get; init; }

    [DataValue("His letters while the village is built again, one for each building that rises, in their order.")]
    public required IReadOnlyList<StoryPage> LettersWhileBuilding { get; init; }

    [DataValue("What he says in his hall. No words are heard, and it never stops the fight.")]
    public required StoryHall Hall { get; init; }

    [DataValue("The voice in voices.json of everybody who speaks, by the name that the conversations give them.")]
    public required IReadOnlyDictionary<string, string> Voices { get; init; }

    [DataValue("How the Landlord looks when he comes up into the village.")]
    public required FigureEntry LandlordLook { get; init; }

    [DataValue("Where he stands there, in tiles.")]
    public required IReadOnlyList<float> LandlordStandsAt { get; init; }

    [DataValue("The small texts of the pages.")]
    public required StoryTexts Texts { get; init; }
}

/// <summary>One page of the story.</summary>
internal sealed record StoryPage
{
    [DataValue("The words. Keep them short, so that they fit into a narrow window with large text.")]
    public required string Text { get; init; }

    [DataValue("Where the camera looks: 'well', 'start', the name of a building, or left out to look at her.")]
    public string? Looks { get; init; }

    [DataValue("Who is named above the words, or left out for the story itself.")]
    public string? Who { get; init; }

    [DataValue("Whether the Landlord stands in the village while this page is read.")]
    public bool? ShowsLandlord { get; init; }
}

/// <summary>What the Landlord says during his fight.</summary>
internal sealed record StoryHall
{
    [DataValue("His name above the words.")]
    public required string Name { get; init; }

    [DataValue("What he says when the fight begins.")]
    public required string Begins { get; init; }

    [DataValue("What he says at the second stage, at the third, and so on.")]
    public required IReadOnlyList<string> Stages { get; init; }

    [DataValue("What he says when he is beaten.")]
    public required string Beaten { get; init; }

    [DataValue("How long the words stay.", Minimum = 1, Maximum = 20)]
    public required float Seconds { get; init; }
}

/// <summary>The small texts of the pages.</summary>
internal sealed record StoryTexts
{
    [DataValue("Below a page. {menu-select} and {pause} are replaced by the names of the keys.")]
    public required string Hint { get; init; }
}
