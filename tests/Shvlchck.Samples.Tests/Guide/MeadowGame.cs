// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A hero who swings at rats. Everybody is drawn as a box.</summary>
internal sealed class MeadowGame : Game
{
    private readonly TileMap map;
    private readonly Fight fight;
    private readonly EnemyGroup rats;
    private readonly Walker walker;
    private readonly Fighter hero;
    private int beatenRats;
    private SpriteSheet? white;

    public MeadowGame(GameStart start)
    {
        const int StepsPerSecond = 60;
        MeadowFile file = start.Data.Read(MeadowFile.FileName, MeadowFile.Format);
        map = TileMap.Load(start.Data, MeadowFile.FileName, file.Map, "map");
        map.IsSolidAboveAndBelow = true;

        // The fight asks the map, so that nobody hits through a wall.
        fight = new Fight(StepsPerSecond, map.IsLineFree);
        rats = new EnemyGroup(fight, EnemiesFile.Load(start.Data, "enemies.json"), map, start.Random, StepsPerSecond);

        Vector2 feet = map.Marks.Single(mark => mark.Name == "hero").BottomCenter;
        Vector2 body = new(file.Walk.Box.TilesWide, file.Walk.Box.TilesHigh);
        walker = new Walker(map, file.Walk, feet, StepsPerSecond);
        hero = fight.Add(FightSide.Players, file.Hero, MovesFile.Load(start.Data, "moves.json"), body, feet);

        foreach (TileMark mark in map.Marks.Where(mark => mark.Name == "rat"))
        {
            rats.Add("rat", mark.BottomCenter);
        }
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

        MoveHero(way);
        rats.Step(hero);
        fight.EndStep();
        CountBeatenRats();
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

    private void CountBeatenRats()
    {
        foreach (FightEvent happened in fight.Events)
        {
            if (happened.Kind == FightEventKind.Beaten)
            {
                beatenRats++;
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
    }

    protected override void ReportState(GameState state)
    {
        state.Add("hero", hero.Feet);
        state.Add("move", hero.Move ?? "none");
        state.Add("rats", rats.All.Length);
        state.Add("beatenRats", beatenRats);
    }

    private void DrawBox(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.Draw(new Sprite(white!) { Position = new Vector3(middle, 0f), Size = size, Tint = color });
    }
}
