// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>An alley with depth at night. A street lamp shines down, somebody stands below it, and a torch burns on the right.</summary>
internal sealed class AlleyGame : Game
{
    private static readonly Color WarmWhite = new(1f, 0.85f, 0.6f);
    private static readonly Color Orange = new(1f, 0.55f, 0.2f);

    private readonly Camera camera = new() { View = CameraView.Perspective };

    // What is left of the light where no lamp shines.
    private readonly Light moon = new()
    {
        Direction = new Vector3(0.4f, -1f, -0.5f),
        Color = new Color(0.6f, 0.7f, 1f),
        Strength = 0.1f,
        AmbientColor = new Color(0.5f, 0.6f, 1f),
        AmbientStrength = 0.08f,
    };

    private readonly LampFlicker flame = new(amount: 0.3f, changesPerSecond: 4f);

    private Texture? white;
    private SpriteSheet? person;
    private Mesh? box;
    private double seconds;

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        person = new SpriteSheet(white, pixelsPerUnit: 1f);
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        camera.LookFrom(new Vector3(0f, 5f, 12f), new Vector3(0f, 1f, 0f));
    }

    protected override void Update(StepTime time, InputState input)
    {
        seconds += time.StepSeconds;
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseLight(moon);
        frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0f, -0.5f, 0f), Scale = new Vector3(40f, 1f, 20f) });

        // A street lamp: a cone that shines down from 4 units above the ground.
        frame.Draw(new Lamp(Reach: 9f)
        {
            Position = new Vector3(-3f, 4f, 0f),
            Color = WarmWhite,
            Strength = 5f,
            Direction = -Vector3.UnitY,
            ConeDegrees = 80f,
        });

        // A torch: a lamp that shines to all sides and flickers.
        frame.Draw(new Lamp(Reach: 6f)
        {
            Position = new Vector3(4f, 1.5f, 0f),
            Color = Orange,
            Strength = 2f * flame.GetBrightness(seconds, lampNumber: 1),
        });

        // Somebody stands below the street lamp. Without IsLit, they would be as bright as by day.
        frame.Draw(new Sprite(person!)
        {
            Position = new Vector3(-3f, 0.9f, 0f),
            Size = new Vector2(0.8f, 1.8f),
            Facing = SpriteFacing.Upright,
            IsLit = true,
        });
    }
}
