// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.Data;

/// <summary>Checks a game's data and puts it into one pack file, with the manual when the game shows it.</summary>
internal static class GamePacker
{
    /// <summary>Makes the pack in artifacts/pack of the work folder, named after the game's id.</summary>
    /// <param name="workFolder">The engine's repository, or the folder of a game that is not in it.</param>
    /// <param name="dataFolder">The game's data.</param>
    /// <returns>The full path of the pack.</returns>
    /// <exception cref="DataProblemsException">
    /// Thrown when the data has a problem. No pack is made then.
    /// </exception>
    public static string Pack(string workFolder, string dataFolder)
    {
        DataFolderReport report = DataFolderChecker.Check(dataFolder);

        if (report.Problems.Count > 0)
        {
            throw new DataProblemsException(report);
        }

        using GameData data = GameData.OpenFolder(dataFolder);
        GameFile game = data.ReadGameFile();
        using IDataSource source = OpenSource(dataFolder, game);
        string packPath = Path.Combine(workFolder, "artifacts", "pack", game.Id + ".pack");
        Directory.CreateDirectory(Path.GetDirectoryName(packPath)!);

        using FileStream pack = File.Create(packPath);
        PackWriter.Write(pack, source);
        return packPath;
    }

    private static IDataSource OpenSource(string dataFolder, GameFile game)
    {
        FolderSource source = new(dataFolder);
        return game.ShowsManual == true
            ? new DataWithManual(source, PackedManual.CreateFiles(FolderManual.Read(dataFolder)))
            : source;
    }
}
