// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>
/// A picture of everything around one place, which things with a <see cref="Material"/> mirror. Give it to <see cref="Frame.UseSurroundings"/>.
/// </summary>
/// <remarks>
/// The engine takes it from what the game draws on the first picture with it, and again when the game calls <see cref="TakeAgain"/>. Between that,
/// it costs nothing. So it does not show what moved since.<br/>
/// Water, glass, what is on the screen, and what bends the picture are not in it. A thing that has the place inside it is not either.<br/>
/// Keep one for the whole game, and give it another <see cref="Place"/> in the next room.
/// </remarks>
public sealed class Surroundings
{
    private const int SmallestSize = 32;
    private const int LargestSize = 1024;

    private bool mustBeTaken = true;

    /// <summary>Gets or sets where the picture is taken, such as the middle of the room or a place above the street.</summary>
    /// <remarks>A new place counts when the picture is taken again.</remarks>
    /// <exception cref="ArgumentException">Thrown when a part is not an ordinary number.</exception>
    public Vector3 Place
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Place));
            field = value;
        }
    }

    /// <summary>Gets the lowest corner of the room, or null when what is around is far away.</summary>
    public Vector3? RoomFrom { get; private set; }

    /// <summary>Gets the highest corner of the room, or null when what is around is far away.</summary>
    public Vector3? RoomTo { get; private set; }

    /// <summary>
    /// Gets or sets how wide and high each of the six sides of the picture is, in pixels. It must be 32, 64, 128, 256, 512 or 1024. More is
    /// sharper, and each step up takes four times as much memory and time.
    /// </summary>
    /// <remarks>With 256, it takes 8 megabytes on the graphics card. A new size counts when the picture is taken again.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is another number.</exception>
    public int Size
    {
        get;
        set
        {
            if (value < SmallestSize || value > LargestSize || !int.IsPow2(value))
            {
                throw new ArgumentOutOfRangeException(nameof(Size), value, $"{nameof(Size)} must be 32, 64, 128, 256, 512 or 1024.");
            }

            field = value;
        }
    } = 256;

    /// <summary>
    /// Gets or sets whether taking the picture is spread over seven pictures of the game, so that none of them takes much longer. Until it is
    /// done, things mirror the one from before, or the sky.
    /// </summary>
    /// <remarks>Without that, all of it happens at once, which is right while a room loads.</remarks>
    public bool IsSpread { get; set; }

    /// <summary>The picture on the graphics card, or null before the first one.</summary>
    internal SurroundingsMemory? Memory { get; set; }

    /// <summary>
    /// Says where the walls, the floor and the ceiling are. What is mirrored then is in the right place everywhere in the room, and not only at
    /// <see cref="Place"/>.
    /// </summary>
    /// <remarks>For a floor in the open, a wide and high room whose bottom is the floor is good.</remarks>
    /// <param name="from">The corner with the lowest X, Y and Z.</param>
    /// <param name="to">The corner with the highest X, Y and Z.</param>
    /// <exception cref="ArgumentException">Thrown when a part is not an ordinary number, or the room is not wide, high or deep.</exception>
    public void SetRoom(Vector3 from, Vector3 to)
    {
        NumberCheck.ThrowIfNotFinite(from, nameof(from));
        NumberCheck.ThrowIfNotFinite(to, nameof(to));

        if (from.X >= to.X || from.Y >= to.Y || from.Z >= to.Z)
        {
            throw new ArgumentException($"The room goes from {from} to {to}, but every part of the second corner must be higher.", nameof(to));
        }

        RoomFrom = from;
        RoomTo = to;
    }

    /// <summary>Forgets the room, so that what is mirrored counts as far away.</summary>
    public void RemoveRoom()
    {
        RoomFrom = null;
        RoomTo = null;
    }

    /// <summary>Takes the picture again when the next picture of the game is drawn, such as after a door has opened.</summary>
    public void TakeAgain()
    {
        mustBeTaken = true;
    }

    /// <summary>Whether the picture has to be taken now. It forgets that when the renderer begins.</summary>
    internal bool BeginTaking()
    {
        bool begins = mustBeTaken;
        mustBeTaken = false;
        return begins;
    }

    /// <summary>What it is now, for the picture that is being drawn.</summary>
    internal SurroundingsPose CreatePose()
    {
        return new SurroundingsPose(Place, RoomFrom, RoomTo);
    }
}
