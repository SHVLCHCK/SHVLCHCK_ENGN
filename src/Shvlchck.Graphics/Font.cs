// 270102_code
// 270102_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics.Fonts;

namespace Shvlchck.Graphics;

/// <summary>Pictures of characters, for drawing a <see cref="Text"/>.</summary>
/// <remarks>
/// Most games use a JSON file and a PNG picture in their data folder. The JSON file says where each character is in the picture. Its
/// schema is <c>schemas/font.schema.json</c>. One picture serves texts of all sizes.<br/>
/// Programs with much small text use a TrueType file instead, and load it once for each size that they need. Its letters are then as sharp
/// as they can be.
/// </remarks>
public sealed class Font : IDisposable
{
    private readonly string name;
    private readonly Dictionary<Rune, FontCharacter> characters;
    private readonly SpriteSheet? sheet;

    /// <summary>What stands for a character that the font does not have, or null when that is a mistake.</summary>
    private readonly FontCharacter? missing;

    private Font(
        string name, int lineHeight, Dictionary<Rune, FontCharacter> characters, SpriteSheet? sheet, FontCharacter? missing = null)
    {
        this.missing = missing;
        this.name = name;
        this.characters = characters;
        this.sheet = sheet;
        LineHeight = lineHeight;
    }

    /// <summary>In pixels of the font's picture.</summary>
    internal int LineHeight { get; }

    /// <summary>The picture with the characters.</summary>
    internal SpriteSheet Sheet => sheet ?? throw new InvalidOperationException(
        $"The font '{name}' was loaded without a graphics card, so it can only measure. Give Font.Load the graphics card.");

    /// <summary>Reads a font from the game's data.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the font's JSON file, such as "fonts/plain.json".</param>
    /// <param name="graphics">The graphics card, or null for a font that can only measure, such as in a test.</param>
    /// <returns>The font.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when a file is missing or wrong, or a character is not inside the picture.
    /// </exception>
    public static Font Load(GameData data, string fileName, GraphicsDevice? graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        (FontFile file, Image picture) = data.ReadChecked(() => ReadFiles(data, fileName));
        SpriteSheet? sheet = graphics is null ? null : new SpriteSheet(graphics.CreateTexture(picture), pixelsPerUnit: 1f);
        return Create(fileName, file, picture.Width, picture.Height, sheet);
    }

    /// <summary>
    /// Reads a font whose letters stay sharp when they are drawn larger, smaller or turned, such as on a card. They can have a line around them, which
    /// is <see cref="Text.Outline"/>.
    /// </summary>
    /// <remarks>
    /// It reads the same files as <see cref="Load"/>, and its texts are as wide. It takes a little longer, because it works out how far every pixel is
    /// from the edge of its letter. Use <see cref="Load"/> for letters that should keep their own colors or hard pixels.
    /// </remarks>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the font's JSON file, such as "fonts/plain.json".</param>
    /// <param name="graphics">The graphics card, or null for a font that can only measure, such as in a test.</param>
    /// <returns>The font.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when a file is missing or wrong, or a character is not inside the picture.
    /// </exception>
    public static Font LoadSharp(GameData data, string fileName, GraphicsDevice? graphics)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (graphics is null)
        {
            return Load(data, fileName, graphics: null);
        }

        (FontFile file, Image picture) = data.ReadChecked(() => ReadFiles(data, fileName));
        int reach = (int)MathF.Ceiling(file.LineHeight * (Text.WidestOutline + 0.02f)) + 1;
        (FontFile sharpFile, Image sharpPicture) = MakeSharp(file, picture, reach);
        SpriteSheet sheet = SpriteSheet.CreateSharp(graphics.CreateTexture(sharpPicture), pixelsPerUnit: 1f, reach);
        return Create(fileName, sharpFile, sharpPicture.Width, sharpPicture.Height, sheet);
    }

    /// <summary>Reads a TrueType font from the game's data, and paints its characters for one size.</summary>
    /// <remarks>
    /// Draw its texts with exactly this line height, at whole pixels, and they are as sharp as possible. It has the letters of all European
    /// languages, as far as the file has them, but no Chinese, Japanese or Korean ones. A character that it does not have is drawn as an
    /// empty box and is no mistake, because players can type anything.
    /// </remarks>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the font's file, such as "fonts/roboto-regular.ttf".</param>
    /// <param name="lineHeight">The height of a line in pixels, from 4 to 400. The letters are smaller.</param>
    /// <param name="graphics">The graphics card, or null for a font that can only measure, such as in a test.</param>
    /// <returns>The font.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the line height is outside its limits.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or damaged, or is another kind of font.
    /// </exception>
    public static Font LoadTrueType(GameData data, string fileName, int lineHeight, GraphicsDevice? graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfLessThan(lineHeight, 4);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lineHeight, 400);

        PaintedFont painted = data.ReadChecked(() => TrueTypePainter.PaintFile(data.ReadBytes(fileName), fileName, lineHeight));
        SpriteSheet? sheet = graphics is null ? null : new SpriteSheet(graphics.CreateTexture(painted.Picture), pixelsPerUnit: 1f);
        return new Font(fileName, lineHeight, painted.Characters, sheet, painted.Missing);
    }

    /// <summary>Frees the picture on the graphics card. The font can no longer draw after this, but still measure.</summary>
    /// <remarks>Only a program that changes the size of its fonts needs this. The engine frees all others when the game ends.</remarks>
    public void Dispose()
    {
        sheet?.Texture.Dispose();
    }

    /// <summary>Finds out how wide a part of a line is, without making a new text for it.</summary>
    /// <param name="content">The characters, without line breaks.</param>
    /// <param name="lineHeight">The line height that the text is drawn with.</param>
    /// <returns>The width.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the font does not have one of the characters.
    /// </exception>
    public float MeasureWidth(ReadOnlySpan<char> content, float lineHeight)
    {
        float width = 0f;

        foreach (Rune character in content.EnumerateRunes())
        {
            width += GetCharacter(character).Advance;
        }

        return width * lineHeight / LineHeight;
    }

    /// <summary>Finds out whether the font has all the characters of a text.</summary>
    /// <param name="content">The text.</param>
    /// <returns>True when each one has a picture of its own. A TrueType font can draw all others too, as empty boxes.</returns>
    public bool CanDraw(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        foreach (Rune character in content.EnumerateRunes())
        {
            if (character.Value != '\n' && !characters.ContainsKey(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads the two files of a font, and finds mistakes before anything is on the graphics card.</summary>
    private static (FontFile File, Image Picture) ReadFiles(GameData data, string name)
    {
        FontFile file = data.Read(name, FontFile.Format);
        Image picture = Image.FromPng(data.ReadBytes(file.Picture), file.Picture);
        Create(name, file, picture.Width, picture.Height, sheet: null);
        return (file, picture);
    }

    /// <summary>Moves all characters to a new picture that knows the distance from the edge at every pixel.</summary>
    private static (FontFile File, Image Picture) MakeSharp(FontFile file, Image picture, int reach)
    {
        long area = file.Characters.Values.Sum(character => (character.Width + (2L * reach)) * (character.Height + (2L * reach)));
        int widest = file.Characters.Values.Max(character => character.Width) + (2 * reach);
        SharpPicture sharp = new(SharpPicture.ChooseWidth(area, widest), reach);
        Dictionary<string, FontCharacter> characters = [];

        // Characters of the same height next to each other leave the least room empty.
        foreach ((string text, FontCharacter character) in file.Characters.OrderByDescending(entry => entry.Value.Height))
        {
            characters.Add(text, character.HasPicture ? Move(character, picture, sharp, reach) : character);
        }

        return (file with { Characters = characters }, sharp.CreateImage());
    }

    private static FontCharacter Move(FontCharacter character, Image picture, SharpPicture sharp, int reach)
    {
        PixelRegion region = sharp.Add(picture.CopyAlpha(character.Region), character.Width, character.Height);
        return character with
        {
            X = region.X,
            Y = region.Y,
            Width = region.Width,
            Height = region.Height,
            Left = character.Left - reach,
            Top = character.Top - reach,
        };
    }

    /// <summary>Makes a font from the contents of its files.</summary>
    internal static Font Create(string name, FontFile file, int pictureWidth, int pictureHeight, SpriteSheet? sheet)
    {
        Dictionary<Rune, FontCharacter> characters = [];

        foreach ((string text, FontCharacter character) in file.Characters)
        {
            if (!Rune.TryGetRuneAt(text + " ", 0, out Rune rune) || rune.Utf16SequenceLength != text.Length)
            {
                throw CreateMistake(name, $"\"{text}\" is not a single character. Give each character its own entry.");
            }

            if (character.HasPicture && !character.Region.IsInside(pictureWidth, pictureHeight))
            {
                throw CreateMistake(
                    name,
                    $"The character \"{text}\" is not inside the picture '{file.Picture}', which is {pictureWidth} by "
                        + $"{pictureHeight} pixels. Correct its x, y, width or height.");
            }

            characters.Add(rune, character);
        }

        return new Font(name, file.LineHeight, characters, sheet);
    }

    internal FontCharacter GetCharacter(Rune character)
    {
        return characters.TryGetValue(character, out FontCharacter? found) ? found : missing ?? throw new ShvlchckException(
            GraphicsErrorCodes.MissingCharacter,
            $"The font '{name}' has no character '{character}' (U+{character.Value:X4}). Add it to the font, or use other words. "
                + "For words that the player can choose, ask Font.CanDraw first.");
    }

    private static ShvlchckException CreateMistake(string name, string problem)
    {
        return new ShvlchckException(GraphicsErrorCodes.WrongFont, $"The font '{name}' cannot be used. {problem}");
    }
}
