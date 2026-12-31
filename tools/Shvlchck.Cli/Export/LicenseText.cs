// 261230_code
// 261230_documentation
using Shvlchck.Cli.Videos;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Cli.Export;

/// <summary>Collects the licenses of the software that becomes part of an exported game.</summary>
internal static class LicenseText
{
    private const string EngineName = "SHVLCHCK";
    private const string EngineLicenseFileName = "LICENSE";

    /// <summary>.NET ships these two in the package whose code ends up in the game.</summary>
    private const string DotNetLicenseFileName = "LICENSE.TXT";
    private const string DotNetNoticesFileName = "THIRD-PARTY-NOTICES.TXT";

    /// <summary>How the name of a file in the data ends that has the license of something else in the data, such as a font.</summary>
    private const string DataLicenseEnding = "-license.txt";

    private static readonly string Line = new('=', 80);

    /// <param name="title">The name of the game.</param>
    /// <param name="repositoryFolder">The folder of the engine.</param>
    /// <param name="sdl3Folder">The folder with the static SDL3 library and its license.</param>
    /// <param name="dotNetFolder">The folder of the .NET package that the game is compiled with.</param>
    /// <param name="dataFolder">The game's data, which can have licenses of its own, such as <c>fonts/roboto-license.txt</c>.</param>
    /// <param name="decoderFolder">The folder with the video decoders, or null for a game without the engine's intro.</param>
    public static string Create(
        string title, string repositoryFolder, string sdl3Folder, string dotNetFolder, string dataFolder, string? decoderFolder = null)
    {
        string[] parts =
        [
            $"{title} contains the software below. Each part keeps its own license.\n",
            Describe($"The {EngineName} engine", Path.Combine(repositoryFolder, EngineLicenseFileName)),
            Describe($"SDL {SdlVersion.Text}", Path.Combine(sdl3Folder, Sdl3StaticBuilder.LicenseFileName)),
            .. DescribeDecoders(decoderFolder),
            Describe(".NET", Path.Combine(dotNetFolder, DotNetLicenseFileName)),
            Describe("Software inside .NET", Path.Combine(dotNetFolder, DotNetNoticesFileName)),
            .. DescribeData(dataFolder),
        ];

        return string.Join('\n', parts);
    }

    private static IEnumerable<string> DescribeDecoders(string? decoderFolder)
    {
        return decoderFolder is null
            ? []
            :
            [
                Describe("dav1d", Path.Combine(decoderFolder, VideoDecoderPackage.Dav1dLicenseFileName)),
                Describe("Opus", Path.Combine(decoderFolder, VideoDecoderPackage.OpusLicenseFileName)),
            ];
    }

    /// <summary>Everything in the data that has a license of its own beside it.</summary>
    private static IEnumerable<string> DescribeData(string dataFolder)
    {
        return Directory.EnumerateFiles(dataFolder, "*" + DataLicenseEnding, SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(path => Describe(FindDataName(path), path));
    }

    /// <summary>Makes "Roboto" out of "fonts/roboto-license.txt".</summary>
    private static string FindDataName(string path)
    {
        string name = Path.GetFileName(path)[..^DataLicenseEnding.Length].Replace('-', ' ');
        return name.Length == 0 ? "A part of the game's data" : char.ToUpperInvariant(name[0]) + name[1..];
    }

    private static string Describe(string name, string licensePath)
    {
        return File.Exists(licensePath)
            ? $"{Line}\n{name}\n{Line}\n\n{File.ReadAllText(licensePath).ReplaceLineEndings("\n").Trim('\n')}\n"
            : throw new ExportException(
                $"The game must contain the license of {name}, but there is no file '{licensePath}'.");
    }
}
