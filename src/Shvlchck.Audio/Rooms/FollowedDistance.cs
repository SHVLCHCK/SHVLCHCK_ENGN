// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>
/// A distance that follows what the game says, like something with weight. A game says it in steps, but the pitch of a sound that moves
/// needs a smooth speed.
/// </summary>
internal struct FollowedDistance
{
    /// <summary>How quickly it follows. It is behind by about two divided by this, in seconds.</summary>
    private const float Quickness = 30f;

    /// <summary>Nothing moves so many meters in one step of a game, so this is a jump. A jump does not change the pitch.</summary>
    private const float ShortestJump = 4f;

    private float wanted;
    private float speed;

    public FollowedDistance(float meters)
    {
        Meters = meters;
        wanted = meters;
    }

    public float Meters { get; private set; }

    public void GoTo(float meters)
    {
        if (MathF.Abs(meters - wanted) > ShortestJump)
        {
            this = new FollowedDistance(meters);
        }

        wanted = meters;
    }

    /// <summary>Goes on by a moment.</summary>
    /// <returns>How fast it grew meanwhile, in meters each second.</returns>
    public float MoveOn(float seconds)
    {
        float before = Meters;
        float behind = Meters - wanted;
        float push = (speed + (Quickness * behind)) * seconds;
        float left = MathF.Exp(-Quickness * seconds);
        Meters = wanted + ((behind + push) * left);
        speed = (speed - (Quickness * push)) * left;
        return (Meters - before) / seconds;
    }
}
