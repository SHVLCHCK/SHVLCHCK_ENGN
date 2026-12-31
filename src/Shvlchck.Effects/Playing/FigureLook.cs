// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>
/// What effects do to one figure or thing: a flash of one color, an outline, copies behind a fast move, and patterns such as frost. It can also
/// dissolve, become a hologram, hide, or fall into its own pieces.
/// </summary>
/// <remarks>
/// Make one for each figure, give it to an effect with <see cref="PlayingEffect.ShowOn"/>, and draw the figure with <see cref="Draw(Frame, ReadOnlySpan{Sprite})"/>
/// instead of <see cref="Frame.Draw(in Sprite)"/>. Without an effect, the figure is drawn exactly as before.<br/>
/// After it dissolved or broke, nothing of it is drawn any more until <see cref="Restore"/>, or until an effect lets it appear.
/// </remarks>
public sealed class FigureLook
{
    /// <summary>A figure can have so many sprites or meshes for its copies. The rest gets none.</summary>
    private const int MostPieces = 48;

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
    private Guise guise;
    private bool hasGuise;
    private Vector3 lampBefore;
    private FigurePieces? broken;
    private FigurePose pose;
    private bool hasPose;

    /// <summary>The middle of a jointed figure, which stays the same while its arms and legs move. Null for other figures.</summary>
    private Vector3? steadyCenter;
    private MeshInstance[] lastMeshes = [];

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

    /// <summary>
    /// Gets or sets the lamp in whose light the figure is seen when an effect shows it only there, or null for the first lamp of the effect.
    /// </summary>
    public Lamp? Lamp { get; set; }

    /// <summary>
    /// Gets or sets the solid pieces into which the first mesh of the figure falls, or null. Without them, a figure of several meshes falls apart
    /// into these. Make them while the game loads, because that takes a moment. The game frees them.
    /// </summary>
    public BrokenMesh? BreaksInto { get; set; }

    /// <summary>Gets whether the figure dissolved, broke or was hidden, so that nothing whole is seen of it.</summary>
    public bool IsGone { get; private set; }

    /// <summary>Gets whether an effect changes the figure at the moment.</summary>
    public bool IsChanged => flash.Alpha > 0f || outline.Alpha > 0f || copyColor.Alpha > 0f || tintCount > 0 || hasGuise || ShowsPieces;

    private bool ShowsPieces => broken is { IsMoving: true };

    /// <summary>Hides the figure at once, such as a mine that only a scan shows.</summary>
    public void Hide()
    {
        IsGone = true;
    }

    /// <summary>Shows the whole figure again, such as at the beginning of a new round. Pieces that still fly are gone.</summary>
    public void Restore()
    {
        IsGone = false;
        BreakNumber++;
        broken?.BeginStep();
    }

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
        Measure(pieces);

        if (ShowsPieces)
        {
            broken!.Draw(frame, pieces, Height);
        }

        if (IsGone && !hasGuise)
        {
            sprites.Forget();
            return;
        }

        DrawCopies(frame, sprites, pieces, static (frame, shape, sprite) => frame.Draw(shape, sprite));

        if (HidesParts)
        {
            DrawInGuise(frame, pieces);
            return;
        }

        if (outline.Alpha > 0f)
        {
            Silhouette edge = new(outline) { Part = SilhouettePart.Edge, Width = lineWidth };

            foreach (ref readonly Sprite piece in pieces)
            {
                frame.Draw(edge, piece);
            }
        }

        if (!pieces.IsEmpty && pieces[0].PartOf is not null)
        {
            DrawPartByPart(frame, pieces);
        }
        else
        {
            DrawInGuise(frame, pieces);
            DrawColors(frame, pieces, FindMiddle(pieces, static sprite => sprite.Position));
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
        Measure(pieces);

        if (ShowsPieces)
        {
            broken!.Draw(frame, pieces);
        }

        if (IsGone && !hasGuise)
        {
            meshes.Forget();
            return;
        }

        DrawCopies(frame, meshes, pieces, static (frame, shape, mesh) => frame.Draw(shape, mesh));
        Guise shown = CreateGuise(frame.Blend);

        if (HidesParts)
        {
            foreach (ref readonly MeshInstance piece in pieces)
            {
                DrawInGuise(frame, shown, piece);
            }

            return;
        }
        Silhouette edge = new(outline) { Part = SilhouettePart.Edge, Width = lineWidth };
        Vector3? middle = FindMiddle(pieces, static mesh => mesh.Position);

        foreach (ref readonly MeshInstance piece in pieces)
        {
            DrawInGuise(frame, shown, piece);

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
    /// Remembers how the figure stands in a step, for its copies and its pieces. Drawing it does the same, so a game needs this only when it does not
    /// draw every step, such as for a single picture of a moment.
    /// </summary>
    /// <param name="pieces">The sprites of the figure.</param>
    public void Remember(ReadOnlySpan<Sprite> pieces)
    {
        Measure(pieces);
        Remember(sprites, pieces);
    }

    /// <inheritdoc cref="Remember(ReadOnlySpan{Sprite})"/>
    /// <param name="pieces">The meshes of the figure.</param>
    public void Remember(ReadOnlySpan<MeshInstance> pieces)
    {
        Measure(pieces);
        Remember(meshes, pieces);
    }

    /// <summary>Changes with each break, so that pieces of an earlier one do not come back.</summary>
    internal int BreakNumber { get; private set; }

    /// <summary>The middle of the figure when it was seen last, or null when it was never seen.</summary>
    internal Vector3? Center => hasPose ? pose.Center : null;

    /// <summary>Breaks the figure where it was seen last.</summary>
    /// <param name="material">What it is made of.</param>
    /// <param name="place">Where the figure is when nobody ever drew it.</param>
    /// <param name="hit">Where it was hit.</param>
    /// <param name="mostPieces">How many pieces a figure of sprites has at most.</param>
    /// <param name="chance">A number from 0 to 1.</param>
    /// <param name="sideColor">The color where it broke.</param>
    /// <param name="style">How the style paints.</param>
    /// <returns>How many pieces there are. There are none when the figure is gone already.</returns>
    internal int Break(BreakMaterial material, Vector3 place, Vector3 hit, int mostPieces, float chance, Color sideColor, PaintingLook style)
    {
        if (IsGone)
        {
            return 0;
        }

        FigurePose figure = hasPose ? pose : new FigurePose(place, new Vector2(Height), MeshCount: 0);
        broken ??= new FigurePieces();
        broken.Break(figure, BreaksInto, material, hit, mostPieces, chance);
        broken.Paint(sideColor, style);
        BreakNumber++;
        IsGone = true;
        return broken.Count;
    }

    /// <summary>Gives where the middle of a piece was before anything moved, and half of about how wide it is.</summary>
    internal (Vector3 Place, float Reach) FindPiece(int piece)
    {
        return broken!.FindStart(piece, lastMeshes.AsSpan(0, pose.MeshCount));
    }

    /// <summary>Says where a piece is in this step.</summary>
    internal void MovePiece(int piece, in PiecePose moved)
    {
        broken!.Move(piece, moved);
    }

    /// <summary>Says how the figure is seen in this step. Of several effects, the last one counts.</summary>
    /// <param name="wanted">The guise. When it is seen only in light, it can come without a lamp.</param>
    /// <param name="shining">The lamp of the effect, or null when it has none that shines.</param>
    /// <param name="placeBefore">Where that lamp was in the step before.</param>
    internal void Add(in Guise wanted, Lamp? shining, Vector3 placeBefore)
    {
        guise = wanted with { Lamp = Lamp ?? shining };
        lampBefore = Lamp?.Position ?? placeBefore;
        hasGuise = true;
    }

    /// <summary>Shows the whole figure again, but lets its pieces fly on.</summary>
    internal void Appear()
    {
        IsGone = false;
    }

    /// <summary>Ends everything that effects do to the figure, until the next step in which one changes it.</summary>
    internal void Clear()
    {
        flash = flash with { Alpha = 0f };
        outline = outline with { Alpha = 0f };
        copyColor = copyColor with { Alpha = 0f };
        showsThroughWalls = false;
        tintCount = 0;
        hasGuise = false;
        broken?.BeginStep();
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

    /// <summary>
    /// The arms and legs of a jointed figure cover each other. Each gets its colors before the next one covers it, because two flashes on top of each
    /// other would be brighter than one.
    /// </summary>
    private void DrawPartByPart(Frame frame, ReadOnlySpan<Sprite> pieces)
    {
        for (int index = 0; index < pieces.Length; index++)
        {
            ReadOnlySpan<Sprite> piece = pieces.Slice(index, 1);
            DrawInGuise(frame, piece);
            DrawColors(frame, piece, steadyCenter);
        }
    }

    /// <summary>Draws the tints and the flash over sprites.</summary>
    private void DrawColors(Frame frame, ReadOnlySpan<Sprite> pieces, Vector3? middle)
    {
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
    }

    /// <summary>Whether only a part of the figure is seen, so that nothing else may be painted where the rest would be.</summary>
    private bool HidesParts => hasGuise && guise.Form is not (GuiseForm.Hologram or GuiseForm.BrokenSignal);

    /// <summary>Gives the guise for a figure that stands where it was measured last.</summary>
    private Guise CreateGuise(float blend)
    {
        if (!hasGuise)
        {
            return default;
        }

        Lamp? lamp = guise.Lamp is Lamp shining ? shining with { Position = Vector3.Lerp(lampBefore, shining.Position, blend) } : null;
        return guise with { Lamp = lamp, Center = steadyCenter ?? pose.Center, Reach = Height / 2f };
    }

    private void DrawInGuise(Frame frame, ReadOnlySpan<Sprite> pieces)
    {
        Guise shown = CreateGuise(frame.Blend);

        foreach (ref readonly Sprite piece in pieces)
        {
            if (!hasGuise)
            {
                frame.Draw(piece);
                continue;
            }

            if (CanBeSeen(shown))
            {
                frame.Draw(shown, piece);
            }

            if (FindRestOfThing(shown) is Guise rest)
            {
                frame.Draw(rest, piece);
            }
        }
    }

    private void DrawInGuise(Frame frame, in Guise shown, in MeshInstance piece)
    {
        if (!hasGuise)
        {
            frame.Draw(piece);
            return;
        }

        if (CanBeSeen(shown))
        {
            frame.Draw(shown, piece);
        }

        if (FindRestOfThing(shown) is Guise rest)
        {
            frame.Draw(rest, piece);
        }
    }

    /// <summary>What is seen only in light is not seen without a lamp.</summary>
    private static bool CanBeSeen(in Guise shown)
    {
        return shown.Form != GuiseForm.InLight || shown.Lamp is not null;
    }

    /// <summary>
    /// Gives how the thing itself goes away while a shimmer comes, which only bends what is behind it. The same counts for one in the light of no lamp.
    /// </summary>
    private static Guise? FindRestOfThing(in Guise shown)
    {
        bool isIncomplete = shown.Form == GuiseForm.Shimmer || !CanBeSeen(shown);
        return isIncomplete && shown.Strength < 1f
            ? shown with { Form = GuiseForm.Dissolved, Way = GuiseWay.ByPattern, Share = 1f - shown.Strength, EdgeWidth = 0f, Halo = 0f, Char = 0f }
            : null;
    }

    private void Measure(ReadOnlySpan<Sprite> pieces)
    {
        if (pieces.IsEmpty)
        {
            return;
        }

        Vector3 least = new(float.PositiveInfinity);
        Vector3 most = new(float.NegativeInfinity);

        foreach (ref readonly Sprite piece in pieces)
        {
            Vector3 half = FindHalf(piece);
            least = Vector3.Min(least, piece.Position - half);
            most = Vector3.Max(most, piece.Position + half);
        }

        Vector3 size = most - least;
        hasPose = size.X > 0f && size.Y > 0f;
        steadyCenter = pieces[0].PartOf is SpriteFigure whole ? whole.StandsAt + (Vector3.UnitY * (Height * whole.Stretch / 2f)) : null;
        pose = new FigurePose((least + most) / 2f, new Vector2(size.X, size.Y), MeshCount: 0);
    }

    /// <summary>Gives how far a sprite reaches to the right and up from its middle. One without a sheet is reported when it is drawn.</summary>
    private static Vector3 FindHalf(in Sprite sprite)
    {
        Vector2 size = Vector2.Zero;

        if (sprite.Size is Vector2 wanted)
        {
            size = Vector2.Abs(wanted);
        }
        else if (sprite.Sheet is SpriteSheet sheet)
        {
            size = sprite.Region is PixelRegion region ? new Vector2(region.Width, region.Height) : new Vector2(sheet.Texture.Width, sheet.Texture.Height);
            size /= sheet.PixelsPerUnit;
        }

        float sine = MathF.Abs(MathF.Sin(sprite.Rotation));
        float cosine = MathF.Abs(MathF.Cos(sprite.Rotation));
        float stretch = sprite.PartOf?.Stretch ?? 1f;
        return new Vector3((size.X * cosine) + (size.Y * sine), ((size.X * sine) + (size.Y * cosine)) * stretch, 0f) / 2f;
    }

    private void Measure(ReadOnlySpan<MeshInstance> pieces)
    {
        if (pieces.IsEmpty)
        {
            return;
        }

        lastMeshes = lastMeshes.Length < pieces.Length ? new MeshInstance[pieces.Length] : lastMeshes;
        pieces.CopyTo(lastMeshes);
        hasPose = true;
        steadyCenter = null;
        pose = new FigurePose(FindMiddle(pieces, static mesh => mesh.Position) ?? pieces[0].Position, new Vector2(Height), pieces.Length);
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
