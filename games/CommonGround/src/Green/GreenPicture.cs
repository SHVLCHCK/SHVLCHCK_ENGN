// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Games.CommonGround.Shared.Drawing;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Green;

/// <summary>Draws the green. It only watches the rules and never changes them.</summary>
internal sealed class GreenPicture : IDisposable
{
    private const string Stand = "stand";
    private const string Walk = "walk";
    private const string Run = "run";
    private const string Dazed = "dazed";
    private const string Beaten = "beaten";

    /// <summary>Somebody who goes slower than this stands, in tiles per second.</summary>
    private const float SlowestWalk = 0.4f;

    private readonly GreenField field;
    private readonly LookFile look;
    private readonly int stepsPerSecond;
    private readonly GroundPicture ground;
    private readonly FigureAnimations ratAnimations;
    private readonly FigurePicture heroinePicture;
    private readonly FigurePicture ratPicture;
    private readonly FigureMotion heroine;
    private readonly DrawOrder order = new();
    private readonly LevelCamera camera;

    /// <summary>How long each move of the heroine is.</summary>
    private readonly Dictionary<string, float> secondsOfMoves;

    /// <summary>The motions of the rats. Whoever is new gets the motion of somebody who is gone.</summary>
    private readonly Dictionary<Enemy, RatMotion> rats = [];

    public GreenPicture(CornerTools tools, GreenField field, LookFile look)
    {
        this.field = field;
        this.look = look;
        stepsPerSecond = tools.StepsPerSecond;
        ground = new GroundPicture(tools.Data, field.Map, tools.Graphics);
        FigureAnimations heroineAnimations = new(
            tools.Data, look.Heroine.Animations, Stand, Walk, Run, GreenField.Swing, GreenField.Roll);
        ratAnimations = new FigureAnimations(tools.Data, look.Rat.Animations, Stand, Walk, Dazed, Beaten);
        heroinePicture = new FigurePicture(heroineAnimations, look.Heroine, tools.Graphics);
        ratPicture = new FigurePicture(ratAnimations, look.Rat, tools.Graphics);
        heroine = new FigureMotion(heroineAnimations, Stand, stepsPerSecond);
        secondsOfMoves = field.Moves.Moves.ToDictionary(move => move.Key, move => move.Value.Sum(part => part.Seconds));

        Camera view = new() { ViewHeight = look.ViewTilesHigh, MinimumViewWidth = look.ViewTilesWide };
        camera = new LevelCamera(
            look.Camera, view, new Vector2(field.Map.Columns, field.Map.Rows), field.Heroine.Feet, stepsPerSecond);
    }

    /// <summary>Follows a step of the rules. Nobody calls it while everybody stands still after a hit.</summary>
    public void Step(ScreenSize screen)
    {
        StepHeroine();

        foreach (Enemy rat in field.Rats.All)
        {
            StepRat(rat);
        }

        camera.Follow(field.Heroine.Feet, screen);
    }

    public void Draw(Frame frame, float blend)
    {
        Camera view = camera.GetCamera(blend, frame.ScreenSize);
        frame.UseCamera(view);
        Vector2 middle = new(view.Target.X, view.Target.Y);
        Vector2 half = view.GetViewSize(frame.ScreenSize) / 2f;
        TileRange visible = TileRange.Find(middle - half, middle + half);

        order.Clear();
        ground.Draw(frame, visible, order);
        AddFigures(visible.Grow(ground.MostTilesAround), blend);
        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            (StandingKind kind, int number) = order[index];

            if (kind != StandingKind.Figure)
            {
                ground.DrawStanding(frame, kind, number);
            }
            else if (number == field.Rats.All.Length)
            {
                heroinePicture.Draw(frame, heroine, FindGround(field.Heroine, blend), blend);
            }
            else
            {
                DrawRat(frame, field.Rats.All[number], blend);
            }
        }
    }

    public void Dispose()
    {
        ground.Dispose();
        heroinePicture.Dispose();
        ratPicture.Dispose();
    }

    private void StepHeroine()
    {
        Fighter fighter = field.Heroine;
        float way = Vector2.Distance(fighter.PreviousFeet, fighter.Feet);
        float speed = way * stepsPerSecond;

        if (fighter.Move is string move)
        {
            heroine.Step(move, fighter.Aim, way, fighter.SecondsInMove / secondsOfMoves[move]);
        }
        else
        {
            heroine.Step(speed >= look.RunsFrom ? Run : speed > SlowestWalk ? Walk : Stand, fighter.Aim, way);
        }
    }

    private void StepRat(Enemy rat)
    {
        Fighter fighter = rat.Fighter;

        if (!rats.TryGetValue(rat, out RatMotion? motion))
        {
            motion = new RatMotion(new FigureMotion(ratAnimations, Stand, stepsPerSecond));
            rats.Add(rat, motion);
        }

        if (motion.Number != fighter.Number)
        {
            motion.Number = fighter.Number;
            motion.Figure.Restart(Stand, fighter.Aim);
        }

        // Those who step aside look where they go, and those who are pushed still look at the heroine.
        bool isWalking = rat.Velocity.Length() > SlowestWalk && !fighter.IsDazed;
        float way = Vector2.Distance(fighter.PreviousFeet, fighter.Feet);
        string movement = fighter.IsBeaten ? Beaten : fighter.IsDazed ? Dazed : isWalking ? Walk : Stand;
        motion.Figure.Step(movement, isWalking ? rat.Velocity : fighter.Aim, way, fighter.IsBeaten ? fighter.BeatenProgress : null);
    }

    /// <summary>Puts everybody into the order whom the picture shows. The number after the last rat is the heroine.</summary>
    private void AddFigures(TileRange visible, float blend)
    {
        ReadOnlySpan<Enemy> all = field.Rats.All;

        for (int index = 0; index < all.Length; index++)
        {
            if (visible.Contains(all[index].Fighter.Feet))
            {
                order.Add(StandingKind.Figure, index, FindFeet(all[index].Fighter, blend).Y);
            }
        }

        order.Add(StandingKind.Figure, all.Length, FindFeet(field.Heroine, blend).Y);
    }

    private void DrawRat(Frame frame, Enemy rat, float blend)
    {
        // Somebody who came in this step has no picture before the next one.
        if (rats.TryGetValue(rat, out RatMotion? motion))
        {
            Fighter fighter = rat.Fighter;
            ratPicture.Draw(
                frame,
                motion.Figure,
                FindGround(fighter, blend),
                blend,
                isWhite: fighter.SecondsSinceHit < look.SecondsOfWhite,
                opacity: 1f - fighter.BeatenProgress);
        }
    }

    private static Vector2 FindFeet(Fighter fighter, float blend)
    {
        return Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, blend);
    }

    /// <summary>The box is where the feet are, so the point between them is in its middle.</summary>
    private static Vector2 FindGround(Fighter fighter, float blend)
    {
        return FindFeet(fighter, blend) + new Vector2(0f, fighter.Body.Y / 2f);
    }

    private sealed class RatMotion(FigureMotion figure)
    {
        public FigureMotion Figure { get; } = figure;

        /// <summary>For which fighter it is. Rats are used again, and their fighters get new numbers.</summary>
        public int Number { get; set; } = -1;
    }
}
