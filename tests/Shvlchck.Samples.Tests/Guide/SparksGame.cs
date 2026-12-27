// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A hammer hits an anvil once each second. Sparks fly, the view shakes, and smoke rises all the time.</summary>
internal sealed class SparksGame : Game
{
    private const double SecondsBetweenBlows = 1.0;

    private static readonly Vector3 Anvil = Vector3.Zero;

    // Little pictures of one kind that begin together. In a real game, this is in a data file.
    private static readonly ParticleBurst Sparks = new()
    {
        Color = new Color(1f, 0.9f, 0.6f),
        EndColor = new Color(1f, 0.4f, 0.1f),
        Count = 30,
        Size = 0.12f,
        Seconds = 0.6f,
        Spread = 0.1f,
        Speed = 4f,
        UpwardSpeed = 5f,
        Gravity = 15f,
        Fade = ParticleFade.Late,
    };

    // A stream goes on, with so many each second.
    private static readonly ParticleStream Smoke = new()
    {
        Color = new Color(0.6f, 0.6f, 0.65f, 0.5f),
        PerSecond = 8f,
        Size = 0.2f,
        EndSize = 0.6f,
        Seconds = 1.5f,
        Spread = 0.2f,
        Speed = 0.2f,
        UpwardSpeed = 1.5f,
        Gravity = 0f,
        Fade = ParticleFade.Even,
    };

    private readonly Camera camera = new() { ViewHeight = 10f };

    // There are never more than 500 at once. When it is full, new ones are left out.
    private readonly ParticleMaker maker = new(new ParticleCloud(mostAtOnce: 500, ParticleView.Flat));
    private readonly ViewShake shake = new();

    private SpriteSheet? white;
    private double secondsUntilBlow = SecondsBetweenBlows;

    /// <summary>True for a player who does not want the view to shake.</summary>
    public bool IsCalm { get; set; }

    public ParticleCloud Cloud => maker.Cloud;

    public bool IsShaking => shake.IsShaking;

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(whitePixel), pixelsPerUnit: 1f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        float seconds = time.StepSeconds;
        maker.Cloud.Step(seconds);
        shake.Step(seconds);
        maker.AddStream(Smoke, Anvil, seconds);
        secondsUntilBlow -= seconds;

        if (secondsUntilBlow <= 0.0)
        {
            secondsUntilBlow += SecondsBetweenBlows;
            maker.AddBurst(Sparks, Anvil);

            if (!IsCalm)
            {
                shake.Begin(strength: 0.2f, seconds: 0.4f);
            }
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.ShakeView(shake.GetOffset(frame.Blend));
        frame.Draw(new Sprite(white!) { Size = new Vector2(2f, 0.6f), Position = Anvil - Vector3.UnitY, Tint = new Color(0.3f, 0.3f, 0.35f) });
        maker.Cloud.Draw(frame, white!, frame.Blend, layer: 1);
    }
}
