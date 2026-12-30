// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The figure of Spadework, which runs to the bank, jumps into the pond, climbs out and goes back.</summary>
internal sealed class PondFigure(PondPlace place)
{
    private const int StepsPerSecond = 60;
    private const float RunSpeed = 7f;
    private const float WalkSpeed = 3f;
    private const float JumpSpeed = 8f;
    private const float Gravity = 25f;
    private const float WidthOfSplash = 1.1f;

    /// <summary>Water carries a body, and slows it down.</summary>
    private const float SpeedWhereItStopsSinking = 0.6f;
    private const float SlowingInWater = 3.2f;
    private const float SwimSpeed = 3.4f;

    /// <summary>How far below the bank it is when it climbs out.</summary>
    private const float DepthBeforeClimbing = 0.9f;

    private readonly PondEntry entry = place.Entry;
    private readonly AnimationPlayer player = new(place.Animations, "stand", StepsPerSecond);
    private Phase phase;
    private Vector2 position = new(place.Entry.Figure.X, place.Entry.Figure.Y);
    private Vector2 before = new(place.Entry.Figure.X, place.Entry.Figure.Y);
    private Vector2 speed;
    private float target;
    private bool looksLeft;

    private enum Phase
    {
        Standing,
        Running,
        Jumping,
        Sinking,
        Swimming,
        Climbing,
        GoingBack,
    }

    public bool IsStanding => phase == Phase.Standing;

    /// <summary>Whether it has just jumped in, or is in the water.</summary>
    public bool IsInWater => phase is Phase.Sinking or Phase.Swimming;

    /// <summary>Where its feet are.</summary>
    public Vector2 Position => position;

    /// <summary>Goes back to its place at once.</summary>
    public void Restart()
    {
        phase = Phase.Standing;
        position = new Vector2(entry.Figure.X, entry.Figure.Y);
        before = position;
        speed = Vector2.Zero;
        looksLeft = false;
        player.Play("stand");
    }

    /// <summary>Lets it run and jump into the pond. While it is still on its way, nothing happens.</summary>
    /// <param name="x">Where it lands in the water.</param>
    /// <returns>Whether it began.</returns>
    public bool JumpTo(float x)
    {
        const float RoomAtTheEnds = 1.2f;

        if (!IsStanding)
        {
            return false;
        }

        target = Math.Clamp(x, entry.Water.Left + RoomAtTheEnds, entry.Water.Right - RoomAtTheEnds);
        phase = Phase.Running;
        player.Play("run");
        return true;
    }

    /// <summary>Lets it go on by one step.</summary>
    public void Step(float seconds, WaterLine water)
    {
        before = position;

        switch (phase)
        {
            case Phase.Running:
                Run(seconds);
                break;
            case Phase.Jumping:
                Fly(seconds, water);
                break;
            case Phase.Sinking:
                Sink(seconds);
                break;
            case Phase.Swimming:
                Swim(seconds, water);
                break;
            case Phase.Climbing:
                Climb(seconds);
                break;
            case Phase.GoingBack:
                GoBack(seconds);
                break;
        }

        player.Step(Vector2.Distance(before, position));
    }

    public void Draw(Frame frame)
    {
        // The pixels of the figure stay on those of the ground.
        Vector2 shown = Vector2.Lerp(before, position, frame.Blend) * entry.PixelsPerUnit;
        shown = new Vector2(MathF.Round(shown.X), MathF.Round(shown.Y)) / entry.PixelsPerUnit;
        frame.Draw(place.Figure.CreateSprite(player.Cell, shown, looksLeft) with { Layer = PondPlace.FigureLayer });
    }

    private void Run(float seconds)
    {
        position.X += RunSpeed * seconds;

        if (position.X >= entry.JumpFrom.X)
        {
            position = new Vector2(entry.JumpFrom.X, entry.JumpFrom.Y);
            float fall = entry.JumpFrom.Y - entry.Water.Height;
            float secondsOfFlight = (JumpSpeed + MathF.Sqrt((JumpSpeed * JumpSpeed) + (2f * Gravity * fall))) / Gravity;
            speed = new Vector2((target - position.X) / secondsOfFlight, JumpSpeed);
            phase = Phase.Jumping;
            player.Play("rise");
        }
    }

    private void Fly(float seconds, WaterLine water)
    {
        bool rose = speed.Y > 0f;
        speed.Y -= Gravity * seconds;
        position += speed * seconds;

        if (rose && speed.Y <= 0f)
        {
            player.Play("fall");
        }

        if (position.Y <= water.FindHeight(position.X))
        {
            water.Splash(position.X, WidthOfSplash, -speed.Y);
            speed = new Vector2(speed.X * 0.3f, speed.Y * 0.75f);
            phase = Phase.Sinking;
        }
    }

    private void Sink(float seconds)
    {
        speed *= MathF.Exp(-SlowingInWater * seconds);
        position += speed * seconds;

        if (-speed.Y < SpeedWhereItStopsSinking)
        {
            phase = Phase.Swimming;
            looksLeft = true;
            player.Play("rise");
        }
    }

    private void Swim(float seconds, WaterLine water)
    {
        Vector2 goal = new(entry.Water.Left + 0.7f, entry.Water.Height - DepthBeforeClimbing);
        Vector2 way = goal - position;
        float distance = way.Length();

        if (distance > SwimSpeed * seconds)
        {
            Vector2 wanted = way / distance * SwimSpeed;
            speed += (wanted - speed) * MathF.Min(seconds * 4f, 1f);
            position += speed * seconds;

            if (Vector2.Distance(position, goal) > 0.25f)
            {
                return;
            }
        }

        const float RoomAboveTheBank = 0.6f;
        float height = entry.ClimbTo.Y - position.Y + RoomAboveTheBank;
        speed = new Vector2(0f, MathF.Sqrt(2f * Gravity * height));
        water.Push(position.X, WidthOfSplash, speed.Y * 0.35f);
        phase = Phase.Climbing;
    }

    private void Climb(float seconds)
    {
        speed.Y -= Gravity * seconds;

        // First up beside the bank, and then over its edge.
        if (position.Y > entry.ClimbTo.Y - 0.2f)
        {
            speed.X = -3.6f;
        }

        position += speed * seconds;

        if (speed.Y < 0f && position.Y <= entry.ClimbTo.Y)
        {
            position.Y = entry.ClimbTo.Y;
            phase = Phase.GoingBack;
            player.Play("walk");
        }
    }

    private void GoBack(float seconds)
    {
        position.X -= WalkSpeed * seconds;

        if (position.X <= entry.Figure.X)
        {
            Restart();
        }
    }
}
