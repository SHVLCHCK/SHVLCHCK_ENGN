// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>village.json</c>: the village above the tunnels, what she can build in it, and who lives there.</summary>
internal sealed record VillageFile
{
    public const string FileName = "village.json";

    public static DataFormat<VillageFile> Format { get; } = new(
        "village", version: 1, "The village above the tunnels.", GameJson.Default.VillageFile);

    [DataValue("Where she can walk. Solid tiles are what stands there, such as houses.")]
    public required TileMapEntry Map { get; init; }

    [DataValue("How the camera looks at the village.")]
    public required ViewEntry Camera { get; init; }

    [DataValue("How much of the village the camera shows at most, in tiles to the sides and to the back.")]
    public required IReadOnlyList<float> ShowsTiles { get; init; }

    [DataValue("The evening light.")]
    public required LightEntry Light { get; init; }

    [DataValue("The ground of the village.")]
    public required VillageGround Ground { get; init; }

    [DataValue("The shapes of which things are made, by their names. Each shape is a list of pieces.")]
    public required IReadOnlyDictionary<string, IReadOnlyList<VillagePiece>> Models { get; init; }

    [DataValue("What stands in the village from the beginning, such as houses and trees.")]
    public required IReadOnlyList<VillageScenery> Scenery { get; init; }

    [DataValue("The places where a lamp shines.")]
    public required IReadOnlyList<VillageLamp> Lamps { get; init; }

    [DataValue("Where she is when she comes into the village, in tiles from the lower left corner.")]
    public required IReadOnlyList<float> Start { get; init; }

    [DataValue("Where the well is, which leads down into the tunnels.")]
    public required IReadOnlyList<float> Well { get; init; }

    [DataValue("Where the storage chest is.")]
    public required IReadOnlyList<float> Chest { get; init; }

    [DataValue("How near she has to be to something to use it, in tiles.", Minimum = 0.5, Maximum = 6)]
    public required float ReachesTiles { get; init; }

    [DataValue("The five lost things in the order of the story, with what each gives.")]
    public required IReadOnlyList<VillageBuilding> Buildings { get; init; }

    [DataValue("Those who live in the village.")]
    public required IReadOnlyList<Villager> Villagers { get; init; }

    [DataValue("How the box looks in which somebody talks.")]
    public required ConversationStyle Talk { get; init; }

    [DataValue("How long a house takes to rise, in seconds.", Minimum = 0.2, Maximum = 10)]
    public required float SecondsToBuild { get; init; }

    [DataValue("How many bricks lie in the room of a lost thing when all five are home.", Minimum = 1, Maximum = 100)]
    public required int BricksWhenAllAreHome { get; init; }

    [DataValue("The sounds.")]
    public required VillageSounds Sounds { get; init; }

    [DataValue("What the village says.")]
    public required VillageTexts Texts { get; init; }
}

/// <summary>The ground of the village.</summary>
internal sealed record VillageGround
{
    [DataValue("The picture of the grass.")]
    public required string Picture { get; init; }

    [DataValue("How many tiles one picture covers.", Minimum = 0.5, Maximum = 20)]
    public required float TilesPerPicture { get; init; }

    [DataValue("The picture of the paths.")]
    public required string PathPicture { get; init; }

    [DataValue("The paths, each as left, bottom, width and depth in tiles.")]
    public required IReadOnlyList<IReadOnlyList<float>> Paths { get; init; }
}

/// <summary>The kind of a piece of a shape.</summary>
[JsonConverter(typeof(DataEnumConverter<PieceShape>))]
internal enum PieceShape
{
    Box,
    Ball,

    /// <summary>A roof with two sides that slope to the front and the back.</summary>
    Roof,
}

/// <summary>A piece of a shape.</summary>
internal sealed record VillagePiece
{
    [DataValue("What it is.")]
    public required PieceShape Shape { get; init; }

    [DataValue("The middle of its lower side: to the right, up, and to the back, in tiles.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("Its width, height and depth, in tiles.")]
    public required IReadOnlyList<float> Size { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }
}

/// <summary>Something that stands in the village from the beginning.</summary>
internal sealed record VillageScenery
{
    [DataValue("The name of its shape.")]
    public required string Model { get; init; }

    [DataValue("Where it stands.")]
    public required IReadOnlyList<float> At { get; init; }
}

/// <summary>A lamp of the village.</summary>
internal sealed record VillageLamp
{
    [DataValue("Where it is.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("How high it is, in tiles.", Minimum = 0, Maximum = 10)]
    public required float Height { get; init; }

    [DataValue("How far it shines, in tiles.", Minimum = 0.5, Maximum = 20)]
    public required float Reach { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How strong it is.", Minimum = 0, Maximum = 5)]
    public required float Strength { get; init; }
}

/// <summary>One of the five lost things and the building that comes back with it.</summary>
internal sealed record VillageBuilding
{
    [DataValue("Its name in saved games, such as oven.")]
    public required string Name { get; init; }

    [DataValue("The word for the lost thing, such as The oven.")]
    public required string Lost { get; init; }

    [DataValue("The word for the building, such as Bakery.")]
    public required string Building { get; init; }

    [DataValue("Where its place is.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("What it costs and gives, for the first time and, when there is one, the second time.")]
    public required IReadOnlyList<VillageLevel> Levels { get; init; }
}

/// <summary>One size of a building.</summary>
internal sealed record VillageLevel
{
    [DataValue("Its price in bricks.", Minimum = 1, Maximum = 2000)]
    public required int Bricks { get; init; }

    [DataValue("What it gives, as a sentence.")]
    public required string Sentence { get; init; }

    [DataValue("The name of its shape.")]
    public required string Model { get; init; }

    [DataValue("How many honey cakes she gets at the beginning of each night.", Minimum = 0, Maximum = 10)]
    public int? Cakes { get; init; }

    [DataValue("The tools and jars that she gets, by their names in items.json.")]
    public IReadOnlyList<string>? Things { get; init; }

    [DataValue("How often a night she can swap the upgrades that she is offered.", Minimum = 0, Maximum = 10)]
    public int? Swaps { get; init; }

    [DataValue("How many squares the bag has.", Minimum = 1, Maximum = 40)]
    public int? BagSquares { get; init; }

    [DataValue("Whether this is the end of the story.")]
    public bool? IsTheEnd { get; init; }
}

/// <summary>Somebody who lives in the village.</summary>
internal sealed record Villager
{
    [DataValue("Where they stand.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("The word for them, such as Baker.")]
    public required string Word { get; init; }

    [DataValue("Their picture.")]
    public required string Picture { get; init; }

    [DataValue("How high they are, in tiles.", Minimum = 0.2, Maximum = 5)]
    public required float Height { get; init; }

    [DataValue("The file of what they say.")]
    public required string Conversation { get; init; }
}

/// <summary>The sounds of the village.</summary>
internal sealed record VillageSounds
{
    [DataValue("When something is built.")]
    public required string Build { get; init; }

    [DataValue("When she cannot build.")]
    public required string Refuse { get; init; }
}

/// <summary>The texts of the village. {bricks}, {price}, {name}, {sentence} and the actions of input.json are put into them.</summary>
internal sealed record VillageTexts
{
    [DataValue("The heading over the village.")]
    public required string Title { get; init; }

    [DataValue("How many bricks are at home. {bricks} is the number.")]
    public required string Bricks { get; init; }

    [DataValue("At the well.")]
    public required string Well { get; init; }

    [DataValue("At the storage chest.")]
    public required string Chest { get; init; }

    [DataValue("At a villager. {name} is who.")]
    public required string Talk { get; init; }

    [DataValue("At a place whose lost thing is not home yet.")]
    public required string Empty { get; init; }

    [DataValue("At a place where she can build.")]
    public required string Build { get; init; }

    [DataValue("At a place where she cannot pay yet.")]
    public required string TooFew { get; init; }

    [DataValue("At a building that is as large as it gets.")]
    public required string Finished { get; init; }

    [DataValue("At the beginning after she was beaten.")]
    public required string WokeUp { get; init; }

    [DataValue("After the bell was built.")]
    public required string TheEnd { get; init; }

    [DataValue("When she finds a lost thing below. {name} is the thing.")]
    public required string Found { get; init; }

    [DataValue("In the room of a lost thing when all are home.")]
    public required string AllHome { get; init; }
}
