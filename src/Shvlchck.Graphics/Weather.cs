// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>Rain, hail, snow or ash that falls around the camera, and how wet and how white the world is. Use it with <see cref="Frame.UseWeather"/>.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in each step of the game. What falls costs the processor almost nothing, because the graphics card works out
/// where each drop is. Nothing falls straight below a roof, and what is there stays dry.<br/>
/// The world gets wet and white slowly, and dries and melts slowly. A game can also set <see cref="Wetness"/> and <see cref="SnowCover"/>
/// itself, and those two numbers are all that it has to save. The same steps always give the same weather, and nothing here makes garbage.
/// </remarks>
public sealed class Weather
{
    /// <summary>Hail melts too fast to cover everything.</summary>
    private const float MostCoverOfHail = 0.4f;

    /// <summary>Rain takes snow and ash away this many times faster than warm air.</summary>
    private const float MeltingInRain = 3f;

    /// <summary>How wet the ground is on which snow melts.</summary>
    private const float WetnessOfMelting = 0.6f;

    private WeatherState before;
    private WeatherState now;

    /// <summary>Gets or sets what falls. Change it only while the <see cref="Amount"/> is 0, because everything in the air changes at once.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is no such kind.</exception>
    public FallingKind Kind
    {
        get;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(Kind), value, "There is no such kind. Choose one of FallingKind.");
            }

            field = value;
        }
    }

    /// <summary>Gets or sets how much falls, from 0 for nothing to 1 for a downpour or a blizzard.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Amount
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Amount));
            field = value;
        }
    }

    /// <summary>Gets or sets the wind that carries what falls, or null for none.</summary>
    public Wind? Wind { get; set; }

    /// <summary>Gets or sets how large the drops or flakes are. 1 is the usual size of their kind.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Size
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Size));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how fast they fall. 1 is the usual speed of their kind. Streaks of rain get longer with it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float FallSpeed
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(FallSpeed));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how far flakes sway to the sides. 1 is the usual way of their kind, and rain and hail never sway.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Sway
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Sway));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets the color of what falls, or null for the usual one of its kind. A lower alpha makes it fainter.</summary>
    public Color? Color { get; set; }

    /// <summary>Gets or sets how many flakes of ash glow, from 0 for none to 1 for about every third.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Glow
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Glow));
            field = value;
        }
    }

    /// <summary>Gets or sets how far around the camera one sees single drops, in units. A <see cref="Haze"/> can stand for those farther away.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float Reach
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Reach));
            field = value;
        }
    } = 22f;

    /// <summary>Gets or sets a number that chooses where each drop is. The same number always gives the same places.</summary>
    public int Seed { get; set; }

    /// <summary>Gets or sets the draw layer of what falls.</summary>
    public int Layer { get; set; }

    /// <summary>Gets or sets how wet everything is that has no roof, from 0 for dry to 1 for soaked. <see cref="Step"/> changes it slowly.</summary>
    /// <remarks>Wet things are darker and smoother. Above about a half, puddles begin to fill the low places of flat ground.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Wetness
    {
        get => now.Wetness;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Wetness));
            now.Wetness = value;
            before.Wetness = value;
        }
    }

    /// <summary>Gets or sets how much snow or ash lies on everything that has no roof, from 0 for none to 1. <see cref="Step"/> changes it slowly.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float SnowCover
    {
        get => now.Cover;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(SnowCover));
            now.Cover = value;
            before.Cover = value;
        }
    }

    /// <summary>Gets or sets how wet rain and melting snow can make the world, from 0 to 1. What is wetter already dries down to it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float MostWetness
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(MostWetness));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how much of the world snow, hail and ash can cover, from 0 to 1. Hail never covers more than 0.4.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float MostCover
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(MostCover));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets the color of what lies there. Ash needs a gray. The alpha makes no difference.</summary>
    public Color SnowColor { get; set; } = new(0.88f, 0.9f, 0.94f);

    /// <summary>Gets or sets how much of flat ground lies so low that puddles fill it, from 0 for none to 1 for almost all.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Puddles
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Puddles));
            field = value;
        }
    } = 0.4f;

    /// <summary>
    /// Gets or sets the one flat area whose puddles mirror the world itself, or null for none. All other puddles mirror the sky, or the picture
    /// from <see cref="Frame.UseSurroundings"/>.
    /// </summary>
    /// <remarks>It draws the world a second time while the area is wet. On a picture that shows the mirror of a <see cref="Water"/>, only that one is drawn.</remarks>
    /// <exception cref="ArgumentException">Thrown when the area has no size, or when one of its numbers is not an ordinary one.</exception>
    public PuddleArea? MirrorArea
    {
        get;
        set
        {
            value?.ThrowIfImpossible();
            field = value;
        }
    }

    /// <summary>Gets or sets how long the heaviest rain takes to soak a dry world.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float SecondsToWet
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(SecondsToWet));
            field = value;
        }
    } = 30f;

    /// <summary>Gets or sets how long a soaked world takes to dry.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float SecondsToDry
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(SecondsToDry));
            field = value;
        }
    } = 120f;

    /// <summary>Gets or sets how long the heaviest snow or ash takes to cover everything.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float SecondsToCover
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(SecondsToCover));
            field = value;
        }
    } = 60f;

    /// <summary>Gets or sets how long a white world takes to melt. A very large number keeps it white, as in a cold winter.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float SecondsToMelt
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(SecondsToMelt));
            field = value;
        }
    } = 180f;

    /// <summary>Gets or sets how far around the camera's target the engine knows the roofs, in units. Farther away, nothing is below one.</summary>
    /// <remarks>A larger number makes the edges of what is dry less exact.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float RoofReach
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(RoofReach));
            field = value;
        }
    } = 40f;

    /// <summary>How often a game has asked for a new search for roofs.</summary>
    internal int RoofSearches { get; private set; }

    /// <summary>
    /// Looks for the roofs again on the next picture. The engine does that by itself on the first one and when the camera has gone far. Call it
    /// when a game has moved, built or removed something that covers the ground.
    /// </summary>
    public void FindRoofs()
    {
        RoofSearches++;
    }

    /// <summary>
    /// Begins where another weather is: the world is as wet and as white, and everything in the air stays where it is. A game can let one weather
    /// become another with it.
    /// </summary>
    /// <param name="other">The other weather.</param>
    public void ContinueFrom(Weather other)
    {
        ArgumentNullException.ThrowIfNull(other);
        before = other.before;
        now = other.now;
    }

    /// <summary>Goes on by one step of the game: everything falls a little, and the world gets wetter, drier or whiter.</summary>
    /// <param name="stepSeconds">How long the step is.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is not an ordinary number of at least 0.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        before = now;
        Vector3 velocity = FindVelocity();
        now.CarriedX += (double)velocity.X * stepSeconds;
        now.CarriedZ += (double)velocity.Z * stepSeconds;
        now.Fallen -= (double)velocity.Y * stepSeconds;
        now.Seconds += stepSeconds;
        StepCover(stepSeconds);
        StepWetness(stepSeconds);
    }

    /// <summary>Gives how wet the world is when it has rained like now for a long time. 0 is dry.</summary>
    /// <returns>The wetness, from 0 to <see cref="MostWetness"/>.</returns>
    public float FindWetnessInTheEnd()
    {
        return Kind == FallingKind.Rain && Amount > 0f ? MostWetness * MathF.Min(0.3f + (1.4f * Amount), 1f) : 0f;
    }

    /// <summary>Gives how much of the world is covered when it has fallen like now for a long time. 0 is nothing.</summary>
    /// <returns>The share, from 0 to <see cref="MostCover"/>.</returns>
    public float FindCoverInTheEnd()
    {
        return Kind switch
        {
            _ when Amount <= 0f => 0f,
            FallingKind.Rain => 0f,
            FallingKind.Hail => MathF.Min(MostCover, MostCoverOfHail),
            _ => MostCover,
        };
    }

    /// <summary>Gives the weather for a picture between the last two steps.</summary>
    internal WeatherPose GetPose(float blend)
    {
        return new WeatherPose(this, WeatherState.Mix(before, now, blend), FindVelocity());
    }

    private static float GoToward(float value, float goal, float way)
    {
        return value < goal ? MathF.Min(value + way, goal) : MathF.Max(value - way, goal);
    }

    /// <summary>Gives how fast and where a usual drop goes now.</summary>
    private Vector3 FindVelocity()
    {
        FallingLook look = FallingLook.Of(Kind);
        Vector3 carried = (Wind?.AverageVelocity ?? Vector3.Zero) * look.CarriedByWind;
        return carried with { Y = -look.Speed * FallSpeed };
    }

    private void StepCover(float seconds)
    {
        bool covers = Amount > 0f && Kind != FallingKind.Rain;

        if (covers)
        {
            now.Cover = MathF.Max(now.Cover, MathF.Min(now.Cover + (Amount * seconds / SecondsToCover), FindCoverInTheEnd()));
            return;
        }

        float faster = Kind == FallingKind.Rain && Amount > 0f ? 1f + ((MeltingInRain - 1f) * Amount) : 1f;
        now.Cover = MathF.Max(now.Cover - (faster * seconds / SecondsToMelt), 0f);
    }

    private void StepWetness(float seconds)
    {
        bool melts = now.Cover > 0f && now.Cover < before.Cover;
        float goal = FindWetnessInTheEnd();
        goal = melts ? MathF.Max(goal, MostWetness * WetnessOfMelting * MathF.Min(now.Cover * 4f, 1f)) : goal;
        float way = now.Wetness < goal ? (0.2f + (0.8f * Amount)) * seconds / SecondsToWet : seconds / SecondsToDry;
        now.Wetness = GoToward(now.Wetness, goal, way);
    }
}
