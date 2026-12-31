// 261231_code
// 261231_documentation
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Cli.Data;
using Shvlchck.Cli.Export;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.JointedFigures;

namespace Shvlchck.Cli.Figures;

/// <summary>Draws the figures with joints of a game from the files with their blocks.</summary>
internal sealed class FiguresCommand(TextWriter output, TextWriter errors)
{
    /// <summary>It is next to the data folder and not in it, because players do not need the blocks.</summary>
    private const string FolderName = "figures";

    private const string Extension = ".json";
    private const string SchemaName = "jointed-figure.schema.json";

    /// <param name="programPath">The program's project file, or the folder it is in.</param>
    public int Run(string programPath)
    {
        try
        {
            MadeFile[] files = MakeAll(GameDataFolder.Find(programPath));
            MadeFile[] changed = [.. files.Where(file => file.IsNew)];

            foreach (MadeFile file in changed)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file.Path)!);
                File.WriteAllBytes(file.Path, file.Contents);
                output.WriteLine($"Saved {file.Path}");
            }

            output.WriteLine($"Figures drawn: {files.Length / 2}. Files that changed: {changed.Length}.");
            return ExitCode.Success;
        }
        catch (Exception exception) when (exception is ShvlchckException or ExportException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"No figures were drawn. {exception.Message}");
            return ExitCode.Failed;
        }
    }

    private static MadeFile[] MakeAll(string dataFolder)
    {
        string folder = Path.Combine(Path.GetDirectoryName(dataFolder)!, FolderName).Replace('\\', '/');

        if (!Directory.Exists(folder))
        {
            throw new ExportException($"There is no folder '{folder}'. Put a file into it for each figure, such as '{folder}/robot.json'.");
        }

        using FolderSource source = new(folder);
        string[] names = [.. source.FileNames.Where(name => name.EndsWith(Extension, StringComparison.Ordinal))];
        return names.Length > 0
            ? [.. names.SelectMany(name => Make(source, name, folder, $"{dataFolder}/{FolderName}"))]
            : throw new ExportException($"There is no {Extension} file in '{folder}'.");
    }

    private static IEnumerable<MadeFile> Make(FolderSource source, string name, string folder, string targetFolder)
    {
        string displayName = source.Describe(name);

        if (DataNames.FindMistake(name) is string mistake)
        {
            throw new ExportException($"{displayName}: {mistake} Rename the file.");
        }

        byte[] contents = source.Read(name);
        BlockFigureFile file = BlockFigureFile.Format.Read(contents, displayName, otherFiles: null, DataErrorCodes.MistakeInFile);
        string pictureName = name[..^Extension.Length] + ".png";
        FigureSheet sheet = FigureSheet.Draw(file, new FigureSource(displayName, contents), displayName, $"{FolderName}/{pictureName}");
        string target = $"{targetFolder}/{name}";
        return
        [
            new MadeFile($"{targetFolder}/{pictureName}", sheet.Picture.ToPng()),
            new MadeFile(target, Encoding.UTF8.GetBytes(sheet.Describe(FindSchema(contents, $"{folder}/{name}", target)))),
        ];
    }

    /// <summary>The schema of the new file lies beside that of the file with the blocks. A file that names none leads to one without a schema.</summary>
    private static string? FindSchema(byte[] contents, string from, string to)
    {
        JsonDocumentOptions options = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

        if ((string?)JsonNode.Parse(contents, documentOptions: options)!["$schema"] is not string schema)
        {
            return null;
        }

        string schemas = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(from)!, Path.GetDirectoryName(schema)!));
        return $"{Path.GetRelativePath(Path.GetDirectoryName(Path.GetFullPath(to))!, schemas)}/{SchemaName}".Replace('\\', '/');
    }

    /// <summary>A file that was made but not saved yet.</summary>
    private sealed record MadeFile(string Path, byte[] Contents)
    {
        /// <summary>Files that stay the same are not written, so that the list shows what a change did.</summary>
        public bool IsNew => !File.Exists(Path) || !File.ReadAllBytes(Path).AsSpan().SequenceEqual(Contents);
    }
}
