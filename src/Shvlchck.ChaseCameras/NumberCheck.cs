// 261227_code
// 261227_documentation
namespace Shvlchck.ChaseCameras;

/// <summary>Finds numbers that make no sense where they come in, before anything is drawn with them.</summary>
internal static class NumberCheck
{
    public static void ThrowIfOutside(float value, float least, float most, string name)
    {
        if (!(value >= least && value <= most))
        {
            throw new ArgumentException(
                FormattableString.Invariant($"{name} is {value}, but it must be from {least} to {most}."), name);
        }
    }
}
