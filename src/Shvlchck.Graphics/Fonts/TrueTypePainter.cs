// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Fonts;

/// <summary>Paints all characters of a TrueType font on one picture, in the size in which they are used.</summary>
internal static class TrueTypePainter
{
    /// <summary>
    /// The last character that is painted. Below it are the letters of Europe and many signs, and above it mostly thousands of Chinese,
    /// Japanese and Korean ones, which would not fit on one picture.
    /// </summary>
    private const int LastCharacter = 0x2BFF;

    /// <summary>Empty pixels between two characters, so that none shows a part of its neighbor.</summary>
    private const int Gap = 1;

    /// <summary>The shape that a font has for everything it lacks, which is nearly always an empty box.</summary>
    private const int MissingShape = 0;

    /// <summary>Paints the characters of a file. The check command uses this too, to find out whether the file is good.</summary>
    /// <param name="contents">The bytes of the file.</param>
    /// <param name="name">Its name, for messages.</param>
    /// <param name="lineHeight">The height of a line in pixels.</param>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is damaged or is another kind of font.
    /// </exception>
    public static PaintedFont PaintFile(byte[] contents, string name, int lineHeight)
    {
        try
        {
            return Paint(new TrueTypeFont(contents), lineHeight);
        }
        catch (Exception exception) when (exception
            is InvalidDataException or ArgumentOutOfRangeException or IndexOutOfRangeException or OverflowException)
        {
            throw new ShvlchckException(
                GraphicsErrorCodes.WrongFont,
                $"The font '{name}' cannot be used. {exception.Message} Use a TrueType font, whose name ends in .ttf.",
                exception);
        }
    }

    /// <summary>Paints the characters.</summary>
    /// <param name="font">The font.</param>
    /// <param name="lineHeight">The height of a line in pixels.</param>
    /// <returns>The picture, where each character is, and the one that stands for all others.</returns>
    public static PaintedFont Paint(TrueTypeFont font, int lineHeight)
    {
        float scale = (float)lineHeight / (font.Ascent - font.Descent);
        int baseline = (int)MathF.Round(font.Ascent * scale);
        List<(Rune? Character, int Advance, CharacterPicture? Picture)> painted = [PaintShape(font, null, MissingShape, scale)];

        foreach ((Rune character, int shape) in font.FindCharacters(LastCharacter))
        {
            painted.Add(PaintShape(font, character, shape, scale));
        }

        Shelves shelves = Shelves.For(painted.Select(item => item.Picture));
        Dictionary<Rune, FontCharacter> characters = [];
        FontCharacter? missing = null;

        // Characters of the same height next to each other leave the least room empty.
        foreach ((Rune? character, int advance, CharacterPicture? picture) in painted.OrderByDescending(item => item.Picture?.Height ?? 0))
        {
            FontCharacter placed = Place(shelves, advance, baseline, picture);

            if (character is Rune rune)
            {
                characters.Add(rune, placed);
            }
            else
            {
                missing = placed;
            }
        }

        return new PaintedFont(shelves.CreateImage(), characters, missing!);
    }

    /// <summary>Whole pixels keep every letter sharp, wherever it is in a line.</summary>
    private static (Rune? Character, int Advance, CharacterPicture? Picture) PaintShape(
        TrueTypeFont font, Rune? character, int shape, float scale)
    {
        int advance = (int)MathF.Round(font.GetAdvance(shape) * scale);
        return (character, advance, OutlinePainter.Paint(font.GetOutline(shape), scale));
    }

    private static FontCharacter Place(Shelves shelves, int advance, int baseline, CharacterPicture? picture)
    {
        (int x, int y) = picture is null ? (0, 0) : shelves.Add(picture);
        return new FontCharacter
        {
            X = x,
            Y = y,
            Width = picture?.Width ?? 0,
            Height = picture?.Height ?? 0,
            Left = picture?.Left ?? 0,
            Top = baseline + (picture?.Top ?? 0),
            Advance = advance,
        };
    }

    /// <summary>Puts pictures next to each other in rows, each row as high as its first picture.</summary>
    private sealed class Shelves(int width)
    {
        private readonly List<(int X, int Y, CharacterPicture Picture)> placed = [];
        private int nextX;
        private int rowTop;
        private int rowHeight;

        /// <summary>Chooses a width that makes the picture about as wide as high.</summary>
        public static Shelves For(IEnumerable<CharacterPicture?> pictures)
        {
            long area = 0;
            int widest = 0;

            foreach (CharacterPicture picture in pictures.OfType<CharacterPicture>())
            {
                area += (picture.Width + Gap) * (picture.Height + Gap);
                widest = Math.Max(widest, picture.Width + Gap);
            }

            return new Shelves(Math.Max(widest, (int)MathF.Ceiling(MathF.Sqrt(area) * 1.05f) + 1));
        }

        public (int X, int Y) Add(CharacterPicture picture)
        {
            if (nextX + picture.Width > width)
            {
                rowTop += rowHeight + Gap;
                nextX = 0;
                rowHeight = 0;
            }

            (int x, int y) = (nextX, rowTop);
            placed.Add((x, y, picture));
            nextX += picture.Width + Gap;
            rowHeight = Math.Max(rowHeight, picture.Height);
            return (x, y);
        }

        public Image CreateImage()
        {
            Image image = new(width, Math.Max(1, rowTop + rowHeight));

            foreach ((int left, int top, CharacterPicture picture) in placed)
            {
                Copy(picture, image, left, top);
            }

            return image;
        }

        private static void Copy(CharacterPicture picture, Image image, int left, int top)
        {
            Span<byte> pixels = image.Pixels;

            for (int row = 0; row < picture.Height; row++)
            {
                for (int column = 0; column < picture.Width; column++)
                {
                    int place = ((((top + row) * image.Width) + left + column) * Image.BytesPerPixel);
                    pixels.Slice(place, Image.BytesPerPixel - 1).Fill(byte.MaxValue);
                    pixels[place + Image.BytesPerPixel - 1] = picture.Coverage[(row * picture.Width) + column];
                }
            }
        }
    }
}

/// <summary>A font that was painted for one size.</summary>
/// <param name="Picture">The picture with all characters.</param>
/// <param name="Characters">Where each character is.</param>
/// <param name="Missing">What to show for a character that the font does not have.</param>
internal sealed record PaintedFont(Image Picture, Dictionary<Rune, FontCharacter> Characters, FontCharacter Missing);
