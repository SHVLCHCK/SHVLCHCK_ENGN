// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A dark forge with a glowing bar of iron, hot air above it and pillars far behind.</summary>
internal sealed class ForgeGame : Game
{
    private const int StepsPerSecond = 60;

    private readonly Camera camera = new()
    {
        View = CameraView.Perspective,
        Target = new Vector3(0f, 1f, 0f),
        ViewHeight = 5f,
    };

    private readonly Light light = new() { Strength = 0.15f, AmbientStrength = 0.05f };

    // The eyes get used to the dark, but a forge should never look more than twice as bright as it is.
    private readonly BrightLight brightLight = new()
    {
        GlareStrength = 0.15f,
        Eyes = new EyeAdaptation(StepsPerSecond) { MostBrighter = 2f },
    };

    private readonly BackgroundBlur blur = new() { Strength = 0.5f };

    private Mesh? box;
    private Texture? iron;
    private Texture? stone;
    private float seconds;

    /// <summary>Gets where the middle of the iron is.</summary>
    public static Vector3 IronPlace { get; } = new(0f, 0.5f, 0f);

    /// <summary>Gets how far away the blur begins.</summary>
    public float SharpUntil => blur.SharpUntil;

    protected override void Load(GameDevices devices)
    {
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        iron = CreateColor(devices.Graphics, new Color(1f, 0.35f, 0.1f));
        stone = CreateColor(devices.Graphics, new Color(0.5f, 0.5f, 0.55f));
    }

    protected override void Update(StepTime time, InputState input)
    {
        seconds += time.StepSeconds;
        brightLight.Eyes!.Step();
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseLight(light);
        frame.UseBrightLight(brightLight);

        // Everything up to a little behind the iron stays sharp.
        blur.SharpUntil = camera.GetDistance(IronPlace, frame.ScreenSize) + 1f;
        frame.UseBackgroundBlur(blur);

        // With 1, the iron would have the color of its texture. With 5, it glows.
        frame.Draw(new MeshInstance(box!, iron!) { Position = IronPlace, Scale = new Vector3(2f, 0.3f, 0.3f), OwnLight = 5f });

        for (int number = -3; number <= 3; number++)
        {
            frame.Draw(new MeshInstance(box!, stone!) { Position = new Vector3(number * 2f, 1f, -8f), Scale = new Vector3(0.6f, 5f, 0.6f) });
        }

        // The air above the iron bends what is behind it.
        frame.Draw(new Bend(BendShape.Heat, new Vector2(2.4f, 2f))
        {
            Position = IronPlace + new Vector3(0f, 1.1f, 0f),
            Strength = 0.08f,
            Seconds = seconds,
        });
    }

    private static Texture CreateColor(GraphicsDevice graphics, Color color)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, color);
        return graphics.CreateTexture(pixel);
    }
}
