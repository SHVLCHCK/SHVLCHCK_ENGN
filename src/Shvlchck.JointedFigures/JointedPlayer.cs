// 261231_code
// 261231_documentation
using System.Numerics;

namespace Shvlchck.JointedFigures;

/// <summary>
/// Plays the movements of one figure. A movement can change at any moment: the figure flows into the new one from wherever it is. A second movement,
/// such as a blow, can go on over the first one, and leaves out the joints that are busy.
/// </summary>
/// <remarks>Each <see cref="JointedActor"/> has one, and moves it on with every step.</remarks>
public sealed class JointedPlayer
{
    /// <summary>How long a group of joints needs to join the movement on top, or to leave it.</summary>
    private const float SecondsToChange = 0.12f;

    private readonly JointedFigure figure;
    private readonly FigureSkeleton skeleton;
    private readonly float[] groupShares;
    private readonly float[] wantedGroupShares;
    private readonly int[] groupOfJoint;
    private readonly float[] jointShares;
    private readonly List<string> reached = [];

    /// <summary>What is left of the way from the old pose to the new movement, when the flow began.</summary>
    private readonly JointPose[] rest;
    private JointPose[] pose;
    private JointPose[] previousPose;
    private JointedMovement movement;
    private JointedMovement? over;
    private float moment;
    private float overMoment;
    private float flowSeconds;
    private float flowTime;

    /// <summary>Whether the game says how far the movement on top is, and whether it did so since the last step.</summary>
    private bool isLed;
    private bool wasLed;

    /// <param name="figure">The figure.</param>
    /// <param name="first">The name of the one with which it begins.</param>
    /// <param name="startsAt">The part of it that is skipped.</param>
    internal JointedPlayer(JointedFigure figure, string first, float startsAt = 0f)
    {
        this.figure = figure;
        skeleton = figure.Skeleton;
        int jointCount = skeleton.JointNames.Count;
        rest = new JointPose[jointCount];
        pose = new JointPose[jointCount];
        previousPose = new JointPose[jointCount];
        jointShares = new float[jointCount];
        groupOfJoint = [.. Enumerable.Range(0, jointCount).Select(joint => IndexOfGroup(skeleton.GetGroup(joint)))];
        groupShares = new float[skeleton.Groups.Count];
        Array.Fill(groupShares, 1f);
        wantedGroupShares = [.. groupShares];
        movement = Find(first);
        Restart(first, startsAt);
    }

    /// <summary>Gets the name of the movement below, such as running.</summary>
    public string Playing => movement.Name;

    /// <summary>Gets the name of the movement that goes on over it, such as a blow, or null.</summary>
    public string? PlayingOver => over?.Name;

    /// <summary>Gets the part of the movement below that is over, from 0 to 1.</summary>
    public float Moment => moment;

    internal ReadOnlySpan<JointPose> Pose => pose;

    /// <summary>The pose of the step before, for smooth drawing.</summary>
    internal ReadOnlySpan<JointPose> PreviousPose => previousPose;

    /// <summary>Forgets everything and begins anew, such as when the figure becomes somebody else. It does not flow there.</summary>
    /// <param name="first">The name of the movement with which it begins.</param>
    /// <param name="startsAt">The part of it that is skipped, from 0 to 1.</param>
    /// <exception cref="ArgumentException">Thrown when the figure has no such movement.</exception>
    public void Restart(string first, float startsAt = 0f)
    {
        movement = Find(first);
        moment = startsAt;
        over = null;
        isLed = false;
        wasLed = false;
        flowSeconds = 0f;
        flowTime = 0f;
        reached.Clear();
        FindWantedPose(pose);
        pose.CopyTo(previousPose, 0);
    }

    /// <summary>Begins a movement, unless it goes on already.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="startsAt">The part of it that is skipped, from 0 to 1.</param>
    /// <exception cref="ArgumentException">Thrown when the figure has no such movement.</exception>
    public void Play(string name, float startsAt = 0f)
    {
        if (movement.Name == name)
        {
            return;
        }

        movement = Find(name);
        moment = startsAt;
        BeginFlow(pose, movement.FlowSeconds);
    }

    /// <summary>Begins a movement over the other one. The same one begins again.</summary>
    /// <param name="name">Its name.</param>
    /// <exception cref="ArgumentException">Thrown when the figure has no such movement.</exception>
    public void PlayOver(string name)
    {
        isLed = false;
        BeginOver(name, 0f);
    }

    /// <summary>
    /// Plays a movement over the other one, and says how far it is, so that it always fits the rules, also when they change their tempo. Call it before
    /// each step. It ends with the first step without it.
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <param name="at">The part of it that is over, from 0 to 1. When it is less than before, the movement begins again.</param>
    /// <exception cref="ArgumentException">Thrown when the figure has no such movement.</exception>
    public void LeadOver(string name, float at)
    {
        if (!isLed || over is null || over.Name != name || at < overMoment)
        {
            BeginOver(name, at);
        }

        overMoment = at;
        isLed = true;
        wasLed = true;
    }

    /// <summary>Says how much of the movement on top counts for a group of joints, such as none for legs that run. It changes softly.</summary>
    /// <param name="group">The name of the group.</param>
    /// <param name="share">From 0 for none to 1 for all.</param>
    /// <exception cref="ArgumentException">Thrown when the figure has no such group.</exception>
    public void UseOverFor(string group, float share)
    {
        wantedGroupShares[IndexOfGroup(group)] = share;
    }

    /// <summary>Says whether a movement came to a moment with this name in the last step, such as for the sound of a foot.</summary>
    /// <param name="momentName">The name of the moment.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    public bool HasReached(string momentName)
    {
        return reached.Contains(momentName);
    }

    /// <summary>Plays one step.</summary>
    /// <param name="seconds">How long it is.</param>
    /// <param name="length">How far the figure went, in its own units.</param>
    internal void Step(float seconds, float length)
    {
        reached.Clear();
        (pose, previousPose) = (previousPose, pose);
        moment = Advance(movement, moment, seconds, length);

        if (over is not null)
        {
            StepOver(over, seconds, length);
        }

        flowTime += seconds;
        FindWantedPose(pose);
        AddFlow();
    }

    private void StepOver(JointedMovement played, float seconds, float length)
    {
        overMoment = isLed ? overMoment : Advance(played, overMoment, seconds, length);
        StepShares(seconds);
        bool isOver = isLed ? !wasLed : overMoment >= 1f && !played.Repeats;
        wasLed = false;

        if (isOver)
        {
            EndOver();
        }
    }

    private void BeginOver(string name, float at)
    {
        over = Find(name);
        overMoment = at;
        wantedGroupShares.CopyTo(groupShares, 0);
        BeginFlow(pose, over.FlowSeconds);
    }

    private void EndOver()
    {
        // The new pose would jump to the movement below, so the figure flows back from what was seen last.
        float back = over!.FlowSeconds;
        over = null;
        isLed = false;
        BeginFlow(previousPose, back);
    }

    /// <summary>Remembers the way from the pose that is seen now to the new movement. This way then gets shorter until nothing of it is left.</summary>
    private void BeginFlow(JointPose[] seen, float seconds)
    {
        FindWantedPose(rest);

        for (int joint = 0; joint < rest.Length; joint++)
        {
            rest[joint] = seen[joint] - rest[joint];
        }

        flowSeconds = seconds;
        flowTime = 0f;
    }

    private void AddFlow()
    {
        float left = FindRestOfFlow();

        if (left <= 0f)
        {
            return;
        }

        for (int joint = 0; joint < pose.Length; joint++)
        {
            pose[joint] += rest[joint] * left;
        }
    }

    /// <summary>Gives how much of the old pose is left, from 1 to 0. It begins and ends softly.</summary>
    private float FindRestOfFlow()
    {
        float share = flowSeconds <= 0f ? 1f : MathF.Min(flowTime / flowSeconds, 1f);
        return 1f - (share * share * (3f - (2f * share)));
    }

    private void FindWantedPose(Span<JointPose> wanted)
    {
        wanted.Clear();
        movement.Apply(moment, wanted);

        if (over is not null)
        {
            for (int joint = 0; joint < jointShares.Length; joint++)
            {
                jointShares[joint] = groupShares[groupOfJoint[joint]];
            }

            over.Apply(overMoment, wanted, jointShares);
        }
    }

    private void StepShares(float seconds)
    {
        float most = seconds / SecondsToChange;

        for (int group = 0; group < groupShares.Length; group++)
        {
            groupShares[group] += Math.Clamp(wantedGroupShares[group] - groupShares[group], -most, most);
        }
    }

    /// <summary>Goes on with a movement, and remembers the moments on the way.</summary>
    private float Advance(JointedMovement played, float before, float seconds, float length)
    {
        float step = played.RoundLength is float round ? length / round : seconds / played.Seconds!.Value;
        float after = before + step;

        // Counted, because going through a list of an unknown kind makes garbage in every step.
        for (int index = 0; index < played.Moments.Count; index++)
        {
            JointedMoment named = played.Moments[index];
            bool isInThisRound = named.At > before && named.At <= after;
            bool isInNextRound = played.Repeats && named.At + 1f > before && named.At + 1f <= after;
            bool isAtTheStart = before == 0f && named.At == 0f && after > 0f;

            if (isInThisRound || isInNextRound || isAtTheStart)
            {
                reached.Add(named.Name);
            }
        }

        return played.Repeats ? after - MathF.Floor(after) : MathF.Min(after, 1f);
    }

    private int IndexOfGroup(string group)
    {
        for (int index = 0; index < skeleton.Groups.Count; index++)
        {
            if (skeleton.Groups[index] == group)
            {
                return index;
            }
        }

        throw new ArgumentException($"The figure has no group of joints with the name '{group}'. It has: {string.Join(", ", skeleton.Groups)}.", nameof(group));
    }

    private JointedMovement Find(string name)
    {
        return figure.FindMovement(name);
    }
}
