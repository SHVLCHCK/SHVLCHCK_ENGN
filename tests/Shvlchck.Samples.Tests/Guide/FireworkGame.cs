// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Rockets burst into stars above a fire at night, and a comet with a tail circles around it.</summary>
internal sealed class FireworkGame : Game
{
    private const double SecondsBetweenRockets = 2.0;
    private const int TailLength = 20;

    private static readonly ParticleBurst Stars = new()
    {
        Color = new Color(1f, 0.9f, 0.5f),
        EndColor = new Color(1f, 0.3f, 0.2f),
        Count = 40,
        Size = 0.12f,
        Seconds = 1f,
        Spread = 0f,
        Speed = 3f,
        UpwardSpeed = 0f,
        Gravity = 2f,
        Fade = ParticleFade.Late,
    };

    private static readonly ParticleBurst Rocket = new()
    {
        Color = Color.White,
        Count = 1,
        Size = 0.15f,
        Seconds = 0.8f,
        Spread = 0f,
        Speed = 0f,
        UpwardSpeed = 6f,
        Gravity = 4f,
        Fade = ParticleFade.None,
    };

    // A rocket flies like every particle. When its time is over, it bursts into the stars.
    private static readonly ParticleHabits BurstsAtTheTop = new() { Burst = Stars, WindShare = 0.5f };

    private readonly Camera camera = new() { ViewHeight = 10f };
    private readonly ParticleMaker maker = new(new ParticleCloud(mostAtOnce: 500, ParticleView.Flat));
    private readonly List<Vector3> tail = [];
    private SpriteSheet? white;
    private double seconds;
    private double secondsUntilRocket = 0.1;

    public ParticleCloud Cloud => maker.Cloud;

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(whitePixel), pixelsPerUnit: 1f);
        maker.Cloud.UseWind(Vector3.UnitX, strength: 1f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        // The maker steps its cloud, and lets things burst.
        maker.Step(time.StepSeconds);
        secondsUntilRocket -= time.StepSeconds;

        if (secondsUntilRocket <= 0.0)
        {
            secondsUntilRocket += SecondsBetweenRockets;
            maker.Add(Rocket, new Vector3(0f, -3f, 0f), habits: BurstsAtTheTop);
        }

        seconds += time.StepSeconds;
        (double sine, double cosine) = Math.SinCos(seconds * 2.0);
        tail.Insert(0, new Vector3((float)cosine * 6f, (float)sine * 3f, 0f));

        if (tail.Count > TailLength)
        {
            tail.RemoveAt(TailLength);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.Clear(new Color(0.02f, 0.03f, 0.08f));
        DrawFire(frame);
        DrawTail(frame);
        maker.Cloud.Draw(frame, white!, frame.Blend, layer: 1);
    }

    private void DrawFire(Frame frame)
    {
        // A real fire has many small clouds that rise and cool down. The part "puffs" of an effect does that.
        frame.Draw(new Painting(PaintingPattern.Cloud, new Vector2(1.5f, 2f))
        {
            Position = new Vector3(0f, -3.5f, 0f),
            Facing = SpriteFacing.Front,
            Color = new Color(0.2f, 0.18f, 0.18f),
            GlowColor = new Color(1f, 0.35f, 0.05f),
            HotColor = new Color(1f, 0.85f, 0.45f),
            Heat = 0.8f,
            Seconds = (float)seconds,
        });
    }

    private void DrawTail(Frame frame)
    {
        // A place in memory that is used once and makes no garbage. The first point is the front.
        Span<RibbonPoint> points = stackalloc RibbonPoint[TailLength];

        for (int index = 0; index < tail.Count; index++)
        {
            float rest = 1f - ((float)index / TailLength);
            points[index] = new RibbonPoint(tail[index], Width: 0.4f * rest, new Color(0.3f, 0.6f, 1f, rest));
        }

        frame.Draw(new Ribbon(), points[..tail.Count]);
    }
}
