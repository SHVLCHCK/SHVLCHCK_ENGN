// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.JointedFigures;

namespace Shvlchck.CartoonArt;

/// <summary>A figure from a file, ready to be drawn.</summary>
internal sealed class CartoonFigure
{
    public const string ErrorCode = "CARTOON1";

    private CartoonFigure(CartoonFigureFile file, IReadOnlyDictionary<string, CartoonPiece> pieces)
    {
        File = file;
        Pieces = pieces;
    }

    public CartoonFigureFile File { get; }

    /// <summary>What is drawn alone, by the name of its picture.</summary>
    public IReadOnlyDictionary<string, CartoonPiece> Pieces { get; }

    /// <summary>Reads a figure.</summary>
    /// <param name="data">The folder with the text files.</param>
    /// <param name="fileName">The file of the figure.</param>
    /// <param name="colors">The colors that its parts can have.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static CartoonFigure Load(GameData data, string fileName, CartoonColorsFile colors)
    {
        return Create(data.Read(fileName, CartoonFigureFile.Format), colors, fileName);
    }

    /// <summary>Makes a figure from what its file says.</summary>
    /// <param name="file">The contents of the file.</param>
    /// <param name="colors">The colors.</param>
    /// <param name="fileName">The name of the file, for messages.</param>
    /// <exception cref="ShvlchckException">Thrown when a color or a shape is missing.</exception>
    public static CartoonFigure Create(CartoonFigureFile file, CartoonColorsFile colors, string fileName)
    {
        try
        {
            return new CartoonFigure(
                file, file.Pictures.ToDictionary(pair => pair.Key, pair => CreatePiece(pair.Key, pair.Value, file, colors, fileName)));
        }
        catch (CartoonFileException exception)
        {
            throw new ShvlchckException(ErrorCode, $"{fileName}: {exception.Message}");
        }
    }

    private static CartoonPiece CreatePiece(
        string name, CartoonPieceEntry entry, CartoonFigureFile file, CartoonColorsFile colors, string fileName)
    {
        if (entry.Parts.Count == 0 || entry.Around.Count == 0 || entry.Above.Count == 0)
        {
            throw new CartoonFileException($"The picture '{name}' needs at least one part, and one number each in 'around' and 'above'.");
        }

        JointPlace hangs = JointedPictures.FindHangingPlace(file.Build, name, fileName);
        bool isAlsoMirrored = file.Build.Parts.Any(part => part.Picture == name && part.IsMirrored == true);
        CartoonPartBuilder builder = new(colors, staysWhole: true);
        List<SolidCartoonPart> parts = [];

        foreach (string partName in entry.Parts)
        {
            CartoonPart part = file.Parts.GetValueOrDefault(partName) ?? throw new CartoonFileException($"The picture '{name}' needs the part '{partName}', which is missing.");
            parts.AddRange(builder.Create(partName, part).Select(solid => solid with { Name = partName }));

            if (part.IsOnBothSides == true && !isAlsoMirrored)
            {
                parts.AddRange(builder.Create(partName, part, isOnLeft: true).Select(solid => solid with { Name = partName }));
            }
        }

        return new CartoonPiece(parts, hangs, entry, [.. (entry.OpenAt ?? []).Select(ReadBall)]);
    }

    private static Sphere ReadBall(IReadOnlyList<float> numbers)
    {
        return numbers.Count == 4
            ? new Sphere(new Vector3(numbers[0], numbers[1], numbers[2]), numbers[3])
            : throw new CartoonFileException("A ball in 'openAt' needs four numbers.");
    }
}

/// <summary>What is drawn alone, because it moves together, such as a hand.</summary>
/// <param name="Parts">Its shapes. Those that the figure has on both sides are here twice, unless the whole piece is.</param>
/// <param name="Hangs">Where it hangs on the standing figure, and how that joint or bone is turned.</param>
/// <param name="Entry">What the file says.</param>
/// <param name="OpenPlaces">Where its edge has no line.</param>
internal sealed record CartoonPiece(
    IReadOnlyList<SolidCartoonPart> Parts, JointPlace Hangs, CartoonPieceEntry Entry, IReadOnlyList<Sphere> OpenPlaces)
{
    public Sphere Bounds { get; } = Parts.Select(part => part.Shape.Bounds).Aggregate((all, next) => all.Hold(next));

    /// <summary>Draws it from one side.</summary>
    /// <param name="file">The figure, for its lines and light.</param>
    /// <param name="around">From where it is seen, in degrees around it. 0 is its front.</param>
    /// <param name="above">How far from above, in degrees.</param>
    public CartoonDrawing Draw(CartoonFigureFile file, float around, float above)
    {
        return new CartoonPainter(CartoonLook.From(file), CartoonSight.Find(file, this, around, above), Parts, OpenPlaces).Draw();
    }
}

/// <summary>One part of a figure.</summary>
/// <param name="Shape">Its shape.</param>
/// <param name="Color">Its color.</param>
/// <param name="Lighter">How much lighter than usual it is.</param>
/// <param name="Joint">Parts with the same number have no line between them.</param>
/// <param name="Marks">The flat colors on its surface.</param>
internal sealed record SolidCartoonPart(
    IRoundShape Shape, CartoonColor Color, float Lighter, int Joint, IReadOnlyList<SolidCartoonMark> Marks)
{
    /// <summary>Gets the name of the part in the file of its figure, or nothing for a part from elsewhere.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the way back to where the file describes a part that was moved, or null for one that is there.</summary>
    private Matrix4x4? Back { get; init; }

    /// <summary>Gives the same part at another place, with everything on its surface.</summary>
    /// <param name="move">Where it goes. It can be turned and mirrored, but must keep its size.</param>
    public SolidCartoonPart Move(Matrix4x4 move)
    {
        return Matrix4x4.Invert(move, out Matrix4x4 back)
            ? this with { Shape = new MovedShape(Shape, move), Back = Back is Matrix4x4 earlier ? back * earlier : back }
            : throw new ArgumentException("The part would be flat.", nameof(move));
    }

    /// <summary>Gives the color of a mark at a place of the surface, or null where there is none.</summary>
    /// <param name="place">The place.</param>
    /// <param name="normal">Which way the surface faces there.</param>
    public Color? FindMark(Vector3 place, Vector3 normal)
    {
        if (Marks.Count == 0)
        {
            return null;
        }

        if (Back is Matrix4x4 back)
        {
            place = Vector3.Transform(place, back);
            normal = Vector3.TransformNormal(normal, back);
        }

        Vector3 onStencil = place with { X = 0f };

        for (int index = Marks.Count - 1; index >= 0; index--)
        {
            SolidCartoonMark mark = Marks[index];

            if (normal.X > 0f != mark.IsOnBack && mark.Stencil.GetDistance(onStencil) <= 0f)
            {
                return mark.Color;
            }
        }

        return null;
    }
}

/// <summary>A flat color on a part.</summary>
/// <param name="Stencil">Its shape. Only how it looks from the front counts.</param>
/// <param name="Color">Its color.</param>
/// <param name="IsOnBack">Whether it is laid on from behind.</param>
internal sealed record SolidCartoonMark(IRoundShape Stencil, Color Color, bool IsOnBack);
