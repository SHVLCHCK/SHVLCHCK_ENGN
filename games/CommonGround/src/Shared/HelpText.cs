// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>The contents of <c>help-text.json</c>: how the texts look that a corner writes on the screen.</summary>
internal sealed record HelpTextFile
{
    public const string FileName = "help-text.json";

    public static DataFormat<HelpTextFile> Format { get; } = new(
        "help-text", version: 1, "How the texts look that a corner writes on the screen.", FrameJson.Default.HelpTextFile);

    [DataValue("The font.", FileExtension = ".json")]
    public required string Font { get; init; }

    [DataValue("The height of a line, as a share of the height of the window.", Minimum = 0.01, Maximum = 0.2)]
    public required float LineShare { get; init; }

    [DataValue("The space around a text, as a share of the height of the window.", Minimum = 0, Maximum = 0.2)]
    public required float MarginShare { get; init; }

    [DataValue("The color of the text.")]
    public required Color Color { get; init; }

    [DataValue("The color behind it.")]
    public required Color Panel { get; init; }
}

/// <summary>Writes texts at the top or the bottom of the screen, with the keys in them that the player has now.</summary>
internal sealed class HelpText
{
    /// <summary>The layer on the screen for texts and other signs. The menus are on layer 0 and above.</summary>
    public const int TextLayer = -1;

    private const int PanelLayer = -2;

    private readonly HelpTextFile look;
    private readonly ChosenControls controls;
    private readonly ControlsScreen keys;
    private readonly SettingsKeeper settings;
    private readonly Font font;
    private readonly SpriteSheet square;

    public HelpText(GameData data, ChosenControls controls, ControlsScreen keys, SettingsKeeper settings, GraphicsDevice graphics)
    {
        look = data.Read(HelpTextFile.FileName, HelpTextFile.Format);
        this.controls = controls;
        this.keys = keys;
        this.settings = settings;
        font = Font.Load(data, look.Font, graphics);
        Image white = new(1, 1);
        white.SetPixel(0, 0, Color.White);
        square = new SpriteSheet(graphics.CreateTexture(white), pixelsPerUnit: 1f);
    }

    /// <summary>
    /// Replaces the name of each action in braces, such as <c>{swing}</c>, by the key or button that does it now. It is only for drawing,
    /// because a recording does not know which device was used.
    /// </summary>
    public string NameControls(string text)
    {
        foreach (ChangeableAction action in keys.Actions)
        {
            text = text.Replace("{" + action.Action + "}", controls.GetName(action.Action, font.CanDraw), StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>Finds what helps against the first enemy who is after the player and has a hint, or gives null.</summary>
    /// <param name="hints">The hints, by the names of the enemies.</param>
    /// <param name="enemies">The enemies.</param>
    public static string? FindHint(IReadOnlyDictionary<string, string> hints, ReadOnlySpan<Enemy> enemies)
    {
        foreach (Enemy enemy in enemies)
        {
            if (enemy.Activity == EnemyActivity.Following && hints.TryGetValue(enemy.Name, out string? hint))
            {
                return hint;
            }
        }

        return null;
    }

    /// <param name="frame">The frame.</param>
    /// <param name="content">The text.</param>
    /// <param name="isAtTop">Whether it is at the top of the screen, or at the bottom.</param>
    public void Draw(Frame frame, string content, bool isAtTop)
    {
        ScreenSize screen = frame.ScreenSize;
        float margin = look.MarginShare * screen.Height;
        Text text = new(font, content)
        {
            LineHeight = look.LineShare * screen.Height * settings.Current.TextScale,
            WrapWidth = screen.Width - (4f * margin),
            Alignment = TextAlignment.Center,
            Color = look.Color,
            Layer = TextLayer,
        };
        Vector2 size = text.Measure();
        Vector3 top = new(screen.Width / 2f, isAtTop ? 2f * margin : screen.Height - size.Y - (2f * margin), 0f);

        frame.DrawOnScreen(new Sprite(square)
        {
            Position = top + new Vector3(0f, size.Y / 2f, 0f),
            Size = size + new Vector2(2f * margin),
            Tint = look.Panel,
            Layer = PanelLayer,
        });
        frame.DrawOnScreen(text with { Position = top });
    }
}
