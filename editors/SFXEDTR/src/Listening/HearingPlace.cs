// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Effects;
using Shvlchck.SoundMaking;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Puts the listener into the place that a stage shows, and says where its sounds come from.</summary>
internal sealed class HearingPlace(SoundSpace space)
{
    /// <summary>A sound in a place with depth is heard so far. The camera is always near, so it only gets a little softer.</summary>
    private const float UsualReach = 100f;

    /// <summary>Thunder is already as loud as its distance makes it, so its place only has to say the side.</summary>
    private const float ReachForDistance = 20f;

    private readonly SoundRoom echoRoom = new(new SoundRoomSettings { Size = 1f, Hardness = 0f, Strength = 0f });
    private RoomsScene? connected;
    private RoomValues? usedEcho;

    /// <summary>The room in which all sounds of a place echo, or null. In the house, each room has its own.</summary>
    private SoundRoom? roomOfAll;
    private bool hasPlaces;

    /// <summary>Takes over from where a stage is heard now.</summary>
    public void Listen(EffectStage stage)
    {
        ConnectDoors(stage.Rooms);

        if (stage.Rooms is RoomsScene rooms)
        {
            ListenInHouse(stage, rooms);
            return;
        }

        space.PitchOfMovement = 0f;
        space.ArrivesLate = false;
        TakeEcho(stage.Echo);
        space.ListenerRoom = roomOfAll;
        hasPlaces = false;

        if (stage.FindEar() is Ear ear)
        {
            hasPlaces = true;
            space.MoveListener(ear.Position, ear.Forward, Vector3.UnitY);
        }
    }

    /// <summary>Says where the sound of the effect itself comes from, or null when it is played as it is.</summary>
    public SoundPlace? FindPlaceOfEffect(EffectStage stage, EffectFile heard)
    {
        if (stage.Rooms is RoomsScene rooms)
        {
            return new SoundPlace(rooms.NoisePlace, rooms.Reach, rooms.FindRoom(rooms.NoisePlace)) { Filter = rooms.Filter };
        }

        if (hasPlaces && stage.FindPlaceOfSound() is Vector3 place)
        {
            return new SoundPlace(place, UsualReach, roomOfAll);
        }

        return heard.Filter is FilterValues filter ? SoundPlace.Everywhere with { Filter = FilterMaker.Create(filter) } : null;
    }

    /// <summary>Gives the place of a sound without one of its own in a place that echoes, or null when nothing echoes.</summary>
    public SoundPlace? FindPlaceInRoom(EffectStage stage)
    {
        return roomOfAll is not null && stage.FindEar() is Ear ear ? new SoundPlace(ear.Position + ear.Forward, UsualReach, roomOfAll) : null;
    }

    /// <summary>Says where something is that an effect wishes to be heard, or null when the picture has no places for sounds.</summary>
    public SoundPlace? FindPlaceOfWish(in EffectWish wish)
    {
        float reach = MathF.Max(UsualReach, (wish.Distance ?? 0f) * ReachForDistance);
        return hasPlaces ? new SoundPlace(wish.Place, reach, roomOfAll) : null;
    }

    /// <summary>Somebody who drags with the mouse is far too fast for the pitch of movement, so only what moves by itself has it.</summary>
    private void ListenInHouse(EffectStage stage, RoomsScene rooms)
    {
        space.PitchOfMovement = rooms.MovesByItself && !stage.IsCameraHeld ? 1f : 0f;
        space.ArrivesLate = rooms.MovesByItself;
        space.MoveListener(rooms.ListenerPlace);
        space.ListenerRoom = rooms.FindRoom(rooms.ListenerPlace);
    }

    private void ConnectDoors(RoomsScene? rooms)
    {
        if (rooms == connected)
        {
            return;
        }

        connected = rooms;
        space.RemoveDoors();

        if (rooms is not null)
        {
            space.AddDoor(rooms.First, rooms.Second, rooms.InnerDoor);
            space.AddDoor(rooms.First, to: null, rooms.YardDoor);
        }
    }

    private void TakeEcho(RoomValues? echo)
    {
        if (echo is not null && !ReferenceEquals(echo, usedEcho))
        {
            usedEcho = echo;
            echoRoom.Settings = SoundRooms.Create(echo);
        }

        roomOfAll = echo is null ? null : echoRoom;
    }
}
