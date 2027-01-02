// 261229_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The file of an effect. Every family begins the same way, and exactly one of the last values says what it does. Only a wind and a weather can have parts too, and be together. Marks come with one of the others. A sound comes with any of them, or alone.</summary>
/// <remarks>
/// Read it with <see cref="Effect.Load"/>, <see cref="EffectMood.Load"/>, <see cref="EffectSky.Load"/>,
/// <see cref="EffectBrightLight.Load"/>, <see cref="EffectBlur.Load"/>, <see cref="EffectScreen.Load"/>, <see cref="EffectChange.Load"/>,
/// <see cref="EffectWater.Load"/>, <see cref="EffectSurface.Load"/>, <see cref="EffectWind.Load"/>,
/// <see cref="EffectGrass.Load"/>, <see cref="EffectWeather.Load"/>, <see cref="EffectSideWater.Load"/>,
/// <see cref="EffectFlatWeather.Load"/>, <see cref="EffectSlime.Load"/>, <see cref="EffectJelly.Load"/> or <see cref="EffectMarks.Load"/>, which also find mistakes that a schema cannot.
/// The library <c>Shvlchck.SoundMaking</c> reads its sound.
/// </remarks>
public sealed record EffectFile
{
    /// <summary>The part of an identifier or of the name of a color or curve, in words.</summary>
    internal const string NameMeaning = "a name that begins with a lowercase letter and has only letters, digits and hyphens, such as smoke";

    internal const string NamePattern = "^[a-z][a-zA-Z0-9-]*$";

    /// <summary>Gets the format of the file.</summary>
    public static DataFormat<EffectFile> Format { get; } = new(
        "effect",
        version: 1,
        "An effect that a game can play, or a mood, sky, bright light, blur, look of the screen, change of scenes, water, material, wind, grass, weather, slime or jelly that it can use, or a sound that is made while it plays, a room or a filter for sounds. SFXEDTR changes it.",
        EffectsJson.Default.EffectFile);

    /// <summary>Gets the name that people read.</summary>
    [DataValue("The name that people read, such as Heavy hit.", Pattern = "\\S", PatternMeaning = "a name that is not empty")]
    public required string Name { get; init; }

    /// <summary>Gets what it is, in one sentence.</summary>
    [DataValue("What it is, in one sentence.", Pattern = "\\S", PatternMeaning = "a sentence that is not empty")]
    public required string About { get; init; }

    /// <summary>Gets its shelf in the library.</summary>
    [DataValue("Where it is in the library.")]
    public required EffectTheme Theme { get; init; }

    /// <summary>Gets the name of its card, which it shares with other versions.</summary>
    [DataValue("The card in the library. Effects with the same group are versions of each other.", Pattern = "\\S", PatternMeaning = "a name that is not empty")]
    public required string Group { get; init; }

    /// <summary>Gets everyday words that find it.</summary>
    [DataValue("Everyday words that somebody could search for, such as boom.")]
    public required IReadOnlyList<string> Tags { get; init; }

    /// <summary>Gets where it works.</summary>
    [DataValue("Where it works: in flat games (2d), in games with depth (3d), or in both.")]
    public required IReadOnlyList<EffectWorld> Views { get; init; }

    /// <summary>Gets where a game puts it, or null for anywhere in the air.</summary>
    [DataValue("Where a game puts it: 'ground' on the ground, 'post' on top of something thin such as a candle, 'house' in front of a house, 'chimney' on top of one, 'weapon' at a weapon that swings or shoots, 'shot' on what flies from it, 'hit' where it hits something, 'figure' on a figure, 'beam' from one figure to another, 'missile' on what flies from one to another, 'shield' around a figure, 'sea' and 'river' in such water, 'waterfall' where a river falls, 'thing' on things that wear a material, 'floor' on all of the ground, 'meadow' on open land with grass, 'viewer' around the camera, with which the game moves it, 'pond' in a pond that is seen from the side, 'underWater' in one that the camera is inside of, or 'air' anywhere, which also counts without this value. SFXEDTR shows it there.")]
    public EffectSpot? Spot { get; init; }

    /// <summary>Gets the weapon with which SFXEDTR shows it, or null for the sword.</summary>
    [DataValue("The weapon with which SFXEDTR shows it, when 'spot' is 'weapon', 'shot' or 'hit'. Without it, that is the sword.")]
    public EffectWeapon? Weapon { get; init; }

    /// <summary>Gets how high all of it reaches, or null when nobody measured it.</summary>
    [DataValue("How high all of it is, in units, from its lowest point to its highest. SFXEDTR then shows just as much of the world.", Minimum = 0.1, Maximum = 1000)]
    public float? Height { get; init; }

    /// <summary>Gets the art style that it was made for.</summary>
    [DataValue("The art style that it was made for.")]
    public required ArtStyleName Style { get; init; }

    /// <summary>Gets its colors by name.</summary>
    [DataValue("The colors by name. The rest of the file uses the names, so a change here is seen everywhere.")]
    public required IReadOnlyDictionary<string, Color> Colors { get; init; }

    /// <summary>Gets how large it is, or null for 1.</summary>
    [DataValue("How large all of it is. 1 is as written below, which is also what counts without this value.", Minimum = 0.1, Maximum = 10)]
    public float? Size { get; init; }

    /// <summary>Gets how fast it runs, or null for 1.</summary>
    [DataValue("How fast all of it runs. 1 is as written below.", Minimum = 0.1, Maximum = 10)]
    public float? Speed { get; init; }

    /// <summary>Gets how strong it is, or null for 1.</summary>
    [DataValue("How strong all of it is: how many things fly, how bright lamps are and how much the view shakes. 0 is none, and 1 is as written below.", Minimum = 0, Maximum = 3)]
    public float? Strength { get; init; }

    /// <summary>Gets up to four controls of its own, or null for none.</summary>
    [DataValue("Up to four controls of its own, for what somebody would most like to change.")]
    public IReadOnlyList<EffectControl>? Controls { get; init; }

    /// <summary>Gets curves of its own by name, or null for none.</summary>
    [DataValue("Curves of its own by name. The usual ones, such as fade and swell, are always there.")]
    public IReadOnlyDictionary<string, IReadOnlyList<CurvePoint>>? Curves { get; init; }

    /// <summary>Gets values that differ in another art style, or null for none.</summary>
    [DataValue("Values that are different in another art style. First the name of the style, then the place of each value, such as smoke.size.", Minimum = -10000, Maximum = 10000, CanUseCurve = true)]
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, Amount>>? Styles { get; init; }

    /// <summary>Gets what it is made of, or null for the other families.</summary>
    [DataValue("What it is made of, for an effect that plays at a place. A file has either parts or one of the other families: mood, sky, brightLight, blur, screen, change, water, material, wind, grass, weather, slime or jelly. Only 'wind' and 'weather' can be together with parts, and 'marks' come with one of the other families. A 'sound' can be alone or together with any of them.")]
    public IReadOnlyList<EffectPart>? Parts { get; init; }

    /// <summary>Gets the light and colors of a whole flat or deep world, or null.</summary>
    [DataValue("The light and the colors of the whole picture.")]
    public MoodValues? Mood { get; init; }

    /// <summary>Gets the sky and haze of a world with depth, or null.</summary>
    [DataValue("The sky, the haze and the sun of a world with depth.")]
    public SkyValues? Sky { get; init; }

    /// <summary>Gets how light that is brighter than white is shown, or null.</summary>
    [DataValue("How the picture shows light that is brighter than white.")]
    public BrightLightValues? BrightLight { get; init; }

    /// <summary>Gets how the background blurs, or null.</summary>
    [DataValue("How everything far away blurs in a world with depth.")]
    public BlurValues? Blur { get; init; }

    /// <summary>Gets how the whole picture looks, or null.</summary>
    [DataValue("How the whole finished picture looks, such as on an old TV.")]
    public ScreenValues? Screen { get; init; }

    /// <summary>Gets how one picture becomes the next, or null.</summary>
    [DataValue("How one scene of a game becomes the next.")]
    public ChangeValues? Change { get; init; }

    /// <summary>Gets what water looks like, or null.</summary>
    [DataValue("What water looks like, such as a lake or a puddle in a world with depth, or a pond seen from the side in a flat view.")]
    public WaterValues? Water { get; init; }

    /// <summary>Gets what things are made of in a world with depth, or null.</summary>
    [DataValue("What things of a world with depth are made of, such as gold, glass or a lawn.")]
    public MaterialValues? Material { get; init; }

    /// <summary>Gets how the wind blows, or null.</summary>
    [DataValue("How the wind blows over a world with depth, such as a light breeze. It can be together with 'parts', such as the flying sand of a sandstorm, and with 'weather', then also in a flat view.")]
    public WindValues? Wind { get; init; }

    /// <summary>Gets what grass looks like in a world with depth, or null.</summary>
    [DataValue("What the grass of a world with depth looks like, blade by blade, such as a meadow.")]
    public GrassValues? Grass { get; init; }

    /// <summary>Gets what falls from the sky, and how wet and white that makes the world, or null.</summary>
    [DataValue("Rain, hail, snow or ash, and how wet and white the world gets, or fog in a flat view. It can be together with 'wind', and with 'parts', which are one strike when it has 'lightning'.")]
    public WeatherValues? Weather { get; init; }

    /// <summary>Gets what slime looks like and how it moves in a flat view, or null.</summary>
    [DataValue("Slime in a flat view: drops that flow into each other and apart again.")]
    public SlimeValues? Slime { get; init; }

    /// <summary>Gets how a picture wobbles in a flat view, or null.</summary>
    [DataValue("How a picture of a flat view wobbles when it lands, is pushed or is hit.")]
    public JellyValues? Jelly { get; init; }

    /// <summary>Gets the marks that something leaves in the ground, the grass or the fog, or null for none.</summary>
    [DataValue("The marks that something leaves, such as footprints. They come together with 'material' or 'weather' for the ground and the snow, with 'grass', or with a 'sky' that has 'groundFog'. They are only seen, and the ground keeps its shape.")]
    public MarksValues? Marks { get; init; }

    /// <summary>Gets a sound that is made while it plays, or null for none.</summary>
    [DataValue("A sound that the game makes while it plays, such as rain, wind, a step or thunder. It is alone in a file that is only heard, or beside what one sees, so that rain is seen and heard from one file.")]
    public SoundValues? Sound { get; init; }

    /// <summary>Gets what a room sounds like, or null.</summary>
    [DataValue("A room in which sounds echo, such as a cave. It is alone in its file, and a game uses it for the room of the listener.")]
    public RoomValues? Room { get; init; }

    /// <summary>Gets what changes the tones of sounds, or null.</summary>
    [DataValue("What is between a sound and the listener, such as a wall or an old radio. It is alone in its file, so that a game can use it for any sound, or beside a 'sound', which then always has it.")]
    public FilterValues? Filter { get; init; }

    /// <summary>Gets how the thing that makes the sound moves, or null when the game says where it is.</summary>
    [DataValue("How the thing moves that makes the 'sound', such as a car that goes by. Without it, only the game says where it is.")]
    public MovementValues? Movement { get; init; }

    /// <summary>Gets whether there is nothing to see: the file has a sound, a room or a filter and none of the other families.</summary>
    internal bool IsOnlyHeard => (Sound is not null || Room is not null || Filter is not null) && this is
    {
        Parts: null, Mood: null, Sky: null, BrightLight: null, Blur: null, Screen: null, Change: null, Water: null, Material: null,
        Wind: null, Grass: null, Weather: null, Slime: null, Jelly: null, Marks: null,
    };

    /// <summary>Gives every place that uses a color, as a path in the file, with the name of the color.</summary>
    internal IEnumerable<(string Path, string Color)> FindColorNames()
    {
        IEnumerable<(string Path, string? Color)> names = (Parts ?? [])
            .SelectMany((part, index) => part.GetColorNames().Select(name => ($"parts[{index}].{name.ValueName}", name.Color)))
            .Concat((Mood?.GetColorNames() ?? []).Select(name => ($"mood.{name.ValueName}", name.Color)))
            .Concat((Sky?.GetColorNames() ?? []).Select(name => ($"sky.{name.ValueName}", name.Color)))
            .Concat((Screen?.GetColorNames() ?? []).Select(name => ($"screen.{name.ValueName}", name.Color)))
            .Concat((Change?.GetColorNames() ?? []).Select(name => ($"change.{name.ValueName}", name.Color)))
            .Concat((Water?.GetColorNames() ?? []).Select(name => ($"water.{name.ValueName}", name.Color)))
            .Concat((Material?.GetColorNames() ?? []).Select(name => ($"material.{name.ValueName}", name.Color)))
            .Concat((Wind?.GetColorNames() ?? []).Select(name => ($"wind.{name.ValueName}", name.Color)))
            .Concat((Grass?.GetColorNames() ?? []).Select(name => ($"grass.{name.ValueName}", name.Color)))
            .Concat((Weather?.GetColorNames() ?? []).Select(name => ($"weather.{name.ValueName}", name.Color)))
            .Concat((Slime?.GetColorNames() ?? []).Select(name => ($"slime.{name.ValueName}", name.Color)))
            .Concat((Jelly?.GetColorNames() ?? []).Select(name => ($"jelly.{name.ValueName}", name.Color)));

        foreach ((string path, string? color) in names)
        {
            if (color is not null)
            {
                yield return (path, color);
            }
        }
    }
}

/// <summary>Where a game puts an effect.</summary>
[JsonConverter(typeof(DataEnumConverter<EffectSpot>))]
public enum EffectSpot
{
    /// <summary>Anywhere in the air, such as where something is hit.</summary>
    Air,

    /// <summary>On the ground, such as a campfire.</summary>
    Ground,

    /// <summary>On top of something thin, such as a candle.</summary>
    Post,

    /// <summary>On the ground in front of a house that is about 4 units wide and high.</summary>
    House,

    /// <summary>On top of a chimney.</summary>
    Chimney,

    /// <summary>At a weapon: along its blade while it swings, or where a shot leaves it.</summary>
    Weapon,

    /// <summary>On what flies from a weapon to what it hits, such as a bullet.</summary>
    Shot,

    /// <summary>Where a weapon hits something.</summary>
    Hit,

    /// <summary>On a figure, which the effect changes.</summary>
    Figure,

    /// <summary>From one figure to another, such as lightning. The game says where it ends.</summary>
    Beam,

    /// <summary>On what flies from one figure to another, such as a fireball. The game ends the effect where it hits.</summary>
    Missile,

    /// <summary>Around a figure or in front of it. The game says where it is hit.</summary>
    Shield,

    /// <summary>Where a ball hits a brick or something else that breaks.</summary>
    Brick,

    /// <summary>Where something is picked up, such as a coin. The game says where it flies to, such as where coins are counted.</summary>
    Pickup,

    /// <summary>At a chest that opens.</summary>
    Chest,

    /// <summary>On a card or another flat picture, which the effect changes.</summary>
    Card,

    /// <summary>Water between hills or meadows, such as a lake or a pond.</summary>
    Lake,

    /// <summary>Water in a basin with straight walls, such as a swimming pool.</summary>
    Pool,

    /// <summary>Water that is only a little deep, such as puddles in a yard.</summary>
    Puddles,

    /// <summary>An open sea, or something that falls into it.</summary>
    Sea,

    /// <summary>A river, or something that falls into it.</summary>
    River,

    /// <summary>Along the edge over which a river falls, with the water below it.</summary>
    Waterfall,

    /// <summary>On things that wear a material, such as a bottle or a chest.</summary>
    Thing,

    /// <summary>On all of the ground, such as a lawn. The pattern of a material then goes on from one piece of the ground to the next.</summary>
    Floor,

    /// <summary>On open land with grass, such as a whirlwind.</summary>
    Meadow,

    /// <summary>Around the camera, such as flying sand. The game moves the effect along with the camera.</summary>
    Viewer,

    /// <summary>In a pond of a flat world that is seen from the side.</summary>
    Pond,

    /// <summary>All around, because the camera is under water in a flat world.</summary>
    UnderWater,
}

/// <summary>A weapon with which SFXEDTR shows an effect. A game can have others.</summary>
[JsonConverter(typeof(DataEnumConverter<EffectWeapon>))]
public enum EffectWeapon
{
    /// <summary>A sword that swings once.</summary>
    Sword,

    /// <summary>A heavy axe for two hands.</summary>
    Axe,

    /// <summary>A sword that swings down and up again.</summary>
    DoubleCut,

    /// <summary>Claws on a hand.</summary>
    Claws,

    /// <summary>A long whip.</summary>
    Whip,

    /// <summary>A shovel that digs.</summary>
    Shovel,

    /// <summary>A pistol.</summary>
    Pistol,

    /// <summary>A shotgun.</summary>
    Shotgun,

    /// <summary>A cannon that is carried.</summary>
    Cannon,
}

/// <summary>A theme of the library of SFXEDTR.</summary>
[JsonConverter(typeof(DataEnumConverter<EffectTheme>))]
public enum EffectTheme
{
    /// <summary>Fire, smoke, explosions and fireworks.</summary>
    FireAndBlasts,

    /// <summary>Swings, sparks, shots, marks and numbers.</summary>
    Hits,

    /// <summary>Beams, shields, portals, healing and conditions.</summary>
    MagicAndEnergy,

    /// <summary>Shattering, dissolving and teleporting.</summary>
    BreakingAndChanging,

    /// <summary>Coins, confetti and treasure.</summary>
    RewardsAndSigns,

    /// <summary>Old screens, blur and ways from one scene to the next.</summary>
    ScreenAndSceneChanges,

    /// <summary>Lamps, evening and neon.</summary>
    LightAndMoods,

    /// <summary>Lakes, rivers, the sea and slime.</summary>
    Water,

    /// <summary>Rain, snow, clouds, lightning and the sky.</summary>
    WeatherAndSky,

    /// <summary>Grass, wind, leaves, footprints and fog.</summary>
    NatureAndGround,

    /// <summary>Metal, glass, wood, stone and what the ground is made of.</summary>
    Materials,

    /// <summary>Weather, fire, steps and rooms that are only heard.</summary>
    Sounds,
}

/// <summary>A kind of world in which an effect works.</summary>
[JsonConverter(typeof(DataEnumConverter<EffectWorld>))]
public enum EffectWorld
{
    /// <summary>A flat world, seen from the side or from above.</summary>
    [JsonStringEnumMemberName("2d")]
    Flat,

    /// <summary>A world with depth.</summary>
    [JsonStringEnumMemberName("3d")]
    Space,
}

/// <summary>One of the art styles in which effects can be drawn.</summary>
[JsonConverter(typeof(DataEnumConverter<ArtStyleName>))]
public enum ArtStyleName
{
    /// <summary>Soft edges and many colors, and everything moves in every picture.</summary>
    Realistic,

    /// <summary>Hard edges, few steps of color and fewer pictures in a second.</summary>
    Cartoon,

    /// <summary>Whole pixels of the size of the game's art, few colors and fewer pictures in a second.</summary>
    PixelArt,
}

/// <summary>A control that only one effect has. It multiplies values, so that 1 is the effect as it was written.</summary>
public sealed record EffectControl
{
    /// <summary>Gets the name beside the control.</summary>
    [DataValue("The name beside the control, such as Smoke.", Pattern = "\\S", PatternMeaning = "a name that is not empty")]
    public required string Name { get; init; }

    /// <summary>Gets what it does, in one sentence.</summary>
    [DataValue("What it does, in one sentence.", Pattern = "\\S", PatternMeaning = "a sentence that is not empty")]
    public required string About { get; init; }

    /// <summary>Gets where it is now, or null for 1.</summary>
    [DataValue("Where the control is now. 0 is none, 1 is as written, which also counts without this value, and 2 is twice as much.", Minimum = 0, Maximum = 10)]
    public float? Value { get; init; }

    /// <summary>Gets where it ends, or null for 2.</summary>
    [DataValue("Where the control ends. Without it, this is 2.", Minimum = 1, Maximum = 10)]
    public float? Most { get; init; }

    /// <summary>Gets the values that it multiplies.</summary>
    [DataValue("The values that it multiplies: the id of a part, a dot and the name of the value, such as smoke.count. For the other families, it is mood.contrast, sky.haze, brightLight.brightness, blur.strength, screen.strength, change.seconds, water.clearDistance, material.roughness, wind.speed, grass.height, slime.rise, jelly.softness, marks.depth or sound.strength.")]
    public required IReadOnlyList<string> Changes { get; init; }
}

/// <summary>A point of a curve. Between two points, the curve goes straight.</summary>
public sealed record CurvePoint
{
    /// <summary>Gets when it is.</summary>
    [DataValue("When it is: 0 is the beginning, and 1 the end.", Minimum = 0, Maximum = 1)]
    public required float At { get; init; }

    /// <summary>Gets how much there is then.</summary>
    [DataValue("By how much the number is multiplied then.", Minimum = 0, Maximum = 10)]
    public required float Value { get; init; }
}
