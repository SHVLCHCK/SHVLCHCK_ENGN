// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Floating;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A crate that floats on the sea. Each press of a button drops it again.</summary>
internal sealed class SeaGame(GameStart start) : Game
{
    private const float CrateSize = 1f;
    private const float DropHeight = 3f;

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly Light sun = new() { Direction = new Vector3(0.4f, -0.6f, 0.7f) };
    private readonly PhysicsWorld world = new() { Gravity = new Vector3(0f, -9.81f, 0f) };

    private Texture? white;
    private Mesh? box;
    private EffectWater? sea;
    private FloatingBodies? floating;
    private Body? crate;

    public Vector3 CratePlace => crate!.Position;

    public float WaterAtCrate => sea!.FindPoint(new Vector2(CratePlace.X, CratePlace.Z))!.Value.Height;

    public int SplashCount { get; private set; }

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(CrateSize)));

        sea = EffectWater.Load(start.Data, "effects/gentle-sea.json");
        sea.AddRings(corner: new Vector2(-10f), size: new Vector2(20f), cellSize: 0.1f, isWater: _ => true);

        // The body is what the crate is in the world. The shape says where it takes up room in the water.
        crate = new Body(
            new BodyShape { Mass = 500f, Size = new Vector3(CrateSize), Balls = [new BodyBall(Vector3.Zero, CrateSize / 2f)] }, highestSpeed: 20f);
        world.Add(crate);
        floating = new FloatingBodies(world, sea.FindPoint);
        floating.Add(crate, FloatShape.CreateBox(new Vector3(CrateSize)), density: 0.5f);

        crate.PlaceAt(new Vector3(0f, DropHeight, 0f), Quaternion.Identity);
        camera.LookFrom(new Vector3(0f, 3f, 11f), new Vector3(0f, 0f, 0f));
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("drop"))
        {
            crate!.PlaceAt(new Vector3(0f, DropHeight, 0f), Quaternion.Identity);
            crate.Velocity = Vector3.Zero;
        }

        sea!.Step(time.StepSeconds);
        floating!.Step(time.StepSeconds);
        world.Step(time.StepSeconds);

        foreach (Splash splash in floating.Splashes)
        {
            sea.Touch(new Vector2(splash.Place.X, splash.Place.Z), radius: 0.5f, depth: 0.3f);
            SplashCount++;
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseLight(sun);
        frame.Draw(new MeshInstance(box!, white!)
        {
            Position = Vector3.Lerp(crate!.PreviousPosition, crate.Position, frame.Blend),
            Rotation = Quaternion.Slerp(crate.PreviousRotation, crate.Rotation, frame.Blend),
            Tint = new Color(0.7f, 0.45f, 0.2f),
        });

        sea!.DrawSea(frame);
    }
}
