// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.SoundMaking;

namespace Shvlchck.Games.Spaces.Hearing.SoundsFromAPlace;

/// <summary>Everything that is heard in the yard and the hall. It makes its sounds while they play, so nothing in them repeats.</summary>
internal sealed class PlaceSounds : IDisposable
{
    private const float DoorStepsPerSecond = 4f;

    private readonly SoundSpace space;
    private readonly SoundMaker maker;
    private readonly PlacesFile file;
    private readonly SoundRoom hall;
    private readonly SoundDoor door;
    private readonly SoundRecipe stepOutside;
    private readonly SoundRecipe stepInHall;
    private readonly SoundMovement beeFlight;
    private readonly int stepsPerSecond;
    private float walked;

    public PlaceSounds(SpaceTools tools, PlacesFile file, Vector2 doorPlace, Vector2 firePlace)
    {
        this.file = file;
        stepsPerSecond = tools.StepsPerSecond;
        space = tools.Mixer.Space;
        maker = new SoundMaker(tools.Mixer);
        stepOutside = SoundRecipe.Load(tools.Data, file.StepOutside);
        stepInHall = SoundRecipe.Load(tools.Data, file.StepInHall);

        // Without a door, nobody in the yard would hear the hall.
        hall = new SoundRoom(SoundRooms.Load(tools.Data, file.Hall));
        door = space.AddDoor(from: hall, to: null, doorPlace);

        SoundRecipe beeRecipe = SoundRecipe.Load(tools.Data, file.Bee.File);
        beeFlight = beeRecipe.Movement ?? throw DataMistake.In(file.Bee.File, "The bee needs a 'movement'.");
        Fire = maker.Start(SoundRecipe.Load(tools.Data, file.Fire.File), new SoundPlace(firePlace, file.Fire.Reach, hall), file.Fire.Volume);
        River = maker.Start(SoundRecipe.Load(tools.Data, file.River.File), new SoundPlace(firePlace, file.River.Reach), file.River.Volume);
        Bee = maker.Start(beeRecipe, new SoundPlace(firePlace, file.Bee.Reach), file.Bee.Volume);

        // Rain is everywhere. It still takes a place, because only a place can have a filter.
        Rain = maker.Start(SoundRecipe.Load(tools.Data, file.Rain), SoundPlace.Everywhere, file.RainVolume, share: 0f);
    }

    public OngoingSound Fire { get; }

    public OngoingSound River { get; }

    public OngoingSound Bee { get; }

    public OngoingSound Rain { get; }

    public bool IsDoorOpen { get; set; } = true;

    public bool IsRaining { get; set; } = true;

    /// <summary>Gives the way of the bee from its home.</summary>
    public Vector2 FindBee(float seconds)
    {
        return beeFlight.Find(seconds);
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="listener">Where the player is.</param>
    /// <param name="tiles">How far the player walked in this step.</param>
    /// <param name="isInHall">Whether the player is in the hall.</param>
    /// <param name="river">The place of the river that is nearest.</param>
    /// <param name="bee">Where the bee is.</param>
    public void Step(Vector2 listener, float tiles, bool isInHall, Vector2 river, Vector2 bee)
    {
        space.MoveListener(listener);
        space.ListenerRoom = isInHall ? hall : null;
        door.Openness = Math.Clamp(door.Openness + ((IsDoorOpen ? 1f : -1f) * DoorStepsPerSecond / stepsPerSecond), 0f, 1f);

        (Fire.Share, River.Share, Bee.Share, Rain.Share) = (1f, 1f, 1f, IsRaining ? 1f : 0f);
        River.MoveTo(river);
        Bee.MoveTo(bee);

        // Under a roof, the rain is heard through the wall.
        Rain.ChangePlace(SoundPlace.Everywhere with { Filter = isInHall ? SoundFilter.BehindWall : null });
        walked += tiles;

        if (walked >= file.StepTiles)
        {
            walked = 0f;
            maker.Play(isInHall ? stepInHall : stepOutside, new SoundPlace(listener, file.Fire.Reach, isInHall ? hall : null));
        }
    }

    /// <summary>Behind a menu, nothing is heard. The next step brings everything back.</summary>
    public void BeQuiet()
    {
        (Fire.Share, River.Share, Bee.Share, Rain.Share) = (0f, 0f, 0f, 0f);
    }

    /// <summary>The next space has other rooms, and nothing of this one may go on there.</summary>
    public void Dispose()
    {
        const float FadeSeconds = 0.2f;

        foreach (OngoingSound sound in (ReadOnlySpan<OngoingSound>)[Fire, River, Bee, Rain])
        {
            sound.Stop(FadeSeconds);
        }

        space.RemoveDoors();
        space.ListenerRoom = null;
        space.MoveListener(Vector2.Zero);
    }
}
