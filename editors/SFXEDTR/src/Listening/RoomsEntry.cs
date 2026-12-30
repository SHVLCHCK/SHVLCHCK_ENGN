// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A house with two rooms and a yard, seen from above, in which somebody hears where a sound comes from. One unit is a meter.</summary>
internal sealed record RoomsEntry
{
    [DataValue("The middle of the picture. Its height is how much is seen from top to bottom.")]
    public required SpotEntry View { get; init; }

    [DataValue("How much is seen from left to right at least.", Minimum = 1, Maximum = 200)]
    public required float LeastWidth { get; init; }

    [DataValue("How far a sound is heard that does not say it itself.", Minimum = 1, Maximum = 1000)]
    public required float Reach { get; init; }

    [DataValue("The first room. An effect with a room of its own is heard here.")]
    public required RoomEntry First { get; init; }

    [DataValue("The second room.")]
    public required RoomEntry Second { get; init; }

    [DataValue("The middle of the door between the rooms.")]
    public required SpotEntry InnerDoor { get; init; }

    [DataValue("The middle of the door from the first room to the yard.")]
    public required SpotEntry YardDoor { get; init; }

    [DataValue("How wide the doors are.", Minimum = 0.1, Maximum = 10)]
    public required float DoorWidth { get; init; }

    [DataValue("How thick the walls are.", Minimum = 0.05, Maximum = 5)]
    public required float WallWidth { get; init; }

    [DataValue("Where the thing is at first that makes the noise.")]
    public required SpotEntry Noise { get; init; }

    [DataValue("Where the listener is at first.")]
    public required SpotEntry Listener { get; init; }

    [DataValue("Where the listener is at first when the thing moves by itself. It moves around this place.")]
    public required SpotEntry ListenerOutside { get; init; }

    [DataValue("The middle of the street, and as its height, how wide the street is.")]
    public required SpotEntry Street { get; init; }

    [DataValue("The sound of the library that is heard at first in an effect with a room.")]
    public required string UsualNoiseInRoom { get; init; }

    [DataValue("The sound of the library that is heard at first through a filter.")]
    public required string UsualNoiseOfFilter { get; init; }

    [DataValue("The color of the grass.")]
    public required Color Grass { get; init; }

    [DataValue("The color of the street.")]
    public required Color Pavement { get; init; }

    [DataValue("The color of the walls.")]
    public required Color Wall { get; init; }

    [DataValue("The floor of a room with the softest walls.")]
    public required Color SoftFloor { get; init; }

    [DataValue("The floor of a room with the hardest walls.")]
    public required Color HardFloor { get; init; }

    [DataValue("The rings that show how long a room echoes.")]
    public required Color Echo { get; init; }

    [DataValue("The way of the sound to the listener.")]
    public required Color Way { get; init; }

    [DataValue("The thing that makes the noise.")]
    public required Color NoiseColor { get; init; }

    [DataValue("The head of the listener.")]
    public required Color ListenerColor { get; init; }

    [DataValue("The names of the rooms.")]
    public required Color Words { get; init; }
}

/// <summary>One of the two rooms.</summary>
internal sealed record RoomEntry
{
    [DataValue("Its name.")]
    public required string Name { get; init; }

    [DataValue("Its left side.")]
    public required float Left { get; init; }

    [DataValue("Its lower side.")]
    public required float Bottom { get; init; }

    [DataValue("How wide it is.", Minimum = 1, Maximum = 100)]
    public required float Width { get; init; }

    [DataValue("How long it is from its lower to its upper side.", Minimum = 1, Maximum = 100)]
    public required float Height { get; init; }

    [DataValue("What it sounds like.")]
    public required RoomValues Echo { get; init; }
}
