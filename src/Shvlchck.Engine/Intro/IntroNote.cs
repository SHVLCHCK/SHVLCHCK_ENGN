// 261230_code
// 261230_documentation
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Engine.Intro;

/// <summary>A small file among the player's own that is there only while the intro runs.</summary>
/// <remarks>
/// If the intro makes the whole program crash, for example in a driver, no code can catch that. The file is then still there at the next
/// start, and the intro stays out until the game has another version. So a crash can happen only once, and the game can always be played.
/// </remarks>
/// <param name="files">The player's files.</param>
/// <param name="gameVersion">The version of the game.</param>
internal sealed class IntroNote(PlayerFiles files, string gameVersion)
{
    internal const string FileName = "engine-intro-running.txt";

    /// <summary>Gets whether the intro of this version of the game did not come to its end the last time.</summary>
    public bool WasLeft => files.TryReadBytes(FileName) is byte[] bytes && Encoding.UTF8.GetString(bytes).Trim() == gameVersion;

    /// <summary>Notes that the intro runs. A note of another version is replaced.</summary>
    public void Write()
    {
        files.WriteBytes(FileName, Encoding.UTF8.GetBytes(gameVersion));
    }

    /// <summary>Notes that the intro is over.</summary>
    public void Remove()
    {
        files.Delete(FileName);
    }
}
