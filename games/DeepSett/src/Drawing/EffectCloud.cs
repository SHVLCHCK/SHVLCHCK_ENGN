// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.DeepSett.Drawing;

/// <summary>Moves and draws the little squares of all bursts. Each has a place on the ground and a height above it.</summary>
/// <param name="mostAtOnce">The most squares at once.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
/// <param name="pixelsPerTile">How many pixels of the art are one tile.</param>
internal sealed class EffectCloud(int mostAtOnce, int stepsPerSecond, int pixelsPerTile)
{
    private const int Seed = 1;

    /// <summary>The slowest and shortest ones have this part of the full values, so that a burst is a cloud and not a ring.</summary>
    private const float LeastShare = 0.4f;

    private readonly Particle[] particles = new Particle[mostAtOnce];
    private readonly float stepSeconds = 1f / stepsPerSecond;

    /// <summary>Its own, because the numbers of the game must stay the same with and without effects.</summary>
    private readonly RandomNumbers random = new(Seed);

    /// <summary>Gets how many squares there are now.</summary>
    public int Count { get; private set; }

    /// <summary>Starts a burst.</summary>
    /// <param name="burst">What it looks like.</param>
    /// <param name="ground">Where it begins on the ground, in tiles.</param>
    public void Add(Burst burst, Vector2 ground)
    {
        for (int number = 0; number < burst.Count && Count < particles.Length; number++)
        {
            Vector2 start = ground + new Vector2(random.NextFloat(-burst.Spread, burst.Spread), 0f);
            float direction = random.NextFloat(0f, MathF.Tau);
            float speed = burst.Speed * random.NextFloat(LeastShare, 1f);

            // The view is slanted, so a circle on the ground looks half as deep as it is wide.
            Vector2 velocity = new(MathF.Cos(direction) * speed, MathF.Sin(direction) * speed * 0.5f);
            float upward = burst.UpwardSpeed * random.NextFloat(LeastShare, 1f);
            Color color = number % 2 == 1 ? burst.OtherColor ?? burst.Color : burst.Color;
            float seconds = burst.Seconds * random.NextFloat(LeastShare, 1f);
            particles[Count] = new Particle(burst, color, seconds, start, start, velocity, Height: 0f, PreviousHeight: 0f, upward, Age: 0f);
            Count++;
        }
    }

    /// <summary>Moves everything on for one step.</summary>
    public void Step()
    {
        int kept = 0;

        for (int index = 0; index < Count; index++)
        {
            Particle particle = particles[index];
            float age = particle.Age + stepSeconds;

            if (age >= particle.Seconds)
            {
                continue;
            }

            float upward = particle.Upward - (particle.Burst.Gravity * stepSeconds);
            float height = MathF.Max(0f, particle.Height + (upward * stepSeconds));
            particles[kept] = particle with
            {
                PreviousPlace = particle.Place,
                Place = particle.Place + (height > 0f ? particle.Velocity * stepSeconds : Vector2.Zero),
                PreviousHeight = particle.Height,
                Height = height,
                Upward = upward,
                Age = age,
            };
            kept++;
        }

        Count = kept;
    }

    /// <summary>Gives where a square is on the ground, which decides what it is in front of.</summary>
    public Vector2 GetGround(int index)
    {
        return particles[index].Place;
    }

    /// <param name="frame">The picture to draw on. It already uses the camera.</param>
    /// <param name="index">Which square.</param>
    /// <param name="plainSquare">One white pixel, which becomes the square.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, int index, SpriteSheet plainSquare, float blend)
    {
        Particle particle = particles[index];
        Vector2 ground = Vector2.Lerp(particle.PreviousPlace, particle.Place, blend);
        float height = float.Lerp(particle.PreviousHeight, particle.Height, blend);
        frame.Draw(new Sprite(plainSquare)
        {
            Position = new Vector3(ground.X, ground.Y + height, 0f),
            Size = new Vector2((float)particle.Burst.Pixels / pixelsPerTile),
            Tint = particle.Color,
            Layer = DrawLayer.Standing,
        });
    }

    private readonly record struct Particle(
        Burst Burst,
        Color Color,
        float Seconds,
        Vector2 Place,
        Vector2 PreviousPlace,
        Vector2 Velocity,
        float Height,
        float PreviousHeight,
        float Upward,
        float Age);
}
