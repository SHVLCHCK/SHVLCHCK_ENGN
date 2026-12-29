// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Somebody who walks in a circle and leaves marks, or a small car that drives around it. The shape of the marks decides which of them it is.</summary>
internal sealed class MarkWalker
{
    private const float WalkingSpeed = 1.15f;
    private const float DrivingSpeed = 1.9f;

    /// <summary>How far it is from one foot to the next, and from the middle to a foot on its side.</summary>
    private const float StepLength = 0.56f;
    private const float FootAside = 0.1f;

    /// <summary>A wheel leaves a short straight piece after each of these ways.</summary>
    private const float PieceOfTrack = 0.06f;
    private static readonly Vector3 CarSize = new(0.72f, 0.56f, 1.3f);

    /// <summary>Its wheels are so far from its middle, as a part of its width.</summary>
    private const float WheelAside = 0.44f;
    private static readonly Color CarColor = new(0.85f, 0.24f, 0.16f);

    private readonly WalkEntry entry;
    private MarkShape shape = MarkShape.Foot;
    private bool isInFog;
    private double gone;
    private double previousGone;
    private long marksLeft;

    public MarkWalker(WalkEntry entry)
    {
        this.entry = entry;
    }

    /// <summary>Whether it is the car.</summary>
    public bool IsCar => shape == MarkShape.Wheel;

    /// <summary>How long it takes to come back to where it began.</summary>
    public float SecondsForRound => Round / Speed;

    /// <summary>How many times a foot came down since it began. A car and something round have none.</summary>
    public long FootprintCount => shape == MarkShape.Foot ? marksLeft : 0;

    /// <summary>The X and Z of where it is.</summary>
    public Vector2 Place => FindPlace(gone, aside: 0f);

    private float Speed => IsCar ? DrivingSpeed : WalkingSpeed;

    private float Radius => IsCar ? entry.CarRadius : entry.Radius;

    private float Round => MathF.Tau * Radius;

    /// <summary>
    /// How far it goes from one mark to the next. A whole and even number of them is one round, so that every foot comes down in its own print
    /// again.
    /// </summary>
    private double WayBetweenMarks
    {
        get
        {
            float wanted = shape == MarkShape.Foot ? StepLength : PieceOfTrack;
            return Round / (Math.Max(MathF.Round(Round / wanted / 2f), 1f) * 2d);
        }
    }

    /// <summary>Uses the marks of an effect. When something else goes from now on, it begins again.</summary>
    /// <returns>Whether something else goes.</returns>
    public bool SetUp(EffectMarks marks)
    {
        bool isOther = marks.Shape != shape || marks.IsInFog != isInFog;
        shape = marks.Shape;
        isInFog = marks.IsInFog;

        if (isOther)
        {
            Restart();
        }

        return isOther;
    }

    public void Restart()
    {
        gone = 0d;
        previousGone = 0d;
        marksLeft = 0;
    }

    /// <summary>Goes on, and leaves its marks.</summary>
    public void Step(float seconds, MarkTrail trail)
    {
        previousGone = gone;
        gone += Speed * seconds;

        if (isInFog)
        {
            if (seconds > 0f)
            {
                trail.Stir(Place, FindDirection(gone) * Speed);
            }

            return;
        }

        double way = WayBetweenMarks;

        while ((marksLeft + 1) * way <= gone)
        {
            LeaveMark(trail, marksLeft * way, (marksLeft + 1) * way, isLeft: marksLeft % 2 == 0);
            marksLeft++;
        }
    }

    /// <summary>Draws the figure or the car.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="backdrops">What draws them.</param>
    /// <param name="ground">Gives the place on the ground at an X and Z.</param>
    /// <param name="eye">Where the camera is.</param>
    public void Draw(Frame frame, Backdrops backdrops, Func<Vector2, Vector3> ground, Vector3 eye)
    {
        double shown = double.Lerp(previousGone, gone, frame.Blend);
        Vector2 direction = FindDirection(shown);
        Vector3 place = ground(FindPlace(shown, aside: 0f));

        if (IsCar)
        {
            backdrops.DrawSolid(frame, new SolidEntry
            {
                Shape = SolidShape.Car,
                X = place.X,
                Z = place.Z,
                Bottom = place.Y,
                Width = CarSize.X,
                Height = CarSize.Y,
                Depth = CarSize.Z,
                TurnDegrees = float.RadiansToDegrees(MathF.Atan2(direction.X, direction.Y)),
                Color = CarColor,
            });
            return;
        }

        Vector2 away = Vector2.Normalize(new Vector2(place.X - eye.X, place.Z - eye.Z));
        SpriteAnimation movement = backdrops.Training.Walker[ChooseMovement(direction, away)];

        // Both feet come down once while the movement is seen once.
        double steps = shown / (StepLength * 2d);
        int picture = Math.Min((int)((steps - Math.Floor(steps)) * movement.FrameCount), movement.FrameCount - 1);
        Sprite figure = backdrops.Training.WalkerPicture.CreateSprite(movement.GetCell(picture), new Vector2(place.X, place.Y));
        frame.Draw(figure with { Position = figure.Position with { Z = place.Z }, Facing = SpriteFacing.Upright, IsLit = true });
    }

    /// <summary>Chooses the picture of a figure that goes one way while the camera looks another way.</summary>
    /// <param name="direction">Where the figure goes, as an X and Z with a length of 1.</param>
    /// <param name="away">Where the camera looks.</param>
    internal static string ChooseMovement(Vector2 direction, Vector2 away)
    {
        float forward = Vector2.Dot(direction, away);
        float right = Vector2.Dot(direction, new Vector2(-away.Y, away.X));
        return MathF.Abs(right) >= MathF.Abs(forward) ? right > 0f ? "walk-right" : "walk-left" : forward > 0f ? "walk-up" : "walk-down";
    }

    private void LeaveMark(MarkTrail trail, double from, double to, bool isLeft)
    {
        if (shape == MarkShape.Foot)
        {
            float aside = isLeft ? FootAside : -FootAside;
            Vector2 foot = FindPlace(to, aside);
            trail.Press(foot - FindDirection(to), foot, isLeft, rolled: 0f);
            return;
        }

        if (!IsCar)
        {
            trail.Press(FindPlace(from, aside: 0f), FindPlace(to, aside: 0f), isLeft, rolled: 0f);
            return;
        }

        // In each round, the tread begins again at the same place, so that it falls into its own track.
        float rolled = (float)(from % Round);

        for (int side = -1; side <= 1; side += 2)
        {
            float aside = side * CarSize.X * WheelAside;
            trail.Press(FindPlace(from, aside), FindPlace(to, aside), isLeft: side < 0, rolled * (Radius - aside) / Radius);
        }
    }

    /// <summary>Gives a place of the circle.</summary>
    /// <param name="way">How far it went.</param>
    /// <param name="aside">How far the place is to the inner side.</param>
    private Vector2 FindPlace(double way, float aside)
    {
        (float sine, float cosine) = MathF.SinCos(FindAngle(way));
        return new Vector2(entry.X, entry.Z) + (new Vector2(cosine, -sine) * (Radius - aside));
    }

    private Vector2 FindDirection(double way)
    {
        (float sine, float cosine) = MathF.SinCos(FindAngle(way));
        return new Vector2(-sine, -cosine);
    }

    private float FindAngle(double way)
    {
        return (float)(way / Round % 1d * Math.Tau);
    }
}
