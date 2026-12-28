// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A coin on a table that jumps to the other side and turns over on the way. It can be called back while it flies.</summary>
internal sealed class CoinGame : Game
{
    private static readonly Pose Left = new(new Vector3(-4f, 0f, 0f), Quaternion.Identity, Scale: 1f);
    private static readonly Pose Right = new Pose(new Vector3(4f, 0f, 0f), Quaternion.Identity, Scale: 1.5f).TurnOver();

    private readonly SmoothedPose coin = new(Left, secondsBehind: 0.15f, stepsPerSecond: 60);

    private readonly Camera camera = new()
    {
        View = CameraView.Perspective,
        Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(-50f)),
        ViewHeight = 10f,
        MinimumViewWidth = 14f,
    };

    private Mesh? box;
    private Texture? color;
    private bool isRight;

    public SmoothedPose Coin => coin;

    protected override void Load(GameDevices devices)
    {
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(2f, 0.2f, 2f)));

        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, new Color(1f, 0.8f, 0.35f));
        color = devices.Graphics.CreateTexture(pixel);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("menu-select"))
        {
            isRight = !isRight;
        }

        coin.StepTo(isRight ? Right : Left, hop: 0.4f);
    }

    protected override void Draw(Frame frame)
    {
        Pose pose = coin.GetBetween(frame.Blend);
        frame.UseCamera(camera);
        frame.Draw(new MeshInstance(box!, color!)
        {
            Position = pose.Position,
            Rotation = pose.Rotation,
            Scale = new Vector3(pose.Scale),
        });
    }

    protected override void ReportState(GameState state)
    {
        state.Add("place", coin.Value.Position);
        state.Add("isAtGoal", coin.IsAtGoal);
    }
}
