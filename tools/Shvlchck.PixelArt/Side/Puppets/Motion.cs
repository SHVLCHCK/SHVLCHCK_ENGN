// 270101_code
// 261226_documentation
using Shvlchck.PixelArt.Side.Files;

namespace Shvlchck.PixelArt.Side.Puppets;

/// <summary>A movement that is ready to give the pose of each picture.</summary>
internal sealed class Motion
{
    private readonly IReadOnlyDictionary<PoseChannel, PoseCurve> curves;

    /// <param name="name">The name.</param>
    /// <param name="file">The file that describes it, without mistakes.</param>
    /// <param name="copied">The movements that it copies poses from, by name.</param>
    public Motion(string name, MotionFile file, IReadOnlyDictionary<string, Motion> copied)
    {
        Name = name;
        File = file;
        curves = BuildCurves(copied);
    }

    public string Name { get; }

    public MotionFile File { get; }

    /// <summary>Gets how many pictures are shown in a second, at the usual speed when that depends on the distance.</summary>
    public float UsualFramesPerSecond => File.GetUsualFramesPerSecond();

    /// <summary>Gets the numbers that no key pose names, so they are 0.</summary>
    public IEnumerable<PoseChannel> UnnamedChannels => Enum.GetValues<PoseChannel>().Where(channel => !curves.ContainsKey(channel));

    public Pose GetPose(float frame)
    {
        Pose pose = new();

        foreach ((PoseChannel channel, PoseCurve curve) in curves)
        {
            pose[channel] = curve.GetValue(frame);
        }

        return pose;
    }

    /// <summary>Says whether a picture is mirrored.</summary>
    public bool IsMirrored(float frame)
    {
        return File.Keys.LastOrDefault(key => key.At <= frame)?.Mirrored == true;
    }

    private Dictionary<PoseChannel, PoseCurve> BuildCurves(IReadOnlyDictionary<string, Motion> copied)
    {
        CurveBuilder<PoseChannel> builder = new(File);

        foreach (KeyPose keyPose in File.Keys)
        {
            builder.Add(
                keyPose.At,
                keyPose.Copy is CopiedPose copy ? copied[copy.Motion].CopyKeys(copy.Frame, keyPose.At, UsualFramesPerSecond) : [],
                KeyPoseValues.Read(keyPose));
        }

        if (File.FarLegFollowsAfterFrames is int followingFrames)
        {
            builder.LetFollow(PoseChannel.NearFootX, PoseChannel.FarFootX, followingFrames);
            builder.LetFollow(PoseChannel.NearFootY, PoseChannel.FarFootY, followingFrames);
            builder.LetFollow(PoseChannel.NearFootTilt, PoseChannel.FarFootTilt, followingFrames);
        }

        return builder.Build();
    }

    /// <summary>Gives the pose of a picture as keys for another movement, which then goes on just as fast.</summary>
    private Dictionary<PoseChannel, CurveKey> CopyKeys(float frame, float newFrame, float newFramesPerSecond)
    {
        PoseChannel[] unusedPlace = GetPose(frame)[PoseChannel.ShovelIsPlacedByTip] > 0.5f
            ? [PoseChannel.ShovelHandX, PoseChannel.ShovelHandY]
            : [PoseChannel.ShovelTipX, PoseChannel.ShovelTipY];

        return CurveBuilder<PoseChannel>.Copy(
            curves.Where(pair => !unusedPlace.Contains(pair.Key)), frame, newFrame, speedShare: UsualFramesPerSecond / newFramesPerSecond);
    }
}
