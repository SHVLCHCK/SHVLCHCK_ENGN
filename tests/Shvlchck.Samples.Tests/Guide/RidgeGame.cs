// 270101_code
// 270101_documentation
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.Platforming;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>
/// A hero who runs, jumps and throws at a beetle, seen from the side. Everybody is drawn as a box, or with pictures of the library when the game has a
/// <c>look.json</c>.
/// </summary>
internal sealed class RidgeGame : Game, IDisposable
{
    private const int StepsPerSecond = 60;
    private readonly RidgeFile file;
    private readonly TileMap map;
    private readonly PlatformerSettings feel;
    private readonly MovesFile moves;
    private readonly EnemiesFile kinds;
    private readonly RandomNumbers random;
    private readonly GameData data;
    private Fight fight;
    private EnemyGroup enemies;
    private PlatformerCharacter character;
    private Fighter hero;
    private SpriteSheet? white;
    private RidgePicture? picture;

    public RidgeGame(GameStart start)
    {
        random = start.Random;
        data = start.Data;
        file = start.Data.Read(RidgeFile.FileName, RidgeFile.Format);
        map = TileMap.Load(start.Data, RidgeFile.FileName, file.Map, "map");
        feel = PlatformerSettings.Load(start.Data, "feel.json", StepsPerSecond);
        moves = MovesFile.Load(start.Data, "moves.json");
        kinds = EnemiesFile.Load(start.Data, "enemies.json", moves);
        BeginFight();
    }

    [MemberNotNull(nameof(fight), nameof(enemies), nameof(character), nameof(hero))]
    private void BeginFight()
    {
        fight = new Fight(StepsPerSecond, map.IsLineFree, isSeenFromTheSide: true);
        enemies = new EnemyGroup(fight, kinds, map, random, StepsPerSecond);

        Vector2 feet = map.Marks.Single(mark => mark.Name == "hero").BottomCenter;
        character = new PlatformerCharacter(map, feel, feet, StepsPerSecond);
        hero = fight.Add(FightSide.Players, file.Hero, moves, new Vector2(feel.Box.TilesWide, feel.Box.TilesHigh), feet, "hero");
        hero.TurnTo(Vector2.UnitX);

        foreach (TileMark mark in map.Marks.Where(mark => mark.Name != "hero"))
        {
            enemies.Add(mark.Name, mark.BottomCenter);
        }
    }

    protected override void Load(GameDevices devices)
    {
        white = new SpriteSheet(devices.Graphics.White, pixelsPerUnit: 1f);

        if (data.FileNames.Contains(RidgeLook.FileName))
        {
            picture = new RidgePicture(data, map, moves, devices.Graphics, StepsPerSecond);
        }
    }

    public void Dispose()
    {
        picture?.Dispose();
    }

    protected override void Update(StepTime time, InputState input)
    {
        PlatformerInput wish = new(
            Direction: input.GetStrength("move-right") - input.GetStrength("move-left"),
            IsJumpPressed: input.WasPressed("jump"),
            IsJumpHeld: input.IsDown("jump"),
            Down: input.GetStrength("move-down"));

        if (wish.Direction != 0f)
        {
            hero.TurnTo(new Vector2(MathF.Sign(wish.Direction), 0f));
        }

        if (input.WasPressed("throw"))
        {
            hero.Wish("throw");
        }

        if (!fight.BeginStep())
        {
            return;
        }

        if (hero.IsGone)
        {
            BeginFight();
            picture?.Restart();
            return;
        }

        MoveHero(wish);
        enemies.Step(hero);
        fight.EndStep();
        picture?.Step(hero, character, enemies);

        if (hero.BounceTilesHigh > 0f)
        {
            // The hero jumped on somebody in this step, and goes up again.
            character.Throw(hero.BounceTilesHigh, character.Velocity.X);
        }
    }

    private void MoveHero(PlatformerInput wish)
    {
        if (hero.IsCarried)
        {
            // A push or a dash carries the hero. Walls and the ground still stop them.
            character.Glide(hero.Velocity);
        }
        else
        {
            // Without control the hero still falls, and comes to a stop.
            character.Step(hero.IsDazed || hero.IsBeaten ? default : wish, hero.SpeedShare);
        }

        hero.MoveTo(character.Feet, character.IsOnGround);
    }

    protected override void Draw(Frame frame)
    {
        Camera view = new()
        {
            ViewHeight = map.Rows,
            MinimumViewWidth = map.Columns,
            Target = new Vector3(map.Columns / 2f, map.Rows / 2f, 0f),
        };
        frame.UseCamera(view);

        if (picture is not null)
        {
            picture.Draw(frame, view, fight, hero, enemies);
            return;
        }

        frame.Clear(new Color(0.65f, 0.85f, 0.95f));

        for (int row = 0; row < map.Rows; row++)
        {
            for (int column = 0; column < map.Columns; column++)
            {
                if (map.GetShape(column, row) == TileShape.Solid)
                {
                    DrawBox(frame, new Vector2(column + 0.5f, row + 0.5f), Vector2.One, new Color(0.45f, 0.32f, 0.22f));
                }
            }
        }

        foreach (Fighter fighter in fight.Fighters)
        {
            Vector2 feet = Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, frame.Blend);
            Color color = fighter == hero ? new Color(0.85f, 0.3f, 0.2f) : new Color(0.3f, 0.25f, 0.4f);
            DrawBox(frame, feet + new Vector2(0f, fighter.Body.Y / 2f), fighter.Body * (1f - fighter.BeatenProgress), color);
        }

        foreach (Shot shot in fight.Shots)
        {
            DrawBox(frame, Vector2.Lerp(shot.PreviousPlace, shot.Place, frame.Blend), new Vector2(shot.Settings.Size), Color.White);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("enemies", enemies.All.Length);
        fight.ReportState(state.AddGroup("fight"));
    }

    private void DrawBox(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.Draw(new Sprite(white!) { Position = new Vector3(middle, 0f), Size = size, Tint = color });
    }
}
