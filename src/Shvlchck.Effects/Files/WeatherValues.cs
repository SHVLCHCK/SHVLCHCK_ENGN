// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of a weather in the file of an effect. <see cref="EffectWeather"/> uses them, and <see cref="EffectFlatWeather"/> in a flat view.</summary>
public sealed record WeatherValues
{
    /// <summary>These change something only in a flat view.</summary>
    internal static readonly string[] OnlyFlat = ["fogHeight", "fogSize", "coverDepth"];

    /// <summary>These change something only in a world with depth.</summary>
    internal static readonly string[] OnlyWithDepth = ["wetness", "puddles", "hazeStart", "hazeHalf"];

    /// <summary>Gets what falls, or fog.</summary>
    [DataValue("What falls: 'rain', 'hail', 'snow' or 'ash'. Rain makes the world wet, and the others make it white or gray. With 'fog', nothing falls, and fog lies on the ground. It is only for a flat view.")]
    public required WeatherKind Kind { get; init; }

    /// <summary>Gets how much falls.</summary>
    [DataValue("How much falls. 0 is nothing, 0.2 a drizzle and 1 a downpour or a blizzard. For 'fog', it is how much the fog hides.", Minimum = 0, Maximum = 1)]
    public required float Amount { get; init; }

    /// <summary>Gets how large drops or flakes are, or null for 1.</summary>
    [DataValue("How large the drops or flakes are. 1 is the usual size of their kind, which also counts without this value.", Minimum = 0.1, Maximum = 10)]
    public float? DropSize { get; init; }

    /// <summary>Gets how fast they fall, or null for 1.</summary>
    [DataValue("How fast they fall. 1 is the usual speed of their kind, which also counts without this value.", Minimum = 0.1, Maximum = 10)]
    public float? FallSpeed { get; init; }

    /// <summary>Gets how far flakes sway, or null for 1.</summary>
    [DataValue("How far flakes of snow or ash sway. 1 is the usual way, which also counts without this value.", Minimum = 0, Maximum = 10)]
    public float? Sway { get; init; }

    /// <summary>Gets how much of the ash glows, or null for none.</summary>
    [DataValue("How much of the ash glows. 1 is about every third flake. Without it, none does.", Minimum = 0, Maximum = 1)]
    public float? Glow { get; init; }

    /// <summary>Gets the name of the color of what falls, or null for the usual one.</summary>
    [DataValue("The name of the color of what falls. Without it, it has the usual one of its kind.")]
    public string? Color { get; init; }

    /// <summary>Gets how wet the world gets, or null for as wet as it can.</summary>
    [DataValue("How wet the world gets, from 0 for dry to 1 for soaked with puddles. Without it, enough rain soaks it. Only rain and melting snow make it wet.", Minimum = 0, Maximum = 1)]
    public float? Wetness { get; init; }

    /// <summary>Gets how much of flat ground is under water in the end, or null for 0.4.</summary>
    [DataValue("How much of flat ground puddles fill in a soaked world. Without it, this is 0.4.", Minimum = 0, Maximum = 1)]
    public float? Puddles { get; init; }

    /// <summary>Gets how white the world gets, or null for as white as it can.</summary>
    [DataValue("How white the world gets, from 0 for not at all to 1 for snow on everything that faces up. Without it, enough snow covers it. Hail covers less.", Minimum = 0, Maximum = 1)]
    public float? Cover { get; init; }

    /// <summary>Gets the name of the color of what lies on the ground, or null for snow white.</summary>
    [DataValue("The name of the color of what lies on the ground. Without it, it is white as snow. Ash needs a gray.")]
    public string? CoverColor { get; init; }

    /// <summary>Gets how long the world takes to change, or null for 30.</summary>
    [DataValue("How many seconds it takes at most until the world is as wet or as white as it gets. Without it, this is 30.", Minimum = 0.1, Maximum = 3600)]
    public float? SecondsToChange { get; init; }

    /// <summary>Gets how long the world takes to be dry and green again, or null for 120.</summary>
    [DataValue("How many seconds a soaked or white world takes until it is dry again, or until all has melted. Without it, this is 120.", Minimum = 0.1, Maximum = 36000)]
    public float? SecondsToEnd { get; init; }

    /// <summary>Gets how much of the sky its clouds cover, or null to leave the sky as it is.</summary>
    [DataValue("How much of the sky clouds cover at least. They are gray, and so is the light. Without it, the sky keeps its clouds. A game can leave out all changes of the sky.", Minimum = 0, Maximum = 1)]
    public float? Clouds { get; init; }

    /// <summary>Gets how dark it gets, or null for no darker.</summary>
    [DataValue("How much darker the sky, the clouds and the light get. 0.3 is a gray day, and 0.8 the dark before a thunderstorm. Without it, they stay as bright.", Minimum = 0, Maximum = 1)]
    public float? Darkness { get; init; }

    /// <summary>Gets how much the haze hides, or null to leave the haze as it is.</summary>
    [DataValue("How much of what is far away hides behind all the drops or flakes. 1 hides all of it. In a flat view, it is fog in front of the game and behind it. Without it, the haze stays as it is.", Minimum = 0, Maximum = 1)]
    public float? Haze { get; init; }

    /// <summary>Gets the name of the color of the haze, or null for that of the horizon.</summary>
    [DataValue("The name of the color of that haze. Without it, it has that of the horizon.")]
    public string? HazeColor { get; init; }

    /// <summary>Gets how far away the haze begins, or null for at once.</summary>
    [DataValue("How far from the viewer that haze begins, in units. Without it, it begins at once.", Minimum = 0, Maximum = 10000)]
    public float? HazeStart { get; init; }

    /// <summary>Gets after how many more units half of the view is hidden, or null for 40.</summary>
    [DataValue("After how many more units that haze hides half of what it can hide. Without it, this is 40.", Minimum = 0.1, Maximum = 10000)]
    public float? HazeHalf { get; init; }

    /// <summary>Gets about how often lightning strikes in one minute, or null for never.</summary>
    [DataValue("About how often lightning strikes in one minute. The 'parts' of the file are then one strike. Its light is also inside of the clouds. Without it, there is none.", Minimum = 0, Maximum = 20)]
    public float? Lightning { get; init; }

    /// <summary>Gets the name of the color of the light of lightning, or null for a bluish white.</summary>
    [DataValue("The name of the color of the light of lightning in the clouds. Without it, it is a bluish white.")]
    public string? LightningColor { get; init; }

    /// <summary>Gets how bright lightning lights the clouds and the world, or null for 1.</summary>
    [DataValue("How bright lightning lights the clouds and the world. Without it, this is 1.", Minimum = 0, Maximum = 3)]
    public float? LightningLight { get; init; }

    /// <summary>Gets how near lightning strikes at least, or null for 90.</summary>
    [DataValue("How far from the viewer the nearest lightning strikes, in units. Without it, this is 90.", Minimum = 1, Maximum = 10000)]
    public float? LightningNear { get; init; }

    /// <summary>Gets how far away lightning strikes at most, or null for 500.</summary>
    [DataValue("How far from the viewer the farthest lightning strikes, in units. The farther, the later one hears the thunder. Without it, this is 500.", Minimum = 1, Maximum = 10000)]
    public float? LightningFar { get; init; }

    /// <summary>Gets the file with the sound of thunder, or null for none.</summary>
    [DataValue("The sound of thunder: a WAV file, or the file of an effect that is only heard, such as effects/sounds/near-thunder.json. The effect wishes for it as long after the light as the sound needs, and the game plays it. When the weather is copied into a game, its thunder is copied too.", FileExtension = ".wav", OtherFileExtension = ".json")]
    public string? Thunder { get; init; }

    /// <summary>Gets how high the fog reaches, or null for all of the view.</summary>
    [DataValue("How high fog reaches above the ground, in units. Only a flat view uses it. Without it, 'haze' is everywhere, and 'fog' reaches 2.5 units.", Minimum = 0.05, Maximum = 1000)]
    public float? FogHeight { get; init; }

    /// <summary>Gets how large the lumps of the fog are, or null for 3.</summary>
    [DataValue("How large the lumps of the fog are, in units. Only a flat view uses it. Without it, this is 3.", Minimum = 0.1, Maximum = 1000)]
    public float? FogSize { get; init; }

    /// <summary>Gets how high snow lies in the end, or null for 0.25.</summary>
    [DataValue("How high snow, hail or ash lies on ledges in the end, in units. Only a flat view uses it. Without it, this is 0.25.", Minimum = 0, Maximum = 100)]
    public float? CoverDepth { get; init; }

    /// <summary>Whether it changes the sky or the light.</summary>
    internal bool ChangesSky => Clouds is not null || Darkness is not null;

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("coverColor", CoverColor), ("hazeColor", HazeColor), ("lightningColor", LightningColor)];
    }
}

/// <summary>What falls in a weather. The kinds are those of <see cref="Graphics.FallingKind"/>, in the same order, and then fog.</summary>
[JsonConverter(typeof(DataEnumConverter<WeatherKind>))]
public enum WeatherKind
{
    /// <summary>Fast streaks that splash.</summary>
    Rain,

    /// <summary>Balls of ice that bounce once.</summary>
    Hail,

    /// <summary>Slow white flakes.</summary>
    Snow,

    /// <summary>Slow dark flakes, some of which can glow.</summary>
    Ash,

    /// <summary>Nothing falls, and fog lies on the ground of a flat view.</summary>
    Fog,
}
