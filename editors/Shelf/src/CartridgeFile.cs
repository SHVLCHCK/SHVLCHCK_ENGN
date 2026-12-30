// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Editors.Shelf;

/// <summary>What happens when a cartridge is chosen.</summary>
[JsonConverter(typeof(DataEnumConverter<CartridgeAction>))]
internal enum CartridgeAction
{
    StartProgram,
    NewGame,
}

/// <summary>One cartridge on the shelf.</summary>
internal sealed record Cartridge
{
    [DataValue("The name under the cartridge.", Pattern = "\\S", PatternMeaning = "text that is not blank")]
    public required string Name { get; init; }

    [DataValue("One sentence about what it does.", Pattern = "\\S", PatternMeaning = "text that is not blank")]
    public required string Sentence { get; init; }

    [DataValue("The name of its picture, which the build copies from the img folder of the program, such as SFXEDTR-Cartridge.png.")]
    public required string Picture { get; init; }

    [DataValue("Whether it starts a program or makes a new game.")]
    public required CartridgeAction Does { get; init; }

    [DataValue("For startProgram, the folder of the program's project from the engine's folder, such as editors/SFXEDTR/src.")]
    public string? Program { get; init; }
}

/// <summary>The file <c>cartridges.json</c>: which cartridges the shelf shows.</summary>
internal sealed record CartridgeFile
{
    public const string FileName = "cartridges.json";

    public static DataFormat<CartridgeFile> Format { get; } = new(
        "cartridges", version: 1, "The cartridges of the shelf.", ShelfJson.Default.CartridgeFile);

    [DataValue("The cartridges, from left to right.")]
    public required IReadOnlyList<Cartridge> Cartridges { get; init; }
}

/// <summary>The code that .NET generates for reading the data files of the shelf.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CartridgeFile))]
internal sealed partial class ShelfJson : JsonSerializerContext;
