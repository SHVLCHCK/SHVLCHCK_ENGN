// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A field at night with a lantern. After three seconds, the morning comes slowly.</summary>
internal sealed class NightGame : Game
{
    private const double MorningBegins = 3.0;
    private const double MorningTakes = 4.0;

    private static readonly Color Night = new(0.25f, 0.35f, 0.65f);

    private readonly Camera camera = new() { ViewHeight = 10f };

    // Everything above layer 5 keeps its colors, such as hearts above people.
    private readonly WorldEffects effects = new() { LightColor = Night, DarkCorners = 0.3f, LastLayer = 5 };

    // A quarter of the light comes and goes, up to 3 times in one second.
    private readonly LampFlicker flame = new(amount: 0.25f, changesPerSecond: 3f);

    private SpriteSheet? white;
    private double seconds;

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(whitePixel), pixelsPerUnit: 1f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        seconds += time.StepSeconds;
        float morning = (float)Math.Clamp((seconds - MorningBegins) / MorningTakes, 0.0, 1.0);
        effects.LightColor = Color.Blend(Night, Color.White, morning);
        effects.Mood = ColorMood.Blend(ColorMood.None, new ColorMood(new Color(1f, 0.95f, 0.85f), Colorfulness: 1.1f), morning);
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseEffects(effects);

        // The night makes the grass dark, except around the lantern.
        frame.Draw(new Sprite(white!) { Size = new Vector2(30f, 20f), Tint = new Color(0.4f, 0.6f, 0.3f) });

        // The lantern shines by itself with a halo, and its lamp lights what is around it.
        Color yellow = new(1f, 0.85f, 0.45f);
        frame.Draw(new Sprite(white!) { Size = new Vector2(0.4f, 0.6f), Layer = 1, Tint = yellow, Glow = new Glow(1f, Halo: 1f) });
        frame.Draw(new Lamp(Reach: 4f)
        {
            Color = yellow,
            Strength = 0.9f * flame.GetBrightness(seconds, lampNumber: 1),
        });

        // A mark on the ground is as bright as by day, but has no halo.
        frame.Draw(new Sprite(white!)
        {
            Position = new Vector3(-6f, 0f, 0f),
            Layer = 1,
            Tint = new Color(0.3f, 0.5f, 0.9f),
            Glow = new Glow(1f),
        });
    }
}
