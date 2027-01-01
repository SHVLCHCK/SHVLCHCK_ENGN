// 270101_code
// 270101_documentation
using Shvlchck.PixelArt.Side.Files;

namespace Shvlchck.PixelArt.Side.Puppets;

/// <summary>Reads all movements of a puppet, and finds the mistakes that only they can have.</summary>
internal sealed class MotionLibrary() : MotionReader<MotionFile, Motion>(MotionFile.Folder, MotionFile.Format, ErrorCode)
{
    /// <summary>Errors of the art program start with this.</summary>
    public const string ErrorCode = "PIXELART2";

    /// <summary>These can be left out of all key poses, and are 0 then.</summary>
    private static readonly PoseChannel[] OptionalChannels =
    [
        PoseChannel.HipTwist, PoseChannel.ShoulderTwist, PoseChannel.Curl, PoseChannel.Shrug, PoseChannel.HeadTurn,
        PoseChannel.EyesClosed, PoseChannel.AirX, PoseChannel.AirY, PoseChannel.ShovelHandX, PoseChannel.ShovelHandY,
        PoseChannel.ShovelTipX, PoseChannel.ShovelTipY,
    ];

    /// <inheritdoc/>
    protected override Motion Create(string name, MotionFile file, IReadOnlyDictionary<string, Motion> copied)
    {
        return new Motion(name, file, copied);
    }

    /// <inheritdoc/>
    protected override IEnumerable<string> FindMissingNumbers(Motion motion)
    {
        return motion.UnnamedChannels.Except(OptionalChannels).Select(channel => channel.ToString());
    }

    /// <inheritdoc/>
    protected override string? FindOwnMistake(MotionFile file, IReadOnlyDictionary<string, MotionFile> files)
    {
        return file.FarLegFollowsAfterFrames is not null && !file.Repeats
            ? "'farLegFollowsAfterFrames' works only in a movement that repeats."
            : null;
    }
}
