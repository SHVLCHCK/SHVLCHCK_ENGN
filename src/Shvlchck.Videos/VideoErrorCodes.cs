// 261230_code
// 261230_documentation
namespace Shvlchck.Videos;

/// <summary>The error codes for videos. docs/TROUBLESHOOTING.md explains each one.</summary>
internal static class VideoErrorCodes
{
    /// <summary>The file is damaged, or is another kind of video than the engine reads.</summary>
    public const string UnreadableVideo = "SHV30001";

    /// <summary>The libraries that turn the file into pictures and sound are not there. The build uses the same code.</summary>
    public const string DecodersMissing = "SHV30002";
}
