// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;

namespace Shvlchck.JointedFigures;

/// <summary>One movement of a figure, ready to be played by a <see cref="JointedPlayer"/>.</summary>
public sealed class JointedMovement
{
    private const string Right = "right-";
    private const string Left = "left-";

    private readonly List<JointTrack> tracks = [];

    /// <param name="name">Its name.</param>
    /// <param name="entry">What the file says.</param>
    /// <param name="skeleton">The joints.</param>
    /// <param name="source">The file, for messages.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when the movement has a mistake.</exception>
    internal JointedMovement(string name, JointedMovementEntry entry, FigureSkeleton skeleton, FigureSource source)
    {
        string path = FigureSource.GetPath("movements", name);

        if (entry.Seconds is null == entry.RoundLength is null)
        {
            throw source.DescribeMistake(path, $"The movement '{name}' needs either 'seconds' or 'roundLength'.");
        }

        if (entry.Poses.Count == 0)
        {
            throw source.DescribeMistake(path, $"The movement '{name}' has no poses.");
        }

        for (int index = 1; index < entry.Poses.Count; index++)
        {
            if (entry.Poses[index].At <= entry.Poses[index - 1].At)
            {
                throw source.DescribeMistake($"{path}.poses[{index}].at", $"The poses of '{name}' must be in the order of their moments, and {entry.Poses[index].At} is not after {entry.Poses[index - 1].At}.");
            }
        }

        Name = name;
        Seconds = entry.Seconds;
        RoundLength = entry.RoundLength;
        Repeats = entry.Repeats == true;
        FlowSeconds = entry.FlowSeconds;
        Moments = [.. (entry.Moments ?? new Dictionary<string, float>()).Select(pair => new JointedMoment(pair.Key, pair.Value))];

        foreach (string joint in entry.Poses.SelectMany(pose => pose.Joints.Keys).Distinct())
        {
            JointInPose[] poses =
            [
                .. entry.Poses.Select((pose, number) => (Pose: pose, Path: $"{path}.poses[{number}].joints"))
                    .Where(pose => pose.Pose.Joints.ContainsKey(joint))
                    .Select(pose => ReadPose(pose.Pose, joint, source, FigureSource.GetPath(pose.Path, joint))),
            ];
            JointTrack track = new(skeleton.FindJoint(joint, source, poses[0].Path), poses, Repeats);
            tracks.Add(track);

            if (entry.LeftFollows?.Contains(joint) == true)
            {
                string leftFollows = $"{path}.leftFollows";

                if (!joint.StartsWith(Right, StringComparison.Ordinal))
                {
                    throw source.DescribeMistake(leftFollows, $"The movement '{name}' lets the left partner of '{joint}' follow, but only the name of a joint on the right side begins with '{Right}'.");
                }

                tracks.Add(track with { Joint = skeleton.FindJoint(Left + joint[Right.Length..], source, leftFollows), IsPartner = true });
            }
        }
    }

    /// <summary>Gets its name.</summary>
    public string Name { get; }

    /// <summary>Gets how many seconds it takes once, or null when it is as fast as the figure.</summary>
    public float? Seconds { get; }

    /// <summary>Gets how far the figure goes in one round, in its own units, or null when it takes a fixed time.</summary>
    public float? RoundLength { get; }

    /// <summary>Gets whether it begins again when it ends.</summary>
    public bool Repeats { get; }

    /// <summary>Gets how many seconds the figure needs to flow into it.</summary>
    public float FlowSeconds { get; }

    /// <summary>Gets its moments with names, in the order of the file.</summary>
    public IReadOnlyList<JointedMoment> Moments { get; }

    /// <summary>
    /// Finds how much of the movement is over, when something with several parts decides that, such as a move of a fight. The movement names the moment
    /// in which each part begins. So a blade is down in the step in which the blow counts, whatever the times of the parts are.
    /// </summary>
    /// <remarks>
    /// The first part begins with the movement and needs no moment. The second part with the same name begins at a moment with <c>-2</c> behind the
    /// name, such as <c>strike-2</c>.
    /// </remarks>
    /// <typeparam name="T">The kind of the parts, such as <c>MovePart</c>.</typeparam>
    /// <param name="parts">The parts, in order.</param>
    /// <param name="getName">Gives the name of a part, such as <c>static part =&gt; part.KindName</c>.</param>
    /// <param name="partIndex">Which part goes on, counted from 0.</param>
    /// <param name="partProgress">How much of that part is over, from 0 to 1.</param>
    /// <returns>A number from 0 to 1, for <see cref="JointedPlayer.LeadOver"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when the movement does not name the moment in which a part begins.</exception>
    public float FindMoment<T>(IReadOnlyList<T> parts, Func<T, string> getName, int partIndex, float partProgress)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(getName);
        return float.Lerp(FindBeginning(parts, getName, partIndex), FindBeginning(parts, getName, partIndex + 1), partProgress);
    }

    /// <summary>Gives what the movement does at a moment. Joints that it does not name keep what they have.</summary>
    /// <param name="moment">The part of it that is over, from 0 to 1.</param>
    /// <param name="pose">The pose, which is changed.</param>
    /// <param name="shares">How much of the movement counts for each joint, or nothing for all of it.</param>
    internal void Apply(float moment, Span<JointPose> pose, ReadOnlySpan<float> shares = default)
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

    private float FindBeginning<T>(IReadOnlyList<T> parts, Func<T, string> getName, int partIndex)
    {
        if (partIndex == 0)
        {
            return 0f;
        }

        if (partIndex == parts.Count)
        {
            return 1f;
        }

        string name = getName(parts[partIndex]);
        int number = 1 + CountEarlier(parts, getName, partIndex, name);

        for (int index = 0; index < Moments.Count; index++)
        {
            if (IsMoment(Moments[index].Name, name, number))
            {
                return Moments[index].At;
            }
        }

        string wanted = number == 1 ? name : $"{name}-{number}";
        throw new ArgumentException($"The movement '{Name}' needs a moment '{wanted}', because what it shows has such a part.", nameof(parts));
    }

    private static int CountEarlier<T>(IReadOnlyList<T> parts, Func<T, string> getName, int partIndex, string name)
    {
        int count = 0;

        for (int index = 1; index < partIndex; index++)
        {
            if (getName(parts[index]) == name)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Compares without making a text, because this happens in every step.</summary>
    private static bool IsMoment(string moment, string name, int number)
    {
        return number == 1
            ? moment == name
            : moment.StartsWith(name, StringComparison.Ordinal)
                && moment.Length > name.Length + 1
                && moment[name.Length] == '-'
                && int.TryParse(moment.AsSpan(name.Length + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int found)
                && found == number;
    }

    private static JointInPose ReadPose(JointedMovementPose pose, string joint, FigureSource source, string path)
    {
        JointPoseEntry entry = pose.Joints[joint];
        return new JointInPose(
            pose.At,
            path,
            entry.Move is null ? null : source.ReadPlace(entry.Move, $"{path}.move"),
            entry.Turn is null ? null : source.ReadPlace(entry.Turn, $"{path}.turn"),
            entry.Hold,
            entry.High - 1f,
            entry.Bend);
    }

    /// <summary>What one pose says about one joint.</summary>
    private readonly record struct JointInPose(float At, string Path, Vector3? Move, Vector3? Turn, float? Hold, float? ExtraHeight, float? Bend);

    /// <summary>What the movement does with one joint. Each of its values has its own curve, or null when no pose names it.</summary>
    private sealed record JointTrack
    {
        private readonly PoseCurve? move;
        private readonly PoseCurve? turn;
        private readonly PoseCurve? hold;
        private readonly PoseCurve? high;
        private readonly PoseCurve? bend;

        public JointTrack(int joint, JointInPose[] poses, bool repeats)
        {
            Joint = joint;
            move = CreateCurve(poses, pose => pose.Move, repeats);
            turn = CreateCurve(poses, pose => pose.Turn, repeats);
            hold = CreateCurve(poses, pose => ToVector(pose.Hold), repeats);
            high = CreateCurve(poses, pose => ToVector(pose.ExtraHeight), repeats);
            bend = CreateCurve(poses, pose => ToVector(pose.Bend), repeats);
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

        private static Vector3? ToVector(float? number)
        {
            return number is float value ? new Vector3(value) : null;
        }

        private static PoseCurve? CreateCurve(JointInPose[] poses, Func<JointInPose, Vector3?> read, bool repeats)
        {
            (float, Vector3)[] points = [.. poses.Where(pose => read(pose) is not null).Select(pose => (pose.At, read(pose)!.Value))];
            return points.Length == 0 ? null : new PoseCurve(points, repeats);
        }
    }
}

/// <summary>A moment with a name, such as the one in which a blade hits.</summary>
/// <param name="Name">The name.</param>
/// <param name="At">The part of the movement that is over then, from 0 to 1.</param>
public readonly record struct JointedMoment(string Name, float At);
