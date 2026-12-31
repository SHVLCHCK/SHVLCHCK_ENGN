// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.JointedFigures;

/// <summary>
/// A figure whose parts move at their joints, with everything that all copies of it share: its pictures and its movements. Each copy in a room is a
/// <see cref="JointedActor"/>.
/// </summary>
/// <example>
/// <code>
/// JointedFigure figure = JointedFigure.Load(context.Data, "figures/robot.json", "figures/robot-movements.json", context.Graphics);
/// JointedActor robot = new(figure, "stand", feet: Vector3.Zero, heading: Vector2.UnitX, height: 1.8f);
/// </code>
/// </example>
public sealed class JointedFigure
{
    /// <summary>The picture is often drawn smaller than it is, and the art program leaves room for these copies.</summary>
    private const int SmallerCopies = 3;

    /// <summary>A camera that looks along the ground would need an endless way, so the way ends at about 15 degrees.</summary>
    private const float LeastSlant = 0.25f;

    /// <summary>A figure counts as at least this wide, as a part of its height. A person does not get wider by it than with a tool in the hands.</summary>
    private const float LeastWidth = 0.6f;

    /// <summary>A long figure such as a rat is about this many times as wide as its farthest joint is away from its middle.</summary>
    private const float JointsToWidth = 2.2f;

    /// <summary>
    /// Something in front of the figure is this much nearer to the camera than its flat picture, as a part of the way in space. It is less than all, or
    /// something behind the figure would sink into the ground.
    /// </summary>
    private const float ShareOfNearness = 0.35f;

    /// <summary>A seen joint is at least this much above the ground, as a part of the figure's height, so that the ground does not cut off its sparks.</summary>
    private const float LeastHeight = 0.2f;

    /// <summary>So many moments of a movement are checked, besides its beginning.</summary>
    private const int CheckedMoments = 40;

    private readonly FigureLayout layout;
    private readonly SpriteSheet? sheet;
    private readonly float width;

    /// <summary>Creates a figure that code made, such as one in a program that draws figures. Games load theirs from files.</summary>
    /// <param name="file">The figure.</param>
    /// <param name="movements">Its movements.</param>
    /// <param name="sheet">Its picture with 1 pixel for each unit, or null when it is never drawn.</param>
    /// <exception cref="ShvlchckException">Thrown when something does not fit together.</exception>
    public JointedFigure(JointedFigureFile file, JointedMovementsFile movements, SpriteSheet? sheet = null)
        : this(file, new FigureSource("The figure"), movements, new FigureSource("The movements"), sheet)
    {
    }

    private JointedFigure(
        JointedFigureFile file, FigureSource source, JointedMovementsFile movements, FigureSource movementsSource, SpriteSheet? sheet)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(movements);
        this.sheet = sheet;
        Skeleton = new FigureSkeleton(file.Build, source);
        layout = new FigureLayout(file, Skeleton, source);
        Movements = movements.Movements.ToDictionary(
            pair => pair.Key, pair => new JointedMovement(pair.Key, pair.Value, Skeleton, movementsSource));
        Height = file.Height;
        width = MathF.Max(file.Height * LeastWidth, Skeleton.RestPlaces.Max(joint => new Vector2(joint.X, joint.Z).Length()) * JointsToWidth);
    }

    /// <summary>Gets its movements, by name.</summary>
    public IReadOnlyDictionary<string, JointedMovement> Movements { get; }

    /// <summary>Gets the names of its joints, in the order of the file.</summary>
    public IReadOnlyList<string> JointNames => Skeleton.JointNames;

    /// <summary>Gets the names of its groups of joints, such as <c>legs</c>. Joints without a group are in the one with an empty name.</summary>
    public IReadOnlyList<string> Groups => Skeleton.Groups;

    /// <summary>Gets how high the standing figure is, in its own units.</summary>
    public float Height { get; }

    internal FigureSkeleton Skeleton { get; }

    /// <summary>Loads a figure and its picture.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">Its file, such as <c>figures/robot.json</c>.</param>
    /// <param name="movementsFileName">The file with its movements.</param>
    /// <param name="graphics">The graphics card, which keeps the picture.</param>
    /// <returns>The figure.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake. The message names the file, the line and the column.</exception>
    public static JointedFigure Load(GameData data, string fileName, string movementsFileName, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        return Load(data, fileName, movementsFileName, picture => new SpriteSheet(
            graphics.CreateTexture(Image.Load(data, picture), smallerCopies: SmallerCopies), pixelsPerUnit: 1f));
    }

    /// <summary>Loads a figure without its picture. It moves, but cannot be drawn, such as in a test.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">Its file, such as <c>figures/robot.json</c>.</param>
    /// <param name="movementsFileName">The file with its movements.</param>
    /// <returns>The figure.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake. The message names the file, the line and the column.</exception>
    public static JointedFigure Load(GameData data, string fileName, string movementsFileName)
    {
        return Load(data, fileName, movementsFileName, _ => null);
    }

    /// <summary>Finds where a joint is at a moment of a movement, such as to check that a hand is on a handle.</summary>
    /// <param name="movement">The name of the movement.</param>
    /// <param name="moment">The part of it that is over, from 0 to 1.</param>
    /// <param name="joint">The name of the joint.</param>
    /// <returns>Its place, in the figure's own units. Nothing swings there.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such movement or joint.</exception>
    public JointPlace FindJoint(string movement, float moment, string joint)
    {
        PlaceInSpace place = Solve(FindMovement(movement), moment).Joints[Skeleton.FindJoint(joint)];
        return new JointPlace(place.Place, place.Turn);
    }

    /// <summary>
    /// Goes through a movement and finds out how far it takes the figure apart. A test can use it, because a wrong number in a file is easy to make and
    /// often only seen for a moment.
    /// </summary>
    /// <param name="movement">The name of the movement.</param>
    /// <returns>What it found.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such movement.</exception>
    public JointedMovementCheck CheckMovement(string movement)
    {
        JointedMovement checkedMovement = FindMovement(movement);
        float farthest = 0f;
        float longest = 1f;

        for (int moment = 0; moment <= CheckedMoments; moment++)
        {
            FigureFrames frames = Solve(checkedMovement, moment / (float)CheckedMoments);

            foreach (PlaceInSpace joint in frames.Joints)
            {
                farthest = MathF.Max(farthest, joint.Place.Length() / Height);
            }

            for (int bone = 0; bone < frames.Bones.Length; bone++)
            {
                BoneInSpace found = frames.Bones[bone];
                farthest = MathF.Max(farthest, found.End.Length() / Height);
                longest = MathF.Max(longest, Vector3.Distance(found.Start, found.End) / Skeleton.GetBoneLength(bone));
            }
        }

        return new JointedMovementCheck(farthest, longest);
    }

    /// <summary>Makes the sprites of a figure that stands somewhere. It is as high on the picture as a drawn person should be, and not squashed.</summary>
    /// <param name="frames">Where its joints are.</param>
    /// <param name="chosen">What it holds and wears, for the parts that are only drawn with it.</param>
    /// <param name="heading">Where it looks on the ground, as X and Z.</param>
    /// <param name="feet">Where it stands.</param>
    /// <param name="height">How high it is, in units of the world.</param>
    /// <param name="camera">The camera of the frame.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <param name="tint">The color by which all of it is multiplied.</param>
    /// <param name="sprites">
    /// Gets the sprites in the order in which they are drawn. The first half are the dark shapes, which make the line around the whole figure.
    /// </param>
    internal void CreateSprites(
        FigureFrames frames, HashSet<string> chosen, Vector2 heading, Vector3 feet, float height, Camera camera, ScreenSize screen, Color tint, List<Sprite> sprites)
    {
        float stretch = camera.GetUprightStretch(feet, screen);

        // The view that makes upright things that much shorter makes the ground this much higher on the picture.
        float groundSlant = MathF.Sqrt(MathF.Max(1f - (1f / (stretch * stretch)), 0f));
        ReadOnlySpan<PlacedPart> parts = layout.Lay(frames, FigureSides.GetDegrees(heading, camera), groundSlant, chosen);
        float unit = height / Height;
        float bottom = 0f;

        foreach (ref readonly PlacedPart part in parts)
        {
            bottom = MathF.Min(bottom, part.Line.Bottom);
        }

        PlaceOfSprites place = new(
            feet + FindWayOutOfGround(-bottom * unit * stretch, camera),
            Vector3.Transform(Vector3.UnitX, camera.Rotation) * unit,
            Vector3.UnitY * (unit * stretch),
            unit,
            new SpriteFigure(feet, width * unit) { Stretch = stretch },
            tint);
        sprites.Clear();

        foreach (ref readonly PlacedPart part in parts)
        {
            sprites.Add(CreateSprite(part.Line, place));
        }

        foreach (ref readonly PlacedPart part in parts)
        {
            sprites.Add(CreateSprite(part.Inside, place));
        }
    }

    /// <summary>
    /// Finds a joint in the world as it is drawn, for sparks at a blade. The figure is a flat picture that stands upright, so a blade in front of it is
    /// seen somewhere else than it would be in space.
    /// </summary>
    /// <param name="joint">Where the joint is, in the figure's own units.</param>
    /// <param name="heading">Where the figure looks on the ground, as X and Z.</param>
    /// <param name="feet">Where it stands.</param>
    /// <param name="height">How high it is, in units of the world.</param>
    /// <param name="camera">The camera.</param>
    internal Vector3 FindSeenPlace(Vector3 joint, Vector2 heading, Vector3 feet, float height, Camera camera)
    {
        Vector3 toCamera = Vector3.Transform(Vector3.UnitZ, camera.Rotation);
        float groundSlant = Math.Clamp(toCamera.Y, 0f, 1f);
        float stretch = 1f / MathF.Max(MathF.Sqrt(1f - (groundSlant * groundSlant)), LeastSlant);
        (Vector2 place, float nearness) = layout.Find(joint, FigureSides.GetDegrees(heading, camera), groundSlant);
        float unit = height / Height;
        Vector3 seen = feet
            + (Vector3.Transform(Vector3.UnitX, camera.Rotation) * (place.X * unit))
            + (Vector3.UnitY * (place.Y * unit * stretch))
            + (toCamera * (nearness * unit * ShareOfNearness));
        float belowGround = feet.Y + (LeastHeight * height) - seen.Y;
        return belowGround > 0f ? seen + FindWayOutOfGround(belowGround, camera) : seen;
    }

    /// <exception cref="ArgumentException">Thrown when there is no such movement.</exception>
    internal JointedMovement FindMovement(string name)
    {
        return Movements.TryGetValue(name, out JointedMovement? found)
            ? found
            : throw new ArgumentException($"The figure has no movement '{name}'. It has: {string.Join(", ", Movements.Keys)}.", nameof(name));
    }

    private static JointedFigure Load(GameData data, string fileName, string movementsFileName, Func<string, SpriteSheet?> loadPicture)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            JointedFigureFile file = data.Read(fileName, JointedFigureFile.Format);
            JointedMovementsFile movements = data.Read(movementsFileName, JointedMovementsFile.Format);
            FigureSource source = new(fileName, data.ReadBytes(fileName));
            FigureSource movementsSource = new(movementsFileName, data.ReadBytes(movementsFileName));
            return new JointedFigure(file, source, movements, movementsSource, loadPicture(file.Picture));
        });
    }

    private FigureFrames Solve(JointedMovement movement, float moment)
    {
        JointPose[] pose = new JointPose[Skeleton.JointNames.Count];
        FigureFrames frames = new(Skeleton);
        movement.Apply(moment, pose);
        Skeleton.Solve(pose, new Vector3[Skeleton.SwingCount], frames);
        return frames;
    }

    private Sprite CreateSprite(in PlacedPiece piece, in PlaceOfSprites place)
    {
        return new Sprite(sheet ?? throw new InvalidOperationException("This figure was made without a picture."))
        {
            Region = piece.Region,
            Position = place.Feet + (place.Right * piece.Middle.X) + (place.Up * piece.Middle.Y),
            Size = piece.Size * place.Unit,
            Rotation = piece.Turn,
            Facing = SpriteFacing.Upright,
            IsLit = true,
            Tint = place.Tint,
            PartOf = place.Figure,
        };
    }

    /// <summary>
    /// The toes are drawn a little below the place where the figure stands, so the ground would cut them off. Going toward the camera takes the whole
    /// figure out of the ground, and on the picture it stays where it is.
    /// </summary>
    private static Vector3 FindWayOutOfGround(float belowGround, Camera camera)
    {
        Vector3 toCamera = Vector3.Transform(Vector3.UnitZ, camera.Rotation);
        return toCamera * (belowGround / MathF.Max(toCamera.Y, LeastSlant));
    }

    /// <param name="Feet">Where the figure stands, a little nearer to the camera.</param>
    /// <param name="Right">1 to the right in the figure's own units.</param>
    /// <param name="Up">1 up in the figure's own units.</param>
    /// <param name="Unit">How large one of its own units is.</param>
    /// <param name="Figure">What tells the engine that all sprites belong together.</param>
    /// <param name="Tint">The color by which they are multiplied.</param>
    private readonly record struct PlaceOfSprites(Vector3 Feet, Vector3 Right, Vector3 Up, float Unit, SpriteFigure Figure, Color Tint);
}

/// <summary>How far a movement takes a figure apart. <see cref="JointedFigure.CheckMovement"/> finds it.</summary>
/// <param name="FarthestPlace">How far something is away from where the figure stands, as a part of its height.</param>
/// <param name="LongestBone">
/// How many times as long as in the file a bone becomes, because a hand or a foot is too far away. Up to 1.3 times, its picture gets longer too. A
/// little more is hidden by a hand or a foot, and much more leaves a gap.
/// </param>
public readonly record struct JointedMovementCheck(float FarthestPlace, float LongestBone);
