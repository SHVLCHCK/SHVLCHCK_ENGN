// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A lawn with trees and a flag, over which gusts carry a light ball. While a button is held, the wind goes to rest.</summary>
internal sealed class WindGame(GameStart start) : Game
{
    private const float HalfLawn = 20f;
    private const float BallRadius = 0.3f;
    private const float TreeHeight = 4f;
    private const float SecondsToCalm = 2f;

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly GrassPush[] pushes = new GrassPush[1];

    private Texture? white;
    private Mesh? ground;
    private Mesh? trunk;
    private Mesh? crown;
    private Mesh? ball;
    private EffectWind? wind;
    private EffectGrass? grass;
    private GrassField? lawn;
    private MeshCopies? trunks;
    private MeshCopies? crowns;

    public Vector3 BallPosition { get; private set; } = new(0f, BallRadius, 0f);

    public float WindSpeed => wind!.Wind.FindSpeed(BallPosition);

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        ball = devices.Graphics.CreateMesh(MeshData.CreateBall(BallRadius));

        wind = EffectWind.Load(start.Data, "effects/gusts.json");
        grass = EffectGrass.Load(start.Data, "effects/meadow.json");

        // Blades grow only where the ground is not steep, so the sides and the bottom of this box stay bare.
        MeshData land = Lift(MeshData.CreateBox(new Vector3(HalfLawn * 2f, 1f, HalfLawn * 2f)), -0.5f);
        ground = devices.Graphics.CreateMesh(land);
        lawn = devices.Graphics.CreateGrassField(land, new GrassPlan { BladesPerUnit = 80f });

        // A trunk and its leaves are two shapes with the same foot. Every tree is a copy of them.
        trunk = devices.Graphics.CreateMesh(Lift(MeshData.CreateBox(new Vector3(0.3f, 2.4f, 0.3f)), 1.2f));
        crown = devices.Graphics.CreateMesh(Lift(MeshData.CreateBall(1.2f), 3f));

        MeshCopy[] trees =
        [
            new(new Vector3(-6f, 0f, -8f)),
            new(new Vector3(2f, 0f, -12f)) { Scale = new Vector3(1.3f) },
            new(new Vector3(9f, 0f, -9f)) ,
        ];
        trunks = devices.Graphics.CreateMeshCopies([.. trees.Select(tree => tree with { Tint = new Color(0.4f, 0.3f, 0.2f) })]);
        crowns = devices.Graphics.CreateMeshCopies([.. trees.Select(tree => tree with { Tint = new Color(0.35f, 0.5f, 0.2f) })]);
        camera.LookFrom(new Vector3(0f, 2.2f, 9f), new Vector3(0f, 1f, 0f));
    }

    protected override void Update(StepTime time, InputState input)
    {
        float change = time.StepSeconds / SecondsToCalm;
        wind!.Share = Math.Clamp(wind.Share + (input.IsDown("calm") ? -change : change), 0f, 1f);
        wind.Step(time.StepSeconds);

        // The rules ask the same wind that bends the grass.
        BallPosition += wind.Wind.FindVelocity(BallPosition) * (0.2f * time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.6f, 0.75f, 0.9f));
        frame.UseCamera(camera);
        frame.UseLight(new Light { Direction = new Vector3(-0.5f, -1f, -0.4f) });

        // Give the ground the average color of the grass, and nobody sees where the blades end.
        frame.Draw(new MeshInstance(ground!, white!) { Tint = grass!.Look.GroundColor });
        frame.Draw(new MeshInstance(ball!, white!) { Position = BallPosition, Tint = new Color(0.9f, 0.4f, 0.2f) });

        pushes[0] = new GrassPush(BallPosition, BallRadius);
        frame.Draw(new Grass(lawn!, grass.Look) { Wind = wind!.Wind }, pushes);

        // Both parts of a tree bend together, and only the leaves flutter.
        Sway tree = new(TreeHeight, Bend: 8f);
        frame.Draw(new CopiedMesh(trunk!, white!, trunks!) { Wind = wind.Wind, Sway = tree });
        frame.Draw(new CopiedMesh(crown!, white!, crowns!) { Wind = wind.Wind, Sway = tree with { Flutter = 0.05f } });

        frame.Draw(new Flag(white!, new Vector3(-2f, 3f, 0f), new Vector2(1.5f, 1f)) { Wind = wind.Wind });
    }

    private static MeshData Lift(MeshData shape, float height)
    {
        MeshVertex[] corners = shape.Vertices.ToArray();

        for (int index = 0; index < corners.Length; index++)
        {
            corners[index] = corners[index] with { Position = corners[index].Position + new Vector3(0f, height, 0f) };
        }

        return new MeshData(corners, shape.Indices.ToArray());
    }
}
