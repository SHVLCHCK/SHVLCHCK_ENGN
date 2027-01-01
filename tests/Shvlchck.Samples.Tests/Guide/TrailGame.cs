// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.SoundMaking;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A snowy field with low fog. While a button is held, somebody walks over it, leaves footprints and opens the fog.</summary>
internal sealed class TrailGame(GameStart start) : Game
{
    private const float WalkingSpeed = 1.4f;
    private const float StepLength = 0.7f;
    private const float FootAside = 0.1f;

    /// <summary>How wide the fog opens to each side of somebody who walks.</summary>
    private const float Opening = 0.8f;

    private static readonly Vector2 Direction = Vector2.UnitX;

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly GroundFog fog = new() { Top = 0.2f, FadeHeight = 0.3f, HalfDistance = 14f };
    private readonly Light sun = new() { Direction = new Vector3(0.7f, -0.6f, 0.4f) };

    private GroundMemory? memory;
    private EffectMarks? footprints;
    private EffectWeather? snow;
    private SoundMaker? sounds;
    private SoundRecipe? stepInSnow;
    private Texture? white;
    private Mesh? ground;
    private float walked;
    private int steps;

    public Vector2 Player { get; private set; }

    public GroundMemory Memory => memory!;

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        ground = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(200f, 1f, 200f)));

        snow = EffectWeather.Load(start.Data, "effects/footprints-in-snow.json");
        snow.Settle();

        memory = new GroundMemory(reach: 10f, cellSize: 0.025f);
        footprints = EffectMarks.Load(start.Data, "effects/footprints-in-snow.json");
        footprints.SetUp(memory);

        sounds = new SoundMaker(devices.Mixer);
        stepInSnow = SoundRecipe.Load(start.Data, "effects/footprints-in-snow.json");
    }

    protected override void Update(StepTime time, InputState input)
    {
        Vector2 velocity = input.IsDown("walk") ? Direction * WalkingSpeed : Vector2.Zero;
        Player += velocity * time.StepSeconds;
        walked += velocity.Length() * time.StepSeconds;

        // The area goes along with the player. What gets too far away is forgotten.
        memory!.Follow(Player);

        if (walked >= (steps + 1) * StepLength)
        {
            steps++;
            LeaveFootprint(isLeft: steps % 2 == 0);
            sounds!.Play(stepInSnow!);
        }

        if (velocity != Vector2.Zero)
        {
            memory.Stir(Player, velocity, Opening);
        }

        memory.Step(time.StepSeconds);
        snow!.Step(time.StepSeconds, FindEye());
    }

    protected override void Draw(Frame frame)
    {
        camera.LookFrom(FindEye(), new Vector3(Player.X, 0f, Player.Y));
        frame.UseCamera(camera);
        frame.UseLight(sun);
        snow!.Use(frame);
        frame.UseGroundFog(fog);

        frame.UseGroundMemory(memory!);
        frame.Draw(new MeshInstance(ground!, white!) { Position = new Vector3(0f, -0.5f, 0f), Marks = GroundMarks.InSnow });
    }

    private void LeaveFootprint(bool isLeft)
    {
        Vector2 left = new(Direction.Y, -Direction.X);
        Vector2 foot = Player + (left * (isLeft ? FootAside : -FootAside));
        footprints!.Press(memory!, foot - Direction, foot, isLeft);
    }

    private Vector3 FindEye()
    {
        return new Vector3(Player.X, 2.2f, Player.Y + 4f);
    }
}
