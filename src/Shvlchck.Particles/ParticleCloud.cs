// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Particles;

/// <summary>Moves and draws many little pictures, such as dust, earth and sparks.</summary>
/// <remarks>
/// It has a fixed number of places and makes no garbage. It uses no random numbers, so it is the same for the same particles. Fill it with
/// a <see cref="ParticleMaker"/> from descriptions in a data file, or add each particle by itself. It is only for the eye: nothing in the
/// rules of a game may depend on it.
/// </remarks>
public sealed class ParticleCloud
{
    private readonly Particle[] particles;

    /// <summary>What burst in the last step, for a <see cref="ParticleMaker"/>. It is null until something can burst.</summary>
    private Particle[]? bursting;
    private int burstingCount;
    private Vector3 wind;
    private Wind? windOverLand;

    /// <summary>Makes an empty cloud.</summary>
    /// <param name="mostAtOnce">The most particles at once. When there are that many, no new ones appear.</param>
    /// <param name="view">From where they are seen.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the number is below 0.
    /// </exception>
    public ParticleCloud(int mostAtOnce, ParticleView view)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(mostAtOnce);
        particles = new Particle[mostAtOnce];
        View = view;
    }

    /// <summary>Gets from where the particles are seen.</summary>
    public ParticleView View { get; }

    /// <summary>Gets how many there are now.</summary>
    public int Count { get; private set; }

    /// <summary>Gets whether there is no place for another one.</summary>
    public bool IsFull => Count == particles.Length;

    /// <summary>Gets all that there are now. The oldest are first.</summary>
    public ReadOnlySpan<Particle> Particles => particles.AsSpan(0, Count);

    /// <summary>What burst in the last step, where it was then.</summary>
    internal ReadOnlySpan<Particle> Bursting => bursting.AsSpan(0, burstingCount);

    /// <summary>Lets a wind blow from now on. It takes only those with a <see cref="ParticleHabits.WindShare"/>.</summary>
    /// <param name="direction">Where it blows to. Its length makes no difference.</param>
    /// <param name="strength">How fast it blows, in units each second. 0 ends it.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the direction points nowhere, or the strength is below 0.
    /// </exception>
    public void UseWind(Vector3 direction, float strength)
    {
        NumberCheck.ThrowIfNotDirection(direction, nameof(direction));
        NumberCheck.ThrowIfBelowZero(strength, nameof(strength));
        wind = Vector3.Normalize(direction) * strength;
        windOverLand = null;
    }

    /// <summary>
    /// Lets the wind of the world blow from now on, with its gusts. Each particle gets the wind of its own place. It takes only those with a
    /// <see cref="ParticleHabits.WindShare"/>.
    /// </summary>
    /// <param name="newWind">The wind. The game calls its <see cref="Wind.Step"/>, once in each step and before the cloud's.</param>
    public void UseWind(Wind newWind)
    {
        ArgumentNullException.ThrowIfNull(newWind);
        windOverLand = newWind;
    }

    /// <summary>Gives the place for a particle in <see cref="ParticleView.FromAbove"/>.</summary>
    /// <param name="ground">The place on the ground, in the units of the world, with Y pointing up the picture.</param>
    /// <param name="height">How high above the ground it is.</param>
    /// <returns>The place.</returns>
    public static Vector3 GetPlace(Vector2 ground, float height = 0f)
    {
        return new Vector3(ground.X, height, ground.Y);
    }

    /// <summary>Gives the place on the ground below a place in <see cref="ParticleView.FromAbove"/>.</summary>
    /// <remarks>It decides what a particle is in front of.</remarks>
    /// <param name="place">The place, such as <see cref="Particle.Position"/>.</param>
    /// <returns>The place on the ground, with Y pointing up the picture.</returns>
    public static Vector2 GetGround(Vector3 place)
    {
        return new Vector2(place.X, place.Z);
    }

    /// <summary>Lets a particle fly. A full cloud does not take it.</summary>
    /// <param name="particle">The particle. Its numbers are checked also when the cloud is full.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of its numbers is not possible.
    /// </exception>
    public void Add(in Particle particle)
    {
        particle.ThrowIfWrong();

        if (particle.Habits.Burst is not null)
        {
            bursting ??= new Particle[particles.Length];
        }

        if (!IsFull)
        {
            particles[Count] = particle with { PreviousPosition = particle.Position };
            Count++;
        }
    }

    /// <summary>Removes all at once, for example because the player is suddenly somewhere else.</summary>
    public void Clear()
    {
        Count = 0;
        burstingCount = 0;
    }

    /// <summary>Moves all of them on, and removes those whose time is over. Call it once in every step in which the game goes on.</summary>
    /// <remarks>When some of them burst, call <see cref="ParticleMaker.Step"/> instead.</remarks>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the length is below 0 or not an ordinary number.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        int kept = 0;
        burstingCount = 0;

        for (int index = 0; index < Count; index++)
        {
            ref readonly Particle particle = ref particles[index];

            if (particle.Habits.Burst is not null && particle.BurstsWithin(stepSeconds))
            {
                bursting![burstingCount] = particle;
                burstingCount++;
            }

            if (particle.Age + stepSeconds < particle.Seconds)
            {
                particles[kept] = particle.Move(stepSeconds, FindWind(particle));
                kept++;
            }
        }

        Count = kept;
    }

    /// <summary>Finds the wind for a particle. Most do not follow it, so nobody has to work it out for them.</summary>
    private Vector3 FindWind(in Particle particle)
    {
        return windOverLand is null || particle.Habits.WindShare == 0f ? wind : windOverLand.FindVelocity(particle.Position);
    }

    /// <summary>Draws all of them on one layer.</summary>
    /// <param name="frame">The picture. It already uses the camera.</param>
    /// <param name="sheet">The picture file, such as one white pixel.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps, or 1 while everything stands still.</param>
    /// <param name="layer">The layer.</param>
    public void Draw(Frame frame, SpriteSheet sheet, float blend, int layer = 0)
    {
        ArgumentNullException.ThrowIfNull(frame);

        for (int index = 0; index < Count; index++)
        {
            frame.Draw(CreateSprite(index, sheet, blend) with { Layer = layer });
        }
    }

    /// <summary>
    /// Gives the sprite of one particle, for a game that draws each by itself, such as between the people that stand in front of it and
    /// behind it.
    /// </summary>
    /// <param name="index">Which one of <see cref="Particles"/>.</param>
    /// <param name="sheet">The picture file.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps, or 1 while everything stands still.</param>
    /// <returns>The sprite.</returns>
    public Sprite CreateSprite(int index, SpriteSheet sheet, float blend)
    {
        ref readonly Particle particle = ref Particles[index];
        float share = particle.Share;
        float opacity = particle.GetOpacity();
        Color color = particle.EndColor is Color endColor ? Color.Blend(particle.Color, endColor, share) : particle.Color;
        float size = particle.EndSize is float endSize ? float.Lerp(particle.Size, endSize, share) : particle.Size;
        Vector3 place = Vector3.Lerp(particle.PreviousPosition, particle.Position, blend);

        return new Sprite(sheet)
        {
            Region = particle.Region,
            Position = View == ParticleView.FromAbove ? new Vector3(place.X, place.Z + place.Y, 0f) : place,
            Size = new Vector2(size),
            Rotation = particle.Turn + (particle.TurnSpeed * particle.Age),
            Facing = View == ParticleView.Space ? SpriteFacing.Camera : SpriteFacing.Front,
            Tint = color with { Alpha = color.Alpha * opacity },
            Glow = particle.Glow with { Halo = particle.Glow.Halo * opacity },
        };
    }
}
