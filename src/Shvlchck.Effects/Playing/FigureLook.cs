// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>What effects do to one figure or thing: a flash of one color, an outline, copies behind a fast move, and patterns such as frost.</summary>
/// <remarks>
/// Make one for each figure, give it to an effect with <see cref="PlayingEffect.ShowOn"/>, and draw the figure with <see cref="Draw(Frame, ReadOnlySpan{Sprite})"/>
/// instead of <see cref="Frame.Draw(in Sprite)"/>. Without an effect, the figure is drawn exactly as before.
/// </remarks>
public sealed class FigureLook
{
    /// <summary>A figure can have so many sprites or meshes for its copies. The rest gets none.</summary>
    private const int MostPieces = 24;

    /// <summary>How dark the inside is where a figure shows through a wall.</summary>
    private const float ShadeThroughWalls = 0.35f;

    /// <summary>So many tints can be on a figure at once. One more takes the place of the weakest.</summary>
    private const int MostTints = 3;

    private readonly PoseMemory<Sprite> sprites = new(MostPieces);
    private readonly PoseMemory<MeshInstance> meshes = new(MostPieces);
    private Color flash = Color.White with { Alpha = 0f };
    private Color outline = Color.White with { Alpha = 0f };
    private Color copyColor = Color.White with { Alpha = 0f };
    private readonly FigureTint[] tints = new FigureTint[MostTints];
    private int tintCount;
    private float lineWidth;
    private bool showsThroughWalls;
    private int copies;
    private float gap;
    private float now;
    private long lastStep = -1;

    /// <summary>
    /// Gets or sets how far in front of the figure something must be to count as a wall, in units of the world. About half the figure is right, so
    /// that its own arm does not hide it.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is below 0.
    /// </exception>
    public float Thickness
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Thickness));
            field = value;
        }
    } = 0.5f;

    /// <summary>Gets or sets how high the figure is, in units of the world. A tint such as frost grows over this way.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not above 0.
    /// </exception>
    public float Height
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(Height));
            field = value;
        }
    } = 1.5f;

    /// <summary>Gets whether an effect changes the figure at the moment.</summary>
    public bool IsChanged => flash.Alpha > 0f || outline.Alpha > 0f || copyColor.Alpha > 0f || tintCount > 0;

    /// <summary>Draws a figure of one sprite.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="sprite">The sprite.</param>
    public void Draw(Frame frame, in Sprite sprite)
    {
        Draw(frame, new ReadOnlySpan<Sprite>(in sprite));
    }

    /// <summary>Draws a figure of one mesh.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="mesh">The mesh.</param>
    public void Draw(Frame frame, in MeshInstance mesh)
    {
        Draw(frame, new ReadOnlySpan<MeshInstance>(in mesh));
    }

    /// <summary>Draws a figure of several sprites. Call it once for all of them, so that no line is between them.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="pieces">The sprites, in the order in which they cover each other.</param>
    public void Draw(Frame frame, ReadOnlySpan<Sprite> pieces)
    {
        ArgumentNullException.ThrowIfNull(frame);
        DrawCopies(frame, sprites, pieces, static (frame, shape, sprite) => frame.Draw(shape, sprite));

        if (outline.Alpha > 0f)
        {
            Silhouette edge = new(outline) { Part = SilhouettePart.Edge, Width = lineWidth };

            foreach (ref readonly Sprite piece in pieces)
            {
                frame.Draw(edge, piece);
            }
        }

        foreach (ref readonly Sprite piece in pieces)
        {
            frame.Draw(piece);
        }

        Vector3? middle = FindMiddle(pieces, static sprite => sprite.Position);

        for (int index = 0; index < tintCount; index++)
        {
            Silhouette tint = CreateTint(index, middle);

            foreach (ref readonly Sprite piece in pieces)
            {
                frame.Draw(tint, piece);
            }
        }

        if (flash.Alpha > 0f)
        {
            foreach (ref readonly Sprite piece in pieces)
            {
                frame.Draw(new Silhouette(flash), piece);
            }
        }

        if (IsSeenThroughWalls(frame))
        {
            foreach (ref readonly Sprite piece in pieces)
            {
                frame.Draw(CreateHidden(SilhouettePart.HiddenEdge), piece);
            }

            foreach (ref readonly Sprite piece in pieces)
            {
                frame.Draw(CreateHidden(SilhouettePart.HiddenInside), piece);
            }
        }
    }

    /// <summary>Draws a figure of several meshes. Call it once for all of them.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="pieces">The meshes.</param>
    public void Draw(Frame frame, ReadOnlySpan<MeshInstance> pieces)
    {
        ArgumentNullException.ThrowIfNull(frame);
        DrawCopies(frame, meshes, pieces, static (frame, shape, mesh) => frame.Draw(shape, mesh));
        Silhouette edge = new(outline) { Part = SilhouettePart.Edge, Width = lineWidth };
        Vector3? middle = FindMiddle(pieces, static mesh => mesh.Position);

        foreach (ref readonly MeshInstance piece in pieces)
        {
            frame.Draw(piece);

            for (int index = 0; index < tintCount; index++)
            {
                frame.Draw(CreateTint(index, middle), piece);
            }

            if (outline.Alpha > 0f)
            {
                frame.Draw(edge, piece);
            }

            if (flash.Alpha > 0f)
            {
                frame.Draw(new Silhouette(flash), piece);
            }
        }

        if (IsSeenThroughWalls(frame))
        {
            foreach (ref readonly MeshInstance piece in pieces)
            {
                frame.Draw(CreateHidden(SilhouettePart.HiddenEdge), piece);
            }

            foreach (ref readonly MeshInstance piece in pieces)
            {
                frame.Draw(CreateHidden(SilhouettePart.HiddenInside), piece);
            }
        }
    }

    /// <summary>
    /// Remembers how the figure stands in a step, for its copies. Drawing it does the same, so a game needs this only when it does not draw every step,
    /// such as for a single picture of a moment.
    /// </summary>
    /// <param name="pieces">The sprites of the figure.</param>
    public void Remember(ReadOnlySpan<Sprite> pieces)
    {
        Remember(sprites, pieces);
    }

    /// <inheritdoc cref="Remember(ReadOnlySpan{Sprite})"/>
    /// <param name="pieces">The meshes of the figure.</param>
    public void Remember(ReadOnlySpan<MeshInstance> pieces)
    {
        Remember(meshes, pieces);
    }

    /// <summary>Ends everything that effects do to the figure, until the next step in which one changes it.</summary>
    internal void Clear()
    {
        flash = flash with { Alpha = 0f };
        outline = outline with { Alpha = 0f };
        copyColor = copyColor with { Alpha = 0f };
        showsThroughWalls = false;
        tintCount = 0;
    }

    /// <summary>Begins a step. Several effects can change one figure, but its time goes on only once.</summary>
    internal void BeginStep(long step, float seconds)
    {
        if (step == lastStep)
        {
            return;
        }

        lastStep = step;
        now += seconds;
        Clear();
    }

    /// <summary>Adds what a part of an effect does to the figure in this step.</summary>
    internal void Add(ReadyLook look, float opacity)
    {
        Color color = look.Color with { Alpha = look.Color.Alpha * opacity };

        switch (look.Form)
        {
            case LookForm.Flash:
                flash = color.Alpha >= flash.Alpha ? color : flash;
                break;

            case LookForm.Outline:
                showsThroughWalls |= look.ShowsThroughWalls;
                (outline, lineWidth) = color.Alpha >= outline.Alpha ? (color, look.LineWidth) : (outline, lineWidth);
                break;

            default:
                (copyColor, copies, gap) = color.Alpha >= copyColor.Alpha ? (color, look.Copies, look.Gap) : (copyColor, copies, gap);
                break;
        }
    }

    /// <summary>Adds a pattern that an effect paints on the figure in this step.</summary>
    internal void Add(in FigureTint tint)
    {
        if (tint.Color.Alpha <= 0f || tint.Pattern.Pattern.Grown <= 0f)
        {
            return;
        }

        if (tintCount < MostTints)
        {
            tints[tintCount] = tint;
            tintCount++;
            return;
        }

        int weakest = 0;

        for (int index = 1; index < MostTints; index++)
        {
            weakest = tints[index].Color.Alpha < tints[weakest].Color.Alpha ? index : weakest;
        }

        tints[weakest] = tint.Color.Alpha > tints[weakest].Color.Alpha ? tint : tints[weakest];
    }

    /// <summary>Gives the middle of all pieces, so that a pattern goes on from one to the next. A single piece knows its own.</summary>
    private static Vector3? FindMiddle<T>(ReadOnlySpan<T> pieces, Func<T, Vector3> getPlace)
    {
        if (pieces.Length < 2)
        {
            return null;
        }

        Vector3 sum = Vector3.Zero;

        foreach (T piece in pieces)
        {
            sum += getPlace(piece);
        }

        return sum / pieces.Length;
    }

    /// <summary>Gives one of the tints. Below another one, a tint must still be seen, so the later ones have less color between their lines.</summary>
    private Silhouette CreateTint(int index, Vector3? middle)
    {
        const float LeftOfFill = 0.35f;
        FigureTint tint = tints[index];
        MixedPattern pattern = tint.Pattern.Pattern;
        pattern = index == 0 ? pattern : pattern with { Fill = pattern.Fill * LeftOfFill };
        return new Silhouette(tint.Color)
        {
            Pattern = tint.Pattern with { Pattern = pattern, Center = middle, Reach = Height / 2f },
        };
    }

    private bool IsSeenThroughWalls(Frame frame)
    {
        return showsThroughWalls && outline.Alpha > 0f && frame.IsInSpace;
    }

    private Silhouette CreateHidden(SilhouettePart part)
    {
        Color color = part == SilhouettePart.HiddenEdge ? outline : Color.Blend(Color.Black, outline, ShadeThroughWalls) with { Alpha = outline.Alpha };
        return new Silhouette(color) { Part = part, Width = lineWidth, HiddenFrom = Thickness };
    }

    private void Remember<T>(PoseMemory<T> memory, ReadOnlySpan<T> pieces)
    {
        if (copyColor.Alpha > 0f)
        {
            memory.Remember(pieces, now, copies * gap);
        }
    }

    private void DrawCopies<T>(Frame frame, PoseMemory<T> memory, ReadOnlySpan<T> pieces, Action<Frame, Silhouette, T> draw)
    {
        if (copyColor.Alpha <= 0f)
        {
            memory.Forget();
            return;
        }

        Remember(memory, pieces);

        for (int copy = copies; copy > 0; copy--)
        {
            Silhouette shape = new(copyColor with { Alpha = copyColor.Alpha * (1f - (copy / (copies + 1f))) });

            foreach (T piece in memory.Find(now - (copy * gap)))
            {
                draw(frame, shape, piece);
            }
        }
    }
}

/// <summary>Remembers how a figure stood during the last moments. It takes memory only when it is used for the first time.</summary>
/// <param name="mostPieces">How many pieces of the figure are remembered.</param>
internal sealed class PoseMemory<T>(int mostPieces)
{
    private const int MostPoses = 24;

    private readonly float[] moments = new float[MostPoses];
    private readonly int[] counts = new int[MostPoses];
    private T[]? pieces;
    private int newest;
    private int count;

    /// <summary>Remembers a pose, unless there is one already from nearly the same moment.</summary>
    /// <param name="pose">The pieces of the figure.</param>
    /// <param name="moment">The moment, in seconds.</param>
    /// <param name="length">How far back somebody will look.</param>
    public void Remember(ReadOnlySpan<T> pose, float moment, float length)
    {
        if (count > 0 && moment - moments[newest] < MathF.Max(length / (MostPoses - 2), 0.001f))
        {
            return;
        }

        pieces ??= new T[mostPieces * MostPoses];
        newest = (newest + 1) % MostPoses;
        count = Math.Min(count + 1, MostPoses);
        moments[newest] = moment;
        counts[newest] = Math.Min(pose.Length, mostPieces);
        pose[..counts[newest]].CopyTo(pieces.AsSpan(newest * mostPieces));
    }

    /// <summary>Gives the pose at a moment, or nothing when the figure was not remembered yet.</summary>
    public ReadOnlySpan<T> Find(float moment)
    {
        const float Rounding = 0.0005f;

        for (int back = 0; back < count; back++)
        {
            int index = (newest - back + MostPoses) % MostPoses;

            if (moments[index] <= moment + Rounding)
            {
                return pieces.AsSpan(index * mostPieces, counts[index]);
            }
        }

        return [];
    }

    /// <summary>Forgets everything, so that a texture that the game frees is not drawn again.</summary>
    public void Forget()
    {
        if (count > 0)
        {
            Array.Clear(pieces!);
            count = 0;
        }
    }
}
