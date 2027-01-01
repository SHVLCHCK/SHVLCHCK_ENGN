// 270101_code
// 270101_documentation
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk;

/// <summary>Where the walk reads and writes.</summary>
/// <param name="repository">The folder of the repository.</param>
internal sealed class WalkFolders(string repository)
{
    private readonly string results = Path.Combine(repository, "artifacts", "walk");

    /// <summary>The code of Common Ground.</summary>
    public string SpacesSource => Path.Combine(repository, "games", "Spaces", "src");

    /// <summary>What was good the last time. Git keeps it.</summary>
    public string Good => Path.Combine(repository, "tools", "Shvlchck.Walk", "Good");

    /// <summary>The files of the pretend player, such as their saved games.</summary>
    public string Player => Path.Combine(results, "player");

    public string Page => Path.Combine(results, "walk.html");

    /// <summary>Finds the repository around this program.</summary>
    public static WalkFolders Find()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);

        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Shvlchck.slnx")))
        {
            folder = folder.Parent;
        }

        return folder is null
            ? throw new ArgumentException("The walk works only inside the repository of the engine.")
            : new WalkFolders(folder.FullName);
    }

    /// <summary>Deletes what the last walk left, so that each walk begins with a new player.</summary>
    public void Empty()
    {
        if (Directory.Exists(results))
        {
            Directory.Delete(results, recursive: true);
        }

        Directory.CreateDirectory(Player);
    }

    /// <summary>Gives the path of the picture that this walk took at a stop.</summary>
    public string GetPicturePath(Stop stop)
    {
        return Path.Combine(results, "pictures", stop.Name.Replace('/', Path.DirectorySeparatorChar) + ".png");
    }

    /// <summary>Saves the picture of a visit in its full size.</summary>
    public void SavePicture(Visit visit)
    {
        if (visit.Picture is not null)
        {
            string path = GetPicturePath(visit.Stop);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            visit.Picture.SavePng(path);
        }
    }
}
