// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>A figure with joints and everything that all copies of it share: its pictures and its movements. It knows no game.</summary>
internal sealed class FigureModel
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

    private readonly FigureLayout layout;
    private readonly SpriteSheet? sheet;
    private readonly float width;

    /// <param name="file">The figure.</param>
    /// <param name="movements">Its movements.</param>
    /// <param name="fileName">The file of the figure, for messages.</param>
    /// <param name="movementsFileName">The file of the movements, for messages.</param>
    /// <param name="sheet">Its picture, or null when nothing is drawn, as in a test.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public FigureModel(FigureFile file, MovementsFile movements, string fileName, string movementsFileName, SpriteSheet? sheet)
    {
        this.sheet = sheet;
        Skeleton = new FigureSkeleton(file.Build, fileName);
        layout = new FigureLayout(file, Skeleton, fileName);
        Movements = movements.Movements.ToDictionary(
            pair => pair.Key, pair => new FigureMovement(pair.Key, pair.Value, Skeleton, movementsFileName));
        Height = file.Height;
        width = MathF.Max(file.Height * LeastWidth, Skeleton.RestPlaces.Max(joint => new Vector2(joint.X, joint.Z).Length()) * JointsToWidth);
    }

    public FigureSkeleton Skeleton { get; }

    public IReadOnlyDictionary<string, FigureMovement> Movements { get; }

    /// <summary>How high the standing figure is, in its own units.</summary>
    public float Height { get; }

    /// <summary>Loads a figure.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">Its file, such as <c>figures/heroine.json</c>.</param>
    /// <param name="movementsFileName">The file with its movements.</param>
    /// <param name="graphics">The graphics card, which keeps the picture.</param>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static FigureModel Load(GameData data, string fileName, string movementsFileName, GraphicsDevice graphics)
    {
        FigureFile file = data.Read(fileName, FigureFile.Format);
        Texture texture = graphics.CreateTexture(Image.Load(data, file.Picture), smallerCopies: SmallerCopies);
        return new FigureModel(
            file, data.Read(movementsFileName, MovementsFile.Format), fileName, movementsFileName, new SpriteSheet(texture, pixelsPerUnit: 1f));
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
    public void CreateSprites(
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
    public Vector3 FindSeenPlace(Vector3 joint, Vector2 heading, Vector3 feet, float height, Camera camera)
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
