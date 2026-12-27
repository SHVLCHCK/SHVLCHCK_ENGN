// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Cars.Tests;

public sealed class HardestHitsTests
{
    [Fact]
    public void TheHardestHitOfEachKindIsKept()
    {
        HardestHits hits = new();

        hits.Add([CreateContact(Vector3.UnitX, 2f), CreateContact(Vector3.UnitY, 1f)]);
        hits.Add([CreateContact(-Vector3.UnitX, 5f)]);
        hits.Add([CreateContact(Vector3.UnitX, 3f)]);

        Assert.Equal(new Hit(5f, -Vector3.UnitX), hits.Get(HitKind.Wall));
        Assert.Equal(1f, hits.Get(HitKind.Ground).Strength);
        Assert.Equal(0f, hits.Get(HitKind.OtherBody).Strength);

        hits.Clear();
        Assert.Equal(0f, hits.Get(HitKind.Wall).Strength);
    }

    /// <summary>A flat wall touches both corners of the car, and each of them has only half of the hit.</summary>
    [Fact]
    public void TouchesInTheSameSmallStepAreOneHit()
    {
        HardestHits hits = new();

        hits.Add([CreateContact(Vector3.UnitX, 4f), CreateContact(Vector3.UnitX, 4f)]);
        hits.Add([CreateContact(Vector3.UnitX, 1f)]);

        Assert.Equal(new Hit(8f, Vector3.UnitX), hits.Get(HitKind.Wall));
    }

    private static Contact CreateContact(Vector3 normal, float strength)
    {
        return new Contact(Vector3.Zero, normal, strength, Surface: null, MovingSurface: null, OtherBall: null);
    }
}
