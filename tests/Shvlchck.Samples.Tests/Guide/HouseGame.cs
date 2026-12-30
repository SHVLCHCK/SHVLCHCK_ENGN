// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.SoundMaking;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A church with a door to a yard, seen from above. A fire burns in it, and somebody walks from the yard to the fire.</summary>
internal sealed class HouseGame(GameStart start) : Game
{
    private const float WalkingSpeed = 1.4f;
    private const float StepLength = 0.7f;
    private const float WallY = 0f;

    private static readonly Vector2 DoorPlace = new(0f, WallY);
    private static readonly Vector2 FirePlace = new(4f, 5f);

    private SoundMixer? mixer;
    private SoundMaker? sounds;
    private SoundRoom? church;
    private SoundDoor? door;
    private SoundRecipe? footstep;
    private SoundRecipe? blast;
    private float walked;
    private int steps;

    /// <summary>The sounds with a place, which the guide calls "space".</summary>
    public SoundSpace Space => mixer!.Space;

    public SoundRoom Church => church!;

    public OngoingSound? Fire { get; private set; }

    public Vector2 Player { get; private set; } = new(0f, -4f);

    protected override void Load(GameDevices devices)
    {
        mixer = devices.Mixer;
        sounds = new SoundMaker(mixer);
        footstep = SoundRecipe.Read(start.Data, "effects/sounds/step-on-stone.json");
        blast = SoundRecipe.Read(start.Data, "effects/sounds/far-blast.json");

        church = new SoundRoom(RoomReader.Read(start.Data, "effects/sounds/church.json"));
        door = mixer.Space.AddDoor(from: church, to: null, DoorPlace);

        SoundRecipe fire = SoundRecipe.Read(start.Data, "effects/sounds/fireplace.json");
        Fire = sounds.Start(fire, new SoundPlace(FirePlace, reach: 25f, church));
    }

    protected override void Update(StepTime time, InputState input)
    {
        float distance = input.IsDown("walk") ? WalkingSpeed * time.StepSeconds : 0f;
        Player += Vector2.UnitY * distance;
        walked += distance;

        SoundRoom? room = Player.Y > WallY ? church : null;
        Space.MoveListener(Player);
        Space.ListenerRoom = room;

        if (walked >= (steps + 1) * StepLength)
        {
            steps++;
            sounds!.Play(footstep!, new SoundPlace(Player, reach: 25f, room));
        }

        if (input.WasPressed("close"))
        {
            door!.Openness = 0f;
        }

        if (input.WasPressed("dive"))
        {
            Space.Filter = Space.Filter is null ? SoundFilter.UnderWater : null;
        }

        if (input.WasPressed("blast"))
        {
            sounds!.Play(blast!, new SoundPlace(new Vector2(60f, -40f), reach: 400f));
            Space.StepBack(new MusicDip { Volume = 0.4f, SecondsDown = 0.05f, SecondsHeld = 0.3f, SecondsUp = 1f });
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(Color.Black);
    }
}
