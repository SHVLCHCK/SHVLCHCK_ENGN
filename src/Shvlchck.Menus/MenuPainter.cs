// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws menus on top of everything else. What is drawn later covers what was drawn before.</summary>
/// <remarks>It stays ready until the game ends. Dispose it only when the game makes another one, such as after reading its data again.</remarks>
public sealed class MenuPainter : IDisposable
{
    /// <summary>How wide the bar is that shows how far a list is scrolled, as a part of the space between texts.</summary>
    private const float ScrollBarShare = 0.25f;

    private readonly MenuStyle style;
    private readonly PlainTexts plainTexts;
    private readonly PlainBoxes boxes;
    private readonly ControlsMenuPainter controlsPainter;
    private readonly SettingsMenuPainter settingsPainter;
    private readonly ManualMenuPainter manualPainter;
    private readonly ResultsMenuPainter resultsPainter;
    private readonly QuestsMenuPainter questsPainter;
    private readonly Font font;

    /// <summary>Prepares for drawing. Call this while the game loads.</summary>
    /// <param name="style">The sizes and colors.</param>
    /// <param name="font">The font, which <see cref="Font.Load"/> reads with the name in <see cref="MenuStyle.Font"/>.</param>
    /// <param name="graphics">The graphics card.</param>
    public MenuPainter(MenuStyle style, Font font, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(graphics);
        this.style = style;
        this.font = font;
        plainTexts = new PlainTexts(font);
        boxes = new PlainBoxes(graphics);
        controlsPainter = new ControlsMenuPainter(this, font);
        settingsPainter = new SettingsMenuPainter(this, font);
        resultsPainter = new ResultsMenuPainter(this);
        questsPainter = new QuestsMenuPainter(this);
        manualPainter = new ManualMenuPainter(this, boxes);
    }

    /// <summary>Frees what it needs on the graphics card. The font stays.</summary>
    public void Dispose()
    {
        boxes.Dispose();
    }

    /// <summary>Covers the game with the shade, and draws a menu on it. The sizes of its texts are those of the style that the menu has.</summary>
    /// <typeparam name="TAction">The game's enum with everything that a line can do.</typeparam>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The menu.</param>
    /// <param name="note">
    /// The text below the heading, when the game puts something into it, such as a score. Without it, the one of the screen.
    /// </param>
    public void Draw<TAction>(Frame frame, Menu<TAction> menu, string? note = null)
        where TAction : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        MenuScreen<TAction> screen = menu.Screen;
        MenuStyle look = menu.Style;
        DrawShade(frame);
        Write(frame, screen.Heading, look.Heading, look.DesignWidth / 2f, screen.HeadingTop);

        if ((note ?? screen.Note) is string shownNote)
        {
            Write(frame, shownNote, look.Note, look.DesignWidth / 2f, screen.NoteTop);
        }

        for (int index = 0; index < screen.Items.Count; index++)
        {
            DrawItem(frame, menu, index);
        }
    }

    /// <summary>Covers the game with the shade, and draws the page for keys and buttons on it.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The page. A text that is too long for its place is written smaller.</param>
    public void Draw(Frame frame, ControlsMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        DrawShade(frame);
        controlsPainter.Draw(frame, menu);
    }

    /// <summary>Covers the game with the shade, and draws the page for settings on it, or the one for keys that is open inside it.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The page. A text that is too long for its place is written smaller.</param>
    public void Draw(Frame frame, SettingsMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);

        if (menu.KeysPage is ControlsMenu keysPage)
        {
            Draw(frame, keysPage);
            return;
        }

        DrawShade(frame);
        settingsPainter.Draw(frame, menu);
    }

    /// <summary>Covers the game with the shade, and draws the page with the manual on it.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The page.</param>
    public void Draw(Frame frame, ManualMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        DrawShade(frame);
        manualPainter.Draw(frame, menu);
    }

    /// <summary>Draws the page with results and darkens what is behind it.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="menu">The page.</param>
    public void Draw(Frame frame, ResultsMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        DrawShade(frame);
        resultsPainter.Draw(frame, menu);
    }

    /// <summary>Darkens the frame and draws the page with what is open and what is done.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The page.</param>
    public void Draw(Frame frame, QuestsMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        DrawShade(frame);
        questsPainter.Draw(frame, menu);
    }

    /// <summary>Tells the player that something could not be read or saved. Draws nothing when all is well.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="problem">What went wrong, from <see cref="SafePlayerFiles.Problem"/>.</param>
    /// <param name="texts">What to say, and where.</param>
    public void DrawProblem(Frame frame, PlayerFileProblem problem, PlayerFileTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);

        if (problem != PlayerFileProblem.None)
        {
            string text = problem == PlayerFileProblem.Unreadable ? texts.Unreadable : texts.NotSaved;
            Write(frame, text, texts.Style, style.DesignWidth / 2f, texts.Top);
        }
    }

    /// <summary>Writes a text of your own on a menu, such as a list of high scores.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="content">The text.</param>
    /// <param name="textStyle">Its size and color.</param>
    /// <param name="x">Where it is from the left, in the unit of <see cref="MenuStyle.DesignWidth"/>.</param>
    /// <param name="top">Where its top is, in the same unit.</param>
    /// <param name="alignment">Whether <paramref name="x"/> is its middle, its left end or its right end.</param>
    public void Write(
        Frame frame, string content, TextStyle textStyle, float x, float top, TextAlignment alignment = TextAlignment.Center)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(textStyle);
        DesignFit fit = DesignFit.Create(style.DesignWidth, style.DesignHeight, frame.ScreenSize);

        plainTexts.Draw(frame, fit, content, textStyle, textStyle.Color, new Vector2(x, top), alignment);
    }

    private void DrawShade(Frame frame)
    {
        Vector2 wholeScreen = new(frame.ScreenSize.Width, frame.ScreenSize.Height);
        boxes.DrawPixels(frame, wholeScreen / 2f, wholeScreen, style.Shade);
    }

    private void DrawItem<TAction>(Frame frame, Menu<TAction> menu, int index)
        where TAction : struct, Enum
    {
        MenuItem<TAction> item = menu.Screen.Items[index];
        MenuBox row = menu.GetRow(index);
        MenuStyle look = menu.Style;
        bool isSelected = index == menu.SelectedIndex;
        TextStyle textStyle = isSelected ? look.Item with { Color = look.SelectedColor } : look.Item;

        if (isSelected)
        {
            DrawBox(frame, row, look.SelectedRowColor);
        }

        float top = row.Center.Y - (look.Item.LineHeight / 2f);

        if (GetValue(item, look, menu.Settings?.Current) is not string value)
        {
            Write(frame, item.Text, textStyle, row.Center.X, top);
            return;
        }

        Write(frame, item.Text, textStyle, row.Left + look.RowMargin, top, TextAlignment.Left);
        Write(frame, value, textStyle, row.Right - look.RowMargin, top, TextAlignment.Right);

        if (menu.Settings is SettingsKeeper settings && Menu<TAction>.HasSlider(item.Setting))
        {
            DrawSlider(frame, look.Slider, menu.GetSlider(index), GetSliderValue(item.Setting, settings.Current) / 100f);
        }
    }

    /// <summary>Gives the text at the right end of a line, or null when the line has only one text.</summary>
    private static string? GetValue<TAction>(MenuItem<TAction> item, MenuStyle look, PlayerSettings? settings)
        where TAction : struct, Enum
    {
        if (settings is null || item.Setting is null)
        {
            return item.Value;
        }

        return item.Setting == MenuSetting.FullScreen
            ? settings.IsFullScreen ? look.On : look.Off
            : GetSliderValue(item.Setting, settings).ToString();
    }

    private static int GetSliderValue(MenuSetting? setting, PlayerSettings settings)
    {
        return setting switch
        {
            MenuSetting.MusicVolume => settings.MusicVolume,
            MenuSetting.VoicesVolume => settings.ShownVoicesVolume,
            MenuSetting.VibrationStrength => settings.ShownVibrationStrength,
            _ => settings.EffectsVolume,
        };
    }

    /// <summary>Writes a text into the middle of a box from top to bottom, and smaller when it is too long.</summary>
    internal void WriteInto(Frame frame, string content, TextStyle look, MenuBox box, float margin, TextAlignment alignment)
    {
        float space = MathF.Max(1f, box.Width - (1.5f * margin));
        float width = font.MeasureWidth(content, look.LineHeight);
        float lineHeight = width > space ? look.LineHeight * space / width : look.LineHeight;
        float x = alignment switch
        {
            TextAlignment.Left => box.Left + margin,
            TextAlignment.Right => box.Right - margin,
            _ => box.Center.X,
        };
        Write(frame, content, look with { LineHeight = lineHeight }, x, box.Center.Y - (lineHeight / 2f), alignment);
    }

    /// <summary>Draws a bar that shows a number, as full as the number says.</summary>
    internal void DrawSlider(Frame frame, SliderStyle look, MenuBox slider, float fullPart)
    {
        DrawBox(frame, slider, look.EmptyColor);
        DrawBox(frame, slider with { Width = slider.Width * fullPart }, look.FullColor);
    }

    /// <summary>Shows beside a list how far it is scrolled. A list that shows completely has no bar.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="look">The sizes and colors.</param>
    /// <param name="lines">Which lines show.</param>
    /// <param name="firstRow">Where the first of them is.</param>
    internal void DrawScrollBar(Frame frame, MenuStyle look, ScrollingList lines, MenuBox firstRow)
    {
        if (!lines.HasMoreAbove && !lines.HasMoreBelow)
        {
            return;
        }

        float height = lines.ShownCount * firstRow.Height;
        float width = look.RowMargin * ScrollBarShare;
        MenuBox bar = new(firstRow.Right + width, firstRow.Top, width, height);
        DrawBox(frame, bar, look.Slider.EmptyColor);
        DrawBox(
            frame,
            bar with { Top = bar.Top + (height * lines.FirstVisible / lines.Count), Height = height * lines.ShownCount / lines.Count },
            look.Slider.FullColor);
    }

    internal void DrawBox(Frame frame, MenuBox box, Color color)
    {
        boxes.Draw(frame, DesignFit.Create(style.DesignWidth, style.DesignHeight, frame.ScreenSize), box, color);
    }
}
