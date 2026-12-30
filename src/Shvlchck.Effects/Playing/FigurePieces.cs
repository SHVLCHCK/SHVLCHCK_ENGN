// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Where a figure was when it was seen last: what somebody needs to know to break it.</summary>
/// <param name="Center">Its middle.</param>
/// <param name="Size">Its width and height.</param>
/// <param name="MeshCount">How many meshes it has, or 0 when it is made of sprites.</param>
internal readonly record struct FigurePose(Vector3 Center, Vector2 Size, int MeshCount);

/// <summary>What an effect does to one piece of a broken figure in a step.</summary>
/// <param name="Offset">How far it has moved.</param>
/// <param name="PreviousOffset">The same in the step before.</param>
/// <param name="Turn">How far it has turned, in radians.</param>
/// <param name="Size">How large it is, as a part of what it was.</param>
/// <param name="Opacity">How solid it is.</param>
/// <param name="Chance">A number from 0 to 1 that is different for each piece.</param>
internal readonly record struct PiecePose(Vector3 Offset, Vector3 PreviousOffset, float Turn, float Size, float Opacity, float Chance)
{
    public bool IsThere => Size > 0f && Opacity > 0f;
}

/// <summary>The pieces of one broken figure. A figure of sprites is cut by the graphics card, and one of meshes needs a <see cref="BrokenMesh"/>.</summary>
/// <remarks>It keeps the figure as it stood when it broke, because the game goes on with it. It takes that memory only when something breaks.</remarks>
internal sealed class FigurePieces
{
    /// <summary>A figure of several meshes without a <see cref="BrokenMesh"/> falls apart into these.</summary>
    private const int MostMeshes = 24;

    /// <summary>After a tenth of a figure's height, the sides of a piece are seen well.</summary>
    private const float LooseAfter = 0.1f;

    private readonly BreakPattern pattern = new();
    private readonly PiecePose[] poses = new PiecePose[BreakPattern.MostPieces + MostMeshes];
    private readonly Vector3[] centers = new Vector3[BreakPattern.MostPieces + MostMeshes];
    private Sprite[] sprites = [];
    private MeshInstance[] meshes = [];
    private int spriteCount;
    private int meshCount;
    private bool hasFigure;
    private Vector3 center;
    private BrokenMesh? broken;
    private Color sideColor;
    private PaintingLook look;

    /// <summary>How many pieces there are.</summary>
    public int Count { get; private set; }

    /// <summary>Whether a piece was moved in this step.</summary>
    public bool IsMoving { get; private set; }

    /// <summary>Breaks a figure.</summary>
    /// <param name="figure">Where it was seen last.</param>
    /// <param name="ready">The pieces of its first mesh, or null when it has none.</param>
    /// <param name="material">What it is made of.</param>
    /// <param name="hit">Where it was hit, in the picture.</param>
    /// <param name="mostPieces">How many pieces a figure of sprites has at most.</param>
    /// <param name="chance">A number from 0 to 1.</param>
    public void Break(in FigurePose figure, BrokenMesh? ready, BreakMaterial material, Vector3 hit, int mostPieces, float chance)
    {
        broken = figure.MeshCount > 0 ? ready : null;
        hasFigure = false;
        center = figure.Center;

        if (figure.MeshCount == 0)
        {
            Vector3 way = hit - center;
            pattern.Break(material, figure.Size, new Vector2(way.X, way.Y), chance, Math.Clamp(mostPieces, 2, BreakPattern.MostPieces));
            Count = pattern.Count;
        }
        else
        {
            Count = (broken?.Count ?? 0) + Math.Min(broken is null ? figure.MeshCount : figure.MeshCount - 1, MostMeshes);
        }
    }

    /// <summary>Sets how the pieces look.</summary>
    public void Paint(Color color, PaintingLook style)
    {
        sideColor = color;
        look = style;
    }

    /// <summary>Gives where the middle of a piece was before anything moved, and half of about how wide it is.</summary>
    /// <param name="piece">The number of the piece.</param>
    /// <param name="meshesOfFigure">The meshes of the figure when it was seen last.</param>
    public (Vector3 Place, float Reach) FindStart(int piece, ReadOnlySpan<MeshInstance> meshesOfFigure)
    {
        if (meshesOfFigure.IsEmpty)
        {
            Vector2 middle = pattern.GetCenter(piece);
            return (center + new Vector3(middle, 0f), MathF.Sqrt(pattern.GetArea(piece)) / 2f);
        }

        if (broken is not null && piece < broken.Count)
        {
            MeshInstance whole = meshesOfFigure[0];
            Vector3 middle = Vector3.Transform(broken.GetCenter(piece) * whole.Scale, whole.Rotation);
            return (whole.Position + middle, MathF.Cbrt(broken.GetVolume(piece)) * whole.Scale.Y / 2f);
        }

        return (meshesOfFigure[FindMesh(piece)].Position, 0f);
    }

    /// <summary>Forgets where the pieces were. Those that are not moved again are gone.</summary>
    public void BeginStep()
    {
        Array.Clear(poses, 0, Count);
        IsMoving = false;
    }

    public void Move(int piece, in PiecePose pose)
    {
        poses[piece] = pose;
        IsMoving = true;
    }

    /// <summary>Draws the pieces of a figure of sprites.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="figure">The figure as the game would draw it now. Only the first one after the hit counts.</param>
    /// <param name="height">The height of the figure.</param>
    public void Draw(Frame frame, ReadOnlySpan<Sprite> figure, float height)
    {
        Keep(figure, ref sprites, ref spriteCount);

        for (int index = 0; index < Count; index++)
        {
            PiecePose pose = poses[index];

            if (!pose.IsThere || index >= pattern.Count)
            {
                continue;
            }

            Vector3 offset = Vector3.Lerp(pose.PreviousOffset, pose.Offset, frame.Blend);
            BrokenPiece piece = new(pattern, index)
            {
                Center = center,
                Offset = offset,
                Rotation = pose.Turn,
                Size = pose.Size,
                Looseness = Math.Clamp(offset.Length() / (height * LooseAfter), 0f, 1f),
                SideColor = sideColor,
                Look = look,
            };

            for (int part = 0; part < spriteCount; part++)
            {
                Sprite sprite = sprites[part];
                frame.Draw(piece, sprite with { Tint = Fade(sprite.Tint, pose.Opacity) });
            }
        }
    }

    /// <summary>Draws the pieces of a figure of meshes.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="figure">The figure as the game would draw it now. Only the first one after the hit counts.</param>
    public void Draw(Frame frame, ReadOnlySpan<MeshInstance> figure)
    {
        Keep(figure, ref meshes, ref meshCount);

        for (int index = 0; index < Count; index++)
        {
            PiecePose pose = poses[index];
            int mesh = FindMesh(index);

            if (pose.IsThere && mesh < meshCount)
            {
                DrawMesh(frame, meshes[mesh], index, pose);
            }
        }
    }

    private void DrawMesh(Frame frame, in MeshInstance whole, int index, in PiecePose pose)
    {
        Vector3 middle = Vector3.Zero;
        Mesh shape = whole.Mesh;

        if (broken is not null && index < broken.Count)
        {
            middle = Vector3.Transform(broken.GetCenter(index) * whole.Scale, whole.Rotation);
            shape = broken.GetMesh(index);
        }

        // Each one turns around an axis of its own.
        (float sine, float cosine) = MathF.SinCos(pose.Chance * MathF.Tau);
        Vector3 axis = Vector3.Normalize(new Vector3(cosine, 0.35f, sine));
        frame.Draw(whole with
        {
            Mesh = shape,
            Position = whole.Position + middle + Vector3.Lerp(pose.PreviousOffset, pose.Offset, frame.Blend),
            Rotation = pose.Turn == 0f ? whole.Rotation : Quaternion.Concatenate(whole.Rotation, Quaternion.CreateFromAxisAngle(axis, pose.Turn)),
            Scale = whole.Scale * pose.Size,
            Tint = Fade(whole.Tint, pose.Opacity),
        });
    }

    /// <summary>Gives which mesh of the figure a piece belongs to. All pieces of a <see cref="BrokenMesh"/> belong to the first.</summary>
    private int FindMesh(int piece)
    {
        return broken is null ? piece : Math.Max(piece - broken.Count + 1, 0);
    }

    /// <summary>Remembers the figure as it is drawn first after the hit.</summary>
    private void Keep<T>(ReadOnlySpan<T> figure, ref T[] kept, ref int count)
    {
        if (hasFigure)
        {
            return;
        }

        hasFigure = true;
        kept = kept.Length < figure.Length ? new T[figure.Length] : kept;
        figure.CopyTo(kept);
        count = figure.Length;
    }

    private static Color Fade(Color color, float opacity)
    {
        return opacity >= 1f ? color : color with { Alpha = color.Alpha * opacity };
    }
}
