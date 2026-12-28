// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Telling;

namespace Shvlchck.Games.WellSpoken.Saving;

/// <summary>
/// Keeps what the heroine said into her jar when a story ended, for the beginning of the next one. A story that is already going on has its
/// own copy, so a later ending does not change it.
/// </summary>
internal sealed class LastJar(SafePlayerFiles files)
{
    /// <summary>The facts that a new story starts with. Before the first ending there are none.</summary>
    public IReadOnlyList<string> Facts { get; private set; } = files.Read(LastJarFile.FileName, LastJarFile.Format)?.Facts ?? [];

    /// <summary>Keeps the jar of a story that has ended, in place of the one before.</summary>
    /// <param name="facts">All facts of the story.</param>
    public void Keep(IEnumerable<string> facts)
    {
        Facts = JarForLater.GetFoundFacts(facts);
        files.Write(LastJarFile.FileName, new LastJarFile { Facts = Facts }, LastJarFile.Format);
    }
}
