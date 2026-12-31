// 261230_code
// 261230_documentation
using Shvlchck.Videos.Decoders;
using Xunit;

namespace Shvlchck.Tests.Shared;

/// <summary>Gives tests the engine's real intro videos and the real decoders.</summary>
internal static class IntroVideos
{
    public const string Full = "SHVLCHCK_ENGN-Intro-Full.mp4";
    public const string Short = "SHVLCHCK_ENGN-Intro-Short.mp4";

    /// <summary>Reads one of the videos.</summary>
    public static byte[] Read(string fileName)
    {
        return File.ReadAllBytes(Path.Combine(SavedSchema.FindRepository(), "media", "EngineIntroVideo", fileName));
    }

    /// <summary>Uses the decoders in the engine's folder, or skips the test on a computer that has none.</summary>
    public static void UseDecodersOrSkip()
    {
        string folder = Path.Combine(
            SavedSchema.FindRepository(), "artifacts", "native", "video-decoders", OperatingSystem.IsWindows() ? "win-x64" : "osx-arm64");
        Assert.SkipUnless(
            File.Exists(DecoderFolder.GetLibraryPath(folder, "dav1d")) && File.Exists(DecoderFolder.GetLibraryPath(folder, "opus")),
            $"The video decoders are not in '{folder}'. The command named decoders downloads them.");
        DecoderFolder.Use(folder);
    }
}
