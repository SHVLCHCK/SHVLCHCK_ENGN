// 261228_code
// 261228_documentation
namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>Where somebody wants to stand, and how much room they need.</summary>
/// <param name="Place">The middle of the person. <see cref="StandingRoom.Share"/> moves it.</param>
/// <param name="Room">How much they need from side to side.</param>
internal record struct StandingPlace(float Place, float Room);

/// <summary>Lets people step aside for each other.</summary>
internal static class StandingRoom
{
    /// <summary>Each round lets everybody step half as far as they are too near, so a few rounds are enough for a full stage.</summary>
    private const int Rounds = 24;

    /// <summary>Moves people apart until nobody is too near to somebody else, or until there is no more room.</summary>
    /// <param name="places">The people from left to right. They keep this order.</param>
    /// <param name="nearness">How much of their room they need, from 0.</param>
    /// <param name="left">The leftmost place where somebody can stand.</param>
    /// <param name="right">The rightmost one.</param>
    public static void Share(Span<StandingPlace> places, float nearness, float left, float right)
    {
        for (int round = 0; round < Rounds; round++)
        {
            for (int index = 1; index < places.Length; index++)
            {
                ref StandingPlace one = ref places[index - 1];
                ref StandingPlace other = ref places[index];
                float missing = ((one.Room + other.Room) / 2f * nearness) - (other.Place - one.Place);

                if (missing > 0f)
                {
                    one.Place -= missing / 2f;
                    other.Place += missing / 2f;
                }
            }

            foreach (ref StandingPlace place in places)
            {
                place.Place = Math.Clamp(place.Place, left, right);
            }
        }
    }
}
