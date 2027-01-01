// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.JointedFigures;

/// <summary>
/// One <see cref="JointedFigure"/> in a room, with everything that moves on it. It follows the rules of the game and never decides anything. Call
/// <see cref="Step"/> in each step of the game, and <see cref="Draw"/> in each picture.
/// </summary>
public sealed class JointedActor
{
    /// <summary>After this time, about two thirds of a turn are done. The rules turn a figure at once, but that would look like a jump.</summary>
    private const float SecondsToTurn = 0.055f;

    private readonly JointedFigure figure;
    private readonly FigureSwinging swinging;
    private readonly JointPose[] mixedPose;
    private readonly Vector3[] mixedPulls;
    private readonly FigureFrames frames;
    private readonly List<Sprite> drawnSprites = [];
    private readonly float height;
    private Vector3 place;
    private float degrees;
    private float previousDegrees;

    /// <summary>Puts a figure somewhere.</summary>
    /// <param name="figure">What it looks like.</param>
    /// <param name="movement">The movement with which it begins.</param>
    /// <param name="feet">Where it stands in the world.</param>
    /// <param name="heading">Where it looks on the ground, as X and Z.</param>
    /// <param name="height">How high it is, in units of the world.</param>
    /// <param name="startsAt">The part of the movement that is skipped, so that many figures do not breathe at the same time.</param>
    /// <exception cref="ArgumentException">Thrown when the figure has no such movement.</exception>
    public JointedActor(JointedFigure figure, string movement, Vector3 feet, Vector2 heading, float height, float startsAt = 0f)
    {
        ArgumentNullException.ThrowIfNull(figure);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        this.figure = figure;
        this.height = height;
        place = feet * (figure.Height / height);
        degrees = GetDegrees(heading);
        previousDegrees = degrees;
        Player = new JointedPlayer(figure, movement, startsAt);
        frames = new FigureFrames(figure.Skeleton);
        swinging = new FigureSwinging(figure.Skeleton);
        mixedPose = new JointPose[figure.Skeleton.JointNames.Count];
        mixedPulls = new Vector3[figure.Skeleton.SwingCount];
        figure.Skeleton.Solve(Player.Pose, swinging.Pulls, frames);
    }

    /// <summary>Lets the figure be somebody else, who stands somewhere else.</summary>
    /// <param name="movement">The movement with which it begins.</param>
    /// <param name="feet">Where it stands in the world.</param>
    /// <param name="heading">Where it looks on the ground, as X and Z.</param>
    /// <param name="startsAt">The part of the movement that is skipped.</param>
    /// <exception cref="ArgumentException">Thrown when the figure has no such movement.</exception>
    public void Restart(string movement, Vector3 feet, Vector2 heading, float startsAt = 0f)
    {
        place = feet * (figure.Height / height);
        degrees = GetDegrees(heading);
        previousDegrees = degrees;
        Player.Restart(movement, startsAt);
        swinging.Restart();
        Tint = Color.White;
        figure.Skeleton.Solve(Player.Pose, swinging.Pulls, frames);
    }

    /// <summary>Gets what the figure does, for choosing its movements.</summary>
    public JointedPlayer Player { get; }

    /// <summary>Gets what the figure holds and wears now, for the parts that are only drawn with it.</summary>
    public HashSet<string> Chosen { get; } = [];

    /// <summary>Gets or sets the color by which the whole figure is multiplied, such as gray for one that nobody should look at now.</summary>
    public Color Tint { get; set; } = Color.White;

    /// <summary>Where the joints are. They are those of the last step until the figure is drawn.</summary>
    internal FigureFrames Frames => frames;

    /// <summary>Plays one step.</summary>
    /// <param name="feet">Where the figure stands now, in the world.</param>
    /// <param name="heading">Where it looks on the ground, as X and Z.</param>
    /// <param name="stepSeconds">How long the step is.</param>
    public void Step(Vector3 feet, Vector2 heading, float stepSeconds)
    {
        Vector3 newPlace = feet * (figure.Height / height);
        previousDegrees = degrees;
        degrees += MathF.IEEERemainder(GetDegrees(heading) - degrees, 360f) * (1f - MathF.Exp(-stepSeconds / SecondsToTurn));
        Player.Step(stepSeconds, Vector3.Distance(newPlace, place));
        place = newPlace;
        swinging.Step(Player.Pose, frames, place, GetTurn(degrees), stepSeconds);
        figure.Skeleton.Solve(Player.Pose, swinging.Pulls, frames);
    }

    /// <summary>Finds where a joint is seen in the world after the last step, such as the blade that strikes sparks.</summary>
    /// <param name="joint">Its name.</param>
    /// <param name="camera">The camera.</param>
    /// <returns>The place in the world.</returns>
    /// <exception cref="ArgumentException">Thrown when the figure has no such joint.</exception>
    public Vector3 FindJoint(string joint, Camera camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        Vector3 there = frames.Joints[figure.Skeleton.FindJoint(joint)].Place;
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degrees));
        return figure.FindSeenPlace(there, new Vector2(cosine, sine), place * (height / figure.Height), height, camera);
    }

    /// <summary>Draws the figure between the last two steps. The lamps of the frame light it.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps, from 0 to 1.</param>
    /// <param name="feet">Where it stands at that moment.</param>
    /// <param name="camera">The camera of the frame.</param>
    public void Draw(Frame frame, float blend, Vector3 feet, Camera camera)
    {
        ArgumentNullException.ThrowIfNull(frame);
        CreateSprites(blend, feet, camera, frame.ScreenSize, drawnSprites);

        foreach (Sprite sprite in drawnSprites)
        {
            frame.Draw(sprite);
        }
    }

    /// <summary>
    /// Makes the sprites of the figure between the last two steps, for a game that does more with them than <see cref="Draw"/>, such as an effect that
    /// changes the figure or a glowing line around it.
    /// </summary>
    /// <param name="blend">How far the drawn moment is between them, from 0 to 1.</param>
    /// <param name="feet">Where it stands at that moment.</param>
    /// <param name="camera">The camera of the frame.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <param name="sprites">
    /// Gets the sprites in the order in which they are drawn. The first half are the dark shapes, which make the line around the whole figure.
    /// </param>
    public void CreateSprites(float blend, Vector3 feet, Camera camera, ScreenSize screen, List<Sprite> sprites)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(sprites);
        Vector2 heading = Mix(blend);
        figure.CreateSprites(frames, Chosen, heading, feet, height, camera, screen, Tint, sprites);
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

        figure.Skeleton.Solve(mixedPose, mixedPulls, frames);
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
