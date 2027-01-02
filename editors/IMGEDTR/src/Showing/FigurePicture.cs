// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>A figure with joints, which is drawn into a small picture of its own as a game in 3D would show it.</summary>
internal sealed class FigurePicture : ShownPicture
{
    public const string Stand = "stand";

    /// <summary>It looks a little to the side, because a figure says more that way than from its front.</summary>
    private const float DegreesFromFront = 30f;

    private const int SmallerCopies = 3;

    /// <summary>The empty room around a figure, as a part of its size.</summary>
    private const float Room = 1.12f;

    /// <summary>So much of a movement is looked at to find out how much room it needs, and after so many steps again.</summary>
    private const float MostSecondsForView = 3f;

    private const int StepsBetweenViews = 3;

    /// <summary>How many rounds of a walk or a run take one second.</summary>
    private const float RoundsPerSecond = 1.4f;

    private const float SecondsAfterEnd = 0.5f;

    /// <summary>Where a figure looks that only shows itself.</summary>
    public static readonly Vector2 Heading = new(MathF.Sin(float.DegreesToRadians(DegreesFromFront)), MathF.Cos(float.DegreesToRadians(DegreesFromFront)));

    private readonly JointedFigure figure;
    private readonly JointedActor actor;
    private readonly DrawnPicture drawn;
    private readonly SpriteSheet drawnSheet;
    private readonly Camera camera;
    private readonly Vector3 middle;
    private readonly Color background;
    private readonly JointedMovement movement;
    private readonly string still;
    private readonly float stepSeconds;
    private readonly Action<Frame> drawFigure;
    private readonly List<Sprite> sprites = [];
    private SpriteSheet parts;
    private Vector3 feet;
    private Vector3 previousFeet;
    private float seconds;
    private bool isDrawn;

    /// <param name="graphics">The graphics card.</param>
    /// <param name="contents">The files of the figure.</param>
    /// <param name="wears">What it wears and holds.</param>
    /// <param name="movementName">The movement that it does when it moves.</param>
    /// <param name="size">How many pixels the picture of it has.</param>
    /// <param name="background">What is behind it.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public FigurePicture(
        GraphicsDevice graphics, FigureContents contents, IReadOnlyList<string> wears, string movementName, PixelSize size, Color background, int stepsPerSecond)
    {
        parts = MakeSheet(graphics, contents.Sheet);
        figure = new JointedFigure(contents.File, contents.Movements, parts);
        movement = figure.Movements[movementName];
        still = figure.Movements.ContainsKey(Stand) ? Stand : movementName;
        actor = new JointedActor(figure, still, Vector3.Zero, Heading, figure.Height);
        actor.Chosen.UnionWith(wears);
        this.background = background;
        stepSeconds = 1f / stepsPerSecond;
        drawn = new DrawnPicture(graphics, size.Width, size.Height);
        drawnSheet = new SpriteSheet(drawn.Texture, pixelsPerUnit: 1f);
        Size = new Vector2(size.Width, size.Height);
        camera = new Camera { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -float.DegreesToRadians(contents.File.DegreesFromAbove)) };
        (middle, camera.ViewHeight) = FindView(size);
        drawFigure = DrawFigure;
        GoToStill();
    }

    public override Vector2 Size { get; }

    public override bool FillsPlace => true;

    public override bool Moves => true;

    /// <summary>Whether it only stands there.</summary>
    public bool IsStill { get; private set; }

    public override void ChangeImage(GraphicsDevice graphics, Image image)
    {
        parts.Texture.Dispose();
        parts = MakeSheet(graphics, image);
        isDrawn = false;
    }

    /// <summary>The part of the movement that is over, from 0 to 1.</summary>
    public float Moment => actor.Player.Moment;

    public override Sprite GetSprite(float scale)
    {
        return new Sprite(drawnSheet);
    }

    public override void GoOnFrom(ShownPicture before)
    {
        if (before is not FigurePicture { IsStill: false } moving)
        {
            return;
        }

        IsStill = false;
        isDrawn = false;
        (seconds, feet, previousFeet) = (moving.seconds, moving.feet, moving.previousFeet);
        actor.Restart(movement.Name, feet, Heading, moving.Moment);
    }

    public override void Step()
    {
        if (IsStill)
        {
            IsStill = false;
            Begin();
        }

        // What has an end begins again after a moment.
        if (!movement.Repeats && seconds > (movement.Seconds ?? 0f) + SecondsAfterEnd)
        {
            Begin();
        }

        seconds += stepSeconds;
        previousFeet = feet;
        float speed = (movement.RoundLength ?? 0f) * RoundsPerSecond;
        feet += new Vector3(Heading.X, 0f, Heading.Y) * (speed * stepSeconds);
        actor.Step(feet, Heading, stepSeconds);
        isDrawn = false;
    }

    public override void GoToStill()
    {
        IsStill = true;
        isDrawn = false;
        (feet, previousFeet) = (Vector3.Zero, Vector3.Zero);
        actor.Restart(still, feet, Heading);
    }

    public override void Draw(float blend)
    {
        if (!isDrawn || !IsStill)
        {
            drawn.Draw(drawFigure, IsStill ? 1f : blend);
            isDrawn = true;
        }
    }

    public override void Dispose()
    {
        drawn.Dispose();
        parts.Texture.Dispose();
    }

    private static SpriteSheet MakeSheet(GraphicsDevice graphics, Image image)
    {
        return new SpriteSheet(graphics.CreateTexture(image, TextureFilter.Smooth, SmallerCopies), pixelsPerUnit: 1f);
    }

    private void Begin()
    {
        seconds = 0f;
        (feet, previousFeet) = (Vector3.Zero, Vector3.Zero);
        actor.Restart(movement.Name, feet, Heading);
    }

    private void DrawFigure(Frame frame)
    {
        Vector3 place = Vector3.Lerp(previousFeet, feet, frame.Blend);
        camera.Target = place + middle;
        frame.Clear(background);
        frame.UseCamera(camera);
        actor.CreateSprites(frame.Blend, place, camera, frame.ScreenSize, sprites);

        // The figure knows only the sheet that it began with.
        foreach (Sprite sprite in sprites)
        {
            frame.Draw(sprite with { Sheet = parts });
        }
    }

    /// <summary>Finds how much of the world has to fit into the picture, so that the figure is whole in every moment, also when it jumps.</summary>
    private (Vector3 Middle, float ViewHeight) FindView(PixelSize size)
    {
        (Vector2 Least, Vector2 Most) seen = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        AddSeen(size, ref seen);
        Begin();
        float length = movement.Repeats && movement.RoundLength is not null ? 1f / RoundsPerSecond : movement.Seconds ?? 0f;
        int steps = (int)MathF.Ceiling(MathF.Min(length, MostSecondsForView) / stepSeconds);

        for (int step = 1; step <= steps; step++)
        {
            Step();

            if (step % StepsBetweenViews == 0 || step == steps)
            {
                AddSeen(size, ref seen);
            }
        }

        Vector2 whole = seen.Most - seen.Least;
        Vector2 center = (seen.Most + seen.Least) / 2f;
        float shape = size.Width / (float)size.Height;
        return ((GetRight() * center.X) + (GetUp() * center.Y), MathF.Max(whole.Y, whole.X / shape) * Room);
    }

    /// <summary>Makes a part of the view larger, until the figure as it is now fits into it.</summary>
    private void AddSeen(PixelSize size, ref (Vector2 Least, Vector2 Most) seen)
    {
        sprites.Clear();
        actor.CreateSprites(1f, feet, camera, new ScreenSize(size.Width, size.Height), sprites);

        foreach (Sprite sprite in sprites)
        {
            Vector3 way = sprite.Position - feet;
            Vector2 place = new(Vector3.Dot(way, GetRight()), Vector3.Dot(way, GetUp()));
            Vector2 half = FindHalfSize(sprite);
            seen = (Vector2.Min(seen.Least, place - half), Vector2.Max(seen.Most, place + half));
        }
    }

    private Vector3 GetRight()
    {
        return Vector3.Transform(Vector3.UnitX, camera.Rotation);
    }

    private Vector3 GetUp()
    {
        return Vector3.Transform(Vector3.UnitY, camera.Rotation);
    }

    private static Vector2 FindHalfSize(in Sprite sprite)
    {
        Vector2 size = Vector2.Abs(sprite.Size ?? Vector2.Zero);
        (float sine, float cosine) = MathF.SinCos(sprite.Rotation);
        (sine, cosine) = (MathF.Abs(sine), MathF.Abs(cosine));
        return new Vector2((size.X * cosine) + (size.Y * sine), (size.X * sine) + (size.Y * cosine)) / 2f;
    }
}

/// <summary>How many pixels a drawn picture has.</summary>
internal readonly record struct PixelSize(int Width, int Height);
