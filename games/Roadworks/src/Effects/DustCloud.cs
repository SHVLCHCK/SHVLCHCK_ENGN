// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Physics;

namespace Shvlchck.Games.Roadworks.Effects;

/// <summary>A small cloud of dust or smoke.</summary>
/// <param name="PreviousPosition">Where it was one step ago.</param>
/// <param name="Position">Where it is now.</param>
/// <param name="Velocity">How fast it moves.</param>
/// <param name="Color">Its color. The alpha says how solid it is at first.</param>
/// <param name="Age">For how long it has been there, in seconds.</param>
/// <param name="Turn">How far it is turned, in radians.</param>
internal readonly record struct DustPuff(
    Vector3 PreviousPosition, Vector3 Position, Vector3 Velocity, Color Color, float Age, float Turn);

/// <summary>Moves the dust behind the wheels of all cars. It has a fixed place for each puff, so driving makes no garbage.</summary>
internal sealed class DustCloud
{
    private const int Seed = 1;

    /// <summary>Below this speed, in meters per second, wheels raise nothing.</summary>
    private const float SlowestSpeed = 3f;

    /// <summary>How much more a wheel raises when it slips a lot.</summary>
    private const float SlipStrength = 1.5f;

    /// <summary>How much of its speed a puff loses in one second.</summary>
    private const float Slowing = 2.2f;

    private readonly DustLook look;
    private readonly DustPuff[] puffs;

    /// <summary>What each ground looks like. The physics gives back the same object that the track gave to it.</summary>
    private readonly Dictionary<SurfaceMaterial, RoadSurface> surfaces = new(ReferenceEqualityComparer.Instance);

    /// <summary>Its own, because the numbers of the race must stay the same with and without dust.</summary>
    private readonly RandomNumbers random = new(Seed);

    public DustCloud(DustLook look, RoadsFile roads)
    {
        this.look = look;
        puffs = new DustPuff[look.Most];

        foreach (RoadSurface surface in roads.Surfaces.Values)
        {
            surfaces[surface.Material] = surface;
        }
    }

    /// <summary>All puffs that there are now.</summary>
    public ReadOnlySpan<DustPuff> Puffs => puffs.AsSpan(0, Count);

    public int Count { get; private set; }

    /// <summary>Moves all puffs on for one step, and removes the old ones.</summary>
    public void Step(float seconds)
    {
        int kept = 0;

        for (int index = 0; index < Count; index++)
        {
            DustPuff puff = puffs[index];
            float age = puff.Age + seconds;

            if (age < look.Seconds)
            {
                Vector3 velocity = puff.Velocity * MathF.Max(1f - (Slowing * seconds), 0f);
                Vector3 step = (velocity + new Vector3(0f, look.Rising, 0f)) * seconds;
                puffs[kept] = puff with { PreviousPosition = puff.Position, Position = puff.Position + step, Velocity = velocity, Age = age };
                kept++;
            }
        }

        Count = kept;
    }

    /// <summary>Lets the wheels of a car raise dust, or smoke when they slide on a hard road.</summary>
    public void Raise(Car car, float seconds)
    {
        float speed = car.Body.Velocity.Length();

        if (speed < SlowestSpeed)
        {
            return;
        }

        for (int index = 0; index < car.Wheels.Count; index++)
        {
            Wheel wheel = car.Wheels[index];

            if (wheel.Ground is SurfaceMaterial ground)
            {
                (Color color, float amount) = GetDust(ground, wheel.Slip, speed);

                if (Count < puffs.Length && random.NextFloat() < look.PerSecond * amount * seconds)
                {
                    Add(car, wheel, color);
                }
            }
        }
    }

    private (Color Color, float Amount) GetDust(SurfaceMaterial ground, float slip, float speed)
    {
        float speedShare = MathF.Min(speed / look.FullSpeed, 1f);

        if (surfaces.TryGetValue(ground, out RoadSurface? surface) && surface.DustColor is Color dust)
        {
            return (dust, MathF.Min(speedShare * (0.35f + (slip * SlipStrength)), 1f));
        }

        return (look.Smoke, slip > look.SmokeSlip ? speedShare : 0f);
    }

    private void Add(Car car, Wheel wheel, Color color)
    {
        Vector3 place = car.Body.GetPlace(wheel.PlaceInCar);
        Vector3 down = car.Body.GetDirection(-Vector3.UnitY);
        Vector3 aside = new(random.NextFloat(-0.6f, 0.6f), random.NextFloat(0f, 0.6f), random.NextFloat(-0.6f, 0.6f));
        Vector3 position = place + (down * 0.3f) + (aside * 0.3f);
        puffs[Count] = new DustPuff(
            position,
            position,
            (car.Body.Velocity * look.SpeedShare) + aside,
            color with { Alpha = look.Strength * random.NextFloat(0.6f, 1f) },
            Age: 0f,
            random.NextFloat(0f, MathF.Tau));
        Count++;
    }
}
