// 270101_code
// 270101_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.RaceViews;

/// <summary>
/// A round dial for the speed at the lower right of the window: a needle, marks, and the speed and the gear as text. It is made in the
/// exact size of the window, so it is never blurred. Dispose it to free its pictures. The font stays yours.
/// </summary>
/// <remarks>It only gets numbers, so it can also show the speed of a boat or of somebody who falls.</remarks>
public sealed class SpeedDial : IDisposable
{
    private const int UsualLayer = -1;

    /// <summary>The needle goes this far to each side from the top, which is a third of the way around. The dial is open at the bottom.</summary>
    private const float MostTurn = MathF.Tau / 3f;

    /// <summary>More marks than this cannot be told apart.</summary>
    private const int MostMarks = 200;

    /// <summary>Where the parts are between the middle, which is 0, and the edge, which is 1, and how thick they are.</summary>
    private const float OuterEnd = 0.93f;
    private const float LongMarkStart = 0.8f;
    private const float ShortMarkStart = 0.86f;
    private const float NeedleStart = 0.58f;
    private const float MarkThickness = 0.03f;
    private const float NeedleThickness = 0.06f;

    private readonly SpeedDialLook look;
    private readonly Font font;
    private readonly SharpPicture face;
    private readonly SharpPicture marks;
    private readonly SharpPicture highMarks;
    private readonly SharpPicture needle;

    /// <summary>Creates the dial.</summary>
    /// <param name="look">How it looks.</param>
    /// <param name="font">The font for its texts.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range, or there are far too many marks.</exception>
    public SpeedDial(SpeedDialLook look, Font font, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(graphics);
        look.ThrowIfWrong();

        if (look.MostSpeed / look.MarkStep > MostMarks)
        {
            throw new ArgumentException(
                $"The dial would have more than {MostMarks} long marks. Make 'markStep' larger, or 'mostSpeed' smaller.", nameof(look));
        }

        this.look = look;
        this.font = font;
        Vector2 middle = new(look.Radius);
        face = new SharpPicture(graphics, 2f * middle, canvas => canvas.AddDisc(middle, look.Radius - 1f));
        marks = new SharpPicture(graphics, 2f * middle, canvas => AddMarks(canvas, areHigh: false));
        highMarks = new SharpPicture(graphics, 2f * middle, canvas => AddMarks(canvas, areHigh: true));

        float thickness = look.Radius * NeedleThickness;
        float length = look.Radius * (OuterEnd - NeedleStart);
        Vector2 needleMiddle = new((thickness / 2f) + 1f, (length / 2f) + 1f);
        Vector2 toEnd = new(0f, (length - thickness) / 2f);
        needle = new SharpPicture(graphics, 2f * needleMiddle, canvas => canvas.AddLine(needleMiddle - toEnd, needleMiddle + toEnd, thickness));
    }

    /// <summary>Gets the draw layer on the screen. The menus of the engine are on layer 0 and above.</summary>
    public int Layer { get; init; } = UsualLayer;

    /// <summary>Draws the dial.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="speed">The speed in meters per second. Backward, below 0, counts like forward.</param>
    /// <param name="gear">The gear, where 0 is backward, as <c>Car.Gear</c> gives it.</param>
    public void Draw(Frame frame, float speed, int gear)
    {
        ArgumentNullException.ThrowIfNull(frame);
        float scale = WindowScale.Get(frame.ScreenSize);
        float shownSpeed = MathF.Abs(speed) * look.SpeedPerMeter;
        float turn = GetTurn(look, shownSpeed);
        Vector2 middle = new Vector2(frame.ScreenSize.Width, frame.ScreenSize.Height) - new Vector2((look.Radius + look.Margin) * scale);

        face.DrawStill(frame, middle, look.Face, Layer);
        marks.DrawStill(frame, middle, look.Marks, Layer);
        highMarks.DrawStill(frame, middle, look.HighMarks, Layer);
        float toNeedle = look.Radius * ((NeedleStart + OuterEnd) / 2f) * scale;
        needle.DrawMoving(frame, middle + (GetDirection(turn) * toNeedle), look.Needle, Layer, turn);

        // The number is a little above the middle, so that the two small lines below it are inside of the marks too.
        float top = middle.Y - (look.NumberHeight * scale * 0.72f);
        top = Write(MathF.Round(shownSpeed).ToString("0", CultureInfo.InvariantCulture), top, look.NumberHeight);
        top = Write(look.Unit, top, look.SmallHeight);
        Write(GetGearText(look, gear), top + (look.SmallHeight * scale * 0.2f), look.SmallHeight);

        float Write(string content, float place, float height)
        {
            if (content.Length > 0)
            {
                frame.DrawOnScreen(new Text(font, content)
                {
                    Position = new Vector3(middle.X, place, 0f),
                    LineHeight = height * scale,
                    Alignment = TextAlignment.Center,
                    Color = look.Text,
                    Layer = Layer,
                });
            }

            return place + (height * scale);
        }
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        face.Dispose();
        marks.Dispose();
        highMarks.Dispose();
        needle.Dispose();
    }

    /// <summary>Where the needle points, in radians clockwise from the top.</summary>
    internal static float GetTurn(SpeedDialLook look, float shownSpeed)
    {
        return float.Lerp(-MostTurn, MostTurn, Math.Clamp(shownSpeed / look.MostSpeed, 0f, 1f));
    }

    internal static string GetGearText(SpeedDialLook look, int gear)
    {
        return gear == 0
            ? look.ReverseText
            : look.GearText.Replace("{gear}", gear.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private void AddMarks(SmoothCanvas canvas, bool areHigh)
    {
        Vector2 middle = new(look.Radius);
        float halfStep = look.MarkStep / 2f;

        for (int number = 0; number * halfStep <= look.MostSpeed; number++)
        {
            float speed = number * halfStep;

            if (speed >= look.HighSpeed == areHigh)
            {
                Vector2 toEdge = GetDirection(GetTurn(look, speed)) * look.Radius;
                float start = number % 2 == 0 ? LongMarkStart : ShortMarkStart;
                canvas.AddLine(middle + (toEdge * start), middle + (toEdge * OuterEnd), look.Radius * MarkThickness);
            }
        }
    }

    private static Vector2 GetDirection(float clockwise)
    {
        return new Vector2(MathF.Sin(clockwise), -MathF.Cos(clockwise));
    }
}
