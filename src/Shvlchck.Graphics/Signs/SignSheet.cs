// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Fonts;
using Shvlchck.Graphics.Signs;

namespace Shvlchck.Graphics;

/// <summary>
/// Signs from a data file, such as a flame for a kind of magic. Each has one color, which the game chooses while it draws, and stays sharp at every size.
/// </summary>
/// <remarks>
/// <code>
/// signs = SignSheet.Load(start.Data, "signs.json", start.Graphics);              // In Load.
/// frame.Draw(signs.CreateSprite("flame", size: 0.5f) with { Position = place, Tint = red });   // In Draw.
/// </code>
/// A <see cref="Relief"/> can have the shape of a sign too, as if it were made of metal.
/// </remarks>
public sealed class SignSheet : IDisposable
{
    private const int UsualPixels = 96;

    /// <summary>The room around a sign, whose pixels know how far they are from its edge, as a part of the square.</summary>
    private const int PartsOfReach = 8;

    private const float SquareSize = 100f;

    private readonly string fileName;
    private readonly Dictionary<string, PixelRegion> regions;
    private readonly SpriteSheet? sheet;

    private SignSheet(string fileName, Dictionary<string, PixelRegion> regions, SpriteSheet? sheet, int pixelsPerSign)
    {
        PixelsPerSign = pixelsPerSign;
        this.fileName = fileName;
        this.regions = regions;
        this.sheet = sheet;
    }

    /// <summary>Gets the names of all signs.</summary>
    public IReadOnlyCollection<string> Names => regions.Keys;

    /// <summary>Gets how many pixels the square of a sign has on the texture.</summary>
    internal int PixelsPerSign { get; }

    /// <summary>Gets how many pixels around it know how far they are from the edge.</summary>
    internal int Reach => PixelsPerSign / PartsOfReach;

    internal SpriteSheet Sheet => sheet ?? throw new InvalidOperationException(
        $"The signs of '{fileName}' were loaded without a graphics card, so they cannot be drawn. Give SignSheet.Load the graphics card.");

    /// <summary>Reads the signs and paints them.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as "signs.json".</param>
    /// <param name="graphics">The graphics card, or null only to check the file, such as in a test.</param>
    /// <returns>The signs. Free them with <see cref="Dispose"/> when nothing draws them anymore.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public static SignSheet Load(GameData data, string fileName, GraphicsDevice? graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() => Create(fileName, data.Read(fileName, SignsFile.Format).Signs, graphics));
    }

    /// <summary>Paints outlines that came from any file.</summary>
    /// <param name="fileName">The file, for messages.</param>
    /// <param name="signs">The outlines by their names.</param>
    /// <param name="graphics">The graphics card, or null only to check them.</param>
    /// <param name="pixelsPerSign">How many pixels the square of a sign gets. Signs that are drawn large need more.</param>
    internal static SignSheet Create(
        string fileName, IReadOnlyDictionary<string, SignOutline> signs, GraphicsDevice? graphics, int pixelsPerSign = UsualPixels)
    {
        (Dictionary<string, PixelRegion> regions, Image picture) = Paint(fileName, signs, pixelsPerSign);
        SpriteSheet? sheet = graphics is null
            ? null
            : SpriteSheet.CreateSharp(graphics.CreateTexture(picture), pixelsPerUnit: pixelsPerSign, pixelsPerSign / PartsOfReach);
        return new SignSheet(fileName, regions, sheet, pixelsPerSign);
    }

    /// <summary>Says whether there is a sign with this name.</summary>
    /// <param name="name">The name of the sign.</param>
    public bool Has(string name)
    {
        return regions.ContainsKey(name);
    }

    /// <summary>Gives a sign as a sprite. Say with <c>with</c> where it is, its color, and how it is turned.</summary>
    /// <param name="name">The name of the sign.</param>
    /// <param name="size">How wide and high the square is in which the sign was drawn.</param>
    /// <returns>The sprite.</returns>
    /// <exception cref="ShvlchckException">Thrown when there is no such sign. The message lists those there are.</exception>
    public Sprite CreateSprite(string name, float size)
    {
        PixelRegion region = FindRegion(name);
        return new Sprite(Sheet) { Region = region, Size = new Vector2(size * region.Width / PixelsPerSign) };
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        sheet?.Texture.Dispose();
    }

    /// <summary>Finds where a sign is on the texture, with the room around it.</summary>
    internal PixelRegion FindRegion(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return regions.TryGetValue(name, out PixelRegion region) ? region : throw new ShvlchckException(
            GraphicsErrorCodes.WrongSign, $"{fileName} has no sign '{name}'. It has these: {string.Join(", ", regions.Keys)}.");
    }

    private static (Dictionary<string, PixelRegion> Regions, Image Picture) Paint(
        string fileName, IReadOnlyDictionary<string, SignOutline> signs, int pixelsPerSign)
    {
        int reach = pixelsPerSign / PartsOfReach;
        int wholeSize = pixelsPerSign + (2 * reach);
        SharpPicture picture = new(SharpPicture.ChooseWidth((long)signs.Count * wholeSize * wholeSize, wholeSize), reach);
        Dictionary<string, PixelRegion> regions = [];

        foreach ((string name, SignOutline outline) in signs)
        {
            float[] covered = PaintAll(fileName, name, outline.Shapes, pixelsPerSign);
            float[] cutOut = PaintAll(fileName, name, outline.Holes ?? [], pixelsPerSign);
            float[] filledAgain = PaintAll(fileName, name, outline.Inlays ?? [], pixelsPerSign);
            byte[] coverage = [.. covered.Zip(cutOut, filledAgain).Select(
                pixel => (byte)((MathF.Max(pixel.First * (1f - pixel.Second), pixel.Third) * 255f) + 0.5f))];
            regions.Add(name, picture.Add(coverage, pixelsPerSign, pixelsPerSign));
        }

        return (regions, picture.CreateImage());
    }

    /// <summary>Paints outlines over each other. Where two of them meet, nothing is cut out.</summary>
    private static float[] PaintAll(string fileName, string name, IReadOnlyList<string> paths, int pixelsPerSign)
    {
        float[] covered = new float[pixelsPerSign * pixelsPerSign];

        foreach (string path in paths)
        {
            foreach (List<Vector2> outline in ReadPath(fileName, name, path))
            {
                CoverageMap map = new(pixelsPerSign, pixelsPerSign);

                for (int corner = 0; corner < outline.Count; corner++)
                {
                    map.AddEdge(outline[corner] * pixelsPerSign / SquareSize, outline[(corner + 1) % outline.Count] * pixelsPerSign / SquareSize);
                }

                byte[] coverage = map.ToBytes();

                for (int index = 0; index < covered.Length; index++)
                {
                    covered[index] = MathF.Max(covered[index], coverage[index] / 255f);
                }
            }
        }

        return covered;
    }

    private static List<List<Vector2>> ReadPath(string fileName, string name, string path)
    {
        List<List<Vector2>> outlines;

        try
        {
            outlines = SignPath.Read(path);
        }
        catch (FormatException exception)
        {
            throw new ShvlchckException(
                GraphicsErrorCodes.WrongSign, $"{fileName}: The sign '{name}' has an outline that cannot be read. {exception.Message}", exception);
        }

        foreach (Vector2 corner in outlines.SelectMany(outline => outline))
        {
            if (corner.X is < 0f or > SquareSize || corner.Y is < 0f or > SquareSize)
            {
                throw new ShvlchckException(
                    GraphicsErrorCodes.WrongSign,
                    $"{fileName}: The sign '{name}' reaches to {corner.X:0.#}, {corner.Y:0.#}, but everything must be between 0 and {SquareSize:0}.");
            }
        }

        return outlines;
    }
}
