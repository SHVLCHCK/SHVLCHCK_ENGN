// 261227_code
// 261227_documentation
namespace Shvlchck.Physics.Tests;

public sealed class WorldBarTests
{
    /// <summary>Compares the calculation with trying many places on both bars.</summary>
    [Fact]
    public void TheClosestPlacesOfTwoBarsAreCloserThanAllOthers()
    {
        Random random = new(4);

        for (int run = 0; run < 2000; run++)
        {
            // Every fifth bar is a ball, and every seventh pair points the same way.
            WorldBar first = new(Pick(), run % 5 == 0 ? PreciseVector.Zero : Pick(), 1.0);
            WorldBar second = new(Pick(), run % 7 == 0 ? first.Way * 1.5 : Pick(), 1.0);

            (double firstShare, double secondShare) = WorldBar.FindClosest(first, second);

            Assert.InRange(firstShare, 0.0, 1.0);
            Assert.InRange(secondShare, 0.0, 1.0);
            double found = GetDistance(firstShare, secondShare);

            for (int firstStep = 0; firstStep <= 20; firstStep++)
            {
                for (int secondStep = 0; secondStep <= 20; secondStep++)
                {
                    Assert.True(found <= GetDistance(firstStep / 20.0, secondStep / 20.0) + 1e-6, $"Run {run} found {found}.");
                }
            }

            double GetDistance(double one, double other)
            {
                return (first.GetPlace(one) - second.GetPlace(other)).Length;
            }
        }

        PreciseVector Pick()
        {
            return new PreciseVector((random.NextDouble() * 4.0) - 2.0, (random.NextDouble() * 4.0) - 2.0, (random.NextDouble() * 4.0) - 2.0);
        }
    }
}
