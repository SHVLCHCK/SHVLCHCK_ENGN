// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>
/// One wind for a whole world, with gusts that travel over the land. Give it to everything that moves in it, such as <see cref="Grass"/>,
/// <see cref="CopiedMesh"/>, <see cref="Flag"/>, <see cref="Water"/> and <see cref="SkyClouds"/>.
/// </summary>
/// <remarks>
/// Call <see cref="Step"/> once in each step of the game. The graphics card works out the same wind as <see cref="FindSpeed"/>, so what
/// flies in a game can follow the gusts that are seen in the grass. The wind blows level and is the same at every height. Changing it never
/// makes anything jump, apart from <see cref="GustSize"/>. The same steps always give the same wind, and nothing here makes garbage.
/// </remarks>
public sealed class Wind
{
    /// <summary>After this many gusts in a row, the land has the same ones again. The shader has the same number.</summary>
    internal const int GustsInRound = 256;

    private const double RadiansPerDegree = Math.PI / 180.0;

    /// <summary>How fast things in the wind go to and fro, in radians for each second: without wind, and what each unit of its speed adds.</summary>
    private const double CalmFlutter = 0.9;
    private const double FlutterForSpeed = 0.07;

    private WindState before;
    private WindState now;
    private bool hasStepped;

    /// <summary>Gets or sets how fast it blows on average, in units for each second. In meters, 3 is a light breeze, 8 fresh and 20 a storm.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Speed
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Speed));
            field = value;
        }
    } = 4f;

    /// <summary>Gets or sets where it blows to, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z).</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float Degrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Degrees));
            field = value;
        }
    }

    /// <summary>Gets or sets how uneven it is, from 0 for the same wind everywhere to 1 for calm places and gusts of almost twice the speed.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Gusts
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Gusts));
            field = value;
        }
    } = 0.5f;

    /// <summary>Gets or sets about how far it is from one gust to the next, in units. Change it only when nobody looks, because the gusts jump.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float GustSize
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(GustSize));
            field = value;
        }
    } = 14f;

    /// <summary>Gets how fast and where it blows on average. Y is always 0.</summary>
    public Vector3 AverageVelocity
    {
        get
        {
            Vector2 velocity = FindAverage();
            return new Vector3(velocity.X, 0f, velocity.Y);
        }
    }

    /// <summary>Goes on by one step of the game. The gusts travel as far as the wind blows on average in this time.</summary>
    /// <param name="stepSeconds">How long the step is.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is not an ordinary number of at least 0.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        before = Current;
        Vector2 velocity = FindAverage();
        now = before with
        {
            Velocity = velocity,
            Gusts = Gusts,
            CarriedX = before.CarriedX + ((double)velocity.X * stepSeconds),
            CarriedZ = before.CarriedZ + ((double)velocity.Y * stepSeconds),
            Way = before.Way + ((double)Speed * stepSeconds),
            Flutter = before.Flutter + ((CalmFlutter + (FlutterForSpeed * Speed)) * stepSeconds),
        };
        hasStepped = true;
    }

    /// <summary>Says how fast the wind blows at a place, in units for each second. The graphics card gets the same answer.</summary>
    /// <param name="place">Where. The height makes no difference.</param>
    /// <param name="secondsFromNow">How much later it is, when the wind goes on as it is now. 0 is now.</param>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not an ordinary number.</exception>
    public float FindSpeed(Vector3 place, float secondsFromNow = 0f)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        NumberCheck.ThrowIfNotFinite(secondsFromNow, nameof(secondsFromNow));
        WindState state = Current;
        state.CarriedX += (double)state.Velocity.X * secondsFromNow;
        state.CarriedZ += (double)state.Velocity.Y * secondsFromNow;
        return WindPose.From(state, GustSize).FindSpeed(new Vector2(place.X, place.Z));
    }

    /// <summary>Says how fast and where the wind blows at a place. Y is always 0.</summary>
    /// <param name="place">Where. The height makes no difference.</param>
    /// <param name="secondsFromNow">How much later it is, when the wind goes on as it is now. 0 is now.</param>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not an ordinary number.</exception>
    public Vector3 FindVelocity(Vector3 place, float secondsFromNow = 0f)
    {
        float speed = FindSpeed(place, secondsFromNow);

        // Without any wind, there is no direction either.
        Vector2 average = Current.Velocity;
        return speed > 0f ? new Vector3(average.X, 0f, average.Y) * (speed / average.Length()) : Vector3.Zero;
    }

    /// <summary>Gives the wind for a picture between the last two steps.</summary>
    internal WindPose GetPose(float blend)
    {
        return WindPose.From(hasStepped ? WindState.Mix(before, now, blend) : Current, GustSize);
    }

    /// <summary>What the last step left, or how it is before the first one.</summary>
    private WindState Current => hasStepped ? now : new WindState { Velocity = FindAverage(), Gusts = Gusts };

    private Vector2 FindAverage()
    {
        // Z points toward the viewer, so 90 degrees are away from them.
        (double sine, double cosine) = Math.SinCos(Degrees * RadiansPerDegree);
        return new Vector2((float)cosine, -(float)sine) * Speed;
    }
}
