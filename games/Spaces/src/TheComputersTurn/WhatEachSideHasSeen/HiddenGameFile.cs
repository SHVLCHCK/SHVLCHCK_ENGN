// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Grids;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.TheComputersTurn.WhatEachSideHasSeen;

/// <summary>The contents of <c>placeholder_what-each-side-has-seen.json</c>.</summary>
internal sealed record HiddenGameFile
{
    public const string FileName = "the-computers-turn/what-each-side-has-seen/placeholder_what-each-side-has-seen.json";

    public static DataFormat<HiddenGameFile> Format { get; } = new(
        "what-each-side-has-seen", version: 1, "A board game in which nobody sees the whole board.", HiddenGameJson.Default.HiddenGameFile);

    [DataValue("How many steps each side has in a turn.", Minimum = 1, Maximum = 20)]
    public required int StepsPerTurn { get; init; }

    [DataValue("How many tiles far both sides see.", Minimum = 1, Maximum = GridSight.MostDistance)]
    public required int TilesOfSight { get; init; }

    [DataValue("How long each step of the computer takes, in seconds.", Minimum = 0.01, Maximum = 5)]
    public required float SecondsPerStep { get; init; }

    [DataValue("How bright a tile is that was seen before. 1 is as bright as one in sight.", Minimum = 0, Maximum = 1)]
    public required float BrightnessOfRemembered { get; init; }

    [DataValue("The words.")]
    public required HiddenGameTexts Texts { get; init; }

    [DataValue("The sound when somebody in sight takes a block.", FileExtension = ".wav")]
    public required string TakeSound { get; init; }

    [DataValue("The board. The sides begin at 'player' and 'computer', blocks lie at 'block', and doors are at 'door'.")]
    public required TileMapEntry Map { get; init; }
}

/// <summary>What the player reads. {own} is how many blocks the player has, and {steps} how many steps are left.</summary>
internal sealed record HiddenGameTexts
{
    [DataValue("The line at the top in the turn of the player.")]
    public required string OwnTurn { get; init; }

    [DataValue("The line at the top in the turn of the computer.")]
    public required string OtherTurn { get; init; }

    [DataValue("The line at the top while the picture shows what the computer knows.")]
    public required string TheirView { get; init; }

    [DataValue("The line at the top at the end. {other} is how many blocks the computer has.")]
    public required string Over { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {end-turn}, become keys.")]
    public required string Help { get; init; }

    [DataValue("The line at the bottom after the end.")]
    public required string Again { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(HiddenGameFile))]
internal sealed partial class HiddenGameJson : JsonSerializerContext;
