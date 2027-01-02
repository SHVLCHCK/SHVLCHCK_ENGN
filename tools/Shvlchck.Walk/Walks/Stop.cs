// 270101_code
// 270101_documentation
namespace Shvlchck.Walk.Walks;

/// <summary>With which device the person plays.</summary>
internal enum Manner
{
    Keyboard,

    /// <summary>The mouse where something can be clicked, and the keyboard for the rest.</summary>
    Mouse,

    Gamepad,
}

/// <summary>A place where the walk stops, tries everything and takes a picture.</summary>
/// <param name="Name">Its name, such as <c>spaces/fights/from-above</c>. Files with its good picture have it too.</param>
/// <param name="Title">What a person calls it.</param>
/// <param name="Says">What it shows, in one sentence.</param>
/// <param name="Parts">The libraries of the engine that it shows.</param>
/// <param name="Manner">With which device the person plays there.</param>
internal sealed record Stop(string Name, string Title, string Says, IReadOnlyList<string> Parts, Manner Manner)
{
    /// <summary>
    /// Chooses a device that is always the same for a name, so that a new space does not change what happens in the others.
    /// </summary>
    public static Manner ChooseManner(string name)
    {
        return (Manner)(name.Sum(letter => letter) % Enum.GetValues<Manner>().Length);
    }
}
