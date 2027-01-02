// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.PictureLibrary;

/// <summary>Finds everything in a game that only stands in for real pictures and sounds.</summary>
/// <remarks>There are two kinds: files whose names begin with <c>placeholder_</c>, and lines that draw with the library Shvlchck.Placeholders.</remarks>
internal sealed partial class StandInFinder
{
    /// <summary>What the name of every file begins with that stands in for another.</summary>
    public const string Prefix = "placeholder_";

    /// <summary>The part of the guide that shows how a picture takes the place of a block.</summary>
    public const string GuideSection = "A picture instead of a block";

    private const string Library = "Shvlchck.Placeholders";
    private const string Json = ".json";

    /// <summary>These draw lines and bars that explain something. They do not stand in for a picture.</summary>
    private static readonly string[] Explanations = ["DrawLine", "DrawGridLine", "DrawGridLines", "DrawFrame", "DrawRing", "DrawHealth"];

    private static readonly string[] OutputFolders = ["bin", "obj"];

    private readonly string engineFolder;
    private readonly string gameFolder;
    private readonly string sourceFolder;
    private readonly string dataFolder;

    /// <param name="engineFolder">The engine's repository.</param>
    /// <param name="sourceFolder">The folder with the code of the game, which holds the data folder.</param>
    public StandInFinder(string engineFolder, string sourceFolder)
    {
        this.engineFolder = engineFolder;
        this.sourceFolder = sourceFolder;
        gameFolder = Path.GetDirectoryName(sourceFolder)!;
        dataFolder = Path.Combine(sourceFolder, "data");
    }

    /// <summary>Finds the pictures, sounds, songs and fonts that stand in for others.</summary>
    public IReadOnlyList<StandIn> FindFiles()
    {
        (string Path, string[] Lines)[] texts = ReadTexts();
        return [.. FindMarkedFiles().GroupBy(RemoveExtension).Where(files => files.Any(file => !IsJson(file)))
            .Select(files => new StandIn(Path.GetFileName(files.Key), [.. files], FindUses(texts, [.. files])))];
    }

    /// <summary>Finds the files with the beginning of a stand-in that hold only numbers and texts. They are as real as they get when somebody has changed them.</summary>
    public IReadOnlyList<string> FindValues()
    {
        return [.. FindMarkedFiles().GroupBy(RemoveExtension).Where(files => files.All(IsJson)).SelectMany(files => files)];
    }

    /// <summary>Finds the lines that draw blocks where the game has no pictures yet.</summary>
    public IReadOnlyList<GameLine> FindDrawing()
    {
        string libraryFolder = Path.Combine(engineFolder, "src", Library);

        if (!Directory.Exists(libraryFolder))
        {
            return [];
        }

        Regex drawing = CreateDrawingPattern(libraryFolder);
        return [.. ReadTexts()
            .Where(text => text.Path.EndsWith(".cs", StringComparison.Ordinal) && text.Lines.Contains($"using {Library};"))
            .SelectMany(text => FindLines(text, drawing.IsMatch))];
    }

    private static bool IsJson(string path)
    {
        return path.EndsWith(Json, StringComparison.Ordinal);
    }

    private static string RemoveExtension(string path)
    {
        return path[..^Path.GetExtension(path).Length];
    }

    private static IEnumerable<GameLine> FindLines((string Path, string[] Lines) text, Func<string, bool> isWanted)
    {
        return text.Lines.Index().Where(line => isWanted(line.Item)).Select(line => new GameLine(text.Path, line.Index + 1, line.Item.Trim()));
    }

    /// <summary>The file with the movements of a picture names the picture. That is no use of its own.</summary>
    private static GameLine[] FindUses((string Path, string[] Lines)[] texts, string[] files)
    {
        string[] quoted = [.. files.Select(file => $"\"{file}\"")];
        return [.. texts.Where(text => !files.Any(file => text.Path.EndsWith($"/data/{file}", StringComparison.Ordinal)))
            .SelectMany(text => FindLines(text, line => quoted.Any(name => line.Contains(name, StringComparison.Ordinal))))];
    }

    private IEnumerable<string> FindMarkedFiles()
    {
        return FindData(Prefix + "*")
            .Select(path => Path.GetRelativePath(dataFolder, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal);
    }

    /// <summary>A small program can have no data at all.</summary>
    private IEnumerable<string> FindData(string pattern)
    {
        return Directory.Exists(dataFolder) ? Directory.EnumerateFiles(dataFolder, pattern, SearchOption.AllDirectories) : [];
    }

    private (string Path, string[] Lines)[] ReadTexts()
    {
        return [.. Directory.EnumerateFiles(sourceFolder, "*.cs", SearchOption.AllDirectories)
            .Concat(FindData("*" + Json))
            .Select(path => (Path: Path.GetRelativePath(gameFolder, path).Replace('\\', '/'), FullPath: path))
            .Where(file => !file.Path.Split('/').Any(OutputFolders.Contains))
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .Select(file => (file.Path, File.ReadAllLines(file.FullPath)))];
    }

    /// <summary>The library says itself what draws: its methods such as DrawBlock, and its types with a method Draw, which are made once.</summary>
    private static Regex CreateDrawingPattern(string libraryFolder)
    {
        List<string> parts = [];

        foreach (string path in Directory.EnumerateFiles(libraryFolder, "*.cs"))
        {
            string code = File.ReadAllText(path).ReplaceLineEndings("\n");
            string[] methods = [.. DrawingMethods().Matches(code).Select(method => method.Value).Distinct().Except(Explanations)];
            parts.AddRange(methods.Where(method => method != "Draw").Select(method => $@"\.{method}\("));

            if (methods.Contains("Draw"))
            {
                parts.AddRange(CodeTypes.Find(code).Select(type => $@"\bnew {type}\("));
            }
        }

        return new Regex(string.Join('|', parts.Distinct()));
    }

    [GeneratedRegex(@"(?m)(?<=^    public [\w<>\[\]]+ )Draw\w*(?=\()")]
    private static partial Regex DrawingMethods();
}
