// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A ball that somebody can roll over the meadow with the mouse. It parts the grass, and <see cref="MarksScene"/> lets it lie down behind it.</summary>
internal sealed class MeadowBall
{
    /// <summary>How far it can roll from the middle, so that nobody loses it.</summary>
    public const float Farthest = 11f;

    private const float FallSpeed = 9.8f;

    /// <summary>Which part of its speed the grass takes away each second.</summary>
    private const float Slowing = 0.7f;

    /// <summary>How strongly the mouse pulls it, and what keeps it from swinging around the mouse.</summary>
    private const float Pull = 34f;
    private const float PullSlowing = 9f;
    private const float MostSpeed = 14f;

    private readonly MeadowLand land;
    private readonly Vector2 start;
    private readonly float radius;
    private Vector2 place;
    private Vector2 previousPlace;
    private Vector2 velocity;
    private Quaternion rotation;
    private Quaternion previousRotation;

    public MeadowBall(MeadowLand land, Vector2 start, float radius)
    {
        this.land = land;
        this.start = start;
        this.radius = radius;
        Restart();
    }

    /// <summary>Where the mouse pulls it to, as an X and Z, or null while nobody holds it.</summary>
    public Vector2? Target { get; set; }

    /// <summary>Where its middle is.</summary>
    public Vector3 Position => FindPosition(place);

    /// <summary>Where it touches the ground, as an X and Z.</summary>
    public Vector2 Place => place;

    /// <summary>The same before the last step.</summary>
    public Vector2 PreviousPlace => previousPlace;

    public bool HasMoved => place != previousPlace;

    public float Radius => radius;

    public Vector2 Velocity => velocity;

    /// <summary>Puts it back.</summary>
    public void Restart()
    {
        place = start;
        previousPlace = start;
        velocity = Vector2.Zero;
        rotation = Quaternion.Identity;
        previousRotation = Quaternion.Identity;
        Target = null;
    }

    /// <summary>Gives it a push.</summary>
    /// <param name="change">How much its speed changes, along X and Z.</param>
    public void Kick(Vector2 change)
    {
        velocity += change;
    }

    public void Step(float seconds)
    {
        previousPlace = place;
        previousRotation = rotation;

        Vector3 slope = land.FindNormal(place);
        velocity += new Vector2(slope.X, slope.Z) * (FallSpeed * seconds);

        if (Target is Vector2 target)
        {
            velocity += (target - place) * (Pull * seconds);
            velocity *= MathF.Max(1f - (PullSlowing * seconds), 0f);
        }
        else
        {
            velocity = SlowDown(velocity * MathF.Max(1f - (Slowing * seconds), 0f), seconds);
        }

        float speed = velocity.Length();
        velocity = speed > MostSpeed ? velocity * (MostSpeed / speed) : velocity;
        place += velocity * seconds;
        TurnBackAtTheEdge();
        Roll(place - previousPlace);
    }

    /// <summary>Says where it pushes the grass aside.</summary>
    /// <param name="blend">How far the moment is between the last two steps.</param>
    public GrassPush FindPush(float blend)
    {
        return new GrassPush(FindShownPosition(blend), radius);
    }

    public void Draw(Frame frame, MeadowPlace meadow)
    {
        meadow.DrawBall(frame, FindShownPosition(frame.Blend), Quaternion.Slerp(previousRotation, rotation, frame.Blend));
    }

    /// <summary>The ground holds a slow ball, so that it comes to rest.</summary>
    private static Vector2 SlowDown(Vector2 velocity, float seconds)
    {
        const float Holding = 0.7f;
        float speed = velocity.Length();
        return speed <= Holding * seconds ? Vector2.Zero : velocity * ((speed - (Holding * seconds)) / speed);
    }

    private void TurnBackAtTheEdge()
    {
        const float SpeedKept = 0.5f;
        float distance = place.Length();

        if (distance <= Farthest)
        {
            return;
        }

        Vector2 outward = place / distance;
        place = outward * Farthest;
        float speedOutward = Vector2.Dot(velocity, outward);

        if (speedOutward > 0f)
        {
            velocity -= outward * (speedOutward * (1f + SpeedKept));
        }
    }

    private void Roll(Vector2 way)
    {
        float distance = way.Length();

        if (distance > 0f)
        {
            Vector3 axis = new(way.Y / distance, 0f, -way.X / distance);
            rotation = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(axis, distance / radius) * rotation);
        }
    }

    private Vector3 FindShownPosition(float blend)
    {
        return FindPosition(Vector2.Lerp(previousPlace, place, blend));
    }

    private Vector3 FindPosition(Vector2 spot)
    {
        return new Vector3(spot.X, land.FindHeight(spot) + radius, spot.Y);
    }
}
