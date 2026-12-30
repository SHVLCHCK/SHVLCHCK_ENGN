// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Audio;

/// <summary>Where a sound comes from, and how far it is heard. <see cref="SoundSpace"/> plays sounds with one.</summary>
/// <remarks>
/// The usual one is made in the line that plays the sound: <c>new SoundPlace(ball.Position, reach: 20f)</c>. Everything else can be left out.
/// </remarks>
public readonly record struct SoundPlace
{
    /// <summary>Makes a place in a world with depth.</summary>
    /// <param name="position">Where the sound comes from, in units of the game.</param>
    /// <param name="reach">How far away it is still heard, in units of the game. There it is silent, and half of the way it is quiet.</param>
    /// <param name="room">The room in which it is, or null for outside.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the reach is not more than 0, or a number is not a usual one.
    /// </exception>
    public SoundPlace(Vector3 position, float reach, SoundRoom? room = null)
    {
        ThrowIfWrong(position, nameof(position));

        if (!(reach > 0f && float.IsFinite(reach)))
        {
            throw new ArgumentOutOfRangeException(nameof(reach), reach, "reach must be more than 0. For a sound all around, use SoundPlace.Everywhere.");
        }

        Position = position;
        Reach = reach;
        Room = room;
    }

    /// <summary>Makes a place in a flat world, where x goes to the right.</summary>
    /// <param name="position">Where the sound comes from, in units of the game.</param>
    /// <param name="reach">How far away it is still heard, in units of the game.</param>
    /// <param name="room">The room in which it is, or null for outside.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the reach is not more than 0, or a number is not a usual one.
    /// </exception>
    public SoundPlace(Vector2 position, float reach, SoundRoom? room = null)
        : this(new Vector3(position, 0f), reach, room)
    {
    }

    /// <summary>
    /// Gets the place of a sound that is all around, such as rain. It keeps both of its sides, has no distance and gets no echo, but can
    /// have a filter.
    /// </summary>
    public static SoundPlace Everywhere => default;

    /// <summary>Gets where the sound comes from.</summary>
    public Vector3 Position { get; }

    /// <summary>Gets how far away it is still heard. It is 0 for <see cref="Everywhere"/>.</summary>
    public float Reach { get; }

    /// <summary>Gets the room in which it is, or null for outside.</summary>
    public SoundRoom? Room { get; }

    /// <summary>Gets what changes its tones, such as a wall in between, or null for nothing.</summary>
    public SoundFilter? Filter { get; init; }

    /// <summary>Gets whether it gets quieter together with the music when <see cref="SoundSpace.StepBack"/> is called for a bang.</summary>
    public bool StepsBack { get; init; }

    /// <summary>Gets whether the sound is all around.</summary>
    public bool IsEverywhere => Reach == 0f;

    internal static void ThrowIfWrong(Vector3 vector, string name)
    {
        if (!(float.IsFinite(vector.X) && float.IsFinite(vector.Y) && float.IsFinite(vector.Z)))
        {
            throw new ArgumentOutOfRangeException(name, vector, $"{name} has a number that is not a usual one.");
        }
    }

    /// <summary>Gives the same sound at another position.</summary>
    internal SoundPlace At(Vector3 position)
    {
        return new SoundPlace(position, Reach, Room) { Filter = Filter, StepsBack = StepsBack };
    }
}
