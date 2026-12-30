// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A river with a rock and a small waterfall between two flat banks.</summary>
internal sealed class RiverGame(GameStart start) : Game
{
    private static readonly Color Sand = new(0.7f, 0.6f, 0.4f);

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly Light sun = new() { Direction = new Vector3(0.4f, -1f, -0.5f) };

    private Texture? white;
    private Mesh? box;
    private Mesh? surface;
    private EffectWater? water;
    private EffectPlayer? effects;

    public WaterPoint? FindWater(Vector2 place) => water!.FindPoint(place);

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(Vector3.One));

        // The line of the river, from its beginning to its end. At the third point, the water falls 1.6 units.
        River river = new(
            [
                new RiverPoint(new Vector3(-8f, 2f, -16f), Width: 5f),
                new RiverPoint(new Vector3(0f, 1.9f, -10f), Width: 4.4f),
                new RiverPoint(new Vector3(0f, 1.8f, -4f), Width: 4.4f) { Fall = 1.6f },
                new RiverPoint(new Vector3(0f, 0.1f, 3f), Width: 5f),
                new RiverPoint(new Vector3(8f, 0f, 9f), Width: 4f),
            ],
            [new RiverRock(new Vector2(0.8f, 1f), Radius: 0.5f)]);
        water = EffectWater.Read(start.Data, "effects/quiet-river.json");
        water.River = river;
        surface = devices.Graphics.CreateMesh(river.CreateSurface(cellSize: 0.2f));

        // The effect of the waterfall begins at the foot of the fall and looks the way that the water goes.
        effects = new EffectPlayer(devices.Graphics, ParticleView.Space);
        Effect waterfall = Effect.Read(start.Data, "effects/waterfall.json");
        effects.Start(waterfall, new Vector3(0f, 0.2f, -4f)).PointAlong(Vector3.UnitZ);
        camera.LookFrom(new Vector3(0f, 5f, 11f), new Vector3(0f, 0f, 0f));
    }

    protected override void Update(StepTime time, InputState input)
    {
        water!.Step(time.StepSeconds);
        effects!.Step(time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseLight(sun);
        frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0f, 0.55f, -14f), Scale = new Vector3(30f, 1f, 20f), Tint = Sand });
        frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0f, -1.2f, 8f), Scale = new Vector3(30f, 1f, 24f), Tint = Sand });
        frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0.8f, 0f, 1f), Scale = new Vector3(0.8f), Tint = new Color(0.5f, 0.5f, 0.5f) });

        water!.Draw(frame, surface!);
        effects!.Draw(frame, frame.Blend, layer: 1);
    }
}
