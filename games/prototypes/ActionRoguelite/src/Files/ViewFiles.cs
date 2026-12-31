// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>views.json</c>: the ways in which the camera can look into a room.</summary>
internal sealed record ViewsFile
{
    public const string FileName = "views.json";

    public static DataFormat<ViewsFile> Format { get; } = new(
        "views", version: 1, "The ways in which the camera can look into a room.", GameJson.Default.ViewsFile);

    [DataValue("The views. The first one counts, and a key goes to the next one for comparing them.")]
    public required IReadOnlyList<ViewEntry> Views { get; init; }

    [DataValue("How high above her feet the camera looks, in tiles.", Minimum = 0, Maximum = 10)]
    public required float LooksAbove { get; init; }

    [DataValue(
        "About how many tiles of a room are in the picture, from left to right and from front to back. In a room that is larger, the camera goes with her "
            + "until its edge is in the picture. This keeps the dark around the room out of it.")]
    public required IReadOnlyList<float> ShowsTiles { get; init; }
}

/// <summary>One way of looking into a room.</summary>
internal sealed record ViewEntry
{
    [DataValue("The name, which shows on the screen.")]
    public required string Name { get; init; }

    [DataValue("The angle and the distance.")]
    public required FollowCameraSettings Camera { get; init; }
}

/// <summary>The contents of <c>lights.json</c>: the kinds of light in which a room can be.</summary>
internal sealed record LightsFile
{
    public const string FileName = "lights.json";

    public static DataFormat<LightsFile> Format { get; } = new(
        "lights", version: 1, "The kinds of light in which a room can be.", GameJson.Default.LightsFile);

    [DataValue("The light that each place has of its own, by the names that room-look.json uses.")]
    public required IReadOnlyDictionary<string, LightEntry> Places { get; init; }

    [DataValue("Other kinds of light, which are the same everywhere. A key goes from the light of the place to each of them, for comparing them.")]
    public required IReadOnlyList<LightEntry> Lights { get; init; }

    /// <summary>Reads the file, and checks that every place of the tunnels has its light.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">How the rooms look.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static LightsFile Load(GameData data, RoomLookFile look)
    {
        LightsFile file = data.Read(FileName, Format);
        IEnumerable<string> names = look.Levels.Select(level => level.Light).Concat(look.Rooms.Values.Select(room => room.Light).OfType<string>());

        return names.FirstOrDefault(name => !file.Places.ContainsKey(name)) is string missing
            ? throw DataMistake.In(FileName, $"There is no light '{missing}' in 'places', but {RoomLookFile.FileName} names it.")
            : file;
    }
}

/// <summary>One kind of light.</summary>
internal sealed record LightEntry
{
    [DataValue("The name, which shows on the screen.")]
    public required string Name { get; init; }

    [DataValue("The light that throws the shadows.")]
    public required MainLightEntry Main { get; init; }

    [DataValue("The color of the light that comes from everywhere.")]
    public required Color AmbientColor { get; init; }

    [DataValue("The strength of the light that comes from everywhere.", Minimum = 0, Maximum = 10)]
    public required float AmbientStrength { get; init; }

    [DataValue("How strong the light of the torches is. 1 is as strong as in the file of the effect.", Minimum = 0, Maximum = 10)]
    public required float TorchStrength { get; init; }

    [DataValue("The color around the room.")]
    public required Color Background { get; init; }

    [DataValue("How dark the corners of the picture are, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float DarkCorners { get; init; }

    [DataValue("How strong the colors are: 0 is gray, 1 leaves them as they are, and more makes them stronger. Leave it out for 1.", Minimum = 0, Maximum = 2)]
    public float? Colorfulness { get; init; }

    [DataValue("How far bright and dark are apart. 1 leaves them as they are. Leave it out for 1.", Minimum = 0, Maximum = 2)]
    public float? Contrast { get; init; }

    /// <summary>Gives what it does to the colors of the picture.</summary>
    public ColorMood CreateMood()
    {
        return new ColorMood(Color.White, Colorfulness ?? 1f, Contrast ?? 1f);
    }

    /// <summary>Makes the light for the engine.</summary>
    public Light CreateLight()
    {
        return new Light
        {
            Direction = Main.GetDirection(),
            Color = Main.Color,
            Strength = Main.Strength,
            AmbientColor = AmbientColor,
            AmbientStrength = AmbientStrength,
        };
    }
}

/// <summary>A light that comes from one direction, like that of the moon.</summary>
internal sealed record MainLightEntry
{
    [DataValue("Where it comes from, in degrees around the room: 0 is from the viewer, 90 from the right, and -90 from the left.", Minimum = -180, Maximum = 180)]
    public required float DegreesAround { get; init; }

    [DataValue("How high it stands, in degrees. At 90 it shines straight down, and the lower it is, the longer the shadows are.", Minimum = 5, Maximum = 90)]
    public required float DegreesUp { get; init; }

    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("Its strength.", Minimum = 0, Maximum = 10)]
    public required float Strength { get; init; }

    /// <summary>Gives the way that the light travels.</summary>
    public Vector3 GetDirection()
    {
        (float aroundSine, float aroundCosine) = MathF.SinCos(float.DegreesToRadians(DegreesAround));
        (float upSine, float upCosine) = MathF.SinCos(float.DegreesToRadians(DegreesUp));
        return -new Vector3(aroundSine * upCosine, upSine, aroundCosine * upCosine);
    }
}
