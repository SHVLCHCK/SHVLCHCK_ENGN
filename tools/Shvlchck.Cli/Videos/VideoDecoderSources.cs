// 261230_code
// 261230_documentation
namespace Shvlchck.Cli.Videos;

/// <summary>One download that the video decoders are built from or with.</summary>
/// <param name="Url">Where its makers publish it.</param>
/// <param name="Sha256">The expected checksum, as lowercase hexadecimal.</param>
internal sealed record VideoDecoderSource(Uri Url, string Sha256)
{
    public string FileName => Path.GetFileName(Url.LocalPath);
}

/// <summary>The exact versions of the video decoders, and of the programs that build them.</summary>
/// <remarks>
/// After changing one, raise <see cref="VideoDecoderPackage.Version"/> and publish new packages. docs/dev/Video-Decoders.md has the steps.
/// </remarks>
internal static class VideoDecoderSources
{
    /// <summary>Decodes the pictures. The checksum is the one in the file beside it on the website of VideoLAN.</summary>
    public static VideoDecoderSource Dav1d { get; } = new(
        new Uri("https://downloads.videolan.org/pub/videolan/dav1d/1.6.0/dav1d-1.6.0.tar.xz"),
        "bf6e056c1260cd0de03bacc41a49c738809750c7c3544ec2629070dc512562b7");

    /// <summary>Decodes the sound. The checksum is the one in the list on the website of Xiph.</summary>
    public static VideoDecoderSource Opus { get; } = new(
        new Uri("https://downloads.xiph.org/releases/opus/opus-1.6.1.tar.gz"),
        "6ffcb593207be92584df15b32466ed64bbec99109f007c82205f0194572411a1");

    /// <summary>Builds dav1d. It is a program in Python. The checksum is the one that GitHub lists.</summary>
    public static VideoDecoderSource Meson { get; } = new(
        new Uri("https://github.com/mesonbuild/meson/releases/download/1.13.1/meson-1.13.1.tar.gz"),
        "5d9174368bcbd90902a8283311ac28f8d8a4aca7e0a01a8da4d547917add3cf2");

    /// <summary>Meson needs it. The checksums are the ones that GitHub lists.</summary>
    public static VideoDecoderSource NinjaForWindows { get; } = new(
        new Uri("https://github.com/ninja-build/ninja/releases/download/v1.13.2/ninja-win.zip"),
        "07fc8261b42b20e71d1720b39068c2e14ffcee6396b76fb7a795fb460b78dc65");

    public static VideoDecoderSource NinjaForMacOS { get; } = new(
        new Uri("https://github.com/ninja-build/ninja/releases/download/v1.13.2/ninja-mac.zip"),
        "c99048673aa765960a99cf10c6ddb9f1fad506099ff0a0e137ad8960a88f321b");

    /// <summary>
    /// Translates the fast parts of dav1d for Intel and AMD processors. Its makers publish no checksum, so this one is of the file from
    /// their website on 2026-12-30.
    /// </summary>
    public static VideoDecoderSource Nasm { get; } = new(
        new Uri("https://www.nasm.us/pub/nasm/releasebuilds/3.02/win64/nasm-3.02-win64.zip"),
        "161d0bfaff53c2f9e9f3e69fd0672323ebabafd1268976a5cec11be92a19aee7");

    /// <summary>Runs Meson on Windows. This is the package of the Python makers that needs no installation.</summary>
    public static VideoDecoderSource PythonForWindows { get; } = new(
        new Uri("https://api.nuget.org/v3-flatcontainer/python/3.14.11/python.3.14.11.nupkg"),
        "8a4fa1ea5416120d30b6488ac4757cd0ccca3f132e3b7da22d696ccad30090ae");
}
