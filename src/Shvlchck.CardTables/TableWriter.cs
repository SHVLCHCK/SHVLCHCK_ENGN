// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardFaces;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>Writes texts and lays stones flat on the table, so that they belong to it as the cards do.</summary>
/// <remarks>All places are on a lying table. The picture shows it upright, because effects are made for that. Use <see cref="Camera"/> to draw it.</remarks>
public sealed class TableWriter
{
    /// <summary>Texts that somebody types are always new ones, so the old ones are forgotten at some time.</summary>
    private const int MostFitted = 2000;

    private const float NextTry = 0.95f;
    private const float LeastShare = 0.3f;

    /// <summary>The table is large, so its light comes from above its middle and not from the mouse. Otherwise all of it would flicker.</summary>
    private static readonly Vector3 LightOfStones = new(-3f, 9f, -5f);

    /// <summary>The place of a text does not count, because a text that is scrolled is at another one in every picture.</summary>
    private readonly Dictionary<(string, float, float, float), (string Lines, float LineHeight, int Count)> fitted = [];
    private readonly CardTableFile file;
    private readonly CardPainter faces;

    /// <summary>Initializes a new instance of the <see cref="TableWriter"/> class.</summary>
    /// <param name="file">The table with its looks and colors.</param>
    /// <param name="faces">The faces of the cards, whose letters and signs it uses. They stand upright from now on, as the table does.</param>
    public TableWriter(CardTableFile file, CardPainter faces)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(faces);
        this.file = file;
        this.faces = faces;
        faces.IsTableUpright = true;
        Camera = file.CreateDrawnCamera();
    }

    /// <summary>Gets the camera for drawing. It sees the same as <see cref="CardTableFile.CreateCamera"/>, but the picture stands upright.</summary>
    public Camera Camera { get; }

    /// <summary>Gives the place of a light above something on the table, such as the mouse.</summary>
    /// <param name="place">The place on the lying table, or null for no light of its own.</param>
    /// <returns>The place of the light, or null.</returns>
    public Vector3? FindLight(Vector3? place)
    {
        return place is Vector3 below ? below + new Vector3(0f, file.LightHeight, 0f) : null;
    }

    /// <summary>Begins a picture: it uses <see cref="Camera"/>, and draws the table with its stones in layer 0.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="seconds">The time for what moves in the stones.</param>
    /// <param name="isEmpty">Whether only the table itself is drawn, such as below a page with something else than a match.</param>
    public void Begin(Frame frame, float seconds, bool isEmpty = false)
    {
        ArgumentNullException.ThrowIfNull(frame);
        frame.UseCamera(Camera);

        for (int index = 0; index < (isEmpty ? 1 : file.Stones.Count); index++)
        {
            TableStone stone = file.Stones[index];
            DrawStone(frame, stone.Place, stone.Look, stone.Color, layer: 0, stone.SecondColor, stone.GlowColor, LightOfStones, seconds);
        }
    }

    /// <summary>Draws a stone, a gem or a light.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="place">Where it is and how large.</param>
    /// <param name="look">The name of its look in the file of the table.</param>
    /// <param name="color">The name of its color there.</param>
    /// <param name="layer">The layer.</param>
    /// <param name="secondColor">The name of the color in its pattern, or null for black.</param>
    /// <param name="glowColor">The name of the color in which its pattern glows, or null for white.</param>
    /// <param name="light">Where the light is, or null for its usual place.</param>
    /// <param name="seconds">The time for what moves in it.</param>
    /// <param name="sign">The name of the sign on it, or null.</param>
    /// <param name="turn">How far it is turned to the left, in radians.</param>
    /// <param name="strength">How much of it one sees, from 0 to 1.</param>
    /// <param name="halo">How strong the light around it is.</param>
    /// <exception cref="ShvlchckException">Thrown when the file of the table has no such look or color.</exception>
    public void DrawStone(
        Frame frame, TableArea place, string look, string color, int layer, string? secondColor = null, string? glowColor = null, Vector3? light = null,
        float seconds = 0f, string? sign = null, float turn = 0f, float strength = 1f, float halo = 0f)
    {
        frame.Draw(new Relief(Find(file.Looks, "look", look), new Vector2(place.Width, place.Height))
        {
            Position = Pose.StandUp(place.Middle),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, turn),
            Color = Find(file.Colors, "color", color),
            SecondColor = secondColor is null ? Color.Black : Find(file.Colors, "color", secondColor),
            GlowColor = glowColor is null ? Color.White : Find(file.Colors, "color", glowColor),
            LightPlace = light is Vector3 lamp ? Pose.StandUp(lamp) : null,
            Signs = sign is null ? null : faces.Signs,
            Sign = sign,
            Seconds = seconds,
            Strength = strength,
            Halo = halo,
            Layer = layer,
        });
    }

    /// <summary>Writes a text into an area. It gets new lines and smaller letters until it fits.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="text">The text. An empty one draws nothing.</param>
    /// <param name="area">Where it has to fit.</param>
    /// <param name="lineHeight">The height of its lines when there is room.</param>
    /// <param name="color">The name of its color in the file of the table.</param>
    /// <param name="layer">The layer.</param>
    /// <param name="alignment">Where its lines begin.</param>
    /// <param name="strength">How much of it one sees, from 0 to 1.</param>
    /// <exception cref="ShvlchckException">Thrown when the file of the table has no such color.</exception>
    public void Write(
        Frame frame, string text, TableArea area, float lineHeight, string color, int layer, TextAlignment alignment = TextAlignment.Center, float strength = 1f)
    {
        if (text.Length == 0)
        {
            return;
        }

        (string lines, float size, int count) = Fit(text, area, lineHeight);
        float aside = alignment switch
        {
            TextAlignment.Left => -0.5f,
            TextAlignment.Right => 0.5f,
            _ => 0f,
        };
        Color outline = Find(file.Colors, "color", "outline");
        Color letters = Find(file.Colors, "color", color);
        frame.Draw(new Text(faces.Font, lines)
        {
            Position = Pose.StandUp(new Vector3(area.X + (aside * area.Width), 0f, area.Z - (count * size / 2f))),
            Turn = Quaternion.Identity,
            LineHeight = size,
            Alignment = alignment,
            Color = letters with { Alpha = letters.Alpha * strength },
            Outline = outline with { Alpha = outline.Alpha * strength },
            OutlineWidth = 0.08f,
            Layer = layer,
        });
    }

    private static TValue Find<TValue>(IReadOnlyDictionary<string, TValue> values, string what, string name)
    {
        return values.TryGetValue(name, out TValue? found)
            ? found
            : throw new ShvlchckException(
                CardTableErrorCodes.WrongTable, $"The file of the table has no {what} '{name}'. It has these: {string.Join(", ", values.Keys)}.");
    }

    private (string Lines, float LineHeight, int Count) Fit(string text, TableArea area, float lineHeight)
    {
        (string, float, float, float) key = (text, area.Width, area.Height, lineHeight);

        if (fitted.TryGetValue(key, out (string, float, int) known))
        {
            return known;
        }

        float size = lineHeight;

        while (true)
        {
            IReadOnlyList<string> lines = new Text(faces.Font, text) { LineHeight = size, WrapWidth = area.Width }.SplitIntoLines();

            if (lines.Count * size <= area.Height || size < lineHeight * LeastShare)
            {
                (string, float, int) found = (string.Join('\n', lines), size, lines.Count);
                if (fitted.Count >= MostFitted)
                {
                    fitted.Clear();
                }

                fitted.Add(key, found);
                return found;
            }

            size *= NextTry;
        }
    }
}
