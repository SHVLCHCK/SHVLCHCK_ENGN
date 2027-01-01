// 270101_code
// 261226_documentation
using Shvlchck.PixelArt.Files;

namespace Shvlchck.PixelArt.Puppets;

/// <summary>A movement that is ready to give the pose of each picture.</summary>
internal sealed class Motion
{
    private readonly IReadOnlyDictionary<PoseChannel, PoseCurve> curves;
    private readonly IReadOnlyDictionary<PoseChannel, PoseCurve> curvesFromFront;

    /// <param name="name">The name.</param>
    /// <param name="file">The file that describes it, without mistakes.</param>
    /// <param name="copied">The movements that it copies poses from, by name.</param>
    public Motion(string name, MotionFile file, IReadOnlyDictionary<string, Motion> copied)
    {
        Name = name;
        File = file;
        curves = BuildCurves(file.Keys, motion => motion.curves, copied);

        // From the front, a pose of another movement is taken from the front too. What has no key poses of its own is as from the side.
        Dictionary<PoseChannel, PoseCurve> fromFront = BuildCurves(file.Keys, motion => motion.curvesFromFront, copied);

        foreach ((PoseChannel channel, PoseCurve curve) in BuildCurves(file.KeysFromFront ?? [], motion => motion.curvesFromFront, copied))
        {
            fromFront[channel] = curve;
        }

        curvesFromFront = fromFront;
    }

    public string Name { get; }

    public MotionFile File { get; }

    /// <summary>Gets how many pictures are shown in a second, at the usual speed when that depends on the distance.</summary>
    public float UsualFramesPerSecond => File.GetUsualFramesPerSecond();

    /// <summary>Gets the sides from which it is drawn.</summary>
    public IReadOnlyList<View> Views => File.Sides == Sides.Four ? View.Four : View.All;

    /// <summary>Says how many pictures it has from a side.</summary>
    public int CountFrames(View view)
    {
        return View.Four.Contains(view) ? File.Frames : File.Sides == Sides.Four ? 0 : File.FourSidesFrom ?? File.Frames;
    }

    /// <summary>Gets the numbers that no key pose names, so they are 0.</summary>
    public IEnumerable<PoseChannel> UnnamedChannels => Enum.GetValues<PoseChannel>().Where(channel => !curves.ContainsKey(channel));

    /// <param name="frame">The picture. It can be between two of them.</param>
    /// <param name="frontShare">How much she is seen from the front or from behind, from 0 to 1.</param>
    public Pose GetPose(float frame, float frontShare)
    {
        return Pose.Mix(GetPose(frame, curves), GetPose(frame, curvesFromFront), frontShare);
    }

    private static Pose GetPose(float frame, IReadOnlyDictionary<PoseChannel, PoseCurve> curves)
    {
        Pose pose = new();

        foreach ((PoseChannel channel, PoseCurve curve) in curves)
        {
            pose[channel] = curve.GetValue(frame);
        }

        return pose;
    }

    private Dictionary<PoseChannel, PoseCurve> BuildCurves(
        IReadOnlyList<KeyPose> keyPoses,
        Func<Motion, IReadOnlyDictionary<PoseChannel, PoseCurve>> getCurves,
        IReadOnlyDictionary<string, Motion> copied)
    {
        CurveBuilder<PoseChannel> builder = new(File);

        foreach (KeyPose keyPose in keyPoses)
        {
            builder.Add(
                keyPose.At,
                keyPose.Copy is CopiedPose copy ? CopyKeys(copy, copied[copy.Motion], getCurves(copied[copy.Motion]), keyPose.At) : [],
                KeyPoseValues.Read(keyPose));
        }

        if (File.LeftLegFollowsAfterFrames is int followingFrames)
        {
            for (PoseChannel right = PoseChannel.RightFootX; right <= PoseChannel.RightFootOut; right++)
            {
                builder.LetFollow(right, right - PoseChannel.RightFootX + PoseChannel.LeftFootX, followingFrames);
            }
        }

        return builder.Build();
    }

    /// <summary>Gives the pose of a picture of another movement as keys for this one, which then goes on just as fast.</summary>
    private Dictionary<PoseChannel, CurveKey> CopyKeys(
        CopiedPose copy, Motion source, IReadOnlyDictionary<PoseChannel, PoseCurve> sourceCurves, float newFrame)
    {
        PoseChannel[] unusedPlace = GetPose(copy.Frame, sourceCurves)[PoseChannel.ShovelIsPlacedByTip] > 0.5f
            ? [PoseChannel.ShovelHandX, PoseChannel.ShovelHandY, PoseChannel.ShovelHandSide]
            : [PoseChannel.ShovelTipX, PoseChannel.ShovelTipY, PoseChannel.ShovelTipSide];

        return CurveBuilder<PoseChannel>.Copy(
            sourceCurves.Where(pair => !unusedPlace.Contains(pair.Key) && (copy.Only is null || copy.Only.Contains(GetPart(pair.Key)))),
            copy.Frame,
            newFrame,
            speedShare: source.UsualFramesPerSecond / UsualFramesPerSecond);
    }

    private static PosePart GetPart(PoseChannel channel)
    {
        return channel switch
        {
            >= PoseChannel.RightFootX and <= PoseChannel.RightFootOut => PosePart.RightFoot,
            >= PoseChannel.LeftFootX and <= PoseChannel.LeftFootOut => PosePart.LeftFoot,
            >= PoseChannel.RightArmSwing and <= PoseChannel.RightArmIn => PosePart.RightArm,
            >= PoseChannel.LeftArmSwing and <= PoseChannel.LeftArmIn => PosePart.LeftArm,
            >= PoseChannel.ShovelHandX and <= PoseChannel.LeftGripHold => PosePart.Shovel,
            _ => PosePart.Body,
        };
    }
}
