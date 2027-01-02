// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Writes a few large words on the screen, such as the name of a game, as if their letters were made of metal or stone.</summary>
/// <remarks>
/// <code>
/// letters = RaisedLetters.Load(start.Data, "letters.json", start.Graphics);                           // In Load.
/// letters.DrawOnScreen(frame, "My game", look.Name, place, height: 90f);                              // In Draw.
/// </code>
/// Each letter is drawn by itself, so use a <see cref="Font"/> for longer texts.
/// </remarks>
public sealed class RaisedLetters : IDisposable
{
    private const float SquareSize = 100f;
    private const float UsualGap = 8f;

    /// <summary>Letters are drawn much larger than signs.</summary>
    private const int PixelsPerLetter = 256;

    private readonly SignSheet signs;
    private readonly Dictionary<char, (string Name, float Width)> letters;
    private readonly float wordGap;

    private RaisedLetters(SignSheet signs, Dictionary<char, (string Name, float Width)> letters, float wordGap)
    {
        this.signs = signs;
        this.letters = letters;
        this.wordGap = wordGap;
    }

    /// <summary>Reads the letters and paints them.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as "letters.json".</param>
    /// <param name="graphics">The graphics card, or null for letters that can only be measured, such as in a test.</param>
    /// <returns>The letters. Free them with <see cref="Dispose"/> when nothing draws them anymore.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public static RaisedLetters Load(GameData data, string fileName, GraphicsDevice? graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            RaisedLettersFile file = data.Read(fileName, RaisedLettersFile.Format);

            if (file.Letters.Keys.FirstOrDefault(name => name.Length != 1) is string wrong)
            {
                throw new ShvlchckException(GraphicsErrorCodes.WrongSign, $"{fileName}: '{wrong}' is not one letter. Name each letter by itself, such as A.");
            }

            SignSheet signs = SignSheet.Create(
                fileName,
                file.Letters.ToDictionary(
                    letter => letter.Key,
                    letter => new SignOutline { Shapes = letter.Value.Shapes, Holes = letter.Value.Holes, Inlays = letter.Value.Inlays }),
                graphics,
                PixelsPerLetter);
            return new RaisedLetters(signs, file.Letters.ToDictionary(letter => letter.Key[0], letter => (letter.Key, letter.Value.Width)), file.WordGap);
        });
    }

    /// <summary>Says whether there is a letter for everything in a text. Spaces need none.</summary>
    /// <param name="text">The text.</param>
    public bool CanWrite(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        foreach (char letter in text)
        {
            if (letter != ' ' && !letters.ContainsKey(letter) && !letters.ContainsKey(char.ToUpperInvariant(letter)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Measures how wide a text is.</summary>
    /// <param name="text">The text.</param>
    /// <param name="look">How the words look.</param>
    /// <param name="height">The height of a capital letter.</param>
    /// <returns>The width in the unit of the height.</returns>
    /// <exception cref="ShvlchckException">Thrown when there is no such letter.</exception>
    public float MeasureWidth(string text, RaisedWords look, float height)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(look);
        float width = 0f;

        foreach (char letter in text)
        {
            width += FindStep(letter, look);
        }

        return MathF.Max(width - (look.Gap ?? UsualGap), 0f) * height / SquareSize;
    }

    /// <summary>Writes a text on the screen in one line.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="text">The text.</param>
    /// <param name="look">How the words look.</param>
    /// <param name="place">Where the top of the capital letters is, in pixels from the upper left corner.</param>
    /// <param name="height">The height of a capital letter in pixels.</param>
    /// <param name="alignment">Whether the place is the middle of the text, its left end or its right end.</param>
    /// <param name="strength">How much one sees of it, from 0 to 1.</param>
    /// <param name="layer">The draw layer.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no such letter.</exception>
    public void DrawOnScreen(
        Frame frame, string text, RaisedWords look, Vector2 place, float height, TextAlignment alignment = TextAlignment.Center, float strength = 1f, int layer = 0)
    {
        ArgumentNullException.ThrowIfNull(frame);
        float width = MeasureWidth(text, look, height);
        float left = alignment switch
        {
            TextAlignment.Left => place.X,
            TextAlignment.Right => place.X - width,
            _ => place.X - (width / 2f),
        };

        // One part of all letters comes before the next one, so that the shadow of a letter does not fall on the one before.
        for (int index = 0; index < look.Parts.Count; index++)
        {
            DrawPart(frame, text, look, look.Parts[index], new Vector2(left, place.Y), height / SquareSize, strength, layer);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        signs.Dispose();
    }

    private void DrawPart(Frame frame, string text, RaisedWords look, RaisedPart part, Vector2 corner, float scale, float strength, int layer)
    {
        float x = 0f;

        foreach (char letter in text)
        {
            if (letter != ' ')
            {
                float share = FindShare(letter, look);
                Vector2 middle = new(x + (SquareSize * share / 2f), SquareSize * (1f - (share / 2f)) + (part.Down ?? 0f));
                frame.DrawOnScreen(part.CreateRelief(new Vector2(SquareSize * share), scale) with
                {
                    Position = new Vector3(corner + (middle * scale), 0f),
                    Signs = signs,
                    Sign = Find(letter).Name,
                    Strength = strength,
                    Layer = layer,
                });
            }

            x += FindStep(letter, look);
        }
    }

    /// <summary>Gives how far it is from the beginning of a letter to that of the next one, where a capital letter is 100 high.</summary>
    private float FindStep(char letter, RaisedWords look)
    {
        return (letter == ' ' ? wordGap : Find(letter).Width * FindShare(letter, look)) + (look.Gap ?? UsualGap);
    }

    private float FindShare(char letter, RaisedWords look)
    {
        return letters.ContainsKey(letter) ? 1f : look.SmallShare ?? 1f;
    }

    private (string Name, float Width) Find(char letter)
    {
        return letters.TryGetValue(letter, out (string Name, float Width) found) || letters.TryGetValue(char.ToUpperInvariant(letter), out found)
            ? found
            : throw new ShvlchckException(
                GraphicsErrorCodes.WrongSign, $"There is no raised letter for '{letter}'. Add it to the file, or ask CanWrite before, and use a font.");
    }
}
