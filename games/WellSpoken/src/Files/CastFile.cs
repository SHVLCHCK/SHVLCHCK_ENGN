// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The contents of <c>cast.json</c>: everybody who can be on the stage.</summary>
internal sealed record CastFile
{
    public const string FileName = "cast.json";

    public static DataFormat<CastFile> Format { get; } = new(
        "cast", version: 1, "Everybody who can be on the stage.", WellSpokenJson.Default.CastFile);

    [DataValue("The people, badgers and jars. Each has the name of their usual voice in voices/voices.json.")]
    public required IReadOnlyDictionary<string, CastMember> People { get; init; }
}

/// <summary>Somebody who can be on the stage.</summary>
internal sealed record CastMember
{
    [DataValue("The name that the player reads above the words.")]
    public required string Name { get; init; }

    [DataValue("The color of the name.")]
    public required Color NameColor { get; init; }

    [DataValue("The echo that goes wherever they go, such as that of a jar, by its name in sounds.json. Without it, it is that of the place.")]
    public string? Echo { get; init; }

    [DataValue("Where they stand when a scene does not say it.")]
    public required StageSpot Stands { get; init; }

    [DataValue("The plain figure that shows until they are painted.")]
    public required PlainFigure Figure { get; init; }
}

/// <summary>A colored shape with a simple face. All sizes are in the unit of <c>stage.json</c>.</summary>
internal sealed record PlainFigure
{
    [DataValue("The shape.")]
    public required FigureShape Shape { get; init; }

    [DataValue("The color.")]
    public required Color Color { get; init; }

    [DataValue("The width.", Minimum = 10, Maximum = 2000)]
    public required float Width { get; init; }

    [DataValue("The height from the lower edge of the picture.", Minimum = 10, Maximum = 2000)]
    public required float Height { get; init; }
}

/// <summary>The shape of a plain figure.</summary>
[JsonConverter(typeof(DataEnumConverter<FigureShape>))]
internal enum FigureShape
{
    /// <summary>A round head above shoulders.</summary>
    Person,

    /// <summary>A round belly with a neck and a lid of wax.</summary>
    Jar,
}
