// 261230_code
// 261230_documentation
using System.IO.Compression;
using System.Security.Cryptography;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.External;
using Shvlchck.Cli.Setup;

namespace Shvlchck.Cli.Videos;

/// <summary>Builds the video decoders from their source, as libraries of both kinds, and packs them for a release of the engine.</summary>
internal sealed class VideoDecoderBuilder(
    VerifiedDownloader downloader, CMakeFinder cmakeFinder, IProgramRunner programs, TextWriter output)
{
    /// <summary>All files in a package have this date, so that it does not change from run to run.</summary>
    private static readonly DateTimeOffset DateInPackage = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>The engine's videos have 8 bits for each color, so the code for more would only make games larger.</summary>
    private static readonly string[] Dav1dOptions =
    [
        "--buildtype", "release",
        "--wrap-mode", "nodownload",
        "-Dbitdepths=8",
        "-Denable_tools=false",
        "-Denable_tests=false",
        "-Dlogging=false",
    ];

    private static readonly string[] OpusOptions =
    [
        "-DOPUS_STATIC_RUNTIME=ON",
        "-DOPUS_BUILD_TESTING=OFF",
        "-DOPUS_BUILD_PROGRAMS=OFF",
    ];

    /// <summary>Builds and installs the decoders in the folder of the work, and saves the package beside them.</summary>
    /// <returns>The path of the package.</returns>
    public async Task<string> BuildAsync(Workplace workplace, VideoDecoderPackage package)
    {
        string cmake = await cmakeFinder.FindAsync(package.Platform);
        string buildFolder = Path.Combine(workplace.WorkFolder, "artifacts", "native", "video-decoders-build");
        OutputFolder.Recreate(buildFolder);
        string resultFolder = Directory.CreateDirectory(Path.Combine(buildFolder, "result")).FullName;

        VideoDecoderTools tools =
            await VideoDecoderTools.DownloadAsync(downloader, programs, buildFolder, package.Platform, output);
        await BuildDav1dAsync(tools, buildFolder, resultFolder, package);
        await BuildOpusAsync(tools, cmake, buildFolder, resultFolder, package);

        byte[] zip = Pack(resultFolder, package);
        string folder = VideoDecoderInstaller.GetFolder(workplace.WorkFolder, package);
        VideoDecoderInstaller.Install(zip, folder, package);
        string packagePath = Path.Combine(Path.GetDirectoryName(folder)!, package.FileName);
        await File.WriteAllBytesAsync(packagePath, zip);
        Directory.Delete(buildFolder, recursive: true);

        output.WriteLine($"The decoders are in {folder}");
        output.WriteLine($"The package for a release is {packagePath}");
        output.WriteLine($"Its SHA-256 is {Convert.ToHexStringLower(SHA256.HashData(zip))}");
        return packagePath;
    }

    private async Task BuildDav1dAsync(
        VideoDecoderTools tools, string buildFolder, string resultFolder, VideoDecoderPackage package)
    {
        string source =
            await VideoDecoderTools.UnpackAsync(downloader, programs, tools.PythonPath, VideoDecoderSources.Dav1d, buildFolder, output);
        UsePrograms(tools.ProgramFolders);
        output.WriteLine("Building dav1d");

        foreach (string kind in (string[])["static", "shared"])
        {
            string target = Path.Combine(buildFolder, "dav1d-" + kind);
            await programs.RunAsync(
                tools.PythonPath,
                [tools.MesonPath, "setup", target, source, "--default-library", kind, .. Dav1dOptions, .. GetDav1dOptions(package.Platform)]);
            await programs.RunAsync(tools.PythonPath, tools.MesonPath, "compile", "-C", target);
            CopyLibrary(target, resultFolder, kind == "static" ? package.StaticLibraries[0] : package.SharedLibraries[0]);
        }

        File.Copy(Path.Combine(source, "COPYING"), Path.Combine(resultFolder, VideoDecoderPackage.Dav1dLicenseFileName));
    }

    private async Task BuildOpusAsync(
        VideoDecoderTools tools, string cmake, string buildFolder, string resultFolder, VideoDecoderPackage package)
    {
        string source =
            await VideoDecoderTools.UnpackAsync(downloader, programs, tools.PythonPath, VideoDecoderSources.Opus, buildFolder, output);
        output.WriteLine("Building Opus");

        foreach (string kind in (string[])["static", "shared"])
        {
            string target = Path.Combine(buildFolder, "opus-" + kind);
            string sharedOption = kind == "shared" ? "ON" : "OFF";
            await programs.RunAsync(
                cmake,
                [
                    "-S", source, "-B", target, $"-DOPUS_BUILD_SHARED_LIBRARY={sharedOption}", .. OpusOptions, .. package.Platform.CMakeOptions,
                ]);
            await programs.RunAsync(
                cmake, "--build", target, "--config", "Release", "--parallel", $"{Environment.ProcessorCount}");
            CopyLibrary(target, resultFolder, kind == "static" ? package.StaticLibraries[1] : package.SharedLibraries[1]);
        }

        File.Copy(Path.Combine(source, "COPYING"), Path.Combine(resultFolder, VideoDecoderPackage.OpusLicenseFileName));
    }

    private static string[] GetDav1dOptions(ExportPlatform platform)
    {
        if (platform.RuntimeIdentifier == ExportPlatform.Windows.RuntimeIdentifier)
        {
            // Native AOT builds the C runtime into the program, so the library must be compiled to expect that.
            return ["--vsenv", "-Db_vscrt=mt"];
        }

        string oldestSystem = $"-mmacosx-version-min={ExportPlatform.OldestMacOSVersion}";
        return [$"-Dc_args={oldestSystem}", $"-Dc_link_args={oldestSystem}"];
    }

    /// <summary>Meson looks for its programs in the search path, and programs that start others give theirs along.</summary>
    private static void UsePrograms(IReadOnlyList<string> folders)
    {
        string path = Environment.GetEnvironmentVariable("PATH") ?? "";
        Environment.SetEnvironmentVariable("PATH", string.Join(Path.PathSeparator, [.. folders, path]));
    }

    private static void CopyLibrary(string buildFolder, string resultFolder, string fileName)
    {
        string path = Directory.EnumerateFiles(buildFolder, fileName, SearchOption.AllDirectories).FirstOrDefault()
            ?? throw new SetupException($"A video decoder was built, but there is no '{fileName}' in '{buildFolder}'.");
        File.Copy(path, Path.Combine(resultFolder, fileName));
    }

    private static byte[] Pack(string folder, VideoDecoderPackage package)
    {
        using MemoryStream stream = new();

        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string name in package.FileNames)
            {
                ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.SmallestSize);
                entry.LastWriteTime = DateInPackage;
                using Stream target = entry.Open();
                target.Write(File.ReadAllBytes(Path.Combine(folder, name)));
            }
        }

        return stream.ToArray();
    }
}
