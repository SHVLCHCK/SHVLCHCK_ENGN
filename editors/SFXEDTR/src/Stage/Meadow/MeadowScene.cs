// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A meadow while somebody looks at it: its wind, its grass, and the ball that they can roll.</summary>
internal sealed class MeadowScene
{
    private readonly Backdrops backdrops;
    private readonly SpaceMeadowEntry entry;
    private readonly MeadowPlace place;
    private readonly MeadowBall ball;
    private readonly MeadowSky sky = new();
    private readonly GrassPush[] pushes = new GrassPush[Grass.MostPushes];
    private GrassLook grass = new();
    private Haze? dust;

    public MeadowScene(Backdrops backdrops, SpaceMeadowEntry entry)
    {
        this.backdrops = backdrops;
        this.entry = entry;
        place = backdrops.GetMeadow(entry);
        ball = new MeadowBall(place.Land, new Vector2(entry.BallX, entry.BallZ), entry.BallWidth / 2f);
    }

    /// <summary>The wind that blows here. It stays the same while somebody drags a slider, so that no gust jumps.</summary>
    public Wind Wind { get; private set; } = new();

    public GrassLook GrassLook => grass;

    /// <summary>What hides far things, or null while the air is clear.</summary>
    public Haze? Dust => dust;

    public MeadowBall Ball => ball;

    /// <summary>The sky with its light and haze.</summary>
    public MeadowSky Sky => sky;

    /// <summary>Uses an effect. What it does not say, the place has from two effects of the library.</summary>
    /// <param name="shown">The effect with its controls used.</param>
    public void SetUp(EffectFile shown)
    {
        EffectWind? newWind = shown.Wind is not null ? new EffectWind(shown) : backdrops.ReadWind(entry.UsualWind);
        EffectGrass? newGrass = shown.Grass is not null ? new EffectGrass(shown) : backdrops.ReadGrass(entry.UsualGrass);
        grass = newGrass?.Look ?? new GrassLook();
        dust = newWind?.Haze;

        if (newWind is not null)
        {
            Wind.Speed = newWind.Wind.Speed;
            Wind.Degrees = newWind.Wind.Degrees;
            Wind.Gusts = newWind.Wind.Gusts;
            Wind.GustSize = newWind.Wind.GustSize;
        }
    }

    /// <summary>Puts the ball and the gusts back to how they began.</summary>
    public void Restart()
    {
        Wind = new Wind { Speed = Wind.Speed, Degrees = Wind.Degrees, Gusts = Wind.Gusts, GustSize = Wind.GustSize };
        ball.Restart();
    }

    public void Step(float seconds)
    {
        Wind.Step(seconds);
        ball.Step(seconds);
    }

    /// <summary>Uses the light and the sky of the place, with the weather that belongs to its wind.</summary>
    public void UseSky(Frame frame, Light light, SkyEntry usual, bool hasWeather)
    {
        sky.Use(frame, light, usual, Wind, dust, hasWeather);
    }

    /// <summary>Draws the ground and everything that stands there.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="whirl">Where an effect stands that blows the grass aside, or null.</param>
    public void Draw(Frame frame, Vector3? whirl)
    {
        const float WhirlRadius = 0.9f;
        const float WhirlStrength = 0.7f;
        int count = ball.FindPushes(pushes, frame.Blend);

        if (whirl is Vector3 middle)
        {
            pushes[count++] = new GrassPush(middle, WhirlRadius) { Strength = WhirlStrength };
        }

        place.Draw(frame, grass, Wind, pushes.AsSpan(0, count));
        ball.Draw(frame, place);
    }

    /// <summary>Whether a spot of the view is on the ball.</summary>
    public bool IsOnBall(Camera camera, Vector2 spot, ScreenSize view)
    {
        const float EasyToHit = 1.4f;
        const float LeastPixels = 14f;
        Vector3 middle = ball.Position;

        if (camera.WorldToScreen(middle, view) is not Vector2 shown || camera.WorldToScreen(middle + new Vector3(0f, ball.Radius, 0f), view) is not Vector2 top)
        {
            return false;
        }

        return Vector2.Distance(spot, shown) <= MathF.Max(Vector2.Distance(shown, top) * EasyToHit, LeastPixels);
    }

    /// <summary>Pulls the ball to where the mouse is on the ground. Above the horizon, the ball stays where it was pulled to.</summary>
    public void PullBall(Camera camera, Vector2 spot, ScreenSize view)
    {
        const int Searches = 6;
        float height = ball.Position.Y;

        for (int search = 0; search < Searches; search++)
        {
            if (camera.ScreenToGround(spot, view, height) is not Vector3 found)
            {
                return;
            }

            Vector2 target = new(found.X, found.Z);
            float distance = target.Length();
            ball.Target = distance > MeadowBall.Farthest ? target * (MeadowBall.Farthest / distance) : target;
            height = place.Land.FindHeight(ball.Target.Value) + ball.Radius;
        }
    }
}
