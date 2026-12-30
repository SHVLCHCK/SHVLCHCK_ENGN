// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Games.CommonGround.Shared.Drawing;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.CommonGround.Green;

/// <summary>The contents of <c>green/green.json</c>: the heroine, who comes, and the map.</summary>
internal sealed record GreenFile
{
    public const string FileName = "green/green.json";
    public const string MovesFileName = "green/moves.json";
    public const string EnemiesFileName = "green/enemies.json";

    public static DataFormat<GreenFile> Format { get; } = new(
        "green", version: 1, "The green: the heroine, who comes, and the map.", GreenJson.Default.GreenFile);

    [DataValue("How the heroine walks.")]
    public required WalkSettings Walk { get; init; }

    [DataValue("What the heroine can take, and what happens when she is hit.")]
    public required FighterSettings Heroine { get; init; }

    [DataValue("The rats.")]
    public required CrowdOfRats Rats { get; init; }

    [DataValue("The enemies who live on the green.")]
    public required Residents Residents { get; init; }

    [DataValue(
        "The map. The mark 'heroine' is where she begins, rats come from the marks 'arrival', and each mark with the name of a resident is a home. A solid tile without a mark is a wall. "
            + "The marks of grounds and things are in ground/ground.json.")]
    public required TileMapEntry Map { get; init; }
}

/// <summary>How many rats there are, and how new ones come.</summary>
internal sealed record CrowdOfRats
{
    [DataValue("The numbers of rats that the player can choose, from the smallest to the largest.")]
    public required IReadOnlyList<int> Sizes { get; init; }

    [DataValue("The number at the beginning. It has to be one of the sizes.", Minimum = 1, Maximum = 5000)]
    public required int StartsWith { get; init; }

    [DataValue("How far from the heroine rats appear at least, in tiles.", Minimum = 0, Maximum = 100)]
    public required float TilesFromHeroine { get; init; }

    [DataValue("How many new ones come in a second at most, while there are too few.", Minimum = 1, Maximum = 1000)]
    public required float ArriveInSecond { get; init; }
}

/// <summary>The contents of <c>green/look.json</c>: how the green looks and sounds.</summary>
internal sealed record LookFile
{
    public const string FileName = "green/look.json";

    public static DataFormat<LookFile> Format { get; } = new(
        "green-look", version: 1, "How the green looks and sounds.", GreenJson.Default.LookFile);

    [DataValue("How many tiles the picture is wide at least.", Minimum = 5, Maximum = 200)]
    public required float ViewTilesWide { get; init; }

    [DataValue("How many tiles the picture is high.", Minimum = 5, Maximum = 200)]
    public required float ViewTilesHigh { get; init; }

    [DataValue("How the view follows the heroine.")]
    public required LevelCameraSettings Camera { get; init; }

    [DataValue("The heroine.")]
    public required FigureLook Heroine { get; init; }

    [DataValue("Each kind of enemy, by its name.")]
    public required IReadOnlyDictionary<string, FigureLook> Enemies { get; init; }

    [DataValue("Warnings and shots.")]
    public required AttackLook Attacks { get; init; }

    [DataValue("From which speed on the heroine runs instead of walking, in tiles per second.", Minimum = 0, Maximum = 100)]
    public required float RunsFrom { get; init; }

    [DataValue("How long somebody is white after a hit.", Minimum = 0, Maximum = 2)]
    public required float SecondsOfWhite { get; init; }

    [DataValue("How long the heroine is pale and then not, while nothing can hit her after a hit.", Minimum = 0.02, Maximum = 1)]
    public required float SecondsOfBlink { get; init; }

    [DataValue("How much of her is seen while she is pale, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float OpacityOfBlink { get; init; }

    [DataValue("The line at the top. {count} is how many rats there are, and {beaten} how many were driven off.")]
    public required string CountText { get; init; }

    [DataValue("The line at the top after the heroine was driven off. Names of actions in braces become keys here too.")]
    public required string OverText { get; init; }

    [DataValue("The line at the bottom. The name of an action in braces, such as {swing}, becomes the key that does it now.")]
    public required string HelpText { get; init; }

    [DataValue("The sounds.")]
    public required FightSoundsLook Sounds { get; init; }
}

/// <summary>The code that .NET generates for reading and writing the files of the green.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GreenFile))]
[JsonSerializable(typeof(LookFile))]
internal sealed partial class GreenJson : JsonSerializerContext;
