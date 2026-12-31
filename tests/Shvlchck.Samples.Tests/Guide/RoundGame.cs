// 261230_code
// 261230_documentation
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A round in the meadow: waves of rats, and an old boar with two stages. Everybody is drawn as a box.</summary>
internal sealed class RoundGame : Game
{
    private const int StepsPerSecond = 60;
    private readonly MeadowFile file;
    private readonly TileMap map;
    private readonly MovesFile moves;
    private readonly EnemiesFile kinds;
    private readonly WavesFile waveFile;
    private readonly WeaponsFile weapons;
    private readonly RandomNumbers random;
    private readonly FightView? boxes;
    private readonly List<HitArea> warnedAreas = [];
    private Fight fight;
    private EnemyGroup enemies;
    private EnemyWaves waves;
    private Walker walker;
    private Fighter hero;
    private SpriteSheet? white;

    public RoundGame(GameStart start)
    {
        random = start.Random;
        file = start.Data.Read(MeadowFile.FileName, MeadowFile.Format);
        map = TileMap.Load(start.Data, MeadowFile.FileName, file.Map, "map");
        map.IsSolidAboveAndBelow = true;

        moves = MovesFile.Load(start.Data, "moves.json");
        kinds = EnemiesFile.Load(start.Data, "enemies.json", moves);
        waveFile = WavesFile.Load(start.Data, "waves.json", kinds, map);
        weapons = WeaponsFile.Load(start.Data, "weapons.json", moves);
        boxes = start.ShowsBoxes ? new FightView() : null;
        BeginFight();
    }

    [MemberNotNull(nameof(fight), nameof(enemies), nameof(waves), nameof(walker), nameof(hero))]
    private void BeginFight()
    {
        // The fight asks the map, so that nobody hits through a wall.
        fight = new Fight(StepsPerSecond, map.IsLineFree);
        enemies = new EnemyGroup(fight, kinds, map, random, StepsPerSecond);

        Vector2 feet = map.Marks.Single(mark => mark.Name == "hero").BottomCenter;
        Vector2 body = new(file.Walk.Box.TilesWide, file.Walk.Box.TilesHigh);
        walker = new Walker(map, file.Walk, feet, StepsPerSecond);
        hero = fight.Add(FightSide.Players, file.Hero, moves, body, feet, "hero");

        // The sling fires by itself, whatever the hero does meanwhile.
        fight.AddWeapon(hero, weapons, "sling");

        waves = new EnemyWaves(enemies, waveFile, random, StepsPerSecond, "normal");
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Vector2 way = new(
            input.GetStrength("move-right") - input.GetStrength("move-left"),
            input.GetStrength("move-up") - input.GetStrength("move-down"));

        // Wishes come first. The fight keeps them for a moment, also while everybody stands still after a hit.
        if (way != Vector2.Zero)
        {
            hero.TurnTo(way);
        }

        if (input.WasPressed("swing"))
        {
            hero.Wish("swing");
        }

        if (!fight.BeginStep())
        {
            return;
        }

        if (hero.IsGone || waves.AreOver)
        {
            BeginFight();
            return;
        }

        MoveHero(way);
        waves.Step(hero);
        enemies.Step(hero);
        PickUpHearts();
        fight.EndStep();
    }

    private void MoveHero(Vector2 way)
    {
        if (hero.IsCarried)
        {
            // A push or a dash carries the hero. The walker still stops at walls.
            walker.Glide(hero.Velocity);
        }
        else
        {
            walker.StepWithoutTurning(way, hero.SpeedShare);
        }

        hero.MoveTo(walker.Feet);
    }

    private void PickUpHearts()
    {
        foreach (DroppedThing thing in enemies.PickedUp)
        {
            // The engine knows only the name. What a heart does is a rule of the game.
            if (thing.Name == "heart")
            {
                hero.Heal(1);
            }
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(new Camera
        {
            ViewHeight = map.Rows,
            MinimumViewWidth = map.Columns,
            Target = new Vector3(map.Columns / 2f, map.Rows / 2f, 0f),
        });
        frame.Clear(new Color(0.45f, 0.65f, 0.35f));

        for (int row = 0; row < map.Rows; row++)
        {
            for (int column = 0; column < map.Columns; column++)
            {
                if (map.GetShape(column, row) == TileShape.Solid)
                {
                    DrawBox(frame, new Vector2(column + 0.5f, row + 0.5f), Vector2.One, new Color(0.35f, 0.35f, 0.4f));
                }
            }
        }

        foreach (Fighter fighter in fight.Fighters)
        {
            DrawWarning(frame, fighter);
        }

        foreach (DroppedThing thing in enemies.Things)
        {
            DrawBox(frame, Vector2.Lerp(thing.PreviousPlace, thing.Place, frame.Blend), new Vector2(0.25f), new Color(1f, 0.3f, 0.4f));
        }

        foreach (Shot shot in fight.Shots)
        {
            DrawBox(frame, shot.Place, new Vector2(0.2f), Color.White);
        }

        foreach (Fighter fighter in fight.Fighters)
        {
            // Between two steps, everybody is drawn between their last place and this one.
            Vector2 feet = Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, frame.Blend);
            Color color = fighter == hero ? new Color(0.85f, 0.3f, 0.2f) : new Color(0.5f, 0.45f, 0.55f);
            color = fighter.IsDazed ? Color.White : color;
            DrawBox(frame, feet + new Vector2(0f, fighter.Body.Y / 2f), fighter.Body * (1f - fighter.BeatenProgress), color);
        }

        if (hero.Part is StrikePart { Area: SliceArea slice })
        {
            DrawBox(frame, hero.Middle + (hero.Aim * slice.Tiles), new Vector2(0.3f), Color.White);
        }

        boxes?.Draw(frame, fight);
        boxes?.Draw(frame, enemies);
        boxes?.Draw(frame, waves, hero);
    }

    private void DrawWarning(Frame frame, Fighter fighter)
    {
        // The list is empty when the fighter does not warn.
        fight.FindWarnedAreas(fighter, warnedAreas);

        foreach (HitArea area in warnedAreas)
        {
            // The area fills until the attack begins.
            Color orange = new(1f, 0.35f, 0.1f);
            frame.Draw(HitAreaPainting.Create(area) with { Color = orange, HotColor = orange, Heat = 1f, Detail = fighter.PartProgress });
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("hero", hero.Feet);
        state.Add("move", hero.Move ?? "none");
        state.Add("health", hero.Health);
        fight.ReportState(state.AddGroup("fight"));
        enemies.ReportState(state.AddGroup("enemies"));
        waves.ReportState(state.AddGroup("waves"));
    }

    private void DrawBox(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.Draw(new Sprite(white!) { Position = new Vector3(middle, 0f), Size = size, Tint = color });
    }
}
