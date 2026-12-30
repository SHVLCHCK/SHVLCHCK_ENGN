// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Audio;

/// <summary>Finds the way of a sound through the doors that the game named. Nothing in the world of the game is searched for.</summary>
internal sealed class DoorWays
{
    /// <summary>A way through a closed door counts as longer by so many units, so that a sound takes an open one nearby instead.</summary>
    private const float DetourForClosedDoor = 25f;

    private const int SideCount = 2;

    private readonly SoundDoor[] doors = new SoundDoor[SoundSpace.MostDoors];

    /// <summary>For each door, the ways on from it: first for a sound that comes from its first room, then from its second one.</summary>
    private readonly Way[] ways = new Way[SoundSpace.MostDoors * SideCount];

    private int count;
    private Vector3 listener;
    private SoundRoom? listenerRoom;

    public void Add(SoundDoor door)
    {
        if (count == doors.Length)
        {
            throw new InvalidOperationException($"There are {doors.Length} doors, and more are not possible. Call RemoveDoors before the next level.");
        }

        doors[count] = door;
        count++;
    }

    public void Clear()
    {
        doors.AsSpan().Clear();
        count = 0;
    }

    /// <summary>Finds the way from each door to the listener. Do this before <see cref="TryFindRoute"/> when something moved.</summary>
    public void Update(Vector3 newListener, SoundRoom? newListenerRoom)
    {
        listener = newListener;
        listenerRoom = newListenerRoom;

        for (int index = 0; index < count * SideCount; index++)
        {
            Vector3 position = doors[index / SideCount].Position;
            ways[index] = FindRoomBehind(index) == listenerRoom
                ? new Way(position, Vector3.Distance(position, listener), doors[index / SideCount].Openness)
                : Way.None;
        }

        bool hasChanged = true;

        // Each time, ways through one more door are found.
        for (int doorsOnWay = 1; hasChanged && doorsOnWay < count; doorsOnWay++)
        {
            hasChanged = ImproveWays();
        }
    }

    /// <summary>Finds how a sound gets to the listener.</summary>
    /// <returns>False when there is no door on any way, so that nothing is heard.</returns>
    public bool TryFindRoute(Vector3 position, SoundRoom? room, out SoundRoute route)
    {
        float straight = Vector3.Distance(position, listener);

        if (room == listenerRoom)
        {
            route = new SoundRoute(straight, position, Detour: 0f, Openness: 1f);
            return true;
        }

        Way best = FindBest(position, room);
        route = new SoundRoute(best.Length, best.LastDoor, MathF.Max(0f, best.Length - straight), best.Openness);
        return best.IsPossible;
    }

    private bool ImproveWays()
    {
        bool hasChanged = false;

        for (int index = 0; index < count * SideCount; index++)
        {
            SoundRoom? behind = FindRoomBehind(index);

            if (behind == listenerRoom)
            {
                continue;
            }

            SoundDoor door = doors[index / SideCount];
            Way next = FindBest(door.Position, behind);
            Way through = next with { Openness = next.Openness * door.Openness };

            if (next.IsPossible && through.Cost < ways[index].Cost)
            {
                ways[index] = through;
                hasChanged = true;
            }
        }

        return hasChanged;
    }

    /// <summary>Finds the best way from a place in a room through one of the doors of the room.</summary>
    private Way FindBest(Vector3 position, SoundRoom? room)
    {
        Way best = Way.None;

        for (int index = 0; index < count * SideCount; index++)
        {
            if (FindRoomInFront(index) != room || !ways[index].IsPossible)
            {
                continue;
            }

            Way way = ways[index].LongerBy(Vector3.Distance(position, doors[index / SideCount].Position));

            if (way.Cost < best.Cost)
            {
                best = way;
            }
        }

        return best;
    }

    private SoundRoom? FindRoomInFront(int index)
    {
        SoundDoor door = doors[index / SideCount];
        return index % SideCount == 0 ? door.From : door.To;
    }

    private SoundRoom? FindRoomBehind(int index)
    {
        SoundDoor door = doors[index / SideCount];
        return index % SideCount == 0 ? door.To : door.From;
    }

    /// <summary>A way to the listener.</summary>
    /// <param name="LastDoor">The door from which the listener hears it.</param>
    /// <param name="Length">How long it is.</param>
    /// <param name="Openness">How far all doors on it are open together.</param>
    private readonly record struct Way(Vector3 LastDoor, float Length, float Openness)
    {
        public static Way None => new(Vector3.Zero, float.PositiveInfinity, Openness: 1f);

        public bool IsPossible => float.IsFinite(Length);

        public float Cost => Length + ((1f - Openness) * DetourForClosedDoor);

        public Way LongerBy(float more)
        {
            return this with { Length = Length + more };
        }
    }
}
