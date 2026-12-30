// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Records;

/// <summary>The contents of <c>records.json</c>, in which a game describes its lists of results.</summary>
internal sealed record RecordsFile
{
    public static DataFormat<RecordsFile> Format { get; } = new(
        "records", version: 1, "The lists of the best results that a game keeps for the player.", RecordsJson.Default.RecordsFile);

    [DataValue("The lists. Each one can have parts, such as one for each course. The game names them when it offers a result.")]
    public required IReadOnlyList<RecordListEntry> Lists { get; init; }
}

/// <summary>One list of results.</summary>
internal sealed record RecordListEntry
{
    [DataValue("A name of your own, such as \"scores\". The results of the player are kept under it, so do not change it later.")]
    public required string Name { get; init; }

    [DataValue("Which result is better.")]
    public required BetterResult Better { get; init; }

    [DataValue("What a result is.")]
    public required ResultKind Kind { get; init; }

    [DataValue("How many results are kept in each part of the list. 1 keeps only the best one.", Minimum = 1, Maximum = 100)]
    public required int Count { get; init; }
}

/// <summary>Which of two results is better.</summary>
[JsonConverter(typeof(DataEnumConverter<BetterResult>))]
internal enum BetterResult
{
    /// <summary>The larger one, as with points.</summary>
    More,

    /// <summary>The smaller one, as with a time.</summary>
    Less,
}

/// <summary>What a result is.</summary>
[JsonConverter(typeof(DataEnumConverter<ResultKind>))]
internal enum ResultKind
{
    /// <summary>A number, such as points.</summary>
    Number,

    /// <summary>A time in seconds, which is written with minutes.</summary>
    Time,
}
