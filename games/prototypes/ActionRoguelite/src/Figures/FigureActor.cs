// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>One figure in a room, with everything that moves on it. It follows the rules of the game and never decides anything.</summary>
internal sealed class FigureActor
{
    /// <summary>After this time, about two thirds of a turn are done. The rules turn a figure at once, but that would look like a jump.</summary>
    private const float SecondsToTurn = 0.055f;

    private readonly FigureModel model;
    private readonly FigureSwinging swinging;
    private readonly JointPose[] mixedPose;
    private readonly Vector3[] mixedPulls;
    private readonly float height;
    private Vector3 place;
    private float degrees;
    private float previousDegrees;

    /// <param name="model">What the figure looks like.</param>
    /// <param name="movement">The movement with which it begins.</param>
    /// <param name="feet">Where it stands in the world.</param>
    /// <param name="heading">Where it looks on the ground, as X and Z.</param>
    /// <param name="height">How high it is, in units of the world.</param>
    /// <param name="startsAt">The part of the movement that is skipped, so that many figures do not breathe at the same time.</param>
    public FigureActor(FigureModel model, string movement, Vector3 feet, Vector2 heading, float height, float startsAt = 0f)
    {
        this.model = model;
        this.height = height;
        place = feet * (model.Height / height);
        degrees = GetDegrees(heading);
        previousDegrees = degrees;
        Player = new FigurePlayer(model.Skeleton, model.Movements, movement, startsAt);
        Frames = new FigureFrames(model.Skeleton);
        swinging = new FigureSwinging(model.Skeleton);
        mixedPose = new JointPose[model.Skeleton.JointNames.Count];
        mixedPulls = new Vector3[model.Skeleton.SwingCount];
        model.Skeleton.Solve(Player.Pose, swinging.Pulls, Frames);
    }

    /// <summary>Lets the figure be somebody else, who stands somewhere else.</summary>
    /// <param name="movement">The movement with which it begins.</param>
    /// <param name="feet">Where it stands in the world.</param>
    /// <param name="heading">Where it looks on the ground, as X and Z.</param>
    /// <param name="startsAt">The part of the movement that is skipped.</param>
    public void Restart(string movement, Vector3 feet, Vector2 heading, float startsAt = 0f)
    {
        place = feet * (model.Height / height);
        degrees = GetDegrees(heading);
        previousDegrees = degrees;
        Player.Restart(movement, startsAt);
        swinging.Restart();
        Tint = Color.White;
        model.Skeleton.Solve(Player.Pose, swinging.Pulls, Frames);
    }

    /// <summary>What the figure does.</summary>
    public FigurePlayer Player { get; }

    /// <summary>What the figure holds and wears now, for the parts that are only drawn with it.</summary>
    public HashSet<string> Chosen { get; } = [];

    /// <summary>The color by which the whole figure is multiplied, such as gray for one that nobody should look at now.</summary>
    public Color Tint { get; set; } = Color.White;

    /// <summary>Where the joints are. They are those of the last step until the figure is drawn.</summary>
    public FigureFrames Frames { get; }

    /// <summary>Plays one step.</summary>
    /// <param name="feet">Where the figure stands now, in the world.</param>
    /// <param name="heading">Where it looks on the ground, as X and Z.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(Vector3 feet, Vector2 heading, float seconds)
    {
        Vector3 newPlace = feet * (model.Height / height);
        previousDegrees = degrees;
        degrees += MathF.IEEERemainder(GetDegrees(heading) - degrees, 360f) * (1f - MathF.Exp(-seconds / SecondsToTurn));
        Player.Step(seconds, Vector3.Distance(newPlace, place));
        place = newPlace;
        swinging.Step(Player.Pose, Frames, place, GetTurn(degrees), seconds);
        model.Skeleton.Solve(Player.Pose, swinging.Pulls, Frames);
    }

    /// <summary>Finds where a joint is seen in the world after the last step, such as the blade that strikes sparks.</summary>
    /// <param name="joint">Its name.</param>
    /// <param name="camera">The camera.</param>
    public Vector3 FindJoint(string joint, Camera camera)
    {
        Vector3 there = Frames.Joints[model.Skeleton.FindJoint(joint, nameof(FindJoint))].Place;
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degrees));
        return model.FindSeenPlace(there, new Vector2(cosine, sine), place * (height / model.Height), height, camera);
    }

    /// <summary>Makes the sprites of the figure between the last two steps.</summary>
    /// <param name="blend">How far the drawn moment is between them, from 0 to 1.</param>
    /// <param name="feet">Where it stands at that moment.</param>
    /// <param name="camera">The camera of the frame.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <param name="sprites">
    /// Gets the sprites in the order in which they are drawn. The first half are the dark shapes, which make the line around the whole figure.
    /// </param>
    public void CreateSprites(float blend, Vector3 feet, Camera camera, ScreenSize screen, List<Sprite> sprites)
    {
        Vector2 heading = Mix(blend);
        model.CreateSprites(Frames, Chosen, heading, feet, height, camera, screen, Tint, sprites);
    }

    /// <summary>Works out where everything is between the last two steps, and where the figure looks then.</summary>
    private Vector2 Mix(float blend)
    {
        for (int joint = 0; joint < mixedPose.Length; joint++)
        {
            mixedPose[joint] = JointPose.Mix(Player.PreviousPose[joint], Player.Pose[joint], blend);
        }

        for (int number = 0; number < mixedPulls.Length; number++)
        {
            mixedPulls[number] = Vector3.Lerp(swinging.PreviousPulls[number], swinging.Pulls[number], blend);
        }

        model.Skeleton.Solve(mixedPose, mixedPulls, Frames);
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(float.Lerp(previousDegrees, degrees, blend)));
        return new Vector2(cosine, sine);
    }

    private static float GetDegrees(Vector2 heading)
    {
        return float.RadiansToDegrees(MathF.Atan2(heading.Y, heading.X));
    }

    /// <summary>The front of a figure is X, and it looks along X and Z in the world.</summary>
    private static Quaternion GetTurn(float degrees)
    {
        return Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(-degrees));
    }
}
