// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Breaking;

/// <summary>Gives numbers that look like chance, but are always the same for the same start. It makes no garbage.</summary>
/// <param name="chance">A number from 0 to 1.</param>
internal struct BreakChance(float chance)
{
    private const uint Step = 0x9E3779B9;

    private uint state = BitConverter.SingleToUInt32Bits(chance) ^ 0x5F356495;

    /// <summary>Gives the next number, from 0 to just below 1.</summary>
    public float Next()
    {
        state += Step;
        uint number = state;
        number = (number ^ (number >> 16)) * 0x21F0AAAD;
        number = (number ^ (number >> 15)) * 0x735A2D97;
        number ^= number >> 15;
        return (number >> 8) / 16777216f;
    }
}
