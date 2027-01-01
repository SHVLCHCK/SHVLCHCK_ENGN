// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Races;
using Shvlchck.Roads;

namespace Shvlchck.RaceViews;

/// <summary>
/// A small map of the track at the lower left of the window, with a dot for each car. It is made in the exact size of the window, so it is
/// never blurred. Dispose it to free its pictures.
/// </summary>
/// <remarks>
/// In each frame, call <see cref="Draw"/> once, and then <see cref="DrawRacers"/>. Without a race, call <see cref="DrawDot"/> for everything
/// that moves on the road, and the player last.
/// </remarks>
public sealed class TrackMap : IDisposable
{
    private const int UsualLayer = -1;

    /// <summary>How thick the start line is and how far it reaches to each side, compared with the width of the road.</summary>
    private const float StartLineThickness = 0.5f;
    private const float StartLineReach = 1.1f;

    /// <summary>How much of the player's dot is its ring.</summary>
    private const float RingShare = 0.3f;

    private readonly TrackMapLook look;
    private readonly TrackMapPlaces places;
    private readonly SharpPicture edge;
    private readonly SharpPicture road;
    private readonly SharpPicture startLine;
    private readonly SharpPicture dot;
    private readonly SharpPicture playerRing;
    private readonly SharpPicture playerDot;

    /// <summary>Creates the map of a track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="look">How it looks.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ArgumentException">Thrown when a size is outside of its range.</exception>
    public TrackMap(RaceTrack track, TrackMapLook look, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(graphics);
        look.ThrowIfWrong();
        this.look = look;
        places = new TrackMapPlaces(track.Line, look);
        edge = CreateRoad(look.RoadWidth + (2f * look.EdgeWidth));
        road = CreateRoad(look.RoadWidth);
        startLine = new SharpPicture(graphics, places.Size, canvas => AddStartLine(canvas, track.Checkpoints[0].Place));
        dot = CreateDot(look.DotSize);
        playerRing = CreateDot(look.PlayerDotSize);
        playerDot = CreateDot(look.PlayerDotSize * (1f - RingShare));

        SharpPicture CreateRoad(float width)
        {
            Vector2[] line = [.. track.Line.Places.Select(place => places.Find(place.Middle))];
            return new SharpPicture(graphics, places.Size, canvas =>
            {
                for (int index = 0; index < line.Length; index++)
                {
                    canvas.AddLine(line[index], line[(index + 1) % line.Length], width);
                }
            });
        }

        SharpPicture CreateDot(float size)
        {
            // There is a unit of space around it, so that its smooth edge is not cut off.
            Vector2 middle = new((size / 2f) + 1f);
            return new SharpPicture(graphics, 2f * middle, canvas => canvas.AddDisc(middle, size / 2f));
        }
    }

    /// <summary>Gets the draw layer on the screen. The menus of the engine are on layer 0 and above.</summary>
    public int Layer { get; init; } = UsualLayer;

    /// <summary>Draws the road and the start line.</summary>
    /// <param name="frame">The frame.</param>
    public void Draw(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        Vector2 middle = GetCorner(frame.ScreenSize) + (places.Size * WindowScale.Get(frame.ScreenSize) / 2f);
        edge.DrawStill(frame, middle, look.Edge, Layer);
        road.DrawStill(frame, middle, look.Road, Layer);
        startLine.DrawStill(frame, middle, look.StartLine, Layer);
    }

    /// <summary>Draws a dot for a car or something else on the road. Later dots cover earlier ones.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="position">Where it is in the world.</param>
    /// <param name="color">The color of the dot.</param>
    /// <param name="isPlayer">Whether it is the player, whose dot is larger and has a ring.</param>
    public void DrawDot(Frame frame, Vector3 position, Color color, bool isPlayer = false)
    {
        ArgumentNullException.ThrowIfNull(frame);
        Vector2 pixel = GetCorner(frame.ScreenSize) + (places.Find(position) * WindowScale.Get(frame.ScreenSize));

        if (isPlayer)
        {
            playerRing.DrawMoving(frame, pixel, look.PlayerRing, Layer);
        }

        (isPlayer ? playerDot : dot).DrawMoving(frame, pixel, color, Layer);
    }

    /// <summary>Draws a dot for everybody in a race. The player comes last, on top of the others.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="race">The race.</param>
    /// <param name="getColor">Gives the color of somebody's dot.</param>
    public void DrawRacers(Frame frame, Race race, Func<Racer, Color> getColor)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(race);
        ArgumentNullException.ThrowIfNull(getColor);

        // The player is the first one in the list.
        for (int index = race.Racers.Count - 1; index >= 0; index--)
        {
            Racer racer = race.Racers[index];
            Vector3 position = Vector3.Lerp(racer.Car.PreviousPosition, racer.Car.Body.Position, frame.Blend);
            DrawDot(frame, position, getColor(racer), racer.IsPlayer);
        }
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        foreach (SharpPicture picture in (SharpPicture[])[edge, road, startLine, dot, playerRing, playerDot])
        {
            picture.Dispose();
        }
    }

    private void AddStartLine(SmoothCanvas canvas, RoadPlace line)
    {
        Vector2 middle = places.Find(line.Middle);
        Vector2 toSide = new Vector2(line.ToRight.X, line.ToRight.Z) * look.RoadWidth * StartLineReach;
        canvas.AddLine(middle - toSide, middle + toSide, look.RoadWidth * StartLineThickness);
    }

    private Vector2 GetCorner(ScreenSize screen)
    {
        float scale = WindowScale.Get(screen);
        return new Vector2(look.Margin * scale, screen.Height - ((look.Margin + places.Size.Y) * scale));
    }
}
