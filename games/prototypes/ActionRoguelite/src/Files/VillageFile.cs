// 261231_code
// 261231_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.MapRooms;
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

    [DataValue("The kinds of light. The first one counts, and a key goes to the next one for comparing them.")]
    public required IReadOnlyList<VillageLight> Lights { get; init; }

    [DataValue("How the camera moves when she comes into the village.")]
    public required VillageArrival Arrival { get; init; }

    [DataValue("The ground of the village.")]
    public required VillageGround Ground { get; init; }

    [DataValue("The name of the model for a place where nothing stands yet.")]
    public required string EmptyPlace { get; init; }

    [DataValue("What stands in the village from the beginning, such as houses and trees.")]
    public required IReadOnlyList<VillageScenery> Scenery { get; init; }

    [DataValue("The places where a lamp shines.")]
    public required IReadOnlyList<VillageLamp> Lamps { get; init; }

    [DataValue("The effects that go on all the time.")]
    public required IReadOnlyList<VillageEffect> Effects { get; init; }

    [DataValue("The effects of a building that rises.")]
    public required VillageBuildEffects BuildEffects { get; init; }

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

/// <summary>One kind of light over the village, with the sky that belongs to it.</summary>
internal sealed record VillageLight
{
    [DataValue("The light on the ground and on everything.")]
    public required LightEntry Light { get; init; }

    [DataValue("The color of the sky straight above.")]
    public required Color SkyTop { get; init; }

    [DataValue("The color of the sky at the horizon, which is also that of everything far away.")]
    public required Color Horizon { get; init; }

    [DataValue("How bright the stars are.", Minimum = 0, Maximum = 10)]
    public required float Stars { get; init; }

    [DataValue("How much of the sky the clouds cover.", Minimum = 0, Maximum = 1)]
    public required float Clouds { get; init; }

    [DataValue("The color of the clouds.")]
    public required Color CloudColor { get; init; }
}

/// <summary>How she comes into the village: the camera begins low, where the sky is seen, and rises.</summary>
internal sealed record VillageArrival
{
    [DataValue("How long the camera takes, in seconds. 0 is not at all.", Minimum = 0, Maximum = 10)]
    public required float Seconds { get; init; }

    [DataValue("How far the camera looks down at the beginning, in degrees.", Minimum = 0, Maximum = 80)]
    public required float DegreesDown { get; init; }

    [DataValue("How high above the ground it looks at the beginning, in tiles.", Minimum = 0, Maximum = 20)]
    public required float LooksAbove { get; init; }

    [DataValue("How far away it is at the beginning, in tiles.", Minimum = 1, Maximum = 100)]
    public required float Distance { get; init; }
}

/// <summary>The ground of the village. Tiles with the mark path are ways, and grass grows on all others.</summary>
internal sealed record VillageGround
{
    [DataValue("The picture below the grass.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How many tiles one picture covers.", Minimum = 0.5, Maximum = 20)]
    public required float TilesPerPicture { get; init; }

    [DataValue("The ways.")]
    public required RoomPatch Path { get; init; }

    [DataValue("How far the ground goes on around the map, in tiles.", Minimum = 0, Maximum = 200)]
    public required float Beyond { get; init; }

    [DataValue("How far the grass goes on around the map, in tiles.", Minimum = 0, Maximum = 40)]
    public required float GrassBeyond { get; init; }

    [DataValue("The effect that says what the grass looks like.", FileExtension = ".json")]
    public required string Grass { get; init; }

    [DataValue("The color of the blades at the ground.")]
    public required Color GrassRoot { get; init; }

    [DataValue("The color of their tips.")]
    public required Color GrassTip { get; init; }

    [DataValue("How many blades grow on a tile.", Minimum = 1, Maximum = 1000)]
    public required float BladesPerTile { get; init; }

    [DataValue("How long the longest blades are, in tiles.", Minimum = 0.01, Maximum = 2)]
    public required float GrassHeight { get; init; }

    [DataValue("How wide a blade is, in tiles.", Minimum = 0.001, Maximum = 0.5)]
    public required float GrassWidth { get; init; }

    [DataValue("The effect that says how the wind blows.", FileExtension = ".json")]
    public required string Wind { get; init; }

    [DataValue("How far a gust bends what sways, in degrees for each tile per second of the wind.", Minimum = 0, Maximum = 10)]
    public required float Sway { get; init; }
}

/// <summary>An effect that goes on all the time in the village, such as smoke.</summary>
internal sealed record VillageEffect
{
    [DataValue("The effect.", FileExtension = ".json")]
    public required string Effect { get; init; }

    [DataValue("Where it is.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("How high it is, in tiles.", Minimum = 0, Maximum = 10)]
    public required float Height { get; init; }

    [DataValue("How large it is. 1 is as large as in its file.", Minimum = 0.05, Maximum = 10)]
    public required float Size { get; init; }

    [DataValue("The building to which it belongs. Leave it out when it is always there.")]
    public string? Building { get; init; }

    [DataValue("From which size of that building on it is there. Leave it out for the first one.", Minimum = 1, Maximum = 9)]
    public int? FromSize { get; init; }
}

/// <summary>What is seen when a building rises.</summary>
internal sealed record VillageBuildEffects
{
    [DataValue("The dust around it while it rises.", FileExtension = ".json")]
    public required string Dust { get; init; }

    [DataValue("How often dust flies up, in seconds.", Minimum = 0.05, Maximum = 5)]
    public required float SecondsBetweenDust { get; init; }

    [DataValue("When it stands.", FileExtension = ".json")]
    public required string Finished { get; init; }
}

/// <summary>Something that stands in the village from the beginning.</summary>
internal sealed record VillageScenery
{
    [DataValue("The name of its model in models.json.")]
    public required string Model { get; init; }

    [DataValue("Where it stands.")]
    public required IReadOnlyList<float> At { get; init; }

    [DataValue("How far it is turned to the left, in degrees. Leave it out for not at all.", Minimum = -360, Maximum = 360)]
    public float? Degrees { get; init; }

    [DataValue("Whether the wind bends it, such as a tree. Leave it out for something firm.")]
    public bool? Sways { get; init; }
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

    [DataValue("How strong it is.", Minimum = 0, Maximum = 10)]
    public required float Strength { get; init; }

    [DataValue("The building to which it belongs. Leave it out when it is always there.")]
    public string? Building { get; init; }

    [DataValue("From which size of that building on it shines. Leave it out for the first one.", Minimum = 1, Maximum = 9)]
    public int? FromSize { get; init; }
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

    [DataValue("The name of its model in models.json.")]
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

    [DataValue("How they look.")]
    public required FigureEntry Look { get; init; }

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

    [DataValue("Her steps in the village.", FileExtension = ".json")]
    public required string Step { get; init; }
}

/// <summary>The texts of the village. {bricks}, {price}, {name}, {sentence} and the actions of input.json are put into them.</summary>
internal sealed record VillageTexts
{
    [DataValue("The heading over the village. {light} is the name of the light.")]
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

    [DataValue("At a place where she can pay, but has no room for what the building gives.")]
    public required string NoRoom { get; init; }

    [DataValue("At a building that is as large as it gets.")]
    public required string Finished { get; init; }

    [DataValue("At the beginning after she was beaten.")]
    public required string WokeUp { get; init; }

    [DataValue("After the bell was built.")]
    public required string TheEnd { get; init; }

    [DataValue("On the page after a night, when nothing is missing any more.")]
    public required string NothingMissing { get; init; }

    [DataValue("When she finds a lost thing below. {name} is the thing.")]
    public required string Found { get; init; }

    [DataValue("In the room of a lost thing when all are home.")]
    public required string AllHome { get; init; }
}
