// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Writes texts at the top or the bottom of the screen, with the keys in them that the player has now. Dispose it to free its font.</summary>
public sealed class ScreenText : IDisposable
{
    /// <summary>The layer on the screen for texts and other signs. The menus are on layer 0 and above.</summary>
    public const int TextLayer = -1;

    private const int PanelLayer = -2;

    private readonly ScreenTextFile look;
    private readonly ChosenControls controls;
    private readonly ControlsScreen keys;
    private readonly SettingsKeeper settings;
    private readonly Font font;
    private readonly SpriteSheet square;

    private ScreenText(ScreenTextFile look, Font font, ChosenControls controls, ControlsScreen keys, SettingsKeeper settings, GraphicsDevice graphics)
    {
        this.look = look;
        this.font = font;
        this.controls = controls;
        this.keys = keys;
        this.settings = settings;
        square = new SpriteSheet(graphics.White, pixelsPerUnit: 1f);
    }

    /// <summary>Loads the look and the font.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the look, such as <c>screen-text.json</c>.</param>
    /// <param name="controls">The keys and buttons that the player has chosen.</param>
    /// <param name="keys">The page with the actions, which knows all their names.</param>
    /// <param name="settings">The player's settings, for the size of the texts.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <returns>What writes the texts.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file or the font is missing or has a mistake.</exception>
    public static ScreenText Load(
        GameData data, string fileName, ChosenControls controls, ControlsScreen keys, SettingsKeeper settings, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(controls);
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(graphics);

        ScreenTextFile look = data.Read(fileName, ScreenTextFile.Format);
        return new ScreenText(look, Font.Load(data, look.Font, graphics), controls, keys, settings, graphics);
    }

    /// <summary>
    /// Replaces the name of each action in braces, such as <c>{swing}</c>, by the key or button that does it now. It is only for drawing,
    /// because a recording does not know which device was used.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with the names of the keys.</returns>
    public string NameControls(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        foreach (ChangeableAction action in keys.Actions)
        {
            text = text.Replace("{" + action.Action + "}", controls.GetName(action.Action, font.CanDraw), StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>Writes a text with a panel behind it.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The text.</param>
    /// <param name="isAtTop">Whether it is at the top of the screen, or at the bottom.</param>
    public void Draw(Frame frame, string content, bool isAtTop)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(content);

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

    /// <summary>Frees the font.</summary>
    public void Dispose()
    {
        font.Dispose();
    }
}
