// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>What a room sounds like, in the file of an effect. <c>RoomReader</c> of the library <c>Shvlchck.SoundMaking</c> uses it.</summary>
public sealed record RoomValues
{
    /// <summary>Gets how wide and high the room is, in meters.</summary>
    [DataValue("How wide and high the room is, in meters. A small room has 3, a church 20.", Minimum = 1, Maximum = 100)]
    public required float Size { get; init; }

    /// <summary>Gets how hard its walls are, from 0 to 1.</summary>
    [DataValue("How hard its walls are, from 0 for curtains and leaves to 1 for polished stone. Hard walls echo longer and brighter.", Minimum = 0, Maximum = 1)]
    public required float Hardness { get; init; }

    /// <summary>Gets how loud its echo is, from 0 to 1.</summary>
    [DataValue("How loud its echo is, from 0 for none to 1 for about as loud as the sound itself.", Minimum = 0, Maximum = 1)]
    public required float Strength { get; init; }

    /// <summary>Gets how long the room is, in meters, or null for as long as it is wide.</summary>
    [DataValue("How long the room is, in meters. A corridor is much longer than wide. Without it, the room is as long as it is wide.", Minimum = 1, Maximum = 200)]
    public float? Length { get; init; }
}

/// <summary>What changes the tones of a sound, in the file of an effect. <c>FilterReader</c> of <c>Shvlchck.SoundMaking</c> uses it.</summary>
public sealed record FilterValues
{
    private const float LowestTone = 10f;
    private const float HighestTone = 20_000f;

    /// <summary>Gets what is between the sound and the listener.</summary>
    [DataValue("What is between the sound and the listener: a 'wall', 'water', an old 'radio' or a 'telephone'. The other values change it.")]
    public required FilterKind Kind { get; init; }

    /// <summary>Gets how much of it there is, or null for all of it.</summary>
    [DataValue("How much of it there is, from 0 for nothing to 1 for all of it, which also counts without this value. A thin wall has less.", Minimum = 0, Maximum = 1)]
    public float? Strength { get; init; }

    /// <summary>Gets the deepest tone that stays, or null for the usual of its kind.</summary>
    [DataValue("The deepest tone that stays, in hertz. Without it, each kind has its usual one, and a wall lets all deep tones through.", Minimum = LowestTone, Maximum = HighestTone)]
    public float? Low { get; init; }

    /// <summary>Gets the highest tone that stays, or null for the usual of its kind.</summary>
    [DataValue("The highest tone that stays, in hertz. Without it, a wall has 420, water 320, a radio 3800 and a telephone 2600.", Minimum = LowestTone, Maximum = HighestTone)]
    public float? High { get; init; }

    /// <summary>Gets how much it scratches, or null for the usual of its kind.</summary>
    [DataValue("How much it scratches, as a loudspeaker that is too loud, from 0 for clean to 1. Without it, only a radio and a telephone do.", Minimum = 0, Maximum = 1)]
    public float? Grit { get; init; }

    /// <summary>Gets how loud what is left is, or null for the usual of its kind.</summary>
    [DataValue("How loud what is left is, from 0 for silent to 1. Without it, each kind has its usual one.", Minimum = 0, Maximum = 1)]
    public float? Volume { get; init; }
}

/// <summary>What is between a sound and the listener.</summary>
[JsonConverter(typeof(DataEnumConverter<FilterKind>))]
public enum FilterKind
{
    /// <summary>A wall, through which only deep tones come.</summary>
    Wall,

    /// <summary>Water over the head of the listener.</summary>
    Water,

    /// <summary>A small old loudspeaker.</summary>
    Radio,

    /// <summary>A telephone, which leaves only what speech needs.</summary>
    Telephone,
}

/// <summary>How the thing that makes a sound moves around the listener, in the file of an effect. <see cref="SoundMovement"/> uses it.</summary>
public sealed record MovementValues
{
    /// <summary>Gets how it moves.</summary>
    [DataValue("How it moves: 'still' stays ahead of the listener, 'pass' goes by from left to right again and again, 'circle' goes around the listener, and 'wander' flies here and there.")]
    public required MovementKind Kind { get; init; }

    /// <summary>Gets how far away it is, in meters.</summary>
    [DataValue("How far away it is, in meters: how far ahead for 'still', how close it comes for 'pass', and how large the circle or the place is where it wanders.", Minimum = 0.1, Maximum = 20000)]
    public required float Distance { get; init; }

    /// <summary>Gets how fast it is, in meters each second, or null for something that stands still.</summary>
    [DataValue("How fast it is, in meters each second. A car in a town has 14. Every kind except 'still' needs it.", Minimum = 0.1, Maximum = 200)]
    public float? Speed { get; init; }

    /// <summary>Gets how far away it is heard, in meters.</summary>
    [DataValue("How far away it is still heard, in meters. It has to be more than 'distance'.", Minimum = 0.5, Maximum = 50000)]
    public required float Reach { get; init; }
}

/// <summary>How something that makes a sound moves.</summary>
[JsonConverter(typeof(DataEnumConverter<MovementKind>))]
public enum MovementKind
{
    /// <summary>It stays where it is.</summary>
    Still,

    /// <summary>It goes by in a straight line, such as a car.</summary>
    Pass,

    /// <summary>It goes around the listener.</summary>
    Circle,

    /// <summary>It flies here and there, such as a bee.</summary>
    Wander,
}
