// 261230_code
// 261230_documentation
using System.IO.Compression;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.Setup;

namespace Shvlchck.Cli.Videos;

/// <summary>Puts the video decoders where games find them. Only games that show the engine's intro need them.</summary>
internal sealed class VideoDecoderInstaller(VerifiedDownloader downloader, TextWriter output)
{
    /// <summary>Written last, so that an interrupted installation is not mistaken for a finished one.</summary>
    public const string ReceiptFileName = "installed.txt";

    /// <summary>The folder with the decoders. build/Shvlchck.Game.targets has the same one.</summary>
    /// <param name="workFolder">The engine's repository, or the folder of a game that is not in it.</param>
    /// <param name="package">The package for this system.</param>
    public static string GetFolder(string workFolder, VideoDecoderPackage package)
    {
        return Path.Combine(workFolder, "artifacts", "native", "video-decoders", package.Platform.RuntimeIdentifier);
    }

    /// <summary>Says whether all files of this version are there, whether they were downloaded or built here.</summary>
    public static bool IsInstalled(string folder, VideoDecoderPackage package)
    {
        string receiptPath = Path.Combine(folder, ReceiptFileName);

        return File.Exists(receiptPath)
            && File.ReadAllText(receiptPath).Trim() == VideoDecoderPackage.Version
            && package.FileNames.All(name => File.Exists(Path.Combine(folder, name)));
    }

    /// <summary>Downloads the decoders, unless the engine or the game has them already.</summary>
    /// <returns>The folder in which they are.</returns>
    /// <exception cref="SetupException">They are not published, or could not be downloaded.</exception>
    public async Task<string> InstallAsync(Workplace workplace, VideoDecoderPackage package)
    {
        string engineFolder = GetFolder(workplace.EngineFolder, package);
        string folder = GetFolder(workplace.WorkFolder, package);

        if (IsInstalled(engineFolder, package))
        {
            return engineFolder;
        }

        if (!IsInstalled(folder, package))
        {
            byte[] zip = await DownloadAsync(package);
            Install(zip, folder, package);
        }

        return folder;
    }

    /// <summary>Unpacks a package.</summary>
    public static void Install(byte[] zip, string folder, VideoDecoderPackage package)
    {
        OutputFolder.Recreate(folder);
        using ZipArchive archive = new(new MemoryStream(zip));

        foreach (string name in package.FileNames)
        {
            ZipArchiveEntry entry = archive.GetEntry(name)
                ?? throw new SetupException($"The package with the video decoders does not contain '{name}'.");
            entry.ExtractToFile(Path.Combine(folder, name));
        }

        File.WriteAllText(Path.Combine(folder, ReceiptFileName), VideoDecoderPackage.Version);
    }

    private async Task<byte[]> DownloadAsync(VideoDecoderPackage package)
    {
        if (package.Sha256 is null)
        {
            throw new SetupException(
                $"The engine's intro needs video decoders, and those for {package.Platform.RuntimeIdentifier} are not published yet. "
                    + "Build them, which takes a few minutes: run the engine's command decoders --build.");
        }

        output.WriteLine($"Downloading {package.Url}");

        try
        {
            return await downloader.DownloadAsync(package.Url, package.Sha256);
        }
        catch (SetupException exception)
        {
            throw new SetupException(
                $"The engine's intro needs video decoders. {exception.Message} You can also build them, which takes a few minutes: run the "
                    + "engine's command decoders --build.",
                exception);
        }
    }
}
