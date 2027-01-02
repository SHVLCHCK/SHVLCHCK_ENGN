// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Particles;

/// <summary>Fills a cloud with what a data file describes.</summary>
/// <remarks>It has random numbers of its own, so that those of the game are the same with and without particles.</remarks>
public sealed class ParticleMaker
{
    /// <summary>A circle on a ground that is seen at a slant looks half as high as it is wide.</summary>
    private const float DepthFromAbove = 0.5f;

    private readonly RandomNumbers random;

    /// <summary>Gets ready to fill a cloud.</summary>
    /// <param name="cloud">The cloud.</param>
    /// <param name="seed">What the random numbers follow from. The same calls give the same particles.</param>
    public ParticleMaker(ParticleCloud cloud, int seed = 1)
    {
        ArgumentNullException.ThrowIfNull(cloud);
        Cloud = cloud;
        random = new RandomNumbers(seed);
    }

    /// <summary>Gets the cloud that it fills.</summary>
    public ParticleCloud Cloud { get; }

    /// <summary>
    /// Moves the cloud on, and lets those burst whose moment came. Call it instead of <see cref="ParticleCloud.Step"/>, once in every step in
    /// which the game goes on.
    /// </summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        Cloud.Step(stepSeconds);

        foreach (ref readonly Particle particle in Cloud.Bursting)
        {
            AddBurst(particle.Habits.Burst!, particle.Position);
        }
    }

    /// <summary>Lets a whole burst begin.</summary>
    /// <param name="burst">What it looks like.</param>
    /// <param name="place">Where it begins. In <see cref="ParticleView.FromAbove"/>, <see cref="ParticleCloud.GetPlace"/> makes it.</param>
    /// <param name="push">A speed that all of them get in addition, such as to throw them somewhere.</param>
    /// <param name="habits">What else they do, such as bounce.</param>
    public void AddBurst(ParticleBurst burst, Vector3 place, Vector3 push = default, ParticleHabits habits = default)
    {
        ArgumentNullException.ThrowIfNull(burst);

        for (int number = 0; number < burst.Count && !Cloud.IsFull; number++)
        {
            Add(burst, place, push, habits);
        }
    }

    /// <summary>Lets a stream go on for one step. Call it in every step in which it flows.</summary>
    /// <param name="stream">What it looks like.</param>
    /// <param name="place">Where it begins now.</param>
    /// <param name="seconds">The length of the step.</param>
    /// <param name="share">How much of the stream there is, from 0 for none to 1. More than 1 makes it denser.</param>
    /// <param name="push">A speed that all of them get in addition.</param>
    /// <param name="habits">What else they do, such as follow the wind.</param>
    public void AddStream(
        ParticleStream stream, Vector3 place, float seconds, float share = 1f, Vector3 push = default, ParticleHabits habits = default)
    {
        for (int left = CountNew(stream, seconds, share); left > 0 && !Cloud.IsFull; left--)
        {
            Add(stream, place, push, habits);
        }
    }

    /// <summary>
    /// Decides how many particles of a stream begin in one step, for a game that gives each a place of its own with
    /// <see cref="Add"/>. Over time there are as many as the stream says.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="seconds">The length of the step.</param>
    /// <param name="share">How much of the stream there is: 0 for none, 1 for all of it, and more for more than it says.</param>
    /// <returns>How many begin.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time or the share is below 0 or not a number.</exception>
    public int CountNew(ParticleStream stream, float seconds, float share = 1f)
    {
        ArgumentNullException.ThrowIfNull(stream);
        NumberCheck.ThrowIfBelowZero(seconds, nameof(seconds));
        NumberCheck.ThrowIfBelowZero(share, nameof(share));
        float wanted = stream.PerSecond * share * seconds;
        int whole = (int)wanted;

        // The rest is the chance for one more, so nothing has to be remembered until the next step.
        return random.NextFloat() < wanted - whole ? whole + 1 : whole;
    }

    /// <summary>Lets a single particle begin.</summary>
    /// <param name="look">What it looks like.</param>
    /// <param name="place">Where it begins.</param>
    /// <param name="push">A speed that it gets in addition.</param>
    /// <param name="habits">What else it does, such as burst.</param>
    public void Add(ParticleLook look, Vector3 place, Vector3 push = default, ParticleHabits habits = default)
    {
        ArgumentNullException.ThrowIfNull(look);
        float leastShare = look.LeastShare ?? ParticleLook.UsualLeastShare;
        Vector3 start = place + (FindDirection() * (look.Spread * random.NextFloat()));
        Vector3 velocity = FindDirection() * (look.Speed * random.NextFloat(leastShare, 1f));
        velocity.Y = look.UpwardSpeed * random.NextFloat(leastShare, 1f);

        Cloud.Add(new Particle(look.Seconds * random.NextFloat(leastShare, 1f))
        {
            Position = start,
            Velocity = velocity + push,
            Drift = new Vector3(0f, look.Rising ?? 0f, 0f),
            Gravity = look.Gravity,
            Slowing = look.Slowing ?? 0f,
            Bend = FindAngle(look.BendDegrees),
            Ground = Cloud.View == ParticleView.FromAbove ? 0f : null,
            Habits = habits,
            Size = look.Size,
            EndSize = look.EndSize,
            Color = look.OtherColor is Color other && random.NextBool() ? other : look.Color,
            EndColor = look.EndColor,
            Fade = look.Fade ?? ParticleFade.None,
            AppearShare = look.AppearShare ?? 0f,
            Glow = new(look.Shine ?? 0f, look.Halo ?? 0f),
            Turn = look.TurnDegrees is null ? 0f : random.NextFloat(0f, MathF.Tau),
            TurnSpeed = FindAngle(look.TurnDegrees),
            Region = look.Part?.Pixels,
        });
    }

    /// <summary>Gives any direction along the ground, as it looks in the view of the cloud.</summary>
    private Vector3 FindDirection()
    {
        (float sine, float cosine) = MathF.SinCos(random.NextFloat(0f, MathF.Tau));

        return Cloud.View switch
        {
            ParticleView.Flat => new Vector3(cosine, 0f, 0f),
            ParticleView.FromAbove => new Vector3(cosine, 0f, sine * DepthFromAbove),
            _ => new Vector3(cosine, 0f, sine),
        };
    }

    /// <summary>Gives an angle to one side or the other, in radians.</summary>
    private float FindAngle(float? mostDegrees)
    {
        return mostDegrees is float degrees ? float.DegreesToRadians(random.NextFloat(-degrees, degrees)) : 0f;
    }
}
