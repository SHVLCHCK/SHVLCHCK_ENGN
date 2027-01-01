// 270101_code
// 270101_documentation
namespace Shvlchck.Races;

/// <summary>
/// Picks where on the road a computer driver goes, so that it passes slower cars. It gives a few places between the two edges a price, and
/// takes the cheapest one.
/// </summary>
/// <param name="habits">How much room a driver needs, and how early it looks for another side.</param>
internal sealed class SidePicker(DriverHabits habits)
{
    /// <summary>How many places it compares. They are at the same distances from each other.</summary>
    private const int Places = 13;

    /// <summary>Two cars are beside each other when their middles are closer than this along the road, in meters.</summary>
    private const float BesideLength = 4.5f;

    /// <summary>A car ahead that is hardly slower is not in the way. This is in meters per second.</summary>
    private const float HardlySlower = 0.5f;

    /// <summary>The prices. 1 is the price of being one meter away from the side that the driver likes.</summary>
    private const float PriceOfLeaving = 0.6f;
    private const float PriceOfTouching = 40f;
    private const float PriceOfCrossing = 80f;
    private const float PriceOfWaiting = 5f;
    private const float PriceOfWaitingSoon = 15f;

    /// <summary>Picks a place, as meters to the right of the middle of the road.</summary>
    /// <param name="side">Where the car is.</param>
    /// <param name="chosen">What the driver picked before. A driver who changes too easily never gets past anybody.</param>
    /// <param name="liked">Where the driver likes to be.</param>
    /// <param name="most">How far from the middle the driver may go.</param>
    /// <param name="speed">How fast the driver would go on a free road.</param>
    /// <param name="others">The other cars.</param>
    public float Pick(float side, float chosen, float liked, float most, float speed, ReadOnlySpan<SeenCar> others)
    {
        float cheapest = chosen;
        float lowestPrice = float.PositiveInfinity;

        for (int number = 0; number < Places; number++)
        {
            float place = float.Lerp(-most, most, number / (Places - 1f));
            float price = MathF.Abs(place - liked) + (PriceOfLeaving * MathF.Abs(place - chosen));

            foreach (SeenCar other in others)
            {
                price += GetPrice(other, place, side, speed);
            }

            if (price < lowestPrice)
            {
                (cheapest, lowestPrice) = (place, price);
            }
        }

        return cheapest;
    }

    /// <summary>What another car adds to the price of a place.</summary>
    private float GetPrice(in SeenCar other, float place, float side, float speed)
    {
        float room = MathF.Abs(place - other.Side);

        if (MathF.Abs(other.Ahead) < BesideLength)
        {
            bool isOnItsOtherSide = place > other.Side != side > other.Side;
            return isOnItsOtherSide ? PriceOfCrossing : PriceOfTouching * MathF.Max(1f - (room / habits.SideGap), 0f);
        }

        float gaining = speed - other.Speed;

        if (other.Ahead < 0f || room >= habits.SideGap || gaining < HardlySlower)
        {
            return 0f;
        }

        float secondsLeft = (other.Ahead - BesideLength) / gaining;
        return secondsLeft < habits.AvoidSeconds
            ? PriceOfWaiting + (PriceOfWaitingSoon * (1f - (secondsLeft / habits.AvoidSeconds)))
            : 0f;
    }
}
