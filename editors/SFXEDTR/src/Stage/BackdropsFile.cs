// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What is behind an effect while somebody looks at it.</summary>
[JsonConverter(typeof(DataEnumConverter<BackdropKind>))]
internal enum BackdropKind
{
    Dark,
    Bright,
    Place,
    Floor,
    Workshop,
    LowSun,
    ToyWorld,
    CloseUp,
    Street,
    Stage,

    /// <summary>A meadow at night.</summary>
    Night,

    /// <summary>A yard with a fence, where a figure hits a post.</summary>
    Yard,

    /// <summary>A ring of old stones at dusk, for magic.</summary>
    Ruins,

    /// <summary>A dark hall with a row of bricks that a ball breaks.</summary>
    Bricks,

    /// <summary>The wall of a small shop, with a chest, a table and cards.</summary>
    Shop,

    /// <summary>The same shop with depth.</summary>
    ShopRoom,

    /// <summary>A lake between mountains, with a pier and a hut.</summary>
    Lake,

    /// <summary>A garden with a swimming pool.</summary>
    Pool,

    /// <summary>An old yard after the rain.</summary>
    Puddles,

    /// <summary>An open sea with a buoy and a small boat.</summary>
    Sea,

    /// <summary>A river with rocks, a small waterfall and logs that float.</summary>
    River,

    /// <summary>A bench in a garden with things that wear a material.</summary>
    Workbench,

    /// <summary>The same things in a dark room under a lamp.</summary>
    WorkbenchLamp,

    /// <summary>The bench in the garden at night.</summary>
    WorkbenchNight,

    /// <summary>Open ground up to the horizon, which wears a material.</summary>
    Ground,

    /// <summary>A clearing in a wood of old trees, for beams of light and fog.</summary>
    Clearing,

    /// <summary>An old room with two windows, for beams of light with dust.</summary>
    DustyRoom,

    /// <summary>A meadow with trees, bushes, a flag and a ball that rolls.</summary>
    Meadow,

    /// <summary>A dry plain with hardly any grass.</summary>
    DryPlain,

    /// <summary>A field without grass, for marks in the snow.</summary>
    SnowField,

    /// <summary>A flat pond with ledges and a cave, seen from the side.</summary>
    Pond,

    /// <summary>A moving picture of the tones of an effect that is only heard.</summary>
    Tones,

    /// <summary>A house with two rooms and a yard, seen from above, to hear where a sound comes from.</summary>
    Rooms,
}

/// <summary>The places in which effects are shown.</summary>
internal sealed record BackdropsFile
{
    public const string FileName = "backdrops.json";

    public static DataFormat<BackdropsFile> Format { get; } = new(
        "backdrops", version: 18, "The places in which SFXEDTR shows effects.", EditorJson.Default.BackdropsFile);

    [DataValue("How much of a flat world is seen from top to bottom, in units.", Minimum = 1, Maximum = 100)]
    public required float ViewHeight { get; init; }

    [DataValue("The same for the small pictures of the library, which show less so that it is larger.", Minimum = 1, Maximum = 100)]
    public required float CardViewHeight { get; init; }

    [DataValue("How far above the middle of a flat view an effect is.", Minimum = -50, Maximum = 50)]
    public required float EffectHeight { get; init; }

    [DataValue("How far a lamp can be dragged to each side, in units.", Minimum = 0, Maximum = 1000)]
    public required float FarthestMove { get; init; }

    [DataValue("A plain dark wall.")]
    public required WallEntry Dark { get; init; }

    [DataValue("A plain bright wall.")]
    public required WallEntry Bright { get; init; }

    [DataValue("A place in pixel art with a figure.")]
    public required PlaceEntry Place { get; init; }

    [DataValue("A floor with depth, around which the camera turns.")]
    public required SpaceEntry Floor { get; init; }

    [DataValue("A dark workshop with glowing metal.")]
    public required SpaceEntry Workshop { get; init; }

    [DataValue("A meadow with the sun low behind it.")]
    public required SpaceEntry LowSun { get; init; }

    [DataValue("A village that looks like toys, seen from above.")]
    public required SpaceEntry ToyWorld { get; init; }

    [DataValue("The camera that looks at the figure in the toy world from near by.")]
    public required CameraEntry CloseUp { get; init; }

    [DataValue("A street at night with a wet road.")]
    public required SpaceEntry Street { get; init; }

    [DataValue("A small stage with three colored lights.")]
    public required SpaceEntry Stage { get; init; }

    [DataValue("A meadow at night, for fire and fireworks.")]
    public required SpaceEntry Night { get; init; }

    [DataValue("A yard with a fence, for hits and shots.")]
    public required SpaceEntry Yard { get; init; }

    [DataValue("A ring of old stones at dusk, for magic.")]
    public required SpaceEntry Ruins { get; init; }

    [DataValue("A dark hall for the row of bricks.")]
    public required SpaceEntry BrickHall { get; init; }

    [DataValue("A small shop with depth, for rewards.")]
    public required SpaceEntry ShopRoom { get; init; }

    [DataValue("A lake between mountains.")]
    public required SpaceEntry Lake { get; init; }

    [DataValue("A garden with a swimming pool.")]
    public required SpaceEntry Pool { get; init; }

    [DataValue("An old yard after the rain, with puddles.")]
    public required SpaceEntry Puddles { get; init; }

    [DataValue("An open sea with a buoy and a small boat.")]
    public required SpaceEntry Sea { get; init; }

    [DataValue("A river with rocks, a small waterfall and logs that float.")]
    public required SpaceEntry River { get; init; }

    [DataValue("A bench in a garden in the sun, for materials.")]
    public required SpaceEntry Workbench { get; init; }

    [DataValue("The same in a dark room under a lamp.")]
    public required SpaceEntry WorkbenchLamp { get; init; }

    [DataValue("The bench in the garden at night.")]
    public required SpaceEntry WorkbenchNight { get; init; }

    [DataValue("Open ground up to the horizon, for materials of the ground.")]
    public required SpaceEntry Ground { get; init; }

    [DataValue("A clearing in a wood of old trees.")]
    public required SpaceEntry Clearing { get; init; }

    [DataValue("An old room with two windows on its left side.")]
    public required SpaceEntry DustyRoom { get; init; }

    [DataValue("A meadow in the wind, with trees, bushes, a flag and a ball.")]
    public required SpaceEntry Meadow { get; init; }

    [DataValue("The same on a dry plain with hardly any grass.")]
    public required SpaceEntry DryPlain { get; init; }

    [DataValue("A field without grass, which gets white when it snows.")]
    public required SpaceEntry SnowField { get; init; }

    [DataValue("A flat pond with ledges and a cave, seen from the side.")]
    public required PondEntry Pond { get; init; }

    [DataValue("What is in the shop.")]
    public required ShopEntry Shop { get; init; }

    [DataValue("What stands there for effects that need something to burn on or in front of.")]
    public required PropsEntry Props { get; init; }

    [DataValue("The figure that hits a post, for effects of weapons.")]
    public required TrainingEntry Training { get; init; }

    [DataValue("The row of bricks that a glowing ball breaks.")]
    public required BricksEntry Bricks { get; init; }

    [DataValue("The picture of the tones of an effect that is only heard.")]
    public required TonesEntry Tones { get; init; }

    [DataValue("The house with two rooms and a yard, in which somebody hears where a sound comes from.")]
    public required RoomsEntry Rooms { get; init; }
}

/// <summary>A small shop: its wall, and where things are in it. All places are to the right of the middle and above the ground.</summary>
internal sealed record ShopEntry
{
    [DataValue("The wall of the shop without depth.")]
    public required WallEntry Wall { get; init; }

    [DataValue("Shelves and other flat boxes on that wall, each by the place of its middle and its size.")]
    public required IReadOnlyList<ShelfEntry> Shelves { get; init; }

    [DataValue("Where something is picked up, on a table.")]
    public required SpotEntry Pickup { get; init; }

    [DataValue("Where coins are counted, to which what is picked up flies.")]
    public required SpotEntry Counter { get; init; }

    [DataValue("Where an effect begins at the chest, which stands below it.")]
    public required SpotEntry Chest { get; init; }

    [DataValue("The middle of the card that an effect changes.")]
    public required SpotEntry Card { get; init; }

    [DataValue("How high a card is.", Minimum = 0.1, Maximum = 10)]
    public required float CardHeight { get; init; }

    [DataValue("How far it is from the middle of one card to that of the next.", Minimum = 0.1, Maximum = 20)]
    public required float CardDistance { get; init; }

    [DataValue("The picture of the cards.")]
    public required string CardPicture { get; init; }

    [DataValue("Where each of three cards is on that picture: how far right, how far down, how wide and how high.")]
    public required IReadOnlyList<IReadOnlyList<int>> CardAreas { get; init; }

    [DataValue("The picture of the chest.")]
    public required string ThingsPicture { get; init; }

    [DataValue("Where the closed chest is on that picture.")]
    public required IReadOnlyList<int> ClosedChest { get; init; }

    [DataValue("Where the open chest is on that picture.")]
    public required IReadOnlyList<int> OpenChest { get; init; }

    [DataValue("How many pixels of the picture of the chest are one unit.", Minimum = 1, Maximum = 1000)]
    public required float ChestPixelsPerUnit { get; init; }

    [DataValue("The color of the table.")]
    public required Color TableColor { get; init; }

    [DataValue("The color of its legs.")]
    public required Color LegColor { get; init; }

    [DataValue("The color of the plate on which coins are counted.")]
    public required Color PlateColor { get; init; }

    [DataValue("The color of the coin on it.")]
    public required Color CoinColor { get; init; }
}

/// <summary>A flat box on the wall of the shop.</summary>
internal sealed record ShelfEntry
{
    [DataValue("How far its middle is to the right.")]
    public required float X { get; init; }

    [DataValue("How far its middle is above the ground.")]
    public required float Y { get; init; }

    [DataValue("How wide it is.", Minimum = 0.01, Maximum = 100)]
    public required float Width { get; init; }

    [DataValue("How high it is.", Minimum = 0.01, Maximum = 100)]
    public required float Height { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }
}

/// <summary>A row of bricks and the ball that breaks them.</summary>
internal sealed record BricksEntry
{
    [DataValue("How wide a brick is.", Minimum = 0.1, Maximum = 10)]
    public required float Width { get; init; }

    [DataValue("How high it is.", Minimum = 0.1, Maximum = 10)]
    public required float Height { get; init; }

    [DataValue("How deep it is in a place with depth.", Minimum = 0.1, Maximum = 10)]
    public required float Depth { get; init; }

    [DataValue("How far it is from the middle of one brick to that of the next.", Minimum = 0.1, Maximum = 20)]
    public required float Distance { get; init; }

    [DataValue("How far the middle of the row is above the ground.", Minimum = 0.1, Maximum = 20)]
    public required float Above { get; init; }

    [DataValue("How wide the ball is.", Minimum = 0.05, Maximum = 5)]
    public required float BallSize { get; init; }

    [DataValue("How fast the ball is, in units each second.", Minimum = 0.1, Maximum = 100)]
    public required float BallSpeed { get; init; }

    [DataValue("The color of the ball and its light.")]
    public required Color BallColor { get; init; }

    [DataValue("How strong its light is.", Minimum = 0, Maximum = 20)]
    public required float BallLight { get; init; }

    [DataValue("How far its light reaches.", Minimum = 0.1, Maximum = 100)]
    public required float BallLightReach { get; init; }

    [DataValue("The bricks from left to right.")]
    public required IReadOnlyList<BrickEntry> Row { get; init; }
}

/// <summary>One brick of the row.</summary>
internal sealed record BrickEntry
{
    [DataValue("What it is made of, which decides the shape of its pieces.")]
    public required EffectMaterial Kind { get; init; }

    [DataValue("Its color. One sees through a color that is not solid.")]
    public required Color Color { get; init; }

    [DataValue("The effect with which it breaks, until somebody works on another one for the same material.")]
    public required string Effect { get; init; }

    /// <summary>The same as <see cref="Kind"/>, for the graphics.</summary>
    [JsonIgnore]
    public BreakMaterial Material => (BreakMaterial)Kind;
}

/// <summary>A post, what it can be made of, and what each weapon does with it.</summary>
internal sealed record TrainingEntry
{
    [DataValue("How wide the post is.", Minimum = 0.05, Maximum = 5)]
    public required float PostWidth { get; init; }

    [DataValue("How high the post is.", Minimum = 0.1, Maximum = 10)]
    public required float PostHeight { get; init; }

    [DataValue("How much of the world is seen from top to bottom.", Minimum = 1, Maximum = 100)]
    public required float ViewHeight { get; init; }

    [DataValue("A wall behind which the figure goes, for effects that show it through walls.")]
    public required SolidEntry Wall { get; init; }

    [DataValue("What the post can be made of. The first one is used until somebody chooses another.")]
    public required IReadOnlyList<PostMaterialEntry> Materials { get; init; }

    [DataValue("What each weapon does.")]
    public required IReadOnlyList<WeaponEntry> Weapons { get; init; }
}

/// <summary>What the post is made of.</summary>
internal sealed record PostMaterialEntry
{
    [DataValue("What people read.")]
    public required string Name { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("The color of its upper end.")]
    public required Color TopColor { get; init; }

    [DataValue("The effect of a hit on it.")]
    public required string Sparks { get; init; }
}

/// <summary>What one weapon does.</summary>
internal sealed record WeaponEntry
{
    [DataValue("The weapon.")]
    public required EffectWeapon Weapon { get; init; }

    [DataValue("The movement of the figure, which is also its name among the places of the weapons.")]
    public required string Motion { get; init; }

    [DataValue("How far the feet are from the middle of the post.", Minimum = 0.1, Maximum = 20)]
    public required float Reach { get; init; }

    [DataValue("At which picture of the movement the effect of the weapon begins: when it swings, or when the shot leaves it.", Minimum = 0, Maximum = 600)]
    public required int BeginsAt { get; init; }

    [DataValue("At which picture the weapon does not swing any more.", Minimum = 0, Maximum = 600)]
    public required int EndsAt { get; init; }

    [DataValue("The pictures in which it hits, or in which something leaves it that flies.")]
    public required IReadOnlyList<int> HitsAt { get; init; }

    [DataValue("The effect of the weapon itself.")]
    public required string Effect { get; init; }

    [DataValue("The effect of what flies to the post. Without it, nothing flies.")]
    public string? Shot { get; init; }

    [DataValue("How fast that is, in units each second. It is needed with 'shot'.", Minimum = 0.1, Maximum = 200)]
    public float? ShotSpeed { get; init; }

    [DataValue("Whether it runs along the ground instead.")]
    public bool? ShotOnGround { get; init; }

    [DataValue("Whether one sees on the post what it is made of. Without it, one does not.")]
    public bool? ShowsMaterial { get; init; }

    [DataValue("How large that is. Without it, this is 1.", Minimum = 0.1, Maximum = 10)]
    public float? SparksSize { get; init; }

    [DataValue("The other effects where it hits.")]
    public required IReadOnlyList<string> Hits { get; init; }
}

/// <summary>Where the weapons are in each picture of the figure. The program that draws the figure writes this file.</summary>
internal sealed record WeaponPlacesFile
{
    public const string FileName = "weapon-places.json";

    public static DataFormat<WeaponPlacesFile> Format { get; } = new(
        "weapon-places", version: 1, "Where the weapons are in each picture of the figure.", EditorJson.Default.WeaponPlacesFile);

    [DataValue("For each movement, a list for each picture: where the hand is and where the tip is, each to the right and up from the feet. A whip also has the end of its handle.")]
    public required IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyList<float>>> Weapons { get; init; }
}

/// <summary>What an effect stands on, or in front of.</summary>
internal sealed record PropsEntry
{
    [DataValue("What an effect is on top of, such as a candle or a torch.")]
    public required SolidEntry Post { get; init; }

    [DataValue("The house behind an effect.")]
    public required SolidEntry House { get; init; }

    [DataValue("The chimney of the house.")]
    public required SolidEntry Chimney { get; init; }
}

/// <summary>A plain wall.</summary>
internal sealed record WallEntry
{
    [DataValue("The color of the wall in full light. A lamp brings it out.")]
    public required Color Wall { get; init; }

    [DataValue("The light that is everywhere.")]
    public required Color Light { get; init; }
}

/// <summary>A place seen from above, from the art of a finished game.</summary>
internal sealed record PlaceEntry
{
    [DataValue("How many pixels of the art fit into a unit.", Minimum = 1, Maximum = 256)]
    public required float PixelsPerUnit { get; init; }

    [DataValue("Where the ground is in its picture: left, top, width and height in pixels.")]
    public required IReadOnlyList<int> Ground { get; init; }

    [DataValue("Where the path is in the same picture.")]
    public required IReadOnlyList<int> Path { get; init; }

    [DataValue("The light for effects with lamps, which nobody would see by day.")]
    public required Color DuskLight { get; init; }

    [DataValue("Where the feet of the figure are.")]
    public required SpotEntry Figure { get; init; }

    [DataValue("Where the effect is.")]
    public required SpotEntry Effect { get; init; }

    [DataValue("A lamp that shows what a dark mood does.")]
    public required LampEntry Lamp { get; init; }

    [DataValue("What stands around.")]
    public required IReadOnlyList<ThingEntry> Things { get; init; }
}

/// <summary>A spot on the ground.</summary>
internal sealed record SpotEntry
{
    [DataValue("How far it is to the right of the middle.")]
    public required float X { get; init; }

    [DataValue("How far it is up the picture.")]
    public required float Y { get; init; }

    [DataValue("How high above the ground it is.")]
    public float? Height { get; init; }
}

/// <summary>A lamp of a backdrop.</summary>
internal sealed record LampEntry
{
    [DataValue("How far it is to the right of the middle.")]
    public required float X { get; init; }

    [DataValue("How far it is up the picture.")]
    public required float Y { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How bright it is.", Minimum = 0, Maximum = 10)]
    public required float Strength { get; init; }

    [DataValue("How far it reaches.", Minimum = 0.1, Maximum = 100)]
    public required float Reach { get; init; }
}

/// <summary>Something that stands on the ground.</summary>
internal sealed record ThingEntry
{
    [DataValue("Where it is in its picture: left, top, width and height in pixels.")]
    public required IReadOnlyList<int> Area { get; init; }

    [DataValue("How far it is to the right of the middle.")]
    public required float X { get; init; }

    [DataValue("Where its lower edge is.")]
    public required float Y { get; init; }
}

/// <summary>A place with depth: a floor with things on it.</summary>
internal sealed record SpaceEntry
{
    [DataValue("The color behind everything, when neither the place nor the effect brings a sky.")]
    public required Color Background { get; init; }

    [DataValue("The color of every other tile.")]
    public required Color LightTile { get; init; }

    [DataValue("The color of the tiles between them.")]
    public required Color DarkTile { get; init; }

    [DataValue("How long each side is.", Minimum = 1, Maximum = 2000)]
    public required float Size { get; init; }

    [DataValue("How many tiles each side has.", Minimum = 2, Maximum = 512)]
    public required int TilesPerSide { get; init; }

    [DataValue("From where it is seen.")]
    public required CameraEntry Camera { get; init; }

    [DataValue("From where it is seen when the effect is a sky with a sun, clouds or more. Without it, that is the same.")]
    public CameraEntry? SkyCamera { get; init; }

    [DataValue("Its light, when the effect brings no sky.")]
    public required SunEntry Sun { get; init; }

    [DataValue("Its sky, when the effect brings none.")]
    public SkyEntry? Sky { get; init; }

    [DataValue("Its light while an effect brings a weather, which one sees better by day. Without it, that is the usual one.")]
    public SunEntry? WeatherSun { get; init; }

    [DataValue("Its sky while an effect brings a weather. Without it, that is the usual one.")]
    public SkyEntry? WeatherSky { get; init; }

    [DataValue("Its light while a scene brings a weather and stays evening. Without it, that is the usual one.")]
    public SunEntry? EveningSun { get; init; }

    [DataValue("Its sky then. Without it, that is the usual one.")]
    public SkyEntry? EveningSky { get; init; }

    [DataValue("Whether light can always be brighter than white here, and not only for an effect that is made for it.")]
    public bool? HasBrightLight { get; init; }

    [DataValue("For how long it is bright and dark, for effects with eyes that get used to it.")]
    public DarknessEntry? Darkness { get; init; }

    [DataValue("How high above the floor the effect is.", Minimum = 0, Maximum = 100)]
    public required float EffectHeight { get; init; }

    [DataValue("What stands on the floor.")]
    public required IReadOnlyList<SolidEntry> Things { get; init; }

    [DataValue("A small roof with its posts, which stands there while an effect brings a weather, to see that it stays dry below. Without it, there is none.")]
    public IReadOnlyList<SolidEntry>? Shelter { get; init; }

    [DataValue("Its lamps. Without them, only the sun shines.")]
    public IReadOnlyList<SpaceLampEntry>? Lamps { get; init; }

    [DataValue("Whether its lamps are off while an effect brings cones of light of its own.")]
    public bool? LampsMakeRoom { get; init; }

    [DataValue("Where the figure stands. Without it, there is none.")]
    public FloorSpotEntry? Figure { get; init; }

    [DataValue("A wet road along the middle, in which the street is mirrored. Without it, there is only the floor.")]
    public RoadEntry? Road { get; init; }

    [DataValue("Its water, which also brings the ground around and below it instead of the floor. Without it, there is no water.")]
    public SpaceWaterEntry? Water { get; init; }

    [DataValue("What wears the material of the effect. Without it, nothing does.")]
    public SpaceMaterialEntry? Material { get; init; }

    [DataValue("Its meadow, which brings the ground instead of the floor and everything that moves in the wind. Without it, there is no wind.")]
    public SpaceMeadowEntry? Meadow { get; init; }

    [DataValue("Where a figure walks, or a small car drives, while an effect brings marks. Without it, nobody does.")]
    public WalkEntry? Walk { get; init; }

    [DataValue("How sounds echo there. Without it, they do not.")]
    public RoomValues? Echo { get; init; }
}

/// <summary>A circle around which somebody goes, to show marks in the ground.</summary>
internal sealed record WalkEntry
{
    [DataValue("How far its middle is to the right.")]
    public required float X { get; init; }

    [DataValue("How far its middle is to the front.")]
    public required float Z { get; init; }

    [DataValue("How far the figure is from the middle.", Minimum = 0.5, Maximum = 10)]
    public required float Radius { get; init; }

    [DataValue("The same for the small car.", Minimum = 0.8, Maximum = 10)]
    public required float CarRadius { get; init; }

    [DataValue("From where it is seen then.")]
    public required CameraEntry Camera { get; init; }
}

/// <summary>Land with grass, trees, bushes, a flag and a ball, over which the wind blows.</summary>
internal sealed record SpaceMeadowEntry
{
    [DataValue("The wind of the library that blows while somebody looks at an effect that brings none, such as grass.")]
    public required string UsualWind { get; init; }

    [DataValue("The grass of the library that grows while somebody looks at an effect that brings none, such as a wind.")]
    public required string UsualGrass { get; init; }

    [DataValue("How many blades of grass there are on each square unit in the middle. 0 is no grass.", Minimum = 0, Maximum = 1000)]
    public required float BladesPerUnit { get; init; }

    [DataValue("The color of the ground. Without it, it has the average color of the grass.")]
    public Color? LandColor { get; init; }

    [DataValue("How high the hills around the middle are.", Minimum = 0, Maximum = 100)]
    public required float HillHeight { get; init; }

    [DataValue("How many trees there are.", Minimum = 0, Maximum = 1000)]
    public required int Trees { get; init; }

    [DataValue("The color of their leaves.")]
    public required Color TreeColor { get; init; }

    [DataValue("How many bushes there are.", Minimum = 0, Maximum = 1000)]
    public required int Bushes { get; init; }

    [DataValue("The color of the bushes.")]
    public required Color BushColor { get; init; }

    [DataValue("How far the pole of the flag is to the right.")]
    public required float FlagX { get; init; }

    [DataValue("How far it is to the front.")]
    public required float FlagZ { get; init; }

    [DataValue("How high the pole is.", Minimum = 0.5, Maximum = 50)]
    public required float PoleHeight { get; init; }

    [DataValue("The color of the flag beside white.")]
    public required Color FlagColor { get; init; }

    [DataValue("How far the ball is to the right at first.")]
    public required float BallX { get; init; }

    [DataValue("How far it is to the front at first.")]
    public required float BallZ { get; init; }

    [DataValue("How wide the ball is.", Minimum = 0.05, Maximum = 5)]
    public required float BallWidth { get; init; }

    [DataValue("The color of the ball beside white.")]
    public required Color BallColor { get; init; }
}

/// <summary>What wears a material in a place with depth, and what it mirrors.</summary>
internal sealed record SpaceMaterialEntry
{
    [DataValue("Whether the whole floor wears it. Without it, the floor has its tiles.")]
    public bool? IsOnFloor { get; init; }

    [DataValue("How long each side of a floor is that wears it.", Minimum = 1, Maximum = 4000)]
    public required float FloorSize { get; init; }

    [DataValue("The things that wear it.")]
    public required IReadOnlyList<WornThingEntry> Things { get; init; }

    [DataValue("How long the things take to turn around once, in seconds.", Minimum = 1, Maximum = 600)]
    public required float TurnSeconds { get; init; }

    [DataValue("Where the picture is taken that the things mirror.")]
    public required FloorSpotEntry MirrorPlace { get; init; }

    [DataValue("How wide and deep the room around the middle is, in which that picture is put together again.", Minimum = 1, Maximum = 4000)]
    public required float RoomSize { get; init; }

    [DataValue("How high that room is.", Minimum = 1, Maximum = 4000)]
    public required float RoomHeight { get; init; }
}

/// <summary>A ball or a block that wears a material.</summary>
internal sealed record WornThingEntry
{
    [DataValue("Whether it is a ball. Without it, it is a block with round edges.")]
    public bool? IsBall { get; init; }

    [DataValue("How far it is to the right.")]
    public required float X { get; init; }

    [DataValue("How far it is to the front.")]
    public required float Z { get; init; }

    [DataValue("How far above the floor it begins.", Minimum = 0, Maximum = 100)]
    public required float Bottom { get; init; }

    [DataValue("How wide it is.", Minimum = 0.01, Maximum = 100)]
    public required float Width { get; init; }

    [DataValue("How high it is.", Minimum = 0.01, Maximum = 100)]
    public required float Height { get; init; }

    [DataValue("How deep it is. Without it, it is as deep as wide.", Minimum = 0.01, Maximum = 100)]
    public float? Depth { get; init; }

    [DataValue("How far it is turned at first, in degrees. Without it, it stands straight.", Minimum = -360, Maximum = 360)]
    public float? TurnDegrees { get; init; }
}

/// <summary>Which ground the water of a place is in. The program builds each of them.</summary>
[JsonConverter(typeof(DataEnumConverter<WaterShape>))]
internal enum WaterShape
{
    Lake,
    Pool,
    Puddles,
    Sea,
    River,
}

/// <summary>The water of a place with depth. What it looks like comes from the effect.</summary>
internal sealed record SpaceWaterEntry
{
    [DataValue("Which ground it is in.")]
    public required WaterShape Shape { get; init; }

    [DataValue("How high its surface is. The water of a lake, a sea and a river is always at 0, and that of the others below it. A river comes from higher places.", Minimum = -10, Maximum = 0)]
    public required float Height { get; init; }

    [DataValue("How large the cells are in which rings run.", Minimum = 0.001, Maximum = 10)]
    public required float RingCellSize { get; init; }

    [DataValue("How wide something is that a click throws into the water, from its middle to its edge.", Minimum = 0.001, Maximum = 10)]
    public required float TouchRadius { get; init; }

    [DataValue("How far it pushes the water down.", Minimum = 0.0001, Maximum = 10)]
    public required float TouchDepth { get; init; }

    [DataValue("The water of the library that is there while somebody looks at an effect that is no water, such as a splash.")]
    public required string UsualWater { get; init; }

    [DataValue("The effect of the library where a ball falls into the water. Without it, there is only a ring.")]
    public string? Splash { get; init; }

    [DataValue("The effect of the library where the river falls. Without it, nothing is seen there.")]
    public string? Waterfall { get; init; }
}

/// <summary>A spot on a floor with depth.</summary>
internal sealed record FloorSpotEntry
{
    [DataValue("How far it is to the right.")]
    public required float X { get; init; }

    [DataValue("How far it is to the front.")]
    public required float Z { get; init; }

    [DataValue("How high above the floor it is. Without it, it is on the floor.", Minimum = 0, Maximum = 100)]
    public float? Height { get; init; }
}

/// <summary>A lamp of a place with depth. It shines in a cone.</summary>
internal sealed record SpaceLampEntry
{
    [DataValue("Where it is.")]
    public required FloorSpotEntry Place { get; init; }

    [DataValue("The spot at which it points. Without it, it shines straight down.")]
    public FloorSpotEntry? Target { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How strong it is.", Minimum = 0, Maximum = 100)]
    public required float Strength { get; init; }

    [DataValue("How far it reaches.", Minimum = 0.1, Maximum = 1000)]
    public required float Reach { get; init; }

    [DataValue("How wide its cone is, in degrees.", Minimum = 1, Maximum = 180)]
    public required float ConeDegrees { get; init; }

    [DataValue("Which part of the cone gets softly darker toward its edge.", Minimum = 0, Maximum = 1)]
    public required float ConeSoftness { get; init; }
}

/// <summary>A wet road of cut stones that goes away from the camera.</summary>
internal sealed record RoadEntry
{
    [DataValue("How wide it is.", Minimum = 0.1, Maximum = 100)]
    public required float Width { get; init; }

    [DataValue("The color of its stones when they are dry.")]
    public required Color Color { get; init; }

    [DataValue("The color of the gaps between them.")]
    public required Color GapColor { get; init; }

    [DataValue("How long a stone is along the road, in units.", Minimum = 0.01, Maximum = 10)]
    public required float StoneSize { get; init; }

    [DataValue("How wet it is. 0 is a dry road, and 1 has puddles in the low places.", Minimum = 0, Maximum = 1)]
    public required float Wetness { get; init; }

    [DataValue("How far it is from the houses on one side to those on the other. What the road mirrors is put together again in there.", Minimum = 0.1, Maximum = 1000)]
    public required float StreetWidth { get; init; }

    [DataValue("How high the houses are.", Minimum = 0.1, Maximum = 1000)]
    public required float StreetHeight { get; init; }
}

/// <summary>A camera that goes around a spot.</summary>
internal sealed record CameraEntry
{
    [DataValue("How far the camera is from the spot, along the floor.", Minimum = 1, Maximum = 100)]
    public required float Distance { get; init; }

    [DataValue("How high the camera is.", Minimum = 0.1, Maximum = 100)]
    public required float Height { get; init; }

    [DataValue("How high the spot is.", Minimum = 0, Maximum = 100)]
    public required float TargetHeight { get; init; }

    [DataValue("How far the spot is to the right of the middle. Without it, it is not.")]
    public float? TargetX { get; init; }

    [DataValue("How far the spot is in front of the middle. Without it, it is not.")]
    public float? TargetZ { get; init; }

    [DataValue("Where the camera starts, in degrees around the spot. Without it, it starts in front.", Minimum = -360, Maximum = 360)]
    public float? StartDegrees { get; init; }

    [DataValue("How far it turns around the spot in one second. Without it, it does not go around.", Minimum = -360, Maximum = 360)]
    public float? TurnDegreesPerSecond { get; init; }

    [DataValue("How far it swings to each side. Without it, it does not swing.", Minimum = 0, Maximum = 180)]
    public float? SwingDegrees { get; init; }

    [DataValue("How long it takes to swing to both sides and back. Without it, this is 20 seconds.", Minimum = 1, Maximum = 600)]
    public float? SwingSeconds { get; init; }

    [DataValue("How low the camera gets when it goes down and up again. Without it, it stays at its height.", Minimum = 0.05, Maximum = 100)]
    public float? LowHeight { get; init; }

    [DataValue("How far it is from the spot when it is that low. Without it, the distance stays the same.", Minimum = 1, Maximum = 100)]
    public float? LowDistance { get; init; }

    [DataValue("How long it takes to go down and up again. Without it, this is 40 seconds.", Minimum = 1, Maximum = 600)]
    public float? LowSeconds { get; init; }
}

/// <summary>The light of a place with depth.</summary>
internal sealed record SunEntry
{
    [DataValue("Where the light comes from, in degrees around the middle. 0 is from the front, and 180 from behind.", Minimum = -360, Maximum = 360)]
    public required float TurnDegrees { get; init; }

    [DataValue("How high it stands, in degrees.", Minimum = 1, Maximum = 90)]
    public required float HeightDegrees { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How strong it is.", Minimum = 0, Maximum = 10)]
    public required float Strength { get; init; }

    [DataValue("The color in the shade.")]
    public required Color Shade { get; init; }

    [DataValue("How much light there is in the shade.", Minimum = 0, Maximum = 10)]
    public required float ShadeStrength { get; init; }

    [DataValue("How far from the camera shadows are seen. Without it, the engine chooses.", Minimum = 1, Maximum = 1000)]
    public float? ShadowDistance { get; init; }
}

/// <summary>The sky of a place with depth.</summary>
internal sealed record SkyEntry
{
    [DataValue("The color straight up.")]
    public required Color Top { get; init; }

    [DataValue("The color at the horizon.")]
    public required Color Horizon { get; init; }

    [DataValue("The color below the horizon.")]
    public required Color Below { get; init; }

    [DataValue("How high the color of the horizon reaches, in degrees.", Minimum = 0.1, Maximum = 90)]
    public required float HorizonDegrees { get; init; }
}

/// <summary>How a place gets dark and bright again.</summary>
internal sealed record DarknessEntry
{
    [DataValue("How long it is bright, in seconds.", Minimum = 0.1, Maximum = 600)]
    public required float BrightSeconds { get; init; }

    [DataValue("How long it is dark, in seconds.", Minimum = 0.1, Maximum = 600)]
    public required float DarkSeconds { get; init; }

    [DataValue("By how much its light is multiplied while it is bright.", Minimum = 0, Maximum = 100)]
    public required float BrightLight { get; init; }

    [DataValue("By how much its light is multiplied while it is dark.", Minimum = 0, Maximum = 100)]
    public required float DarkLight { get; init; }
}

/// <summary>Something solid on a floor.</summary>
internal sealed record SolidEntry
{
    [DataValue("What it is. Without it, it is a box.")]
    public SolidShape? Shape { get; init; }

    [DataValue("How far it is to the right.")]
    public required float X { get; init; }

    [DataValue("How far it is to the front.")]
    public required float Z { get; init; }

    [DataValue("How far above the floor it begins. Without it, it stands on the floor.", Minimum = 0, Maximum = 100)]
    public float? Bottom { get; init; }

    [DataValue("How wide it is.", Minimum = 0.01, Maximum = 200)]
    public required float Width { get; init; }

    [DataValue("How high it is.", Minimum = 0.01, Maximum = 200)]
    public required float Height { get; init; }

    [DataValue("How deep it is. Without it, it is as deep as wide.", Minimum = 0.01, Maximum = 200)]
    public float? Depth { get; init; }

    [DataValue("How far it is turned, in degrees. Without it, it stands straight.", Minimum = -360, Maximum = 360)]
    public float? TurnDegrees { get; init; }

    [DataValue("Its color, or that of the walls of a house and of the leaves of a tree.")]
    public required Color Color { get; init; }

    [DataValue("The color of the light in the windows of a town house and of the bulb of a street lamp. Without it, all windows are dark.")]
    public Color? LightColor { get; init; }

    [DataValue("The color of the roof of a house. Without it, the roof has the color of the walls.")]
    public Color? RoofColor { get; init; }

    [DataValue("How much light it gives off by itself, or its windows, bulbs and tail lights, where light can be brighter than white. Glowing metal has about 5. Without it, it gives off none.", Minimum = 0, Maximum = 1000)]
    public float? OwnLight { get; init; }
}

/// <summary>What something solid looks like.</summary>
[JsonConverter(typeof(DataEnumConverter<SolidShape>))]
internal enum SolidShape
{
    Box,
    Ball,
    Cone,
    House,
    Tree,
    TownHouse,
    StreetLamp,
    Car,

    /// <summary>A tree with a round crown of many leaves, through which light falls.</summary>
    LeafyTree,
}
