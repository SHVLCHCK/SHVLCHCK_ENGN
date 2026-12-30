// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of a look of the whole picture in the file of an effect. <see cref="EffectScreen"/> uses them.</summary>
public sealed record ScreenValues
{
    /// <summary>Gets what the picture looks like.</summary>
    [DataValue("What the picture looks like: an old 'tv', a broken 'signal', an old 'film', color 'fringes', 'danger' that creeps in from the edges, 'nightVision', a 'fisheye', 'bigPixels', or 'rain' or 'frost' on the lens. A game can use several at once.")]
    public required ScreenForm Form { get; init; }

    /// <summary>Gets how much of it is seen, or null for all of it.</summary>
    [DataValue("How much of it is seen. 1 is all of it, which also counts without this value.", Minimum = 0, Maximum = 1)]
    public float? Strength { get; init; }

    /// <summary>Gets how long it takes to come and to go, in seconds, or null for at once.</summary>
    [DataValue("How long it takes to come and to go when the game shows or hides it, in seconds. Without it, that happens at once.", Minimum = 0.01, Maximum = 60)]
    public float? GrowSeconds { get; init; }

    /// <summary>Gets whether texts and menus change too, or null for no.</summary>
    [DataValue("Whether texts and menus on the screen change too. That looks more like one real screen, but they are harder to read. Without it, they stay as they are.")]
    public bool? CoversTexts { get; init; }

    /// <summary>Gets the name of the color, or null for the usual one.</summary>
    [DataValue("The name of the color: of the danger, of an old film, of the light of night vision, or of the frost.")]
    public string? Color { get; init; }

    /// <summary>Gets how curved the screen of a TV is, or null for 0.5.</summary>
    [DataValue("How curved the screen of an old TV is. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Curve { get; init; }

    /// <summary>Gets how dark the lines of a TV are, or null for 0.5.</summary>
    [DataValue("How dark the lines between the rows of an old TV are. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Lines { get; init; }

    /// <summary>Gets how many rows a TV has, or null for 240.</summary>
    [DataValue("How many rows an old TV has. A small window shows fewer. Without it, there are 240.", Minimum = 60, Maximum = 540)]
    public int? LineCount { get; init; }

    /// <summary>Gets how soft the picture of a TV is, or null for 0.5.</summary>
    [DataValue("How soft the picture of an old TV is. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Softness { get; init; }

    /// <summary>Gets how clearly the colored stripes of a TV are seen, or null for 0.4.</summary>
    [DataValue("How clearly the red, green and blue stripes of an old TV are seen. Without it, this is 0.4.", Minimum = 0, Maximum = 1)]
    public float? Stripes { get; init; }

    /// <summary>Gets how clearly a brighter band moves down a TV, or null for 0.4.</summary>
    [DataValue("How clearly a slightly brighter band moves down an old TV. Without it, this is 0.4.", Minimum = 0, Maximum = 1)]
    public float? Band { get; init; }

    /// <summary>Gets how dark the edge of a TV or a film is, or null for 0.5.</summary>
    [DataValue("How dark the edge of an old TV or film is. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? DarkEdge { get; init; }

    /// <summary>Gets how far the rows of a broken signal slip, or null for 0.6.</summary>
    [DataValue("How far the rows of a broken signal slip to the side. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? Slip { get; init; }

    /// <summary>Gets how far the colors of a broken signal come apart, or null for 0.5.</summary>
    [DataValue("How far the colors of a broken signal come apart. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Fringes { get; init; }

    /// <summary>Gets how many blocks of a broken signal are wrong, or null for 0.5.</summary>
    [DataValue("How many blocks of a broken signal are wrong. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Blocks { get; init; }

    /// <summary>Gets how much grain a film or night vision has, or null for 0.5.</summary>
    [DataValue("How much grain an old film or night vision has. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Grain { get; init; }

    /// <summary>Gets how many scratches a film has, or null for 0.5.</summary>
    [DataValue("How many scratches and how much dust an old film has. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Scratches { get; init; }

    /// <summary>Gets how unsteady a film is, or null for 0.5.</summary>
    [DataValue("How unsteady the picture and the light of an old film are. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Unrest { get; init; }

    /// <summary>Gets how much of the color fringes is also in the middle, or null for none.</summary>
    [DataValue("How much of the color fringes is also seen near the middle of the picture. Without it, they are only at the edge.", Minimum = 0, Maximum = 1)]
    public float? InMiddle { get; init; }

    /// <summary>Gets how far the danger reaches into the picture, or null for 0.5.</summary>
    [DataValue("How far the danger reaches into the picture. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Reach { get; init; }

    /// <summary>Gets how ragged the border of the danger is, or null for 0.6.</summary>
    [DataValue("How ragged the border of the danger is. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? Ragged { get; init; }

    /// <summary>Gets how many times in one second the danger beats, or null for 1.</summary>
    [DataValue("How many times in one second the danger beats like a heart. Without it, this is 1.", Minimum = 0, Maximum = 2)]
    public float? Beats { get; init; }

    /// <summary>Gets how strong the beat of the danger is, or null for 0.6.</summary>
    [DataValue("How strong the beat of the danger is. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? BeatStrength { get; init; }

    /// <summary>Gets how much brighter night vision makes dark places, or null for 0.6.</summary>
    [DataValue("How much brighter night vision makes dark places. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? Boost { get; init; }

    /// <summary>Gets how much of the round edge of the glasses is seen, or null for all of it.</summary>
    [DataValue("How much of the round, dark edge of the glasses for night vision is seen. Without it, this is 1.", Minimum = 0, Maximum = 1)]
    public float? Glasses { get; init; }

    /// <summary>Gets how many big pixels are above each other, or null for 180.</summary>
    [DataValue("How many big pixels are above each other. Fewer are larger. Without it, there are 180.", Minimum = 8, Maximum = 1080)]
    public int? Rows { get; init; }

    /// <summary>Gets how many steps of brightness each color has, or null for all of them.</summary>
    [DataValue("How many steps of brightness red, green and blue have with big pixels. A few look like a very old game. Without it, they keep all of them.", Minimum = 2, Maximum = 64)]
    public int? ColorSteps { get; init; }

    /// <summary>Gets how large the rain drops are, or null for 1.</summary>
    [DataValue("How large the drops of the rain are. 1 is a normal size, which also counts without this value.", Minimum = 0.25, Maximum = 4)]
    public float? DropSize { get; init; }

    /// <summary>Gets how fast the drops run down, or null for 1.</summary>
    [DataValue("How fast the drops of the rain run down. 1 is normal, which also counts without this value.", Minimum = 0, Maximum = 3)]
    public float? DropSpeed { get; init; }

    /// <summary>Gets how misty the lens is between the drops, or null for 0.5.</summary>
    [DataValue("How misty the lens is between the drops of the rain. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? Mist { get; init; }

    /// <summary>Gets how clearly the needles of the frost are seen, or null for 0.7.</summary>
    [DataValue("How clearly the needles of the frost are seen. Without it, this is 0.7.", Minimum = 0, Maximum = 1)]
    public float? Needles { get; init; }

    /// <summary>Gets how much the frost hides, or null for 0.8.</summary>
    [DataValue("How much the frost hides. 0 is clear ice. Without it, this is 0.8.", Minimum = 0, Maximum = 1)]
    public float? Thickness { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color)];
    }
}

/// <summary>The values of a change from one picture to the next in the file of an effect. <see cref="EffectChange"/> uses them.</summary>
public sealed record ChangeValues
{
    /// <summary>Gets how the picture changes.</summary>
    [DataValue("How the old picture becomes the new one: a soft 'fade', a 'circle' or a 'wipe' with the new one, 'bigPixels' that grow and shrink again, 'melting' like wax, the slats of 'blinds', a 'slash' that cuts it in two, 'burning' like paper, 'shattering' like glass, or 'tvOff', as when an old TV goes out.")]
    public required SceneChangeForm Form { get; init; }

    /// <summary>Gets how long it takes, in seconds.</summary>
    [DataValue("How long it takes, in seconds. Players wait for it, so about 1 is often right.", Minimum = 0.1, Maximum = 30)]
    public required float Seconds { get; init; }

    /// <summary>Gets the name of the color of the border, or null for the usual one.</summary>
    [DataValue("The name of the color of the border between both pictures, or of the light of a slash or a fire.")]
    public string? Color { get; init; }

    /// <summary>Gets the name of the color where the border is brightest, or null for the usual one.</summary>
    [DataValue("The name of the color where the border is brightest. For a TV that goes out, it is that of its light.")]
    public string? HotColor { get; init; }

    /// <summary>Gets the name of a color between both pictures, or null for none.</summary>
    [DataValue("The name of a color that covers the old picture before the new one comes, such as black. Without it, the new one comes at once.")]
    public string? Between { get; init; }

    /// <summary>Gets how wide the border is, or null for 0.3.</summary>
    [DataValue("How wide the glowing border between both pictures is. 0 has none. Without it, this is 0.3.", Minimum = 0, Maximum = 1)]
    public float? EdgeWidth { get; init; }

    /// <summary>Gets the side that changes first, in degrees, or null for the left.</summary>
    [DataValue("The side that changes first, in degrees: 0 is the right, 90 the top, 180 the left and 270 the bottom. A slash cuts across it. Without it, this is 180.", Minimum = 0, Maximum = 360)]
    public float? FromDegrees { get; init; }

    /// <summary>Gets how many slats, columns, pixels or lumps there are, or null for what looks good.</summary>
    [DataValue("How many slats the blinds have, how many columns run down, how many pixels are left at the largest, or how fine the border of a fire is.", Minimum = 1, Maximum = 64)]
    public int? Count { get; init; }

    /// <summary>Gets its sound, or null for none.</summary>
    [DataValue("The sound that the game plays when it starts: a WAV file, or the file of an effect that is only heard. When the change is copied into a game, its sound is copied too.", FileExtension = ".wav", OtherFileExtension = ".json")]
    public string? Sound { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("hotColor", HotColor), ("between", Between)];
    }
}

/// <summary>What the whole picture looks like.</summary>
[JsonConverter(typeof(DataEnumConverter<ScreenForm>))]
public enum ScreenForm
{
    /// <summary>The screen of an old TV.</summary>
    Tv,

    /// <summary>A bad signal, with rows that slip.</summary>
    Signal,

    /// <summary>An old film with scratches.</summary>
    Film,

    /// <summary>Colors that come apart.</summary>
    Fringes,

    /// <summary>Danger that creeps in from the edges.</summary>
    Danger,

    /// <summary>Glasses for the night.</summary>
    NightVision,

    /// <summary>A very wide, round lens.</summary>
    Fisheye,

    /// <summary>Few and large pixels.</summary>
    BigPixels,

    /// <summary>Rain drops on the lens.</summary>
    Rain,

    /// <summary>Frost on the lens.</summary>
    Frost,
}

/// <summary>How one picture becomes the next. The numbers are those of <see cref="Graphics.ChangeForm"/>.</summary>
[JsonConverter(typeof(DataEnumConverter<SceneChangeForm>))]
public enum SceneChangeForm
{
    /// <summary>The new picture comes softly.</summary>
    Fade = 0,

    /// <summary>A circle grows.</summary>
    Circle = 1,

    /// <summary>The new picture comes from one side.</summary>
    Wipe = 2,

    /// <summary>The pixels grow and shrink again.</summary>
    BigPixels = 3,

    /// <summary>The old picture runs down like wax.</summary>
    Melting = 4,

    /// <summary>The slats of a blind turn.</summary>
    Blinds = 5,

    /// <summary>A cut goes through the old picture.</summary>
    Slash = 6,

    /// <summary>The old picture burns away.</summary>
    Burning = 7,

    /// <summary>The old picture breaks like glass.</summary>
    Shattering = 8,

    /// <summary>An old TV goes out and on again.</summary>
    TvOff = 9,
}

/// <summary>Knows which values belong to which form of a <see cref="ScreenValues"/> or a <see cref="ChangeValues"/>.</summary>
internal static class PictureForms
{
    /// <summary>The values that only some looks of the picture have. All others have every form.</summary>
    private static readonly Dictionary<string, string[]> OfScreen = new(StringComparer.Ordinal)
    {
        ["tv"] = ["curve", "lines", "lineCount", "softness", "stripes", "band", "darkEdge"],
        ["signal"] = ["slip", "fringes", "blocks"],
        ["film"] = ["color", "grain", "scratches", "unrest", "darkEdge"],
        ["fringes"] = ["inMiddle"],
        ["danger"] = ["color", "reach", "ragged", "beats", "beatStrength"],
        ["nightVision"] = ["color", "grain", "boost", "glasses"],
        ["fisheye"] = [],
        ["bigPixels"] = ["rows", "colorSteps"],
        ["rain"] = ["dropSize", "dropSpeed", "mist"],
        ["frost"] = ["color", "needles", "thickness"],
    };

    /// <summary>The same for changes of the picture.</summary>
    private static readonly Dictionary<string, string[]> OfChange = new(StringComparer.Ordinal)
    {
        ["fade"] = ["between"],
        ["circle"] = ["color", "hotColor", "between", "edgeWidth"],
        ["wipe"] = ["color", "hotColor", "between", "edgeWidth", "fromDegrees"],
        ["bigPixels"] = ["count"],
        ["melting"] = ["count"],
        ["blinds"] = ["color", "hotColor", "between", "edgeWidth", "fromDegrees", "count"],
        ["slash"] = ["color", "hotColor", "edgeWidth", "fromDegrees"],
        ["burning"] = ["color", "hotColor", "edgeWidth", "fromDegrees", "count"],
        ["shattering"] = [],
        ["tvOff"] = ["hotColor"],
    };

    /// <summary>Gives the forms that can have a value, or none when every form can.</summary>
    /// <param name="family">The name of the family in the file.</param>
    /// <param name="value">The name of the value.</param>
    public static IReadOnlyList<string> FindForms(string family, string value)
    {
        return [.. (family == "screen" ? OfScreen : OfChange).Where(form => form.Value.Contains(value)).Select(form => form.Key)];
    }
}
