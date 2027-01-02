// 270101_code
// 270101_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Courses;
using Shvlchck.Graphics;
using Shvlchck.Races;

namespace Shvlchck.RaceViews;

/// <summary>
/// The words of a race for its player: the place, the lap and the time at the upper right, and in the middle the countdown, the time of a
/// lap, and a warning for the wrong way or a checkpoint that was left out. The font stays yours.
/// </summary>
public sealed class RaceSigns
{
    private const int UsualLayer = -1;

    /// <summary>How far the shadow is from its text, compared with the height of the line.</summary>
    private const float ShadowShare = 0.07f;

    private readonly RaceSignsLook look;
    private readonly Font font;

    /// <summary>Creates the words.</summary>
    /// <param name="look">How they look and what they say.</param>
    /// <param name="font">The font.</param>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range.</exception>
    public RaceSigns(RaceSignsLook look, Font font)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(font);
        look.ThrowIfWrong();
        this.look = look;
        this.font = font;
    }

    /// <summary>Gets the draw layer on the screen. The menus of the engine are on layer 0 and above.</summary>
    public int Layer { get; init; } = UsualLayer;

    /// <summary>Finds what the middle of the window says now, such as for a report or a test.</summary>
    /// <param name="look">What the signs say.</param>
    /// <param name="race">The race.</param>
    /// <returns>The text, or null when there is nothing to say.</returns>
    public static string? GetMessage(RaceSignsLook look, Race race)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(race);
        TrackRun laps = race.Player.Laps;

        if (race.State == RaceState.Countdown)
        {
            return MathF.Ceiling(race.SecondsUntilStart).ToString("0", CultureInfo.InvariantCulture);
        }

        if (race.Player.HasFinished || race.State == RaceState.Over)
        {
            return null;
        }

        if (laps.IsWrongWay)
        {
            return look.WrongWayText;
        }

        if (laps.Clock.HasMissedCheckpoint)
        {
            return look.MissedText;
        }

        if (-race.SecondsUntilStart < look.MessageSeconds)
        {
            return look.StartText;
        }

        return laps.Clock.LastLapSeconds is double lapSeconds && laps.Clock.LapSeconds < look.MessageSeconds
            ? look.LapDoneText.Replace("{time}", TimeText.Write(lapSeconds), StringComparison.Ordinal)
            : null;
    }

    /// <summary>Finds the lines with the place, the lap and the time, such as for a report or a test.</summary>
    /// <param name="look">What the signs say.</param>
    /// <param name="race">The race.</param>
    /// <returns>The lines from the top to the bottom.</returns>
    public static IReadOnlyList<string> GetLines(RaceSignsLook look, Race race)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(race);
        CourseClock clock = race.Player.Laps.Clock;

        // Before the start line, the first lap is already the one that counts.
        return
        [
            Fill(Fill(look.PlaceText, "{place}", race.GetPlaceOf(race.Player)), "{cars}", race.Racers.Count),
            Fill(Fill(look.LapText, "{lap}", Math.Max(clock.LapNumber, 1)), "{laps}", race.LapCount),
            look.TimeText
                .Replace("{time}", TimeText.Write(clock.LapSeconds), StringComparison.Ordinal)
                .Replace("{race}", TimeText.Write(clock.Seconds), StringComparison.Ordinal),
        ];
    }

    /// <summary>Draws the words.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="race">The race.</param>
    public void Draw(Frame frame, Race race)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(race);
        float scale = WindowScale.Get(frame.ScreenSize);
        Vector2 place = new(frame.ScreenSize.Width - (look.Margin * scale), look.Margin * scale);

        foreach (string line in GetLines(look, race))
        {
            Write(frame, line, place, look.LineHeight * scale, TextAlignment.Right, look.Text);
            place.Y += look.LineHeight * scale;
        }

        if (GetMessage(look, race) is string message)
        {
            bool isLarge = race.State == RaceState.Countdown || message == look.StartText;
            Vector2 middle = new(frame.ScreenSize.Width / 2f, look.MessageTop * scale);
            Write(frame, message, middle, (isLarge ? look.CountdownHeight : look.MessageHeight) * scale, TextAlignment.Center, look.Message);
        }
    }

    private static string Fill(string text, string name, int number)
    {
        return text.Replace(name, number.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private void Write(Frame frame, string content, Vector2 place, float height, TextAlignment alignment, Color color)
    {
        Text text = new(font, content)
        {
            Position = new Vector3(place + new Vector2(height * ShadowShare), 0f),
            LineHeight = height,
            Alignment = alignment,
            Color = look.Shadow,
            Layer = Layer,
        };
        frame.DrawOnScreen(text);
        frame.DrawOnScreen(text with { Position = new Vector3(place, 0f), Color = color });
    }
}
