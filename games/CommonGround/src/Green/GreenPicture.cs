// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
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
    private const string Hurt = "hurt";
    private const string Beaten = "beaten";

    /// <summary>Somebody who goes slower than this stands, in tiles per second.</summary>
    private const float SlowestWalk = 0.4f;

    private readonly GreenField field;
    private readonly LookFile look;
    private readonly int stepsPerSecond;
    private readonly GroundPicture ground;
    private readonly FigurePicture heroinePicture;
    private readonly EnemyPictures enemies;
    private readonly AttackPicture attacks;
    private readonly HeartsPicture hearts;

    /// <summary>What shows the boxes of the rules, or null when nobody asked for it.</summary>
    private readonly FightView? boxes;
    private readonly FigureMotion heroine;
    private readonly DrawOrder order = new();
    private readonly LevelCamera camera;

    /// <summary>How long each move of the heroine is.</summary>
    private readonly Dictionary<string, float> secondsOfMoves;
    private int shownFight;

    public GreenPicture(CornerTools tools, GreenField field, LookFile look)
    {
        this.field = field;
        this.look = look;
        stepsPerSecond = tools.StepsPerSecond;
        ground = new GroundPicture(tools.Data, field.Map, tools.Graphics);
        FigureAnimations heroineAnimations = new(
            tools.Data, look.Heroine.Animations, Stand, Walk, Run, Hurt, Beaten, GreenField.Swing, GreenField.Roll);
        heroinePicture = new FigurePicture(heroineAnimations, look.Heroine, tools.Graphics);
        enemies = new EnemyPictures(tools, look.Enemies, look.SecondsOfWhite);
        attacks = new AttackPicture(look.Attacks);
        hearts = new HeartsPicture(tools.Data, tools.Graphics);
        boxes = tools.ShowsBoxes ? new FightView() : null;
        shownFight = field.FightNumber;
        heroine = new FigureMotion(heroineAnimations, Stand, stepsPerSecond);
        secondsOfMoves = field.Moves.Moves.ToDictionary(move => move.Key, move => move.Value.Sum(part => part.Seconds));

        Camera view = new() { ViewHeight = look.ViewTilesHigh, MinimumViewWidth = look.ViewTilesWide };
        camera = new LevelCamera(
            look.Camera, view, new Vector2(field.Map.Columns, field.Map.Rows), field.Heroine.Feet, stepsPerSecond);
    }

    /// <summary>Follows a step of the rules. Nobody calls it while everybody stands still after a hit.</summary>
    public void Step(ScreenSize screen)
    {
        if (shownFight != field.FightNumber)
        {
            shownFight = field.FightNumber;
            enemies.Clear();
            heroine.Restart(Stand, field.Heroine.Aim);
            camera.JumpTo(field.Heroine.Feet);
        }

        StepHeroine();

        foreach (Enemy enemy in field.Enemies.All)
        {
            enemies.Step(enemy);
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
            else if (number == field.Enemies.All.Length)
            {
                DrawHeroine(frame, blend);
            }
            else
            {
                Enemy enemy = field.Enemies.All[number];
                enemies.Draw(frame, enemy, FindGround(enemy.Fighter, blend), blend);
            }
        }

        attacks.Draw(frame, field.Fight, blend);
        boxes?.Draw(frame, field.Fight);
        hearts.Draw(frame, field.Heroine.Health, field.Heroine.MostHealth);
    }

    public void Dispose()
    {
        ground.Dispose();
        heroinePicture.Dispose();
        enemies.Dispose();
        hearts.Dispose();
    }

    private void StepHeroine()
    {
        Fighter fighter = field.Heroine;
        float way = Vector2.Distance(fighter.PreviousFeet, fighter.Feet);
        float speed = way * stepsPerSecond;

        if (fighter.IsBeaten || fighter.IsDazed)
        {
            heroine.Step(fighter.IsBeaten ? Beaten : Hurt, fighter.Aim, way);
        }
        else if (fighter.Move is string move)
        {
            heroine.Step(move, fighter.Aim, way, fighter.SecondsInMove / secondsOfMoves[move]);
        }
        else
        {
            heroine.Step(speed >= look.RunsFrom ? Run : speed > SlowestWalk ? Walk : Stand, fighter.Aim, way);
        }
    }

    /// <summary>She blinks for as long as nothing can hit her after a hit.</summary>
    private void DrawHeroine(Frame frame, float blend)
    {
        Fighter fighter = field.Heroine;
        bool isPale = fighter.IsSafeAfterHit && !fighter.IsBeaten && fighter.SecondsSinceHit % (2f * look.SecondsOfBlink) >= look.SecondsOfBlink;
        heroinePicture.Draw(
            frame,
            heroine,
            FindGround(fighter, blend),
            blend,
            isWhite: fighter.SecondsSinceHit < look.SecondsOfWhite,
            opacity: isPale ? look.OpacityOfBlink : 1f);
    }

    /// <summary>Puts everybody into the order whom the picture shows. The number after the last enemy is the heroine.</summary>
    private void AddFigures(TileRange visible, float blend)
    {
        ReadOnlySpan<Enemy> all = field.Enemies.All;

        for (int index = 0; index < all.Length; index++)
        {
            if (visible.Contains(all[index].Fighter.Feet))
            {
                order.Add(StandingKind.Figure, index, FindFeet(all[index].Fighter, blend).Y);
            }
        }

        order.Add(StandingKind.Figure, all.Length, FindFeet(field.Heroine, blend).Y);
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
}
