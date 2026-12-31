// 261230_code
// 261230_documentation
using Shvlchck.Cli.Export;

namespace Shvlchck.Cli.Videos;

/// <summary>The built video decoders for one system, as a zip file in a release of the engine.</summary>
/// <param name="Platform">The system.</param>
/// <param name="Sha256">The expected checksum, as lowercase hexadecimal, or null while it is not published.</param>
/// <param name="StaticLibraries">What becomes part of an exported game. build/Shvlchck.Game.targets has the same names.</param>
/// <param name="SharedLibraries">What a game uses while it is being made. DecoderFolder in src/Shvlchck.Videos has the same names.</param>
internal sealed record VideoDecoderPackage(
    ExportPlatform Platform, string? Sha256, IReadOnlyList<string> StaticLibraries, IReadOnlyList<string> SharedLibraries)
{
    /// <summary>The name of the release. Raise its number whenever something in the packages changes.</summary>
    public const string Version = "video-decoders-1";

    public const string Dav1dLicenseFileName = "DAV1D-LICENSE.txt";

    public const string OpusLicenseFileName = "OPUS-LICENSE.txt";

    private const string ReleasesUrl = "https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/download";

    public static VideoDecoderPackage Windows { get; } = new(
        ExportPlatform.Windows,
        Sha256: "c9d7eee93e3d6b2453838067d5da5e6eec0e1feadadb2f1ed3cc935d47540c5b",
        StaticLibraries: ["libdav1d.a", "opus.lib"],
        SharedLibraries: ["dav1d.dll", "opus.dll"]);

    /// <summary>GitHub's computers build this one. Its checksum is known once that has happened.</summary>
    public static VideoDecoderPackage MacOS { get; } = new(
        ExportPlatform.MacOS,
        Sha256: null,
        StaticLibraries: ["libdav1d.a", "libopus.a"],
        SharedLibraries: ["libdav1d.dylib", "libopus.dylib"]);

    public string FileName => $"{Version}-{Platform.RuntimeIdentifier}.zip";

    public Uri Url => new($"{ReleasesUrl}/{Version}/{FileName}");

    /// <summary>Everything that is in the package. All of it is needed.</summary>
    public IEnumerable<string> FileNames =>
        [.. StaticLibraries, .. SharedLibraries, Dav1dLicenseFileName, OpusLicenseFileName];

    public static VideoDecoderPackage For(ExportPlatform platform)
    {
        return platform.RuntimeIdentifier == MacOS.Platform.RuntimeIdentifier ? MacOS : Windows;
    }
}
