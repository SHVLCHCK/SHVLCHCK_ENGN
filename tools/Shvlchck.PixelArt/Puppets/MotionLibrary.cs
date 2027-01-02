// 270101_code
// 270101_documentation
using Shvlchck.PixelArt.Files;

namespace Shvlchck.PixelArt.Puppets;

/// <summary>Reads all movements of the person, and finds the mistakes that only they can have.</summary>
/// <param name="sheets">The names of the sheets.</param>
internal sealed class MotionLibrary(IReadOnlyCollection<string> sheets)
    : MotionReader<MotionFile, Motion>(MotionFile.Folder, MotionFile.Format, ErrorCode)
{
    /// <summary>Errors of the art program start with this.</summary>
    public const string ErrorCode = "PIXELART1";

    /// <summary>The first key pose has to name these. Everything else is 0 when no key pose names it.</summary>
    private static readonly PoseChannel[] NeededChannels =
    [
        PoseChannel.HipsX, PoseChannel.HipsY, PoseChannel.Lean,
        PoseChannel.RightFootX, PoseChannel.RightFootY, PoseChannel.LeftFootX, PoseChannel.LeftFootY,
        PoseChannel.RightArmSwing, PoseChannel.LeftArmSwing,
        PoseChannel.ShovelTurn, PoseChannel.ShovelLift, PoseChannel.RightGripAt, PoseChannel.LeftGripAt,
    ];

    /// <inheritdoc/>
    protected override Motion Create(string name, MotionFile file, IReadOnlyDictionary<string, Motion> copied)
    {
        return new Motion(name, file, copied);
    }

    /// <inheritdoc/>
    protected override IEnumerable<string> FindMissingNumbers(Motion motion)
    {
        return motion.UnnamedChannels.Intersect(NeededChannels).Select(channel => channel.ToString());
    }

    /// <inheritdoc/>
    protected override string? FindOwnMistake(MotionFile file, IReadOnlyDictionary<string, MotionFile> files)
    {
        return FindUnknownSheet(file) ?? FindNextOnOtherSheet(file, files) ?? FindMistakeInLeftLeg(file);
    }

    private string? FindUnknownSheet(MotionFile file)
    {
        return sheets.Contains(file.Sheet)
            ? null
            : $"There is no sheet '{file.Sheet}' in {PuppetFile.FileName}. The sheets are {string.Join(", ", sheets)}.";
    }

    private static string? FindNextOnOtherSheet(MotionFile file, IReadOnlyDictionary<string, MotionFile> files)
    {
        return file.Next is NextMotion next && files[next.Motion].Sheet != file.Sheet
            ? $"The next movement '{next.Motion}' is on the sheet '{files[next.Motion].Sheet}', and this one on '{file.Sheet}'. Put both on the same sheet, or leave out 'next' and let the game start it."
            : null;
    }

    private static string? FindMistakeInLeftLeg(MotionFile file)
    {
        return file.LeftLegFollowsAfterFrames is not null && !file.Repeats
            ? "'leftLegFollowsAfterFrames' works only in a movement that repeats."
            : null;
    }
}
