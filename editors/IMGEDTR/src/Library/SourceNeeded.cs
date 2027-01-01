// 270101_code
// 270101_documentation
namespace Shvlchck.Editors.IMGEDTR;

/// <summary>What the editor says in the place of a button that changes the library, when the library is packed into the program.</summary>
internal static class SourceNeeded
{
    /// <summary>Says what somebody has to do. All such places use it, so that they say the same.</summary>
    /// <param name="wish">What the person wants, such as "add a picture".</param>
    public static string To(string wish)
    {
        return $"To {wish}, start IMGEDTR from the engine's source. This program has the library packed inside, and cannot change it.";
    }
}
