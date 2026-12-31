// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.JointedFigures;

/// <summary>The joints and bones of a figure. It works out where all of them are in a pose, in space and without a camera.</summary>
internal sealed class FigureSkeleton
{
    private const int PointsOfALimb = 3;

    private const string JointsPath = "build.joints";
    private const string LimbsPath = "build.limbs";

    private readonly FigureSource source;
    private readonly Dictionary<string, int> jointNumbers = [];
    private readonly Joint[] joints;
    private readonly Limb[] limbs;

    /// <param name="build">How the figure is put together.</param>
    /// <param name="source">The file that says so, for messages.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when a name is missing, or a joint comes before the one that carries it.</exception>
    public FigureSkeleton(JointedBuild build, FigureSource source)
    {
        this.source = source;
        joints = new Joint[build.Joints.Count];
        List<string> swinging = [];

        foreach ((string name, JointEntry entry) in build.Joints)
        {
            int number = jointNumbers.Count;
            joints[number] = CreateJoint(name, entry, swinging);
            jointNumbers.Add(name, number);
        }

        IReadOnlyDictionary<string, JointedLimb> limbEntries = build.Limbs ?? new Dictionary<string, JointedLimb>();
        LimbNames = [.. limbEntries.Keys];
        limbs = [.. limbEntries.Select(pair => CreateLimb(pair.Key, pair.Value))];
        JointNames = [.. build.Joints.Keys];
        Groups = [.. build.Joints.Values.Select(joint => joint.Group ?? "").Distinct()];
        SwingCount = swinging.Count;
    }

    public IReadOnlyList<string> JointNames { get; }

    public IReadOnlyList<string> LimbNames { get; }

    /// <summary>The names of the groups of joints. Joints without one are in the group without a name.</summary>
    public IReadOnlyList<string> Groups { get; }

    /// <summary>Where the joints are while the figure stands.</summary>
    public IEnumerable<Vector3> RestPlaces => joints.Select(joint => joint.Rest);

    /// <summary>How many joints swing by themselves.</summary>
    public int SwingCount { get; }

    /// <summary>Finds the number of a joint.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="file">The file that names it.</param>
    /// <param name="path">Where that file does so.</param>
    public int FindJoint(string name, FigureSource file, string path)
    {
        return jointNumbers.TryGetValue(name, out int number)
            ? number
            : throw file.DescribeMistake(path, $"There is no joint '{name}'{(joints.Length > jointNumbers.Count ? " before this one" : "")}. There are: {string.Join(", ", jointNumbers.Keys)}.");
    }

    /// <summary>Finds the number of a joint that code names.</summary>
    /// <exception cref="ArgumentException">Thrown when there is no such joint.</exception>
    public int FindJoint(string name)
    {
        return jointNumbers.TryGetValue(name, out int number)
            ? number
            : throw new ArgumentException($"The figure has no joint '{name}'. It has: {string.Join(", ", jointNumbers.Keys)}.", nameof(name));
    }

    /// <summary>Finds the number of a bone.</summary>
    /// <param name="limb">The name of its limb.</param>
    /// <param name="bone">Which of the two bones it is.</param>
    /// <param name="path">Where the file of the figure names it.</param>
    public int FindBone(string limb, LimbBone bone, string path)
    {
        for (int number = 0; number < LimbNames.Count; number++)
        {
            if (LimbNames[number] == limb)
            {
                return (number * 2) + (int)bone;
            }
        }

        throw source.DescribeMistake(path, $"There is no limb '{limb}'. There are: {string.Join(", ", LimbNames)}.");
    }

    /// <summary>How long a bone is while the figure stands.</summary>
    public float GetBoneLength(int bone)
    {
        Limb limb = limbs[bone / 2];
        return bone % 2 == (int)LimbBone.Upper ? limb.UpperLength : limb.LowerLength;
    }

    public string GetGroup(int joint)
    {
        return joints[joint].Group;
    }

    /// <summary>How the joint swings, or null.</summary>
    public SwingSettings? GetSwing(int joint)
    {
        return joints[joint].Swing;
    }

    /// <summary>Works out where everything is.</summary>
    /// <param name="pose">What each joint does.</param>
    /// <param name="swings">Where the loose end of each swinging joint is, seen from where it would be without swinging.</param>
    /// <param name="frames">Gets where the joints and bones are.</param>
    public void Solve(ReadOnlySpan<JointPose> pose, ReadOnlySpan<Vector3> swings, FigureFrames frames)
    {
        for (int number = 0; number < joints.Length; number++)
        {
            frames.Joints[number] = SolveJoint(joints[number], pose[number], swings, frames);
        }

        for (int number = 0; number < limbs.Length; number++)
        {
            SolveLimb(limbs[number], pose, frames, number);
        }
    }

    /// <summary>Gives how a swinging joint would be turned if it did not swing. Its own turn in the pose does not count.</summary>
    public Quaternion GetTurnWithoutSwing(int joint, FigureFrames frames)
    {
        int carrier = joints[joint].Carrier;
        return carrier < 0 ? Quaternion.Identity : frames.Joints[carrier].Turn;
    }

    private static PlaceInSpace SolveJoint(in Joint joint, in JointPose pose, ReadOnlySpan<Vector3> swings, FigureFrames frames)
    {
        PlaceInSpace carrier = joint.Carrier < 0 ? PlaceInSpace.Ground : frames.Joints[joint.Carrier];
        PlaceInSpace own = new(carrier.Find(joint.FromCarrier + pose.Move), carrier.Turn * FigureSpace.Turn(pose.Turn), carrier.High * (1f + pose.ExtraHeight));

        if (joint.HeldJoint >= 0 && pose.Hold > 0f)
        {
            // A hand keeps its own place on what it holds, also while the body does something else.
            PlaceInSpace held = frames.Joints[joint.HeldJoint];
            own = own with { Place = Vector3.Lerp(own.Place, held.Find(joint.FromHeld), MathF.Min(pose.Hold, 1f)) };
        }

        if (joint.Swing is SwingSettings swing)
        {
            Vector3 way = Vector3.Transform(swing.ToEnd, own.Turn);
            Vector3 swung = Vector3.Normalize(way + swings[swing.Number]);
            own = own with { Turn = FigureSpace.TurnBetween(Vector3.Normalize(way), swung, swing.MostRadians) * own.Turn };
        }

        return own;
    }

    /// <summary>
    /// Finds the knee or elbow from both ends. The two bones are the sides of a triangle, which lies on the side to which the limb bends.
    /// </summary>
    private static void SolveLimb(in Limb limb, ReadOnlySpan<JointPose> pose, FigureFrames frames, int number)
    {
        PlaceInSpace carrier = frames.Joints[limb.Carrier];
        Vector3 start = carrier.Find(limb.FromCarrier);
        Vector3 end = frames.Joints[limb.End].Find(limb.FromEnd);
        Vector3 way = end - start;
        float distance = MathF.Max(way.Length(), 0.001f);
        Vector3 along = way / distance;

        // Too far away, both bones get longer by the same share. Too near, they fold up.
        float longer = MathF.Max(distance / (limb.UpperLength + limb.LowerLength), 1f);
        float upper = limb.UpperLength * longer;
        float lower = limb.LowerLength * longer;
        float toMiddle = Math.Clamp(((distance * distance) + (upper * upper) - (lower * lower)) / (2f * distance), -upper, upper);
        float aside = MathF.Sqrt(MathF.Max((upper * upper) - (toMiddle * toMiddle), 0f));

        Vector3 bend = Vector3.Transform(limb.Bend, carrier.Turn);
        bend = Vector3.Transform(bend, Quaternion.CreateFromAxisAngle(along, float.DegreesToRadians(pose[limb.End].Bend)));
        bend -= along * Vector3.Dot(bend, along);
        bend = bend.LengthSquared() > 0.000001f ? Vector3.Normalize(bend) : Vector3.Transform(Vector3.UnitX, FigureSpace.TurnUpTo(-along, Vector3.UnitX));
        Vector3 middle = start + (along * toMiddle) + (bend * aside);

        frames.Bones[(number * 2) + (int)LimbBone.Upper] = CreateBone(start, middle, bend * limb.FrontSide);
        frames.Bones[(number * 2) + (int)LimbBone.Lower] = CreateBone(middle, end, bend * limb.FrontSide);
    }

    private static BoneInSpace CreateBone(Vector3 start, Vector3 end, Vector3 front)
    {
        Vector3 up = start - end;
        float length = up.Length();
        return new BoneInSpace(start, end, FigureSpace.TurnUpTo(length > 0.0001f ? up / length : Vector3.UnitY, front));
    }

    private Joint CreateJoint(string name, JointEntry entry, List<string> swinging)
    {
        string path = FigureSource.GetPath(JointsPath, name);
        Vector3 rest = source.ReadPlace(entry.At, $"{path}.at");
        int carrier = entry.On is null ? -1 : FindJoint(entry.On, source, $"{path}.on");
        int held = entry.Holds is null ? -1 : FindJoint(entry.Holds.On, source, $"{path}.holds.on");
        SwingSettings? swing = null;

        if (entry.Swings is JointSwing wanted)
        {
            swing = new SwingSettings(
                swinging.Count, source.ReadPlace(wanted.End, $"{path}.swings.end") - rest, wanted.SwingsPerSecond, wanted.Calm, float.DegreesToRadians(wanted.MostDegrees));
            swinging.Add(name);

            if (swing.Value.ToEnd.LengthSquared() < 0.0001f)
            {
                throw source.DescribeMistake($"{path}.swings.end", $"The loose end of '{name}' must be somewhere else than the joint.");
            }
        }

        return new Joint(
            entry.Group ?? "",
            rest,
            carrier,
            carrier < 0 ? rest : rest - joints[carrier].Rest,
            held,
            held < 0 ? Vector3.Zero : source.ReadPlace(entry.Holds!.At, $"{path}.holds.at") - joints[held].Rest,
            swing);
    }

    private Limb CreateLimb(string name, JointedLimb entry)
    {
        string path = FigureSource.GetPath(LimbsPath, name);

        if (entry.Points.Count != PointsOfALimb)
        {
            throw source.DescribeMistake($"{path}.points", $"The limb '{name}' needs three points: its upper end, its middle and its lower end.");
        }

        Vector3 start = source.ReadPlace(entry.Points[0], $"{path}.points[0]");
        Vector3 middle = source.ReadPlace(entry.Points[1], $"{path}.points[1]");
        Vector3 end = source.ReadPlace(entry.Points[2], $"{path}.points[2]");
        Vector3 along = end - start;
        Vector3 bend = middle - start;
        bend -= along * (Vector3.Dot(bend, along) / MathF.Max(along.LengthSquared(), 0.0001f));

        if (bend.Length() < 0.01f)
        {
            throw source.DescribeMistake($"{path}.points[1]", $"The middle of the limb '{name}' lies on the straight line between its ends, so nobody knows where it bends to.");
        }

        int carrier = FindJoint(entry.On, source, $"{path}.on");
        int endJoint = FindJoint(entry.To, source, $"{path}.to");
        bend = Vector3.Normalize(bend);
        return new Limb(
            carrier,
            start - joints[carrier].Rest,
            endJoint,
            end - joints[endJoint].Rest,
            Vector3.Distance(start, middle),
            Vector3.Distance(middle, end),
            bend,
            bend.X >= 0f ? 1f : -1f);
    }

    /// <param name="Group">The name of its group.</param>
    /// <param name="Rest">Its place while standing.</param>
    /// <param name="Carrier">The number of the joint that carries it, or -1 for the ground.</param>
    /// <param name="FromCarrier">Its place, seen from there.</param>
    /// <param name="HeldJoint">The number of the joint that it can hold on to, or -1.</param>
    /// <param name="FromHeld">The place that it then holds, seen from there.</param>
    /// <param name="Swing">How it swings, or null.</param>
    private readonly record struct Joint(
        string Group, Vector3 Rest, int Carrier, Vector3 FromCarrier, int HeldJoint, Vector3 FromHeld, SwingSettings? Swing);

    /// <param name="Carrier">The joint that carries the upper end.</param>
    /// <param name="FromCarrier">The upper end, seen from there.</param>
    /// <param name="End">The joint at the lower end.</param>
    /// <param name="FromEnd">The lower end, seen from there.</param>
    /// <param name="UpperLength">The length of the upper bone.</param>
    /// <param name="LowerLength">The length of the lower bone.</param>
    /// <param name="Bend">Where the middle goes when the limb bends.</param>
    /// <param name="FrontSide">1 when that is its front, such as at a knee, and -1 for its back, such as at an elbow.</param>
    private readonly record struct Limb(
        int Carrier, Vector3 FromCarrier, int End, Vector3 FromEnd, float UpperLength, float LowerLength, Vector3 Bend, float FrontSide);
}

/// <summary>How a joint swings after the figure.</summary>
/// <param name="Number">Its number among the swinging joints.</param>
/// <param name="ToEnd">Its loose end, seen from the joint while the figure stands.</param>
/// <param name="SwingsPerSecond">How fast it swings.</param>
/// <param name="Calm">How quickly it calms down.</param>
/// <param name="MostRadians">How far it turns at most.</param>
internal readonly record struct SwingSettings(int Number, Vector3 ToEnd, float SwingsPerSecond, float Calm, float MostRadians);

/// <summary>Where a joint is and how it is turned.</summary>
/// <param name="Place">Its place.</param>
/// <param name="Turn">Its turn.</param>
/// <param name="High">How many times as high everything on it is.</param>
internal readonly record struct PlaceInSpace(Vector3 Place, Quaternion Turn, float High)
{
    public static PlaceInSpace Ground { get; } = new(Vector3.Zero, Quaternion.Identity, 1f);

    /// <summary>Gives a place on it. What gets higher gets thinner, so that it stays as much as it was.</summary>
    public Vector3 Find(Vector3 fromHere)
    {
        float wide = 1f / MathF.Sqrt(High);
        return Place + Vector3.Transform(fromHere * new Vector3(wide, High, wide), Turn);
    }
}

/// <summary>Where a bone is. Its top is the upper end.</summary>
/// <param name="Start">The upper end.</param>
/// <param name="End">The lower end.</param>
/// <param name="Turn">How it is turned.</param>
internal readonly record struct BoneInSpace(Vector3 Start, Vector3 End, Quaternion Turn);

/// <summary>Room for the places of all joints and bones of a figure.</summary>
/// <param name="skeleton">The figure.</param>
internal sealed class FigureFrames(FigureSkeleton skeleton)
{
    public PlaceInSpace[] Joints { get; } = new PlaceInSpace[skeleton.JointNames.Count];

    /// <summary>The upper and the lower bone of each limb.</summary>
    public BoneInSpace[] Bones { get; } = new BoneInSpace[skeleton.LimbNames.Count * 2];
}
