// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Stones on a field, over which a day goes by in a minute. It goes faster while a button is held, there is fog in the morning, and a lantern is lit at night.</summary>
internal sealed class DayGame(GameStart start) : Game
{
    private const int StoneCount = 8;
    private const float TimesFaster = 10f;

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly BrightLight brightLight = new();
    private readonly Lamp lantern = new(Reach: 6f) { Position = new Vector3(0f, 1.5f, 1f), Color = new Color(1f, 0.8f, 0.5f), Strength = 3f };
    private readonly GroundFog morningFog = new() { Top = 0.2f, FadeHeight = 0.8f, HalfDistance = 8f };

    private Texture? white;
    private Mesh? box;
    private EffectSky? sky;

    public float Hours => sky!.Day!.Hours;

    public bool IsNight => sky!.Day!.SunHeightDegrees < 0f;

    public float FogStrength => morningFog.Strength;

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(Vector3.One));

        sky = EffectSky.Read(start.Data, "effects/whole-day.json");
        camera.LookFrom(new Vector3(0f, 1.8f, 9f), new Vector3(0f, 2.6f, 0f));
    }

    protected override void Update(StepTime time, InputState input)
    {
        sky!.Step(time.StepSeconds * (input.IsDown("wait") ? TimesFaster : 1f));

        // The fog is thickest at 7 in the morning, and gone two hours before and after.
        morningFog.Strength = Math.Clamp(1f - (MathF.Abs(Hours - 7f) / 2f), 0f, 1f);
        morningFog.Offset += new Vector2(0.3f, 0.1f) * time.StepSeconds;
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseBrightLight(brightLight);

        // This gives the frame the sky, the light with its shadows, and the haze.
        sky!.Use(frame);
        frame.UseGroundFog(morningFog);

        if (IsNight)
        {
            frame.Draw(lantern);
        }

        frame.Draw(new MeshInstance(box!, white!) { Position = new Vector3(0f, -0.5f, 0f), Scale = new Vector3(200f, 1f, 200f), Tint = new Color(0.3f, 0.45f, 0.2f) });

        for (int number = 0; number < StoneCount; number++)
        {
            Vector3 place = new((number - (StoneCount / 2)) * 1.8f, 0.75f, -number % 3);
            frame.Draw(new MeshInstance(box!, white!) { Position = place, Scale = new Vector3(0.7f, 1.5f, 0.5f), Tint = new Color(0.5f, 0.5f, 0.52f) });
        }
    }
}
