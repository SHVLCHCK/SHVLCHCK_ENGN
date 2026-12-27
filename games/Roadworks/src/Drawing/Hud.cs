// 261226_code
// 261226_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Drawing;

/// <summary>
/// Draws the text on the screen: the speed and the gear at the bottom right, the laps at the top right, the keys at the top left and
/// messages in the middle.
/// </summary>
internal sealed class Hud(HudFile file, Font font)
{
    /// <summary>How far the shadow is from its text, as a part of the height of a line.</summary>
    private const float ShadowShare = 0.07f;

    /// <summary>How far down the messages are, as a part of the height of the window.</summary>
    private const float MessageShare = 0.24f;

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

    /// <summary>Puts a time into one of the texts of the file.</summary>
    public static string PutTimeInto(string text, double seconds)
    {
        return text.Replace("{time}", ClockText.Format(seconds), StringComparison.Ordinal);
    }

    /// <summary>The message about the laps that matters most now, or null when there is none.</summary>
    /// <param name="file">The texts.</param>
    /// <param name="laps">The laps.</param>
    /// <param name="lapDone">The message about the last lap, as long as it is shown.</param>
    public static (string Text, bool IsWarning)? GetMessage(HudFile file, LapRun laps, string? lapDone)
    {
        if (laps.HasMissedGate)
        {
            return (file.MissedCheckpointText, true);
        }

        if (laps.IsWrongWay)
        {
            return (file.WrongWayText, true);
        }

        return lapDone is null ? null : (lapDone, false);
    }

    /// <summary>Draws the lap and its clock at the top right, and a message in the middle.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="laps">The laps.</param>
    /// <param name="bestSeconds">The best lap on this track, or null when there is none.</param>
    /// <param name="lapDone">The message about the last lap, as long as it is shown.</param>
    public void DrawLaps(Frame frame, LapRun laps, double? bestSeconds, string? lapDone)
    {
        (float width, float height) = (frame.ScreenSize.Width, frame.ScreenSize.Height);
        float lineHeight = height * file.LineHeight;
        float clockLineHeight = height * file.ClockLineHeight;
        Vector2 place = new(width - lineHeight, lineHeight);
        string lap = laps.LapNumber.ToString(CultureInfo.InvariantCulture);
        string lapText = laps.LapNumber == 0 ? file.BeforeLapText : file.LapText.Replace("{lap}", lap, StringComparison.Ordinal);
        DrawText(frame, lapText, place, lineHeight, TextAlignment.Right, file.TextColor);
        place.Y += lineHeight;
        DrawText(frame, ClockText.Format(laps.LapSeconds), place, clockLineHeight, TextAlignment.Right, file.TextColor);
        place.Y += clockLineHeight;

        foreach ((string text, double? seconds) in new[] { (file.LastLapText, laps.LastLapSeconds), (file.BestLapText, bestSeconds) })
        {
            if (seconds is double time)
            {
                DrawText(frame, PutTimeInto(text, time), place, lineHeight, TextAlignment.Right, file.TextColor);
                place.Y += lineHeight;
            }
        }

        if (GetMessage(file, laps, lapDone) is (string message, bool isWarning))
        {
            Vector2 middle = new(width / 2f, height * MessageShare);
            Color color = isWarning ? file.WarningColor : file.TextColor;
            DrawText(frame, message, middle, height * file.MessageLineHeight, TextAlignment.Center, color);
        }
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
