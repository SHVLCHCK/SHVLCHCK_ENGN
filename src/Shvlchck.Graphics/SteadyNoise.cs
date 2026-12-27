// 261227_code
// 261227_documentation
namespace Shvlchck.Graphics;

/// <summary>Numbers that look random but are always the same, so that nothing has to be remembered.</summary>
internal static class SteadyNoise
{
    /// <summary>Gives a number from 0 to 1 for a row of numbers and a place in it.</summary>
    public static float FindNumber(int row, long place)
    {
        // Multiplying by large odd numbers and folding the upper bits down spreads neighbors far apart.
        ulong bits = ((ulong)place * 0x9E3779B97F4A7C15UL) ^ ((ulong)(uint)row * 0xD6E8FEB86659FD93UL);
        bits = (bits ^ (bits >> 32)) * 0xD6E8FEB86659FD93UL;
        bits ^= bits >> 32;
        return (uint)bits / (float)uint.MaxValue;
    }

    /// <summary>Changes an even way from one number to the next, from 0 to 1, into one that begins and ends slowly.</summary>
    public static float Soften(float way)
    {
        return way * way * (3f - (2f * way));
    }
}
