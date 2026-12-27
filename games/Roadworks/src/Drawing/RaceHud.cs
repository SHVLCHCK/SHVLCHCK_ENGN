// 261227_code
// 261227_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Drawing;

/// <summary>Draws the countdown and the result list of a race.</summary>
/// <param name="file">The texts, sizes and colors.</param>
/// <param name="writer">Writes the text.</param>
/// <param name="white">A white picture, for the shade behind the result list.</param>
internal sealed class RaceHud(HudFile file, HudText writer, SpriteSheet white)
{
    /// <summary>How far down the countdown and the result list begin, as a part of the height of the window.</summary>
    private const float CountdownTop = 0.2f;
    private const float ResultTop = 0.2f;

    /// <summary>The space between the lines of the result list, compared with the height of its text.</summary>
    private const float RowSpacing = 1.4f;

    public static string GetPlaceText(HudFile file, Race race)
    {
        return Put(Put(file.Race.PlaceText, "{place}", race.GetPlaceOf(race.Player)), "{cars}", race.Racers.Count);
    }

    /// <summary>The words for the lap. Before the line, it is already the first one.</summary>
    public static string GetLapText(HudFile file, Race race)
    {
        int lap = Math.Clamp(race.Player.Laps.LapNumber, 1, race.LapCount);
        return Put(Put(file.Race.LapText, "{lap}", lap), "{laps}", race.LapCount);
    }

    /// <summary>The number before the start, the word at the start, or null later.</summary>
    public static string? GetCountdownText(HudFile file, Race race)
    {
        if (!race.HasStarted)
        {
            return MathF.Ceiling(race.SecondsUntilStart).ToString("0", CultureInfo.InvariantCulture);
        }

        return -race.SecondsUntilStart < file.Race.GoSeconds ? file.Race.GoText : null;
    }

    /// <summary>The lines of the result list, from the winner to the last.</summary>
    public static IEnumerable<ResultLine> GetResults(HudFile file, Race race)
    {
        return race.Order.Select((racer, index) => new ResultLine(
            Put(file.Race.ResultText, "{place}", index + 1).Replace("{name}", racer.Name, StringComparison.Ordinal),
            racer.FinishSeconds is double seconds ? ClockText.Format(seconds) : file.Race.StillDrivingText,
            racer.IsPlayer));
    }

    public static string GetResultHeading(HudFile file, Race race)
    {
        int place = race.GetPlaceOf(race.Player);
        return place == 1 ? file.Race.WonText : Put(file.Race.FinishedText, "{place}", place);
    }

    public void Draw(Frame frame, Race race)
    {
        (float width, float height) = (frame.ScreenSize.Width, frame.ScreenSize.Height);

        if (GetCountdownText(file, race) is string countdown)
        {
            Vector2 middle = new(width / 2f, height * CountdownTop);
            float lineHeight = height * file.Race.CountdownLineHeight;
            writer.Draw(frame, countdown, middle, lineHeight, TextAlignment.Center, file.Race.HighlightColor);
        }

        if (race.Player.HasFinished)
        {
            DrawResults(frame, race, new Vector2(width / 2f, height * ResultTop), height);
        }
    }

    private void DrawResults(Frame frame, Race race, Vector2 top, float height)
    {
        float headingHeight = height * file.MessageLineHeight;
        float lineHeight = height * file.LineHeight;
        float rowHeight = lineHeight * RowSpacing;
        float halfWidth = height * file.Race.ResultWidth / 2f;

        // One row of space is above the heading and one below the hint, and one between them and the list.
        float wholeHeight = headingHeight + (rowHeight * (race.Racers.Count + 4));
        frame.DrawOnScreen(new Sprite(white)
        {
            Position = new Vector3(top.X, top.Y + (wholeHeight / 2f), 0f),
            Size = new Vector2(halfWidth * 2f, wholeHeight),
            Tint = file.Race.ResultShade,
        });

        Vector2 place = top + new Vector2(0f, rowHeight / 2f);
        writer.Draw(frame, GetResultHeading(file, race), place, headingHeight, TextAlignment.Center, file.TextColor);
        place.Y += headingHeight + rowHeight;
        Vector2 toSide = new(halfWidth - rowHeight, 0f);

        foreach (ResultLine line in GetResults(file, race))
        {
            Color color = line.IsPlayer ? file.Race.HighlightColor : file.TextColor;
            writer.Draw(frame, line.Name, place - toSide, lineHeight, TextAlignment.Left, color);
            writer.Draw(frame, line.Time, place + toSide, lineHeight, TextAlignment.Right, color);
            place.Y += rowHeight;
        }

        place.Y += rowHeight / 2f;
        writer.Draw(frame, file.Race.ResultHint, place, lineHeight, TextAlignment.Center, file.TextColor);
    }

    private static string Put(string text, string name, int number)
    {
        return text.Replace(name, number.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}

/// <summary>A line of the result list.</summary>
/// <param name="Name">The place and the name.</param>
/// <param name="Time">The time of the whole race, or what is shown until there is one.</param>
/// <param name="IsPlayer">Whether it is the player's line.</param>
internal readonly record struct ResultLine(string Name, string Time, bool IsPlayer);
