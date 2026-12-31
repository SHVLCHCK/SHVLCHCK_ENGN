// 261230_code
// 261230_documentation
using Shvlchck.Cli.Export;
using Shvlchck.Cli.External;
using Shvlchck.Cli.Setup;

namespace Shvlchck.Cli.Videos;

/// <summary>Gets the video decoders for games that show the engine's intro.</summary>
internal sealed class DecodersCommand(
    VideoDecoderInstaller installer, VideoDecoderBuilder builder, Func<ExportPlatform> findPlatform, TextWriter output, TextWriter errors)
{
    /// <summary>Builds the decoders from their source instead of downloading them.</summary>
    public const string BuildOption = "--build";

    /// <param name="startingFolder">A folder in the engine's repository, or in a game with a folder of its own.</param>
    /// <param name="builds">Whether to build them here.</param>
    public async Task<int> RunAsync(string startingFolder, bool builds)
    {
        try
        {
            Workplace workplace = Workplace.FindFrom(startingFolder);
            VideoDecoderPackage package = VideoDecoderPackage.For(findPlatform());

            if (builds)
            {
                await builder.BuildAsync(workplace, package);
            }
            else
            {
                output.WriteLine($"The video decoders are in {await installer.InstallAsync(workplace, package)}");
            }

            return ExitCode.Success;
        }
        catch (Exception exception) when (exception
            is SetupException or ExportException or ProgramFailedException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"The video decoders are not ready. {exception.Message}");
            return ExitCode.Failed;
        }
    }
}
