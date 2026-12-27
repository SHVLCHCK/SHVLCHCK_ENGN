// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Physics;
using Shvlchck.Roadworks.Tests.Racing;

namespace Shvlchck.Roadworks.Tests.Driving;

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
        Assert.Equal(0f, hits.Get(HitKind.Car).Strength);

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

    /// <summary>
    /// The physics makes several small steps in each step of the game and remembers only the last one. A hit in another one still
    /// counts, so the speed that the car loses in a step is never larger than what the hits explain.
    /// </summary>
    [Fact]
    public void NoHitWithAnotherCarIsLost()
    {
        RaceLab lab = new(TestFiles.Game.Tracks[0].FileName);
        lab.SkipCountdown();
        Car own = lab.Drive.Car;
        Car other = lab.Race.Racers[3].Car;
        other.PlaceAt(own.Body.Position + (own.Forward * 6f), own.Body.Rotation);
        own.Body.Velocity = own.Forward * 15f;
        Vector3 forward = own.Forward;
        int stepsWithHit = 0;

        for (int step = 0; step < 60; step++)
        {
            float before = own.ForwardSpeed;
            lab.Step(default);
            Hit hit = lab.Drive.Hits.Get(HitKind.Car);

            // The brakes and the air take a little too.
            Assert.True(before - own.ForwardSpeed < (hit.Strength * 1.2f) + 0.6f, $"Step {step} lost speed without a hit.");

            if (hit.Strength > 1f)
            {
                stepsWithHit++;
                Assert.True(Vector3.Dot(hit.Push, forward) < -0.5f);
            }
        }

        Assert.InRange(stepsWithHit, 1, 10);
    }

    private static Contact CreateContact(Vector3 normal, float strength)
    {
        return new Contact(Vector3.Zero, normal, strength, Surface: null, MovingSurface: null, OtherBall: null);
    }
}
