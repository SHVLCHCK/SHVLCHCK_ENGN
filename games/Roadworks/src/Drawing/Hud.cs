// 261226_code
// 261226_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Drawing;

/// <summary>Draws the text on the screen: the speed and the gear at the bottom right, and the keys at the top left.</summary>
internal sealed class Hud(HudFile file, Font font)
{
    /// <summary>How far the shadow is from its text, as a part of the height of a line.</summary>
    private const float ShadowShare = 0.07f;

    /// <summary>The words for the speed. Backward counts like forward.</summary>
    public static string GetSpeedText(HudFile file, float forwardSpeed)
    {
        string number = MathF.Round(MathF.Abs(forwardSpeed) * file.SpeedPerMeter).ToString("0", CultureInfo.InvariantCulture);
        return file.SpeedText.Replace("{speed}", number, StringComparison.Ordinal);
    }

    public static string GetGearText(HudFile file, int gear)
    {
        return gear == 0
            ? file.ReverseText
            : file.GearText.Replace("{gear}", gear.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    /// <param name="frame">The picture.</param>
    /// <param name="forwardSpeed">How fast the car drives.</param>
    /// <param name="gear">The gear, or 0 for backward.</param>
    /// <param name="showsHints">Whether the keys are shown.</param>
    public void Draw(Frame frame, float forwardSpeed, int gear, bool showsHints)
    {
        (float width, float height) = (frame.ScreenSize.Width, frame.ScreenSize.Height);
        float lineHeight = height * file.LineHeight;
        float speedLineHeight = height * file.SpeedLineHeight;
        float right = width - lineHeight;
        float speedTop = height - speedLineHeight - lineHeight;
        DrawText(frame, GetSpeedText(file, forwardSpeed), new Vector2(right, speedTop), speedLineHeight, TextAlignment.Right, file.TextColor);
        DrawText(frame, GetGearText(file, gear), new Vector2(right, speedTop - lineHeight), lineHeight, TextAlignment.Right, file.TextColor);

        for (int index = 0; showsHints && index < file.Hints.Count; index++)
        {
            DrawText(frame, file.Hints[index], new Vector2(lineHeight, lineHeight * (index + 1)), lineHeight, TextAlignment.Left, file.TextColor);
        }
    }

    /// <summary>Draws a message at the bottom left, such as that the data files were read again.</summary>
    public void DrawNotice(Frame frame, string text, bool isMistake)
    {
        float lineHeight = frame.ScreenSize.Height * file.LineHeight;
        Color color = isMistake ? file.MistakeColor : file.TextColor;
        float wrapWidth = frame.ScreenSize.Width * 0.6f;
        int lines = new Text(font, text) { LineHeight = lineHeight, WrapWidth = wrapWidth }.SplitIntoLines().Count;
        Vector2 place = new(lineHeight, frame.ScreenSize.Height - (lineHeight * (lines + 1)));
        DrawText(frame, text, place, lineHeight, TextAlignment.Left, color, wrapWidth);
    }

    private void DrawText(
        Frame frame, string content, Vector2 place, float lineHeight, TextAlignment alignment, Color color, float? wrapWidth = null)
    {
        Text text = new(font, content)
        {
            LineHeight = lineHeight,
            Alignment = alignment,
            WrapWidth = wrapWidth,
            Position = new Vector3(place + new Vector2(lineHeight * ShadowShare), 0f),
            Color = file.ShadowColor,
        };
        frame.DrawOnScreen(text);
        frame.DrawOnScreen(text with { Position = new Vector3(place, 0f), Color = color });
    }
}
