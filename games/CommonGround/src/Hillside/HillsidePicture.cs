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

namespace Shvlchck.Games.CommonGround.Hillside;

/// <summary>Draws the hillside. It only watches the rules and never changes them.</summary>
internal sealed class HillsidePicture : IDisposable
{
    /// <summary>Somebody who goes slower than this stands, in tiles per second.</summary>
    private const float SlowestWalk = 0.4f;

    private readonly HillsideField field;
    private readonly HillsideLook look;
    private readonly int stepsPerSecond;
    private readonly ScrollingBackground background;
    private readonly SideGround ground;
    private readonly SidePictures heroPictures;
    private readonly SidePictures goalPictures;
    private readonly Dictionary<string, SidePictures> enemyPictures;
    private readonly Dictionary<Enemy, SideFigure> enemies = [];
    private readonly AttackPicture attacks;
    private readonly HeartsPicture hearts;
    private readonly BossBar bossBar;

    /// <summary>What shows the boxes of the rules, or null when nobody asked for it.</summary>
    private readonly FightView? boxes;
    private readonly LevelCamera camera;
    private SideFigure hero;
    private SideFigure goal;
    private SideFigure restingPlace;
    private bool isLanding;
    private int shownRun;

    public HillsidePicture(CornerTools tools, HillsideField field, HillsideLook look)
    {
        this.field = field;
        this.look = look;
        stepsPerSecond = tools.StepsPerSecond;
        ground = new SideGround(tools.Data, field.Map, tools.Graphics);
        background = new ScrollingBackground(
            [.. look.Background.Select(far => new BackgroundLayer(Image.Load(tools.Data, far.Picture), far.Speed))],
            look.Attacks.PixelsPerTile,
            tools.Graphics);
        heroPictures = new SidePictures(tools, look.Hero);
        goalPictures = new SidePictures(tools, look.Goal);
        enemyPictures = look.Enemies.ToDictionary(kind => kind.Key, kind => new SidePictures(tools, kind.Value));
        attacks = new AttackPicture(look.Attacks);
        hearts = new HeartsPicture(tools.Data, tools.Graphics);
        bossBar = new BossBar(tools.Data, tools.Graphics);
        boxes = tools.ShowsBoxes ? new FightView() : null;
        hero = new SideFigure(heroPictures, stepsPerSecond);
        goal = new SideFigure(goalPictures, stepsPerSecond);
        restingPlace = new SideFigure(goalPictures, stepsPerSecond);
        shownRun = field.RunNumber;

        Camera view = new() { ViewHeight = look.ViewTilesHigh, MinimumViewWidth = look.ViewTilesWide };
        camera = new LevelCamera(look.Camera, view, new Vector2(field.Map.Columns, field.Map.Rows), field.Hero.Feet, stepsPerSecond);
    }

    /// <summary>Follows a step of the rules.</summary>
    public void Step(ScreenSize screen)
    {
        if (shownRun != field.RunNumber)
        {
            shownRun = field.RunNumber;
            enemies.Clear();
            hero = new SideFigure(heroPictures, stepsPerSecond);
            goal = new SideFigure(goalPictures, stepsPerSecond);
            restingPlace = new SideFigure(goalPictures, stepsPerSecond);
            camera.JumpTo(field.Hero.Feet);
        }

        StepHero();
        goal.Step(field.HasReachedGoal ? SidePose.Rise : SidePose.Stand, 0f);
        restingPlace.Step(field.HasRested ? SidePose.Rise : SidePose.Stand, 0f);

        foreach (Enemy enemy in field.Enemies.All)
        {
            if (!enemies.TryGetValue(enemy, out SideFigure? figure))
            {
                figure = new SideFigure(enemyPictures[enemy.Name], stepsPerSecond);
                enemies.Add(enemy, figure);
            }

            (SidePose pose, float? progress) = FindPose(enemy);
            figure.Step(pose, MathF.Abs(enemy.Fighter.Feet.X - enemy.Fighter.PreviousFeet.X), progress);
        }

        camera.Follow(field.Hero.Feet, screen, field.Character.IsOnGround);
    }

    public void Draw(Frame frame, float blend)
    {
        Camera view = camera.GetCamera(blend, frame.ScreenSize);
        frame.Clear(background.Air);
        frame.UseCamera(view);
        background.Draw(frame, view, SideLayer.Background);
        Vector2 middle = new(view.Target.X, view.Target.Y);
        Vector2 half = view.GetViewSize(frame.ScreenSize) / 2f;
        ground.Draw(frame, TileRange.Find(middle - half, middle + half));
        goalPictures.Draw(frame, goal, field.Goal, blend);
        goalPictures.Draw(frame, restingPlace, field.RestingPlace, blend);

        foreach (Enemy enemy in field.Enemies.All)
        {
            // Somebody who came in this step has no picture before the next one.
            if (enemies.TryGetValue(enemy, out SideFigure? figure))
            {
                enemyPictures[enemy.Name].Draw(frame, figure, FindFeet(enemy.Fighter, blend), blend, enemy.FacesRight);
            }
        }

        DrawHero(frame, blend);
        attacks.Draw(frame, field.Fight, blend);
        boxes?.Draw(frame, field.Fight);
        hearts.Draw(frame, field.Hero.Health, field.Hero.MostHealth);
        bossBar.Draw(frame, field.Enemies.All);
    }

    public void Dispose()
    {
        background.Dispose();
        ground.Dispose();
        heroPictures.Dispose();
        goalPictures.Dispose();
        hearts.Dispose();
        bossBar.Dispose();

        foreach (SidePictures pictures in enemyPictures.Values)
        {
            pictures.Dispose();
        }
    }

    private void StepHero()
    {
        float way = field.Character.WalkedDistance;
        float speed = MathF.Abs(field.Character.Speed.X);
        isLanding = field.Character.HasLanded || (isLanding && speed <= SlowestWalk);

        if (field.Hero.Move is not null)
        {
            hero.Step(SidePose.Attack, way, field.Hero.SecondsInMove / field.SecondsOfThrow);
            return;
        }

        hero.Step(
            field.Hero switch
            {
                { IsBeaten: true } => SidePose.Beaten,
                { IsDazed: true } => SidePose.Dazed,
                { IsOnGround: false } => field.Character.Speed.Y > 0f ? SidePose.Rise : SidePose.Fall,
                _ when speed >= look.RunsFrom => SidePose.Run,
                _ when speed > SlowestWalk => SidePose.Walk,
                _ => isLanding ? SidePose.Land : SidePose.Stand,
            },
            way);
    }

    /// <summary>She blinks for as long as nothing can hit her after a hit.</summary>
    private void DrawHero(Frame frame, float blend)
    {
        Fighter fighter = field.Hero;
        bool isPale = fighter.IsSafeAfterHit && !fighter.IsBeaten && fighter.SecondsSinceHit % (2f * look.SecondsOfBlink) >= look.SecondsOfBlink;
        float opacity = isPale ? look.OpacityOfBlink : 1f - fighter.BeatenProgress;
        heroPictures.Draw(frame, hero, FindFeet(fighter, blend), blend, facesRight: fighter.Aim.X >= 0f, opacity);
    }

    /// <summary>Finds what an enemy does, and how much of it is over when it must end together with a part of a move.</summary>
    private static (SidePose Pose, float? Progress) FindPose(Enemy enemy)
    {
        return enemy.Fighter switch
        {
            { IsBeaten: true } => (SidePose.Beaten, null),
            { IsDazed: true } => (SidePose.Dazed, null),
            { Part: WarnPart } => (SidePose.Warn, enemy.Fighter.PartProgress),
            { Part: RestPart } => (SidePose.Rest, enemy.Fighter.PartProgress),
            { Part: not null } => (SidePose.Attack, null),
            _ => (enemy.Posture switch
            {
                EnemyPosture.Walking => SidePose.Walk,
                EnemyPosture.Turning => SidePose.Turn,
                EnemyPosture.Crouching => SidePose.Crouch,
                EnemyPosture.Rising => SidePose.Rise,
                EnemyPosture.Falling => SidePose.Fall,
                EnemyPosture.Landed => SidePose.Land,
                EnemyPosture.Flying => SidePose.Fly,
                _ => SidePose.Stand,
            }, null),
        };
    }

    private static Vector2 FindFeet(Fighter fighter, float blend)
    {
        return Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, blend);
    }
}
