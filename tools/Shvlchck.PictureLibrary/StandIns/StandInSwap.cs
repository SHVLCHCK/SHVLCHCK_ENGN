// 270101_code
// 270101_documentation
using System.Text;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.PictureLibrary;

/// <summary>What was done for a stand-in.</summary>
/// <param name="NewFiles">The files that took its place, from the data folder.</param>
/// <param name="Changed">The files of the game that name them now, from the folder of the game.</param>
/// <param name="Deleted">The files of the stand-in, which are gone.</param>
/// <param name="MissingMovements">The movements that the stand-in had and the new picture does not have.</param>
/// <param name="InTheWay">The other files of the game with the names of the new picture. When there are any, nothing was swapped.</param>
internal sealed record SwapResult(
    IReadOnlyList<string> NewFiles,
    IReadOnlyList<string> Changed,
    IReadOnlyList<string> Deleted,
    IReadOnlyList<string> MissingMovements,
    IReadOnlyList<string> InTheWay);

/// <summary>Puts a picture of the library, or a file of the game, where a stand-in was. Everything that named the old file names the new one then.</summary>
/// <remarks>The swap command and IMGEDTR use it.</remarks>
/// <param name="project">The game.</param>
/// <param name="library">The data folder with the library of pictures.</param>
internal sealed class StandInSwap(GameSources project, GameData library)
{
    /// <summary>Swaps a stand-in.</summary>
    /// <param name="old">The stand-in.</param>
    /// <param name="newName">The name of a picture in the library, or the path of a file in the data folder of the game.</param>
    /// <param name="canReplace">Whether other files of the game with the names of the new picture may be replaced.</param>
    /// <exception cref="StandInException">It cannot be done. The message says why, and the game is as it was.</exception>
    /// <exception cref="ShvlchckException">
    /// A file cannot be written. The game is as it was then, unless the message names files that could not be brought back.
    /// </exception>
    public SwapResult Swap(StandIn old, string newName, bool canReplace)
    {
        Dictionary<string, byte[]> copies = [];
        string[] inTheWay = [];
        string[] newFiles = FindInGame(newName) ?? FindInLibrary(newName, canReplace, copies, out inTheWay);

        if (inTheWay.Length > 0)
        {
            return new SwapResult([], [], [], [], inTheWay);
        }

        Dictionary<string, string> names = PairFiles(old, newFiles, newName);
        string[] missing = CompareMovements(names, copies);
        string[] deleted = [.. old.Files.Select(file => $"src/data/{file}"), .. FindDescriptions(old)];
        ThrowIfSameFiles(old, [.. newFiles, .. copies.Keys], newName);
        string[] changed = [];

        FileChanges.Make(changes =>
        {
            foreach ((string path, byte[] contents) in copies)
            {
                changes.Write(project.Game.GetPath(path), contents);
            }

            foreach (string path in deleted)
            {
                changes.Delete(Path.Combine(project.Folder, path));
            }

            changed = ChangeNames(names, deleted, changes);
        });
        return new SwapResult([.. names.Values.Distinct()], changed, deleted, missing, []);
    }

    /// <summary>The files of the stand-in are deleted, so none of them can take its place. Windows does not care about large and small letters.</summary>
    private static void ThrowIfSameFiles(StandIn old, string[] newFiles, string newName)
    {
        if (old.Files.Intersect(newFiles, StringComparer.OrdinalIgnoreCase).Any())
        {
            throw new StandInException($"Nothing was swapped. '{newName}' is {old.Name} itself. Name another picture or file.");
        }
    }

    private static string? FindSchemaName(string json)
    {
        return JsonTextPatch.Find(json, DataFileShape.SchemaProperty)?.Trim('"').Split('/')[^1];
    }

    private static string[] FindMovements(string json)
    {
        return JsonNode.Parse(json)?["animations"] is JsonObject movements ? [.. movements.Select(movement => movement.Key)] : [];
    }

    /// <summary>Gives the files with the same name and different endings, such as a picture with its movements, or null when there is none.</summary>
    private string[]? FindInGame(string newName)
    {
        string dataFolder = project.Game.DataFolder;
        string path = new[] { project.Game.GetPath(newName), Path.GetFullPath(newName) }.FirstOrDefault(File.Exists) ?? "";
        string name = path.Length == 0 ? ".." : Path.GetRelativePath(dataFolder, path).Replace('\\', '/');

        if (name.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(name))
        {
            return path.Length == 0
                ? null
                : throw new StandInException($"'{path}' is not in the data folder of the game. Put it into {dataFolder} first, in a folder of your choice.");
        }

        return [.. Directory.EnumerateFiles(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path) + ".*")
            .Select(file => Path.GetRelativePath(dataFolder, file).Replace('\\', '/'))];
    }

    private string[] FindInLibrary(string newName, bool canReplace, Dictionary<string, byte[]> copies, out string[] inTheWay)
    {
        LibraryPictures shelf = LibraryPictures.Load(library);

        if (shelf.FindByName(newName) is not LibraryPicture picture)
        {
            IReadOnlyList<string> similar = shelf.FindSimilarNames(newName);
            string nearest = similar.Count == 0 ? "" : $" Did you mean {string.Join(", ", similar)}?";
            throw new StandInException(
                $"There is no picture '{newName}' in the library, and no such file in the data folder of {project.Game.Title}.{nearest} "
                    + "The pictures command without anything after it lists them all.");
        }

        if (picture.IsReserved)
        {
            throw new StandInException(
                $"'{picture.Name}' is one of our main characters, and those belong to our own stories. Choose another picture. If this game is one of "
                    + "our stories, copy it with the pictures command first, and then name its file here.");
        }

        CopiedFile[] files = [.. picture.FileNames.Select(name => new CopiedFile(name, library.ReadBytes(name)))];
        inTheWay = canReplace
            ? []
            : [.. files.Where(file => File.Exists(project.Game.GetPath(file.Name)) && !project.Game.Has(file)).Select(file => file.Name)];

        if (inTheWay.Length > 0)
        {
            return [];
        }

        foreach (CopiedFile file in files)
        {
            copies[file.Name] = project.Game.Adapt(file, PictureFiles.PiecesSchema);
        }

        return [.. files.Select(file => file.Name).Where(name => Path.GetFileNameWithoutExtension(name) == picture.Name)];
    }

    /// <summary>Finds the new file for each old one that something names, by its ending.</summary>
    private Dictionary<string, string> PairFiles(StandIn old, string[] newFiles, string newName)
    {
        Dictionary<string, string> names = [];

        foreach (string file in old.Files)
        {
            string extension = Path.GetExtension(file);

            if (newFiles.FirstOrDefault(other => Path.GetExtension(other) == extension) is string match)
            {
                names[file] = match;
            }
            else if (old.Uses.Any(use => use.Text.Contains($"\"{file}\"", StringComparison.Ordinal)))
            {
                throw new StandInException(
                    $"Nothing was swapped. {old.Name} is a {extension} file, and '{newName}' has none. {DescribeNeed(extension)}");
            }
        }

        return names;
    }

    private static string DescribeNeed(string extension)
    {
        return extension switch
        {
            ".json" => "The game asks for movements here, so choose somebody who moves, such as smith.",
            ".png" or ".jpg" => "Choose a picture.",
            _ => $"Put a {extension} file into the data folder of the game, and name it here.",
        };
    }

    /// <summary>A file with movements can only take the place of another one. What the game may ask for and not find is worth a sentence.</summary>
    private string[] CompareMovements(Dictionary<string, string> names, Dictionary<string, byte[]> copies)
    {
        foreach ((string oldFile, string newFile) in names.Where(pair => Path.GetExtension(pair.Key) == ".json"))
        {
            string oldText = File.ReadAllText(project.Game.GetPath(oldFile));
            string newText = copies.TryGetValue(newFile, out byte[]? copy) ? Encoding.UTF8.GetString(copy) : File.ReadAllText(project.Game.GetPath(newFile));

            if (FindSchemaName(oldText) != FindSchemaName(newText))
            {
                throw new StandInException(
                    $"Nothing was swapped. {Path.GetFileName(oldFile)} follows {FindSchemaName(oldText)}, and {Path.GetFileName(newFile)} follows "
                        + $"{FindSchemaName(newText)}, so the game could not read it.");
            }

            return [.. FindMovements(oldText).Where(movement => !FindMovements(newText).Any(other =>
                other == movement || other.StartsWith(movement + "-", StringComparison.Ordinal)))];
        }

        return [];
    }

    /// <summary>The sounds command would make the old sound again from its description.</summary>
    private IEnumerable<string> FindDescriptions(StandIn old)
    {
        return old.Files.Where(file => file.EndsWith(".wav", StringComparison.Ordinal))
            .Select(file => $"src/{Path.ChangeExtension(file, ".json")}")
            .Where(path => File.Exists(Path.Combine(project.Folder, path)));
    }

    /// <summary>Changes the names in the code, the data and the tests. They stand in quotes everywhere, as paths from the data folder.</summary>
    private string[] ChangeNames(Dictionary<string, string> names, string[] deleted, FileChanges changes)
    {
        List<string> changed = [];

        foreach (string path in FindTexts())
        {
            string before = File.ReadAllText(path);
            string after = names.Aggregate(before, (text, pair) => text.Replace($"\"{pair.Key}\"", $"\"{pair.Value}\"", StringComparison.Ordinal));

            if (after != before)
            {
                changes.Write(path, Encoding.UTF8.GetBytes(after));
                changed.Add(Path.GetRelativePath(project.Folder, path).Replace('\\', '/'));
            }
        }

        return [.. changed.Except(deleted)];
    }

    private string[] FindTexts()
    {
        return [.. new[] { project.SourceFolder, project.TestsFolder }.Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Where(path => Path.GetExtension(path) is ".cs" or ".json"
                    && !Path.GetRelativePath(folder, path).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj")))];
    }
}
