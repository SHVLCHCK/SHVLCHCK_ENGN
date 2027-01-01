// 270101_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Audio;

/// <summary>What a room sounds like, for data files. <see cref="SoundRoom"/> uses it.</summary>
/// <remarks>How long its echo lasts is not in it, because that follows from the size and the walls, as in a real room.</remarks>
public sealed record SoundRoomSettings
{
    /// <summary>What a file may say. Settings that are made in code are checked with the same numbers.</summary>
    internal const float SmallestSize = 1f;
    internal const float LargestSize = 100f;
    internal const float LongestLength = 200f;

    /// <summary>Gets how wide and high the room is, in meters. A small room has 3, a church 20.</summary>
    [DataValue("How wide and high the room is, in meters. A small room has 3, a church 20.", Minimum = SmallestSize, Maximum = LargestSize)]
    public required float Size { get; init; }

    /// <summary>Gets how hard its walls are, from 0 for curtains and leaves to 1 for polished stone. Hard walls echo longer and brighter.</summary>
    [DataValue(
        "How hard its walls are, from 0 for curtains and leaves to 1 for polished stone. Hard walls echo longer and brighter.",
        Minimum = 0, Maximum = 1)]
    public required float Hardness { get; init; }

    /// <summary>Gets how loud its echo is, from 0 for none to 1 for about as loud as the sound itself.</summary>
    [DataValue("How loud its echo is, from 0 for none to 1 for about as loud as the sound itself.", Minimum = 0, Maximum = 1)]
    public required float Strength { get; init; }

    /// <summary>Gets how long the room is, in meters, or null for as long as it is wide. A corridor is much longer.</summary>
    [DataValue(
        "How long the room is, in meters. Without it, the room is as long as it is wide. A corridor is much longer.",
        Minimum = SmallestSize, Maximum = LongestLength)]
    public float? Length { get; init; }

    internal static void ThrowIfWrong(SoundRoomSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        SoundMixer.ThrowIfOutside(settings.Size, SmallestSize, LargestSize, nameof(Size));
        SoundMixer.ThrowIfOutside(settings.Hardness, 0f, 1f, nameof(Hardness));
        SoundMixer.ThrowIfOutside(settings.Strength, 0f, 1f, nameof(Strength));
        SoundMixer.ThrowIfOutside(settings.Length ?? settings.Size, SmallestSize, LongestLength, nameof(Length));
    }
}
