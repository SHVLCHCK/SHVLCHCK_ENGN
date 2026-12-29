// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Audio;

/// <summary>
/// A doorway, a window or any other opening through which sounds get from one room to another one. <see cref="SoundSpace"/> makes it.
/// </summary>
public sealed class SoundDoor
{
    private readonly SoundSpace space;
    private Vector3 position;
    private float openness = 1f;

    internal SoundDoor(SoundSpace space, SoundRoom? from, SoundRoom? to, Vector3 position)
    {
        this.space = space;
        From = from;
        To = to;
        this.position = position;
    }

    /// <summary>Gets the room on one side, or null for outside.</summary>
    public SoundRoom? From { get; }

    /// <summary>Gets the room on the other side, or null for outside.</summary>
    public SoundRoom? To { get; }

    /// <summary>Gets or sets where its middle is, in units of the game.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when a number is not a usual one.
    /// </exception>
    public Vector3 Position
    {
        get => position;
        set
        {
            SoundPlace.ThrowIfWrong(value, nameof(Position));

            lock (space.Access)
            {
                position = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets how far it is open, from 0 for closed to 1. Through a closed door a sound is still heard, but quiet and dull. A door
    /// that swings can set it in every step.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not from 0 to 1.
    /// </exception>
    public float Openness
    {
        get => openness;
        set
        {
            SoundMixer.ThrowIfOutside(value, 0f, 1f, nameof(Openness));

            lock (space.Access)
            {
                openness = value;
            }
        }
    }
}
