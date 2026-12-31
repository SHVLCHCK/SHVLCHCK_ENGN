// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>
/// Lets loose things swing after a figure, such as a ponytail. Each has a loose end, which is pulled to its place as if by a spring, while the air holds
/// it back.
/// </summary>
/// <param name="skeleton">The figure.</param>
internal sealed class FigureSwinging(FigureSkeleton skeleton)
{
    /// <summary>A figure that suddenly is somewhere else, such as at the start of a room, does not drag its hair across it. In units per step.</summary>
    private const float LongestStep = 60f;

    private readonly Vector3[] ends = new Vector3[skeleton.SwingCount];
    private readonly Vector3[] speeds = new Vector3[skeleton.SwingCount];
    private Vector3[] pulls = new Vector3[skeleton.SwingCount];
    private Vector3[] previousPulls = new Vector3[skeleton.SwingCount];
    private bool hasBegun;

    /// <summary>Where each loose end is, seen from where it would be without swinging.</summary>
    public ReadOnlySpan<Vector3> Pulls => pulls;

    /// <summary>The same in the step before, for smooth drawing.</summary>
    public ReadOnlySpan<Vector3> PreviousPulls => previousPulls;

    /// <summary>Lets everything hang still, because the figure is somebody else now.</summary>
    public void Restart()
    {
        hasBegun = false;
        Array.Clear(pulls);
        Array.Clear(previousPulls);
    }

    /// <summary>Plays one step.</summary>
    /// <param name="pose">The pose of the figure.</param>
    /// <param name="frames">Room for its joints, which this changes.</param>
    /// <param name="place">Where the figure stands in the world, in its own units.</param>
    /// <param name="turn">How the figure is turned in the world.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(ReadOnlySpan<JointPose> pose, FigureFrames frames, Vector3 place, Quaternion turn, float seconds)
    {
        if (pulls.Length == 0)
        {
            return;
        }

        (pulls, previousPulls) = (previousPulls, pulls);
        previousPulls.CopyTo(pulls, 0);
        skeleton.Solve(pose, pulls, frames);

        for (int joint = 0; joint < frames.Joints.Length; joint++)
        {
            if (skeleton.GetSwing(joint) is SwingSettings swing)
            {
                StepEnd(swing, frames, joint, place, turn, seconds);
            }
        }

        hasBegun = true;
    }

    private void StepEnd(in SwingSettings swing, FigureFrames frames, int joint, Vector3 place, Quaternion turn, float seconds)
    {
        // Where the end would be if it did not swing. What carries it may swing too, so that is found first.
        Vector3 rest = frames.Joints[joint].Place + Vector3.Transform(swing.ToEnd, skeleton.GetTurnWithoutSwing(joint, frames));
        Vector3 wanted = place + Vector3.Transform(rest, turn);
        int number = swing.Number;

        if (!hasBegun || Vector3.Distance(wanted, ends[number]) > LongestStep + swing.ToEnd.Length())
        {
            ends[number] = wanted;
            speeds[number] = Vector3.Zero;
        }

        float speed = swing.SwingsPerSecond * MathF.Tau;

        // The new speed counts for the way, which keeps a spring from shaking itself to pieces.
        Vector3 pull = (wanted - ends[number]) * (speed * speed);
        speeds[number] = (speeds[number] + (pull * seconds)) / (1f + (2f * swing.Calm * speed * seconds));
        ends[number] += speeds[number] * seconds;
        pulls[number] = Vector3.Transform(ends[number] - wanted, Quaternion.Conjugate(turn));
    }
}
