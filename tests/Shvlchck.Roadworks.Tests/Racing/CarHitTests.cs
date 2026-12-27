// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Cars;

namespace Shvlchck.Roadworks.Tests.Racing;

public sealed class CarHitTests
{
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
            Hit hit = lab.Drive.Hits.Get(HitKind.OtherBody);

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
}
