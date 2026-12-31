// 261230_code
// 261230_documentation
using System.IO.Compression;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.External;
using Shvlchck.Cli.Setup;

namespace Shvlchck.Cli.Videos;

/// <summary>The programs that build the video decoders. Nothing is installed: they are in a folder that can be deleted.</summary>
/// <param name="PythonPath">Runs Meson, and unpacks source code on every system in the same way.</param>
/// <param name="MesonPath">Meson itself, which is a Python file.</param>
/// <param name="ProgramFolders">The folders with the programs that Meson looks for.</param>
internal sealed record VideoDecoderTools(string PythonPath, string MesonPath, IReadOnlyList<string> ProgramFolders)
{
    /// <summary>Downloads the tools, and checks each of them.</summary>
    public static async Task<VideoDecoderTools> DownloadAsync(
        VerifiedDownloader downloader, IProgramRunner programs, string folder, ExportPlatform platform, TextWriter output)
    {
        bool isWindows = platform.RuntimeIdentifier == ExportPlatform.Windows.RuntimeIdentifier;
        string python = isWindows ? await DownloadPythonAsync() : "python3";
        string mesonFolder = await UnpackAsync(downloader, programs, python, VideoDecoderSources.Meson, folder, output);
        List<string> programFolders = [await DownloadZipAsync(isWindows ? VideoDecoderSources.NinjaForWindows : VideoDecoderSources.NinjaForMacOS)];

        if (isWindows)
        {
            programFolders.Add(await DownloadZipAsync(VideoDecoderSources.Nasm));
        }
        else
        {
            MakeRunnable(Path.Combine(programFolders[0], "ninja"));
        }

        return new VideoDecoderTools(python, Path.Combine(mesonFolder, "meson.py"), programFolders);

        async Task<string> DownloadPythonAsync()
        {
            return Path.Combine(await DownloadZipAsync(VideoDecoderSources.PythonForWindows), "tools", "python.exe");
        }

        async Task<string> DownloadZipAsync(VideoDecoderSource source)
        {
            output.WriteLine($"Downloading {source.Url}");
            byte[] zip = await downloader.DownloadAsync(source.Url, source.Sha256);
            string target = Path.Combine(folder, Path.GetFileNameWithoutExtension(source.FileName));
            ZipFile.ExtractToDirectory(new MemoryStream(zip), target);
            return FindOnlyFolder(target);
        }
    }

    /// <summary>Downloads and unpacks source code, and gives its folder.</summary>
    public static async Task<string> UnpackAsync(
        VerifiedDownloader downloader, IProgramRunner programs, string python, VideoDecoderSource source, string folder, TextWriter output)
    {
        output.WriteLine($"Downloading {source.Url}");
        byte[] contents = await downloader.DownloadAsync(source.Url, source.Sha256);
        string archivePath = Path.Combine(folder, source.FileName);
        string target = Path.Combine(folder, "source-" + source.FileName);
        Directory.CreateDirectory(target);
        await File.WriteAllBytesAsync(archivePath, contents);

        // .NET cannot read .tar.xz files, and Python can.
        await programs.RunAsync(python, "-I", "-m", "tarfile", "-e", archivePath, target);
        return FindOnlyFolder(target);
    }

    /// <summary>Most archives have one folder with everything in it.</summary>
    private static string FindOnlyFolder(string folder)
    {
        string[] entries = Directory.GetFileSystemEntries(folder);
        return entries.Length == 1 && Directory.Exists(entries[0]) ? entries[0] : folder;
    }

    private static void MakeRunnable(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, File.GetUnixFileMode(path) | UnixFileMode.UserExecute);
        }
    }
}
