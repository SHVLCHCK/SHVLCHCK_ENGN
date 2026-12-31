// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;

namespace Shvlchck.Cli.Figures;

/// <summary>A drawn piece of a figure.</summary>
/// <param name="Image">The picture.</param>
/// <param name="Hangs">The place on which the piece hangs, in pixels from the left and the top.</param>
internal sealed record DrawnPiece(Image Image, Vector2 Hangs);

/// <summary>Draws the blocks of one picture from one side. It looks along a straight line for every pixel, and takes the first block that it meets.</summary>
internal sealed class BlockPainter
{
    /// <summary>Each pixel is looked at this many times to the right and down, so that edges are soft.</summary>
    private const int LooksPerPixel = 4;

    /// <summary>In pixels. It stays empty around the dark shape.</summary>
    private const int EmptyEdge = 1;

    /// <summary>How bright a side is that the light does not reach.</summary>
    private const float Shade = 0.72f;

    private readonly BoxInSpace[] boxes;
    private readonly ViewDirections view;
    private readonly Vector3 light;
    private readonly float pixelsPerUnit;
    private readonly float lineWidth;
    private readonly Color lineColor;
    private readonly Vector2 lowest;
    private readonly int width;
    private readonly int height;

    /// <param name="file">The figure.</param>
    /// <param name="boxes">The blocks, seen from where the piece hangs while the figure stands.</param>
    /// <param name="hangs">Where the piece hangs.</param>
    /// <param name="around">From where it is seen, around it.</param>
    /// <param name="above">How far from above it is seen.</param>
    public BlockPainter(BlockFigureFile file, BoxInSpace[] boxes, JointPlace hangs, float around, float above)
    {
        this.boxes = boxes;
        pixelsPerUnit = file.PixelsPerUnit;
        lineWidth = file.LineWidth;
        lineColor = file.LineColor;
        ViewDirections seen = JointedPictures.GetDirections(around, above);
        view = new ViewDirections(
            Vector3.Transform(seen.Toward, hangs.Turn), Vector3.Transform(seen.Right, hangs.Turn), Vector3.Transform(seen.Up, hangs.Turn));
        light = Vector3.Normalize(view.Toward + (2f * view.Up) - (0.6f * view.Right));

        Vector2[] corners = [.. boxes.SelectMany(box => box.ListCorners()).Select(corner => Project(corner))];
        float margin = lineWidth + ((EmptyEdge + 1) / pixelsPerUnit);
        lowest = corners.Aggregate(Vector2.Min) - new Vector2(margin);
        Vector2 size = (corners.Aggregate(Vector2.Max) + new Vector2(margin) - lowest) * pixelsPerUnit;
        (width, height) = ((int)MathF.Ceiling(size.X), (int)MathF.Ceiling(size.Y));
    }

    /// <summary>Draws the blocks, and their dark shape, which is a little larger.</summary>
    public (DrawnPiece Inside, DrawnPiece Line) Draw()
    {
        Image inside = new(width, height);
        float[,] covered = new float[width, height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                (Color color, covered[x, y]) = LookAt(x, y);
                inside.SetPixel(x, y, color with { Alpha = covered[x, y] });
            }
        }

        Vector2 hangs = new(-lowest.X * pixelsPerUnit, height + (lowest.Y * pixelsPerUnit));
        return (new DrawnPiece(inside, hangs), new DrawnPiece(DrawShape(covered), hangs));
    }

    /// <summary>Gives the color of a pixel, and how much of it is covered. An empty one has the color of the line, so that no edge gets a bright border.</summary>
    private (Color Color, float Covered) LookAt(int x, int y)
    {
        Vector3 sum = Vector3.Zero;
        int hits = 0;

        for (int look = 0; look < LooksPerPixel * LooksPerPixel; look++)
        {
            Vector2 onPicture = new(
                x + (((look % LooksPerPixel) + 0.5f) / LooksPerPixel), height - y - (((look / LooksPerPixel) + 0.5f) / LooksPerPixel));

            if (FindColor(lowest + (onPicture / pixelsPerUnit)) is Vector3 color)
            {
                sum += color;
                hits++;
            }
        }

        Vector3 mixed = hits == 0 ? ToVector(lineColor) : sum / hits;
        return (new Color(mixed.X, mixed.Y, mixed.Z), hits / (float)(LooksPerPixel * LooksPerPixel));
    }

    private Vector3? FindColor(Vector2 onPicture)
    {
        Vector3 start = (view.Right * onPicture.X) + (view.Up * onPicture.Y);
        float nearest = float.NegativeInfinity;
        Vector3? found = null;

        foreach (BoxInSpace box in boxes)
        {
            if (box.Meet(start, view.Toward) is BoxHit hit && hit.Nearness > nearest)
            {
                nearest = hit.Nearness;
                float brightness = Shade + ((1f - Shade) * MathF.Max(0f, Vector3.Dot(hit.Side, light)));
                found = hit.ToEdge < lineWidth / 2f ? ToVector(lineColor) : ToVector(box.Color) * brightness;
            }
        }

        return found;
    }

    private Image DrawShape(float[,] covered)
    {
        Image shape = new(width, height);
        float reach = lineWidth * pixelsPerUnit;
        int around = (int)MathF.Ceiling(reach);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float most = 0f;

                for (int otherY = Math.Max(0, y - around); otherY <= Math.Min(height - 1, y + around); otherY++)
                {
                    for (int otherX = Math.Max(0, x - around); otherX <= Math.Min(width - 1, x + around); otherX++)
                    {
                        float distance = Vector2.Distance(new Vector2(x, y), new Vector2(otherX, otherY));
                        most = MathF.Max(most, covered[otherX, otherY] * Math.Clamp(reach + 0.5f - distance, 0f, 1f));
                    }
                }

                shape.SetPixel(x, y, lineColor with { Alpha = MathF.Max(most, covered[x, y]) });
            }
        }

        return shape;
    }

    private Vector2 Project(Vector3 place)
    {
        return new Vector2(Vector3.Dot(place, view.Right), Vector3.Dot(place, view.Up));
    }

    private static Vector3 ToVector(Color color)
    {
        return new Vector3(color.Red, color.Green, color.Blue);
    }
}
