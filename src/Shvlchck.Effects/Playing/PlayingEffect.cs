// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Effects;

/// <summary>An effect that an <see cref="EffectPlayer"/> started. Keep it to move or end the effect.</summary>
/// <remarks>Everything here does nothing once the effect is over, so nobody has to remember whether it still plays.</remarks>
public readonly struct PlayingEffect
{
    private readonly EffectPlayer? player;
    private readonly int index;
    private readonly long number;

    internal PlayingEffect(EffectPlayer player, int index, long number)
    {
        this.player = player;
        this.index = index;
        this.number = number;
    }

    /// <summary>Gets whether something of it is left.</summary>
    public bool IsPlaying => Slot is not null;

    private PlayingSlot? Slot => player?.FindSlot(index, number);

    /// <summary>Moves it to another place, such as along with the figure that it belongs to. Call it before the step.</summary>
    /// <param name="place">The place.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the place is not made of ordinary numbers.
    /// </exception>
    public void MoveTo(Vector3 place)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));

        if (Slot is PlayingSlot slot)
        {
            slot.Place = place;
        }
    }

    /// <summary>Turns it. Only what flies in the direction of the effect looks at it. At first, that is to the right.</summary>
    /// <param name="direction">The direction. Its length makes no difference.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when it points nowhere.
    /// </exception>
    public void PointAlong(Vector3 direction)
    {
        NumberCheck.ThrowIfNotDirection(direction, nameof(direction));

        if (Slot is PlayingSlot slot)
        {
            slot.Direction = Vector3.Normalize(direction);
        }
    }

    /// <summary>Changes how large, fast and strong it is, on top of what its file says. What flies already keeps its size.</summary>
    /// <param name="size">How large it is. 1 is as in the file.</param>
    /// <param name="speed">How fast it runs.</param>
    /// <param name="strength">How strong it is, from 0 for none.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the size or speed is not above 0, or the strength is below 0.
    /// </exception>
    public void Adjust(float size = 1f, float speed = 1f, float strength = 1f)
    {
        NumberCheck.ThrowIfNotAboveZero(size, nameof(size));
        NumberCheck.ThrowIfNotAboveZero(speed, nameof(speed));
        NumberCheck.ThrowIfBelowZero(strength, nameof(strength));

        if (Slot is PlayingSlot slot)
        {
            slot.Size = size;
            slot.Speed = speed;
            slot.Strength = strength;
        }
    }

    /// <summary>Ends it softly. Nothing new begins, and what is there fades as usual.</summary>
    public void End()
    {
        Slot?.End();
    }

    /// <summary>Ends it at once. Nothing of it is left.</summary>
    public void Stop()
    {
        if (IsPlaying)
        {
            player!.Stop(index);
        }
    }
}
