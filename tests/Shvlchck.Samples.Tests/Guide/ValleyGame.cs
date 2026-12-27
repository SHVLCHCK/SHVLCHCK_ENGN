// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A row of towers that goes into the distance, under a sky and in a haze.</summary>
internal sealed class ValleyGame : Game
{
    private const int TowerCount = 12;
    private const float TowerGap = 15f;

    private readonly Camera camera = new()
    {
        View = CameraView.Perspective,
        ViewHeight = 12f,
        Target = new Vector3(0f, 4f, 0f),
    };

    private readonly Sky sky = new()
    {
        TopColor = new Color(0.3f, 0.55f, 0.85f),
        HorizonColor = new Color(0.8f, 0.88f, 0.92f),
        GroundColor = new Color(0.55f, 0.65f, 0.5f),
    };

    // 40 units behind the first 10, half of every color is gone.
    private readonly Haze haze = new() { StartDistance = 10f, HalfDistance = 40f };

    private Texture? white;
    private Mesh? tower;

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        tower = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(2f, 8f, 2f)));
    }

    protected override void Update(StepTime time, InputState input)
    {
        // Nothing moves here.
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseSky(sky);
        frame.UseHaze(haze);

        for (int number = 0; number < TowerCount; number++)
        {
            Vector3 place = new(number % 2 == 0 ? -4f : 4f, 4f, -number * TowerGap);
            frame.Draw(new MeshInstance(tower!, white!) { Position = place, Tint = new Color(0.6f, 0.25f, 0.2f) });
        }
    }
}
