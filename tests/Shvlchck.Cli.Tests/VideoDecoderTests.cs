// 261230_code
// 261230_documentation
using System.Net;
using System.Security.Cryptography;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.Setup;
using Shvlchck.Cli.Videos;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

public sealed class VideoDecoderTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly StringWriter output = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("win-x64")]
    [InlineData("osx-arm64")]
    public async Task APublishedPackageIsDownloadedOnce(string platform)
    {
        VideoDecoderPackage package = Publish(platform, out byte[] zip);
        using FakeDownloads downloads = new(HttpStatusCode.OK, zip);
        Workplace workplace = new(folder.FullPath, OutsideGameFolder: null);

        string installed = await CreateInstaller(downloads).InstallAsync(workplace, package);
        await CreateInstaller(downloads).InstallAsync(workplace, package);

        Assert.Equal([package.Url], downloads.RequestedUrls);
        Assert.All(package.FileNames, name => Assert.Equal($"content of {name}", File.ReadAllText(Path.Combine(installed, name))));
    }

    [Fact]
    public async Task AGameOutsideUsesThoseOfTheEngineOrGetsItsOwn()
    {
        VideoDecoderPackage package = Publish("win-x64", out byte[] zip);
        using FakeDownloads downloads = new(HttpStatusCode.OK, zip);
        Workplace workplace = new(folder.PathTo("engine"), folder.PathTo("game"));

        string own = await CreateInstaller(downloads).InstallAsync(workplace, package);
        Assert.StartsWith(folder.PathTo("game"), own);
        Assert.False(Directory.Exists(folder.PathTo("engine")));

        string ofEngine = PretendDecoders.Install(folder.PathTo("engine"), package);
        Assert.Equal(ofEngine, await CreateInstaller(downloads).InstallAsync(workplace, package));
    }

    [Fact]
    public async Task ADamagedDownloadIsNotInstalled()
    {
        VideoDecoderPackage package = Publish("win-x64", out _);
        using FakeDownloads downloads = new(HttpStatusCode.OK, "damaged"u8.ToArray());

        SetupException error = await Assert.ThrowsAsync<SetupException>(
            () => CreateInstaller(downloads).InstallAsync(new Workplace(folder.FullPath, null), package));

        Assert.Contains("is not the one the engine expects", error.Message);
        Assert.Contains("decoders --build", error.Message);
        Assert.False(Directory.Exists(folder.PathTo("artifacts")));
    }

    [Fact]
    public async Task WhatIsNotPublishedYetSaysHowToGoOn()
    {
        using FakeDownloads downloads = new(HttpStatusCode.OK, []);

        SetupException error = await Assert.ThrowsAsync<SetupException>(() => CreateInstaller(downloads)
            .InstallAsync(new Workplace(folder.FullPath, null), VideoDecoderPackage.MacOS with { Sha256 = null }));

        Assert.Contains("not published yet", error.Message);
        Assert.Contains("decoders --build", error.Message);
        Assert.Empty(downloads.RequestedUrls);
    }

    [Theory]
    [InlineData("opus.dll")]
    [InlineData("DAV1D-LICENSE.txt")]
    public void APackageWithoutAFileIsNotInstalled(string missing)
    {
        VideoDecoderPackage package = VideoDecoderPackage.Windows;
        byte[] zip = PretendDecoders.CreateZip(package, missing);

        SetupException error =
            Assert.Throws<SetupException>(() => VideoDecoderInstaller.Install(zip, folder.PathTo("decoders"), package));

        Assert.Contains(missing, error.Message);
        Assert.False(VideoDecoderInstaller.IsInstalled(folder.PathTo("decoders"), package));
    }

    [Fact]
    public void AFileThatWasDeletedIsNoticed()
    {
        string installed = PretendDecoders.Install(folder.FullPath, VideoDecoderPackage.Windows);
        Assert.True(VideoDecoderInstaller.IsInstalled(installed, VideoDecoderPackage.Windows));

        File.Delete(Path.Combine(installed, "opus.lib"));
        Assert.False(VideoDecoderInstaller.IsInstalled(installed, VideoDecoderPackage.Windows));
    }

    [Fact]
    public void EveryDownloadHasAChecksumAndASafeAddress()
    {
        VideoDecoderSource[] sources =
        [
            VideoDecoderSources.Dav1d, VideoDecoderSources.Opus, VideoDecoderSources.Meson, VideoDecoderSources.Nasm,
            VideoDecoderSources.NinjaForWindows, VideoDecoderSources.NinjaForMacOS, VideoDecoderSources.PythonForWindows,
        ];

        Assert.All(sources, source => Assert.Matches("^[0-9a-f]{64}$", source.Sha256));
        Assert.All(sources, source => Assert.Equal("https", source.Url.Scheme));
        Assert.Equal(
            "https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/download/video-decoders-1/video-decoders-1-win-x64.zip",
            VideoDecoderPackage.Windows.Url.ToString());
    }

    /// <summary>The build files name the libraries again, because they cannot ask the command.</summary>
    [Fact]
    public void TheBuildFilesNameTheSameLibraries()
    {
        string targets = File.ReadAllText(Path.Combine(SavedSchema.FindRepository(), "build", "Shvlchck.Game.targets"));

        foreach (string library in VideoDecoderPackage.Windows.StaticLibraries.Concat(VideoDecoderPackage.MacOS.StaticLibraries))
        {
            Assert.Contains($"$(ShvlchckVideoDecodersFolder)/{library}\"", targets);
        }

        Assert.Contains("artifacts/native/video-decoders/", targets);
    }

    private static VideoDecoderPackage Publish(string platform, out byte[] zip)
    {
        VideoDecoderPackage package = platform == "win-x64" ? VideoDecoderPackage.Windows : VideoDecoderPackage.MacOS;
        zip = PretendDecoders.CreateZip(package);
        return package with { Sha256 = Convert.ToHexStringLower(SHA256.HashData(zip)) };
    }

    private VideoDecoderInstaller CreateInstaller(FakeDownloads downloads)
    {
        return new VideoDecoderInstaller(new VerifiedDownloader(new HttpClient(downloads)), output);
    }
}
