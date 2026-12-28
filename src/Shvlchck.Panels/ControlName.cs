// 261228_code
// 261228_documentation
namespace Shvlchck.Panels;

/// <summary>Turns the names of controls into numbers, and into what can be seen of them.</summary>
internal static class ControlName
{
    /// <summary>What comes after it in a name tells controls apart and is not shown.</summary>
    public const string HiddenStart = "##";

    private const uint Start = 2166136261;

    private const uint Factor = 16777619;

    /// <summary>Gives a name a number, which is the same in every run. It is the well-known FNV-1a.</summary>
    /// <param name="name">The name.</param>
    /// <param name="scope">The number of what the name belongs to.</param>
    /// <returns>The number, which is never 0.</returns>
    public static uint Hash(string name, uint scope)
    {
        uint hash = Combine(Start, scope);

        foreach (char character in name)
        {
            hash = unchecked((hash ^ character) * Factor);
        }

        return Math.Max(1u, hash);
    }

    public static uint Combine(uint hash, uint number)
    {
        for (int part = 0; part < sizeof(uint); part++)
        {
            hash = unchecked((hash ^ (byte)(number >> (8 * part))) * Factor);
        }

        return Math.Max(1u, hash);
    }

    public static string GetShown(string name)
    {
        int hidden = name.IndexOf(HiddenStart, StringComparison.Ordinal);
        return hidden < 0 ? name : name[..hidden];
    }
}
