// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Cli.New;
using Shvlchck.Core.Data;

namespace Shvlchck.Cli.Places;

/// <summary>Copies a place of Common Ground into a game: everything that it needs, or nothing.</summary>
internal sealed class PlaceCopy
{
    private const string SpaceList = "SpaceList.cs";
    private const string Input = "input.json";
    private const string Menus = "menus.json";
    private const string SettingsPage = "settings-page.json";

    private readonly CommonGround commonGround;
    private readonly PlaceNeeds needs;
    private readonly GameProject project;

    /// <param name="commonGround">Where the place comes from.</param>
    /// <param name="needs">What it needs.</param>
    /// <param name="project">The game that gets it.</param>
    public PlaceCopy(CommonGround commonGround, PlaceNeeds needs, GameProject project)
    {
        this.commonGround = commonGround;
        this.needs = needs;
        this.project = project;
    }

    /// <summary>Copies the place.</summary>
    /// <param name="canReplace">Whether the files of the place may be replaced when the game has others with the same names.</param>
    /// <returns>How many files are new or different now.</returns>
    /// <exception cref="PlaceException">The place is there already, or something is in the way. The game is as it was.</exception>
    public int Copy(bool canReplace)
    {
        string list = ReadSpaceList();
        bool isInList = GameEdits.HasPlace(list, needs.Place);

        if (isInList && !canReplace)
        {
            throw new PlaceException(
                $"Nothing was copied, because {project.Game.Title} has the place {needs.Place.Name} already. "
                    + $"Add {AddCommand.ReplaceOption} at the end to get the original again. That loses your changes to its files.");
        }

        Dictionary<string, byte[]> own = CreateOwnFiles();
        string[] inTheWay = [.. own.Where(file => File.Exists(file.Key) && !IsSame(file.Key, file.Value)).Select(file => file.Key)];

        if (inTheWay.Length > 0 && !canReplace)
        {
            throw new PlaceException(
                $"Nothing was copied, because {project.Game.Title} has other files with these names: {string.Join(", ", inTheWay)}. "
                    + $"Add {AddCommand.ReplaceOption} at the end to replace them, which cannot be undone.");
        }

        IEnumerable<KeyValuePair<string, byte[]>> changed = own.Where(file => !File.Exists(file.Key) || !IsSame(file.Key, file.Value))
            .Concat(CreateSharedFiles().Where(file => !File.Exists(file.Key)))
            .Concat(CreateEdits(list, isInList).Where(file => !IsSame(file.Key, file.Value)));
        return Write([.. changed]);
    }

    private static int Write(IReadOnlyCollection<KeyValuePair<string, byte[]>> files)
    {
        FileChanges.Make(changes =>
        {
            foreach ((string path, byte[] contents) in files)
            {
                changes.Write(path, contents);
            }
        });
        return files.Count;
    }

    /// <summary>The dates in C# files and the ends of lines do not count.</summary>
    private static bool IsSame(string path, byte[] contents)
    {
        byte[] present = File.ReadAllBytes(path);
        return present.AsSpan().SequenceEqual(contents)
            || (Path.GetExtension(path) is ".cs" or ".json" && Simplify(present) == Simplify(contents));
    }

    private static string Simplify(byte[] contents)
    {
        return CodeDates.Remove(Encoding.UTF8.GetString(contents).TrimStart('\uFEFF').ReplaceLineEndings("\n"));
    }

    private string ReadSpaceList()
    {
        string path = Path.Combine(project.SourceFolder, SpaceList);
        return File.Exists(path)
            ? File.ReadAllText(path)
            : throw new PlaceException(
                $"{project.Game.Title} has no src/{SpaceList}, so there is no list for the place. The add command works with games that the new command "
                    + "made since version 27.1.0.17.");
    }

    /// <summary>The files that belong only to this place. Somebody who changed one of them has to say that it may be replaced.</summary>
    private Dictionary<string, byte[]> CreateOwnFiles()
    {
        Dictionary<string, byte[]> files = [];
        string source = $"{CommonGround.GameFolder}/src";

        foreach (string path in needs.Code)
        {
            files[GetFullPath(project.SourceFolder, path)] = AdaptCode(source, path);
        }

        foreach (string path in needs.Data)
        {
            files[project.Game.GetPath(path)] = AdaptData(path);
        }

        foreach (string name in needs.Schemas)
        {
            files[GetFullPath(project.SourceFolder, $"schemas/{name}")] = ToBytes(PlaceText.AdaptData(commonGround.ReadText(source, $"schemas/{name}"))
                .Replace("{back-to-map}", "{pause}", StringComparison.Ordinal));
        }

        if (Directory.Exists(project.TestsFolder))
        {
            foreach (string path in needs.Tests)
            {
                files[GetFullPath(project.TestsFolder, path)] = AdaptCode(CommonGround.TestsFolder, path);
            }
        }

        return files;
    }

    /// <summary>The files that several places use. When the game has one already, it keeps its own.</summary>
    private Dictionary<string, byte[]> CreateSharedFiles()
    {
        Dictionary<string, byte[]> files = needs.SharedData.ToDictionary(project.Game.GetPath, AdaptData);

        foreach (string path in needs.Sounds)
        {
            string fullPath = GetFullPath(project.SourceFolder, path);
            files[fullPath] = AdaptSchema(fullPath, commonGround.ReadText($"{CommonGround.GameFolder}/src", path));
        }

        return files;
    }

    private Dictionary<string, byte[]> CreateEdits(string list, bool isInList)
    {
        Dictionary<string, byte[]> files = new()
        {
            [Path.Combine(project.SourceFolder, SpaceList)] = ToBytes(isInList ? list : GameEdits.AddPlace(list, needs)),
        };
        Edit(Input, (input, common) => GameEdits.AddActions(input, common, needs.Actions));
        Edit(Menus, (menus, common) => GameEdits.AddKeyLines(menus, common, needs.Actions));
        Edit(SettingsPage, (page, common) => GameEdits.AddSettings(page, common, needs.Settings));
        string[] missing = [.. needs.Libraries.Where(library => !project.Game.Uses(library))];

        if (missing.Length > 0)
        {
            files[project.ProjectFile] = ToBytes(GameEdits.AddLibraries(File.ReadAllText(project.ProjectFile), missing));
        }

        return files;

        void Edit(string name, Func<string, string, string> change)
        {
            string path = project.Game.GetPath(name);

            if (File.Exists(path))
            {
                files[path] = ToBytes(change(File.ReadAllText(path), commonGround.ReadText($"{CommonGround.GameFolder}/src/data", name)));
            }
        }
    }

    private byte[] AdaptCode(string folder, string path)
    {
        return ToBytes(PlaceText.AdaptCode(commonGround.ReadText(folder, path), project.Code));
    }

    private byte[] AdaptData(string path)
    {
        string folder = $"{CommonGround.GameFolder}/src/data";
        return path.EndsWith(".json", StringComparison.Ordinal)
            ? AdaptSchema(project.Game.GetPath(path), PlaceText.AdaptData(commonGround.ReadText(folder, path)))
            : File.ReadAllBytes(commonGround.GetPath(folder, path));
    }

    /// <summary>The schemas of the place have the same way in every game. Those of the engine are somewhere else when the game has a folder of its own.</summary>
    private byte[] AdaptSchema(string path, string json)
    {
        string? way = JsonTextPatch.Find(json, DataFileShape.SchemaProperty)?.Trim('"');

        if (way is null || needs.Schemas.Contains(way.Split('/')[^1]))
        {
            return ToBytes(json);
        }

        string newWay = Path.GetRelativePath(Path.GetDirectoryName(path)!, project.Game.FindSchema(way.Split('/')[^1])).Replace('\\', '/');
        return ToBytes(JsonTextPatch.Set(json, [DataFileShape.SchemaProperty], JsonTextPatch.Quote(newWay)));
    }

    private static string GetFullPath(string folder, string path)
    {
        return Path.Combine(folder, path.Replace('/', Path.DirectorySeparatorChar));
    }

    private static byte[] ToBytes(string text)
    {
        return Encoding.UTF8.GetBytes(text);
    }
}
