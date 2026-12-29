// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A yard of paving stones with a golden ball, a ball of glass and a lamp of lava. The yard gets wet while a button is held.</summary>
internal sealed class YardGame(GameStart start) : Game
{
    private const float BallSize = 1f;
    private const float SecondsUntilWet = 4f;

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly Light sun = new() { Direction = new Vector3(0.4f, -0.8f, -0.5f) };
    private readonly Lamp lavaLamp = new(Reach: 4f) { Position = new Vector3(1.4f, 0.8f, 1.2f), Color = new Color(1f, 0.45f, 0.1f) };
    private readonly Surroundings surroundings = new() { Place = new Vector3(0f, 1f, 0f) };

    private Mesh? ball;
    private Mesh? box;
    private EffectSurface? gold;
    private EffectSurface? glass;
    private EffectSurface? paving;
    private EffectSurface? lava;

    public float Wetness => paving!.Material.Wetness;

    public double LavaSeconds => lava!.Seconds;

    protected override void Load(GameDevices devices)
    {
        ball = devices.Graphics.CreateMesh(MeshData.CreateBall(BallSize / 2f, 48));
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(Vector3.One));

        gold = EffectSurface.Read(start.Data, "effects/gold.json");
        glass = EffectSurface.Read(start.Data, "effects/clear-glass.json");
        paving = EffectSurface.Read(start.Data, "effects/paving.json");
        lava = EffectSurface.Read(start.Data, "effects/lava.json");

        // A solid ball of glass is as thick as it is wide.
        glass.Material.Thickness = BallSize;

        // The floor mirrors what is around it at the right place, when it knows how large the yard is.
        surroundings.SetRoom(new Vector3(-20f, 0f, -20f), new Vector3(20f, 12f, 20f));
        camera.LookFrom(new Vector3(0f, 1.8f, 5f), new Vector3(0f, 0.5f, 0f));
    }

    protected override void Update(StepTime time, InputState input)
    {
        lava!.Step(time.StepSeconds);

        float change = time.StepSeconds / SecondsUntilWet * (input.IsDown("rain") ? 1f : -1f);
        paving!.Material.Wetness = Math.Clamp(paving.Material.Wetness + change, 0f, 1f);
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseSky(new Sky());
        frame.UseLight(sun);
        frame.UseSurroundings(surroundings);
        frame.Draw(lavaLamp);

        frame.Draw(new MeshInstance(box!, paving!.Material) { Position = new Vector3(0f, -0.5f, 0f), Scale = new Vector3(40f, 1f, 40f) });
        frame.Draw(new MeshInstance(ball!, gold!.Material) { Position = new Vector3(-1.2f, 0.5f, 0f) });
        frame.Draw(new MeshInstance(ball!, glass!.Material) { Position = new Vector3(0f, 0.5f, 0.8f) });
        frame.Draw(new MeshInstance(box!, lava!.Material) { Position = new Vector3(1.4f, 0.5f, 0f) });
    }
}
