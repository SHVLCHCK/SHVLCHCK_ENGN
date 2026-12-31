// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Figures.Files;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>One movement of a figure, ready to be played.</summary>
internal sealed class FigureMovement
{
    private const string Right = "right-";
    private const string Left = "left-";

    private readonly List<JointTrack> tracks = [];

    /// <param name="name">Its name.</param>
    /// <param name="entry">What the file says.</param>
    /// <param name="skeleton">The joints.</param>
    /// <param name="fileName">The file, for messages.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when the movement has a mistake.</exception>
    public FigureMovement(string name, MovementEntry entry, FigureSkeleton skeleton, string fileName)
    {
        if (entry.Seconds is null == entry.RoundLength is null)
        {
            throw FigureMistake.In(fileName, $"The movement '{name}' needs either 'seconds' or 'roundLength'.");
        }

        if (entry.Poses.Count == 0)
        {
            throw FigureMistake.In(fileName, $"The movement '{name}' has no poses.");
        }

        for (int index = 1; index < entry.Poses.Count; index++)
        {
            if (entry.Poses[index].At <= entry.Poses[index - 1].At)
            {
                throw FigureMistake.In(fileName, $"The poses of '{name}' must be in the order of their moments, and {entry.Poses[index].At} is not after {entry.Poses[index - 1].At}.");
            }
        }

        Name = name;
        Seconds = entry.Seconds;
        RoundLength = entry.RoundLength;
        Repeats = entry.Repeats == true;
        FlowSeconds = entry.FlowSeconds;
        Moments = [.. (entry.Moments ?? new Dictionary<string, float>()).Select(pair => new FigureMoment(pair.Key, pair.Value))];

        foreach (string joint in entry.Poses.SelectMany(pose => pose.Joints.Keys).Distinct())
        {
            JointTrack track = new(
                skeleton.FindJoint(joint, name), [.. entry.Poses.Where(pose => pose.Joints.ContainsKey(joint)).Select(pose => (pose.At, pose.Joints[joint]))], Repeats, name, fileName);
            tracks.Add(track);

            if (entry.LeftFollows?.Contains(joint) == true)
            {
                if (!joint.StartsWith(Right, StringComparison.Ordinal))
                {
                    throw FigureMistake.In(fileName, $"The movement '{name}' lets the left partner of '{joint}' follow, but only the name of a joint on the right side begins with '{Right}'.");
                }

                tracks.Add(track with { Joint = skeleton.FindJoint(Left + joint[Right.Length..], name), IsPartner = true });
            }
        }
    }

    public string Name { get; }

    public float? Seconds { get; }

    public float? RoundLength { get; }

    public bool Repeats { get; }

    public float FlowSeconds { get; }

    public IReadOnlyList<FigureMoment> Moments { get; }

    /// <summary>Gives what the movement does at a moment. Joints that it does not name keep what they have.</summary>
    /// <param name="moment">The part of it that is over, from 0 to 1.</param>
    /// <param name="pose">The pose, which is changed.</param>
    /// <param name="shares">How much of the movement counts for each joint, or nothing for all of it.</param>
    public void Apply(float moment, Span<JointPose> pose, ReadOnlySpan<float> shares = default)
    {
        foreach (JointTrack track in tracks)
        {
            float share = shares.IsEmpty ? 1f : shares[track.Joint];

            if (share > 0f)
            {
                ref JointPose joint = ref pose[track.Joint];
                joint = JointPose.Mix(joint, track.Get(moment, joint), share);
            }
        }
    }

    /// <summary>What the movement does with one joint. Each of its values has its own curve, or null when no pose names it.</summary>
    private sealed record JointTrack
    {
        private readonly PoseCurve? move;
        private readonly PoseCurve? turn;
        private readonly PoseCurve? hold;
        private readonly PoseCurve? high;
        private readonly PoseCurve? bend;

        public JointTrack(int joint, (float At, JointPoseEntry Entry)[] poses, bool repeats, string name, string fileName)
        {
            Joint = joint;
            move = CreateCurve(poses, entry => entry.Move is null ? null : FigureSpace.ReadPlace(entry.Move, fileName, name), repeats);
            turn = CreateCurve(poses, entry => entry.Turn is null ? null : FigureSpace.ReadPlace(entry.Turn, fileName, name), repeats);
            hold = CreateCurve(poses, entry => entry.Hold is float value ? new Vector3(value) : null, repeats);
            high = CreateCurve(poses, entry => entry.High is float value ? new Vector3(value - 1f) : null, repeats);
            bend = CreateCurve(poses, entry => entry.Bend is float value ? new Vector3(value) : null, repeats);
        }

        public int Joint { get; init; }

        /// <summary>Whether it is the partner on the left side, which does the same half a round later and as in a mirror.</summary>
        public bool IsPartner { get; init; }

        public JointPose Get(float moment, in JointPose before)
        {
            if (!IsPartner)
            {
                return Read(moment, before);
            }

            float earlier = moment + 0.5f;
            return Read(earlier >= 1f ? earlier - 1f : earlier, before.Mirror()).Mirror();
        }

        private JointPose Read(float moment, in JointPose before)
        {
            return new JointPose(
                move?.Get(moment) ?? before.Move,
                turn?.Get(moment) ?? before.Turn,
                hold?.Get(moment).X ?? before.Hold,
                high?.Get(moment).X ?? before.ExtraHeight,
                bend?.Get(moment).X ?? before.Bend);
        }

        private static PoseCurve? CreateCurve((float At, JointPoseEntry Entry)[] poses, Func<JointPoseEntry, Vector3?> read, bool repeats)
        {
            (float, Vector3)[] points = [.. poses.Where(pose => read(pose.Entry) is not null).Select(pose => (pose.At, read(pose.Entry)!.Value))];
            return points.Length == 0 ? null : new PoseCurve(points, repeats);
        }
    }
}

/// <summary>A moment with a name, such as the one in which a blade hits.</summary>
/// <param name="Name">The name.</param>
/// <param name="At">The part of the movement that is over then, from 0 to 1.</param>
internal readonly record struct FigureMoment(string Name, float At);
