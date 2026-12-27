// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.DeepSett.Tests.Saving;

/// <summary>Real files of a player in the temporary folder, for tests of damaged ones.</summary>
internal sealed class TemporaryFolderOfPlayer : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("shvlchck-player-").FullName;

    public TemporaryFolderOfPlayer()
    {
        Files = PlayerFiles.InFolder(folder);
    }

    public PlayerFiles Files { get; }

    public string PathTo(string name)
    {
        return Path.Combine(folder, name);
    }

    public void Write(string name, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathTo(name))!);
        File.WriteAllText(PathTo(name), content);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }
}
