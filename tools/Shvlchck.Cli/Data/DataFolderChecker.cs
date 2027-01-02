// 270101_code
// 261229_documentation
using System.Text;
using System.Text.Json;
using Shvlchck.Audio;
using Shvlchck.Cli.Export;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Fonts;
using Shvlchck.Music;
using Shvlchck.Voices;

namespace Shvlchck.Cli.Data;

/// <summary>Checks every file in a game's data folder, and lists all the problems at once.</summary>
/// <remarks>
/// It does not know the C# types of the game. It reads the schema that each file names, which was made from the type, and
/// then uses the same checker as the game.
/// </remarks>
internal sealed class DataFolderChecker
{
    private const string SchemaAdvice =
        "The check command needs it to know what the file must look like, for example "
            + "\"$schema\": \"../../../../schemas/game.schema.json\".";

    /// <summary>Painting every letter shows whether all of them are good. The size does not matter for that.</summary>
    private const int FontCheckHeight = 16;

    private const string EditorFileAdvice =
        "This is a project of the Soundtrack Editor. In a game's data it needs a name with only lowercase letters, digits and "
            + $"hyphens that ends in {Song.FileExtension}, such as songs/castle{Song.FileExtension}. Rename the file. Nothing in it "
            + "needs to be changed.";

    private readonly string dataFolder;
    private readonly FolderSource source;
    private readonly DataFileIndex index;
    private readonly string schemaAdvice;

    /// <summary>The picture that game.json names as the icon, or null when there is none.</summary>
    private readonly string? iconName;
    private readonly Dictionary<string, DataFileShape> shapesByPath = [];
    private readonly VoiceChecker voices = new();
    private readonly SettingsPageChecker settingsPage = new();
    private readonly ManualChecker manual;
    private readonly CardFilesChecker cards;

    private DataFolderChecker(string dataFolder, FolderSource source)
    {
        this.dataFolder = dataFolder;
        this.source = source;
        index = new DataFileIndex(source.FileNames);
        manual = new ManualChecker(dataFolder, source);
        cards = new CardFilesChecker(dataFolder);
        schemaAdvice = "The check command needs it to know what the file must look like, for example "
            + $"\"$schema\": \"{FindSchemasFolder()}/game.schema.json\".";
        iconName = FindIconName();
    }

    /// <summary>Checks a folder. The problems name the files the way the folder was named.</summary>
    public static DataFolderReport Check(string dataFolder)
    {
        using FolderSource source = new(dataFolder);
        DataFolderChecker checker = new(dataFolder, source);
        List<DataProblem> problems = [.. source.FileNames.SelectMany(checker.CheckFile)];

        if (!source.FileNames.Contains(GameFile.FileName))
        {
            string advice = checker.index.FindMistake(GameFile.FileName)!.Message;
            problems.Insert(0, new DataProblem(
                checker.Describe(GameFile.FileName), null, $"Every game needs this file. {advice}"));
        }

        (IReadOnlyList<DataProblem> voiceProblems, IReadOnlyList<DataProblem> warnings) = checker.voices.Compare();
        IEnumerable<DataProblem> pageProblems = checker.settingsPage.FindMistakes(checker.voices.HasVoices)
            .Concat(checker.manual.FindMistakes())
            .Concat(checker.cards.FindMistakes());
        return new DataFolderReport(source.FileNames.Count, [.. problems, .. pageProblems, .. voiceProblems], warnings);
    }

    private IEnumerable<DataProblem> CheckFile(string name)
    {
        if (name.EndsWith(Song.EditorFileExtension, StringComparison.OrdinalIgnoreCase))
        {
            return [new DataProblem(Describe(name), null, EditorFileAdvice)];
        }

        IEnumerable<DataProblem> nameProblems = DataNames.FindMistake(name) is string mistake
            ? [new DataProblem(Describe(name), null, $"{mistake} Rename the file.")]
            : [];

        // The ending is compared in lowercase, so that a file with a wrong name is still checked.
        IEnumerable<DataProblem> contentProblems = Path.GetExtension(name).ToLowerInvariant() switch
        {
            // The voice editor made this file, so it names no schema.
            ".json" when VoiceBank.IsVoicesFile(name) =>
                CheckByReading(name, contents => voices.AddVoices(contents, name, Describe(name))),
            ".json" => CheckJson(name, source.Read(name)),
            ".png" or ".jpg" => CheckByReading(name, contents => ReadPicture(contents, name)),
            ".ttf" => CheckByReading(name, contents => TrueTypePainter.PaintFile(contents, name, FontCheckHeight)),
            ".wav" => CheckByReading(name, contents => Sound.FromWav(contents, name)),
            Song.FileExtension => CheckByReading(name, contents => Song.Read(contents, name, Describe(name))),
            _ => [],
        };

        return nameProblems.Concat(contentProblems);
    }

    private void ReadPicture(byte[] contents, string name)
    {
        Image picture = Image.Read(contents, name);

        if (name == iconName && GameIcon.FindMistake(picture) is string mistake)
        {
            throw new ShvlchckException(DataErrorCodes.MistakeInFile, mistake);
        }
    }

    /// <summary>Reads a picture, a sound, a song or voices the way the game does it.</summary>
    private IEnumerable<DataProblem> CheckByReading(string name, Action<byte[]> read)
    {
        try
        {
            read(source.Read(name));
            return [];
        }
        catch (ShvlchckException exception)
        {
            return exception.Problems.Count > 0
                ? exception.Problems
                : [new DataProblem(Describe(name), null, exception.Message)];
        }
    }

    private IEnumerable<DataProblem> CheckJson(string name, byte[] contents)
    {
        string displayName = Describe(name);

        if (DataFileChecker.FindTextProblem(contents, displayName) is DataProblem textProblem)
        {
            return [textProblem];
        }

        (DataFileShape? shape, string? schemaMistake) = FindShape(name, contents);

        // The engine knows this format itself, so a problem with the schema does not hide the other ones.
        shape = name == GameFile.FileName ? GameFile.Format.Shape : shape;
        IEnumerable<DataProblem> schemaProblems = schemaMistake is null
            ? []
            : [new DataProblem(displayName, FindSchemaLine(contents), schemaMistake)];
        IReadOnlyList<DataProblem> otherProblems = shape is null
            ? []
            : DataFileChecker.Check(contents, displayName, shape, index);

        if (shape is not null)
        {
            cards.AddFile(name, shape, otherProblems.Count > 0);
        }

        if (shape is not null && otherProblems.Count == 0)
        {
            // Only game.json itself counts. Another file of the same kind, such as a copy that was kept, says nothing about the game.
            if (name == GameFile.FileName || shape.Name != GameFile.Format.Shape.Name)
            {
                settingsPage.AddFile(contents, displayName, shape);
                manual.AddFile(contents, displayName, shape);
            }

            otherProblems = shape.Name == EffectFile.Format.Shape.Name
                ? CheckEffect(name, contents, displayName)
                : voices.AddFile(contents, displayName, shape);
        }

        return schemaProblems.Concat(otherProblems);
    }

    /// <summary>Finds what a schema cannot say about an effect, also in the files that it names as its sounds.</summary>
    private IReadOnlyList<DataProblem> CheckEffect(string name, byte[] contents, string displayName)
    {
        IReadOnlyList<DataProblem> problems = EffectChecker.CheckMeaning(contents, displayName);
        return problems.Count > 0
            ? problems
            : [.. EffectShelf.FindWrongSounds(EffectShelf.Create(name, contents), source.Read).Select(problem => problem with { FileName = displayName })];
    }

    /// <summary>Reads the schema that the file names. Returns the shape, or what is wrong.</summary>
    private (DataFileShape? Shape, string? Mistake) FindShape(string name, byte[] contents)
    {
        string? schemaPath = ReadText(contents, DataFileShape.SchemaProperty);

        if (schemaPath is null)
        {
            return (null, $"'{DataFileShape.SchemaProperty}' is missing. It must be the path to the file's schema. {schemaAdvice}");
        }

        string fileFolder = Path.GetDirectoryName(Path.Combine(dataFolder, name))!;
        string fullPath = Path.GetFullPath(Path.Combine(fileFolder, schemaPath));

        if (!File.Exists(fullPath))
        {
            return (null,
                $"'{DataFileShape.SchemaProperty}' is \"{schemaPath}\", but there is no file '{fullPath}'. Write the path from this "
                    + "file's folder to the schema.");
        }

        try
        {
            if (!shapesByPath.TryGetValue(fullPath, out DataFileShape? shape))
            {
                shape = SchemaReader.Read(File.ReadAllBytes(fullPath));
                shapesByPath.Add(fullPath, shape);
            }

            return (shape, null);
        }
        catch (FormatException exception)
        {
            return (null,
                $"The schema '{fullPath}' cannot be used. {exception.Message} Make it from the C# type with DataFormat.CreateSchema, "
                    + "and do not change it by hand.");
        }
    }

    /// <summary>Gives the way from the data folder to the engine's schemas. A game in a folder of its own has a copy of them.</summary>
    private string FindSchemasFolder()
    {
        const string CopyInGame = "../../engine/schemas";
        return Directory.Exists(Path.Combine(dataFolder, CopyInGame)) ? CopyInGame : "../../../../schemas";
    }

    /// <summary>A mistake in game.json is reported when that file is checked, so here it only means that there is no icon.</summary>
    private string? FindIconName()
    {
        if (!source.FileNames.Contains(GameFile.FileName))
        {
            return null;
        }

        byte[] contents = source.Read(GameFile.FileName);
        return DataFileChecker.FindTextProblem(contents, GameFile.FileName) is null ? ReadText(contents, "icon") : null;
    }

    /// <summary>Reads a text at the top level of a JSON file, or gives null when it is not there.</summary>
    private static string? ReadText(byte[] contents, string property)
    {
        using JsonDocument document = JsonDocument.Parse(
            Encoding.UTF8.GetString(DataFileChecker.SkipByteOrderMark(contents)));
        return document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty(property, out JsonElement value)
            && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }

    private static int FindSchemaLine(byte[] contents)
    {
        int offset = contents.AsSpan().IndexOf("\"$schema\""u8);
        return LineFinder.Find(contents, Math.Max(offset, 0));
    }

    private string Describe(string name)
    {
        return Path.Combine(dataFolder, name).Replace('\\', '/');
    }
}

/// <summary>The result of checking a data folder.</summary>
/// <param name="FileCount">How many files there are.</param>
/// <param name="Problems">What must be corrected.</param>
/// <param name="Warnings">What could sound or look wrong, but does not stop the game.</param>
internal sealed record DataFolderReport(
    int FileCount, IReadOnlyList<DataProblem> Problems, IReadOnlyList<DataProblem> Warnings);
