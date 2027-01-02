// 270102_code
// 270102_documentation
using System.Numerics;

namespace Shvlchck.Effects;

/// <summary>An effect that an <see cref="EffectPlayer"/> started. Keep it to move or end the effect.</summary>
/// <remarks>
/// Once the effect is over, its methods do nothing, so nobody has to remember whether it still plays. They still refuse an argument that is
/// not allowed.
/// </remarks>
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

    /// <summary>Moves it along with a weapon that swings, so that the band behind it is a crescent. Its own place is then the tip.</summary>
    /// <remarks>Call it right after the start and before each step.</remarks>
    /// <param name="handle">Where the blade begins, near the hand.</param>
    /// <param name="tip">Where it ends.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when a place is not made of ordinary numbers.
    /// </exception>
    public void Swing(Vector3 handle, Vector3 tip)
    {
        NumberCheck.ThrowIfNotFinite(handle, nameof(handle));
        NumberCheck.ThrowIfNotFinite(tip, nameof(tip));

        if (Slot is PlayingSlot slot)
        {
            slot.Place = tip;
            slot.Handle = handle;
        }
    }

    /// <summary>Says where its beam or its lightning ends. That place can move, as its own can.</summary>
    /// <remarks>Call it right after the start and before each step. Without it, a beam goes in the direction of the effect.</remarks>
    /// <param name="end">Where it ends.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the place is not made of ordinary numbers.
    /// </exception>
    public void ReachTo(Vector3 end)
    {
        ReachAlong(new ReadOnlySpan<Vector3>(in end));
    }

    /// <summary>Says over which places its lightning jumps, such as from one enemy to the next. It begins at the place of the effect.</summary>
    /// <remarks>Call it right after the start and before each step. It can jump to 8 places, and more of them make no difference.</remarks>
    /// <param name="places">The places, one after the other.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when there is no place, or one is not made of ordinary numbers.
    /// </exception>
    public void ReachAlong(ReadOnlySpan<Vector3> places)
    {
        if (places.IsEmpty)
        {
            throw new ArgumentException("A beam needs at least one place where it ends.", nameof(places));
        }

        foreach (Vector3 place in places)
        {
            NumberCheck.ThrowIfNotFinite(place, nameof(places));
        }

        Slot?.Reach(places);
    }

    /// <summary>
    /// Says that something hit it, such as a shield. A ripple spreads from there over its painted patterns, and the parts begin that wait for a hit.
    /// </summary>
    /// <remarks>Up to 8 ripples are seen at once. One more takes the place of the oldest.</remarks>
    /// <param name="place">Where it was hit. On a ball, it can also be inside or outside, because only the direction counts.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the place is not made of ordinary numbers.
    /// </exception>
    public void Hit(Vector3 place)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));

        if (Slot is PlayingSlot { IsEnding: false } slot)
        {
            slot.Hit(place);
            player!.BeginWithHit(index, place);
        }
    }

    /// <summary>Gives it the number that its words show, such as the damage. Call it right after the start.</summary>
    /// <param name="shownNumber">The number.</param>
    public void Say(int shownNumber)
    {
        if (Slot is PlayingSlot slot)
        {
            slot.Said = player!.GetText(shownNumber);
        }
    }

    /// <summary>Gives it the word that its words show. Call it right after the start.</summary>
    /// <param name="word">The word. A short one is easier to read.</param>
    public void Say(string word)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(word);

        if (Slot is PlayingSlot slot)
        {
            slot.Said = word;
        }
    }

    /// <summary>Lets its words show nothing, also when its file has a text.</summary>
    internal void SayNothing()
    {
        if (Slot is PlayingSlot slot)
        {
            slot.Said = "";
        }
    }

    /// <summary>
    /// Lets it change a figure: its flash, its outline, its copies and its tints, such as frost. It can also let it dissolve, hide or break.
    /// Call it right after the start.
    /// </summary>
    /// <param name="figure">The look with which the game draws the figure.</param>
    public void ShowOn(FigureLook figure)
    {
        ArgumentNullException.ThrowIfNull(figure);

        if (Slot is PlayingSlot slot)
        {
            slot.Figure = figure;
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

    /// <summary>Ends it at once, with its words. Only the marks that it left on the ground or a wall stay.</summary>
    /// <remarks>Once it is over, this does nothing, also when a word of it still flies.</remarks>
    public void Stop()
    {
        if (IsPlaying)
        {
            player!.Stop(index);
        }
    }
}
