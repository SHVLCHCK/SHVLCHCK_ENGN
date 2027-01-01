// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A small lake with a red wall behind it and a post in it. Each click throws a stone, which makes rings.</summary>
internal sealed class LakeGame(GameStart start) : Game
{
    private static readonly Vector2 LakeCorner = new(-10f, -6f);
    private static readonly Vector2 LakeSize = new(20f, 12f);
    private static readonly Color Sand = new(0.7f, 0.6f, 0.4f);
    private static readonly Color Red = new(0.8f, 0.1f, 0.05f);

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly Light sun = new() { Direction = new Vector3(0.4f, -1f, -0.5f) };

    private Texture? white;
    private Mesh? box;
    private Mesh? shore;
    private EffectWater? lake;

    public bool HasRings => lake is { Rings.IsCalm: false };

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        shore = devices.Graphics.CreateMesh(CreateShore());
        lake = EffectWater.Load(start.Data, "effects/mountain-lake.json");
        lake.AddRings(LakeCorner, LakeSize, cellSize: 0.1f, IsWater);
        camera.LookFrom(new Vector3(0f, 3f, 11f), new Vector3(0f, 0f, -2f));
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("throw") && input.MousePosition is Vector2 mouse
            && camera.ScreenToGround(mouse, input.ScreenSize, height: 0f) is Vector3 place)
        {
            lake!.Touch(new Vector2(place.X, place.Z), radius: 0.4f, depth: 0.3f);
        }

        lake!.Step(time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseLight(sun);

        // The ground of the lake is drawn too, 1.5 units below the water. The water shows it.
        frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0f, -2f, 0f), Scale = new Vector3(20f, 1f, 12f), Tint = Sand });
        frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0f, 0f, -6.5f), Scale = new Vector3(20f, 5f, 1f), Tint = Red });
        frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(4f, -0.5f, 0f), Scale = new Vector3(0.5f, 3f, 0.5f) });

        lake!.Draw(frame, shore!);
    }

    // The outline of the water: a flat mesh whose corners all have the same Y. Seen from above, they run counterclockwise.
    private static MeshData CreateShore()
    {
        Vector2 end = LakeCorner + LakeSize;
        return new MeshData(
            [
                new MeshVertex(new Vector3(LakeCorner.X, 0f, end.Y), Vector2.Zero, Color.White),
                new MeshVertex(new Vector3(end.X, 0f, end.Y), Vector2.Zero, Color.White),
                new MeshVertex(new Vector3(end.X, 0f, LakeCorner.Y), Vector2.Zero, Color.White),
                new MeshVertex(new Vector3(LakeCorner.X, 0f, LakeCorner.Y), Vector2.Zero, Color.White),
            ],
            [0, 1, 2, 0, 2, 3]);
    }

    // Rings come back from the post, and from everything around the lake.
    private static bool IsWater(Vector2 place) => MathF.Abs(place.X - 4f) > 0.25f || MathF.Abs(place.Y) > 0.25f;
}
