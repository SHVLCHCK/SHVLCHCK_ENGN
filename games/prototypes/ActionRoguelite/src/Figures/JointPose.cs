// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>What a movement does with one joint. Everything is a plain number, so that poses can be mixed and flow into each other.</summary>
/// <param name="Move">How far it is from its place while standing.</param>
/// <param name="Turn">How it is turned, in degrees.</param>
/// <param name="Hold">How firmly it holds on to something else, from 0 to 1.</param>
/// <param name="ExtraHeight">How much higher everything on it is, as a part of its height.</param>
/// <param name="Bend">How far the elbow or knee before it goes around, in degrees.</param>
internal readonly record struct JointPose(Vector3 Move, Vector3 Turn, float Hold, float ExtraHeight, float Bend)
{
    public static JointPose operator +(in JointPose first, in JointPose second)
    {
        return new JointPose(
            first.Move + second.Move,
            first.Turn + second.Turn,
            first.Hold + second.Hold,
            first.ExtraHeight + second.ExtraHeight,
            first.Bend + second.Bend);
    }

    public static JointPose operator -(in JointPose first, in JointPose second)
    {
        return first + (second * -1f);
    }

    public static JointPose operator *(in JointPose pose, float share)
    {
        return new JointPose(pose.Move * share, pose.Turn * share, pose.Hold * share, pose.ExtraHeight * share, pose.Bend * share);
    }

    public static JointPose Mix(in JointPose first, in JointPose second, float share)
    {
        return first + ((second - first) * share);
    }

    /// <summary>Gives the pose of the partner on the other side, as in a mirror.</summary>
    public JointPose Mirror()
    {
        return this with
        {
            Move = Move with { Z = -Move.Z },
            Turn = new Vector3(Turn.X, -Turn.Y, -Turn.Z),
            Bend = -Bend,
        };
    }
}
