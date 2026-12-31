// 261230_code
// 261230_documentation
using System.IO.Compression;
using Shvlchck.Cli.Videos;

namespace Shvlchck.Cli.Tests;

/// <summary>Files with the names of the video decoders, each with its own name as its text.</summary>
internal static class PretendDecoders
{
    public static byte[] CreateZip(VideoDecoderPackage package, string? missing = null)
    {
        using MemoryStream stream = new();

        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string name in package.FileNames.Where(name => name != missing))
            {
                using StreamWriter writer = new(archive.CreateEntry(name).Open());
                writer.Write($"content of {name}");
            }
        }

        return stream.ToArray();
    }

    /// <returns>The folder in which they are.</returns>
    public static string Install(string engineFolder, VideoDecoderPackage package)
    {
        string folder = VideoDecoderInstaller.GetFolder(engineFolder, package);
        VideoDecoderInstaller.Install(CreateZip(package), folder, package);
        return folder;
    }
}
