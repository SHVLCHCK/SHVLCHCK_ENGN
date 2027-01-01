// 270101_code
// 270101_documentation
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Shvlchck.Cli.New;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Cli.Places;

/// <summary>Common Ground, our game with a place for each system of the engine. New games copy places from it.</summary>
/// <remarks>
/// What a place needs is found in its code and data each time, so nobody keeps a list, and a new place needs no change here.
/// </remarks>
internal sealed partial class CommonGround
{
    /// <summary>The folder of the game, from the engine's folder.</summary>
    public const string GameFolder = "games/Spaces";

    /// <summary>The folder of its tests, from the engine's folder.</summary>
    public const string TestsFolder = "tests/Shvlchck.Spaces.Tests";

    /// <summary>The namespace of all its code.</summary>
    public const string RootNamespace = "Shvlchck.Games.Spaces";

    private const string StandInLibrary = "src/Shvlchck.Placeholders";

    /// <summary>It knows all kinds of stand-ins, so naming it does not say which ones a place uses.</summary>
    private const string AllPainters = "PlaceholderPainters";

    /// <summary>Every game has these already, because the menus need them.</summary>
    private const string MenuActions = "menu-";

    /// <summary>Only Common Ground has a map.</summary>
    private const string MapAction = "back-to-map";

    private static readonly (string Library, string Setting)[] LibrarySettings =
    [
        ("Shvlchck.Music", "musicVolume"),
        ("Shvlchck.Voices", "voicesVolume"),
    ];

    private readonly string engineFolder;
    private readonly string source;
    private readonly string data;
    private readonly string[] dataFiles;
    private readonly string[] actions;
    private readonly string[] libraries;

    /// <summary>The stand-ins that the tools of a place give, and the type of each, such as <c>Blocks</c> and <c>BlockPainter</c>.</summary>
    private readonly Dictionary<string, string> painters;

    private readonly (string Code, string[] Types)[] standIns;

    /// <param name="engineFolder">The engine's repository.</param>
    public CommonGround(string engineFolder)
    {
        this.engineFolder = engineFolder;
        source = Path.Combine(engineFolder, GameFolder, "src");
        data = Path.Combine(source, "data");
        dataFiles = FindFiles(data, "*");
        actions = [.. ReadJson("input.json")["actions"]!.AsObject().Select(action => action.Key)
            .Where(action => action != MapAction && !action.StartsWith(MenuActions, StringComparison.Ordinal))];
        libraries = [.. References().Matches(File.ReadAllText(Path.Combine(source, "Spaces.csproj"))).Select(library => library.Value)];
        painters = ToolPainters().Matches(File.ReadAllText(Path.Combine(source, "Shared", "SpaceTools.cs")))
            .ToDictionary(painter => painter.Groups["name"].Value, painter => painter.Groups["type"].Value);
        standIns = [.. FindFiles(Path.Combine(engineFolder, StandInLibrary), "*.cs")
            .Select(file => File.ReadAllText(Path.Combine(engineFolder, StandInLibrary, file)))
            .Select(code => (code, CodeTypes.Find(code.ReplaceLineEndings("\n")).ToArray()))];
        Places = ReadPlaces();
    }

    /// <summary>Gets all places that somebody has built, in the order of the map.</summary>
    public IReadOnlyList<Place> Places { get; }

    /// <summary>Finds a place by its name.</summary>
    /// <exception cref="PlaceException">There is none. The message names similar ones.</exception>
    public Place Find(string name)
    {
        string wanted = name.Trim('/').ToLowerInvariant();

        if (Places.FirstOrDefault(place => place.Name == wanted) is Place found)
        {
            return found;
        }

        string[] similar = FindSimilar(wanted);
        string nearest = similar.Length == 0 ? "" : $" Did you mean {string.Join(", ", similar)}?";
        throw new PlaceException($"Common Ground has no place '{name}'.{nearest} The add command without a name lists them all.");
    }

    /// <summary>Reads a text file of the game or its tests, with line endings of a single character.</summary>
    public string ReadText(string folder, string path)
    {
        return File.ReadAllText(GetPath(folder, path)).ReplaceLineEndings("\n");
    }

    /// <summary>Gives the whole path of a file of the game or its tests.</summary>
    public string GetPath(string folder, string path)
    {
        return Path.Combine(engineFolder, folder, path);
    }

    /// <summary>Reads a file in the data folder of the game.</summary>
    public JsonNode ReadJson(string name)
    {
        return JsonNode.Parse(File.ReadAllText(Path.Combine(data, name)))!;
    }

    /// <summary>Finds everything that a place needs.</summary>
    public PlaceNeeds FindNeeds(Place place)
    {
        string[] code = [.. FindFiles(Path.Combine(source, place.CodeFolder), "*.cs").Select(file => $"{place.CodeFolder}/{file}")];
        string allCode = string.Concat(code.Select(file => ReadText($"{GameFolder}/src", file)));
        string placeNamespace = FindNamespace(place, code);
        string[] used = [.. libraries.Where(library => Regex.IsMatch(allCode, $@"(?m)^using {Regex.Escape(library)}[;.]"))];

        string[] ownData = [.. dataFiles.Where(file => IsOwnData(file, place))];
        string standInCode = FindStandInCode(allCode);
        string[] allData = FindNamedData(allCode + standInCode, ownData);
        string dataTexts = string.Concat(allData.Where(IsJson).Select(file => File.ReadAllText(Path.Combine(data, file))));

        return new PlaceNeeds
        {
            Place = place,
            Namespace = placeNamespace,
            Code = code,
            Tests = FindTests(place, placeNamespace),
            Data = ownData,
            SharedData = [.. allData.Except(ownData)],
            Schemas = FindSchemas(allCode, dataTexts),
            Sounds = [.. allData.Select(file => Path.ChangeExtension(file, ".json"))
                .Where(file => file.StartsWith("sounds/", StringComparison.Ordinal) && File.Exists(Path.Combine(source, file)))],
            Actions = [.. actions.Where(action => NamesAction(action, allCode + ReadInputOfLibraries(used), dataTexts))],
            Libraries = used,
            Settings = [.. LibrarySettings.Where(setting => used.Contains(setting.Library)).Select(setting => setting.Setting)],
        };
    }

    private static bool IsJson(string path)
    {
        return path.EndsWith(".json", StringComparison.Ordinal);
    }

    private static bool IsOwnData(string file, Place place)
    {
        return file.StartsWith($"{place.Name}/", StringComparison.Ordinal);
    }

    /// <summary>Code names an action in quotes, and a text for the player names it in braces.</summary>
    private static bool NamesAction(string action, string code, string dataTexts)
    {
        return code.Contains($"\"{action}\"", StringComparison.Ordinal) || dataTexts.Contains($"{{{action}}}", StringComparison.Ordinal);
    }

    /// <summary>Finds files below a folder by their paths from it with slashes, without what a build made.</summary>
    private static string[] FindFiles(string folder, string pattern)
    {
        return [.. Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/'))
            .Where(path => !path.StartsWith("bin/", StringComparison.Ordinal) && !path.StartsWith("obj/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>Gives the names that share the most words with a wrong one.</summary>
    private string[] FindSimilar(string wanted)
    {
        string[] words = [.. wanted.Split('/', '-').Where(word => word.Length > 3)];
        (string Name, int Shared)[] counted = [.. Places.Select(place => (place.Name, place.Name.Split('/', '-').Intersect(words).Count()))];
        int most = counted.Max(place => place.Shared);
        return most == 0 ? [] : [.. counted.Where(place => place.Shared == most).Select(place => place.Name)];
    }

    /// <summary>Two places can have the same title below different headings on the map. In a game, they stand in one list.</summary>
    private Place[] ReadPlaces()
    {
        string list = File.ReadAllText(Path.Combine(source, "SpaceList.cs"));
        Dictionary<string, string> titles = Entries().Matches(list).ToDictionary(entry => entry.Groups["name"].Value, entry => entry.Groups["title"].Value);
        return [.. BuiltEntries().Matches(list).Select(entry => new Place(
            entry.Groups["name"].Value, FindTitle(entry.Groups["name"].Value, titles), entry.Groups["about"].Value, entry.Groups["type"].Value))];
    }

    private static string FindTitle(string name, Dictionary<string, string> titles)
    {
        string title = titles[name];
        return titles.Values.Count(other => other == title) > 1
            ? $"{titles[name.Split('/')[0]]}: {char.ToLowerInvariant(title[0])}{title[1..]}"
            : title;
    }

    private string FindNamespace(Place place, string[] code)
    {
        string declaring = code.Select(file => ReadText($"{GameFolder}/src", file)).First(text => CodeTypes.Find(text).Contains(place.TypeName));
        return Namespace().Match(declaring).Value;
    }

    /// <summary>A test belongs to a place when it is in the folder for its heading, and uses no other place.</summary>
    private string[] FindTests(Place place, string placeNamespace)
    {
        string folder = Path.Combine(engineFolder, TestsFolder, place.TopFolder);
        return !Directory.Exists(folder)
            ? []
            : [.. FindFiles(folder, "*.cs").Select(file => $"{place.TopFolder}/{file}").Where(file =>
                UsedNamespaces().Matches(ReadText(TestsFolder, file)).Select(used => used.Value).Where(used => used != "Shared").ToArray() is [string only]
                && only == placeNamespace)];
    }

    /// <summary>Gives the code of the stand-ins that a place draws with. The library stays in the engine, but it reads data files of the game.</summary>
    private string FindStandInCode(string placeCode)
    {
        HashSet<string> words = GameCode.FindWords(placeCode);
        words.UnionWith(FindPainters(placeCode, "ools"));
        List<(string Code, string[] Types)> left = [.. standIns.Where(file => !file.Types.Contains(AllPainters))];
        string found = "";

        while (left.FirstOrDefault(file => file.Types.Any(words.Contains)) is (string code, string[]) next)
        {
            left.Remove(next);
            words.UnionWith(GameCode.FindWords(CommentLines().Replace(code, "")));
            words.UnionWith(FindPainters(code, "painters"));
            found += code;
        }

        return found;
    }

    /// <summary>Finds the types of the painters that code asks for through a variable, such as <c>painters.Blocks</c>.</summary>
    private IEnumerable<string> FindPainters(string code, string variable)
    {
        return painters.Where(painter => code.Contains($"{variable}.{painter.Key}", StringComparison.Ordinal)).Select(painter => painter.Value);
    }

    /// <summary>Finds the data files that code names, those that they name, and so on.</summary>
    private string[] FindNamedData(string code, IEnumerable<string> ownData)
    {
        SortedSet<string> found = new(ownData, StringComparer.Ordinal);
        Queue<string> toRead = new([code, .. found.Where(IsJson).Select(ReadData)]);

        while (toRead.TryDequeue(out string? text))
        {
            HashSet<string> named = [.. QuotedTexts().Matches(text).Select(quoted => quoted.Value)];

            foreach (string file in dataFiles.Where(file => named.Contains(file) && found.Add(file)))
            {
                if (IsJson(file))
                {
                    toRead.Enqueue(ReadData(file));
                }
            }
        }

        return [.. found];
    }

    private string ReadData(string name)
    {
        return File.ReadAllText(Path.Combine(data, name));
    }

    /// <summary>A data file leads to its schema, and a record in the code has the name of its schema. Some are only for files that the player gets.</summary>
    private string[] FindSchemas(string code, string dataTexts)
    {
        HashSet<string> named = [.. QuotedTexts().Matches(code).Select(quoted => $"{quoted.Value}.schema.json")];
        named.UnionWith(SchemaNames().Matches(dataTexts).Select(schema => schema.Value));
        return [.. FindFiles(Path.Combine(source, "schemas"), "*.json").Where(named.Contains)];
    }

    /// <summary>A library can ask for actions too, such as the pages of the bag. Only its files that get the input count.</summary>
    private string ReadInputOfLibraries(IEnumerable<string> used)
    {
        return string.Concat(used.Select(library => Path.Combine(engineFolder, "src", library))
            .SelectMany(folder => FindFiles(folder, "*.cs").Select(file => File.ReadAllText(Path.Combine(folder, file))))
            .Where(code => code.Contains("InputState", StringComparison.Ordinal)));
    }

    [GeneratedRegex("""new\(\s*"(?<name>[a-z0-9/-]+)",\s*"(?<title>[^"]+)",\s*"(?<about>[^"]+)"[,)]""")]
    private static partial Regex Entries();

    [GeneratedRegex("""new\(\s*"(?<name>[a-z0-9/-]+)",\s*"[^"]+",\s*"(?<about>[^"]+)",\s*tools => new (?<type>\w+)\(tools\)\)""")]
    private static partial Regex BuiltEntries();

    [GeneratedRegex(@"(?<=/)Shvlchck\.\w+(?=\.csproj)")]
    private static partial Regex References();

    [GeneratedRegex(@"(?m)^    public (?<type>\w+) (?<name>\w+) => Placeholders\.")]
    private static partial Regex ToolPainters();

    [GeneratedRegex(@"(?<=(^|\n)namespace Shvlchck\.Games\.Spaces\.)[\w.]+")]
    private static partial Regex Namespace();

    [GeneratedRegex(@"(?<=(^|\n)using Shvlchck\.Games\.Spaces\.)[\w.]+")]
    private static partial Regex UsedNamespaces();

    [GeneratedRegex(@"(?m)^ *//.*$")]
    private static partial Regex CommentLines();

    [GeneratedRegex("""(?<=")[^"\\\r\n]+(?=")""")]
    private static partial Regex QuotedTexts();

    [GeneratedRegex("""(?<="\$schema": "[^"]*/)[\w.-]+\.schema\.json(?=")""")]
    private static partial Regex SchemaNames();
}
