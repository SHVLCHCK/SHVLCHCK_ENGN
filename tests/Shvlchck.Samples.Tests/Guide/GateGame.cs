// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Grids;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A small battle in turns: a guard and an archer hold a gate against wolves. Everybody is drawn as a box.</summary>
internal sealed class GateGame : Game
{
    private const float SecondsPerCommand = 0.4f;
    private static readonly GridPointerSettings Pointing = new() { SecondsBeforeRepeat = 0.3f, SecondsBetweenRepeats = 0.1f };

    private readonly Queue<BattleCommand> waiting = [];
    private readonly Battle battle;
    private readonly BattleChooser chooser;
    private readonly BattleOpponent opponent;
    private readonly Camera camera;
    private IReadOnlyList<BattleEvent> events = [];
    private float secondsToWait;
    private bool isThinking;
    private SpriteSheet? white;

    public GateGame(GameStart start)
    {
        FightersFile fighters = FightersFile.Load(start.Data, "fighters.json");
        BattleFile file = BattleFile.Load(start.Data, "battle.json", fighters);
        battle = new Battle(fighters, file, BattleLevel.Normal);
        chooser = new BattleChooser(battle, Pointing);
        opponent = new BattleOpponent(battle, start.Random);
        camera = new Camera
        {
            ViewHeight = battle.Rows,
            MinimumViewWidth = battle.Columns,
            Target = new Vector3(battle.Columns / 2f, battle.Rows / 2f, 0f),
        };
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
    }

    protected override void Update(StepTime time, InputState input)
    {
        // Each command is shown for a moment before the next one happens.
        secondsToWait -= time.StepSeconds;

        if (secondsToWait > 0f || battle.End != BattleEnd.None)
        {
            return;
        }

        if (waiting.Count == 0)
        {
            AddCommands(chooser.IsTurn ? chooser.Step(ReadChoice(input), time.StepSeconds) : Think());
        }

        if (waiting.TryDequeue(out BattleCommand command))
        {
            events = battle.Do(command);
            secondsToWait = SecondsPerCommand;
        }
    }

    private BattleChooserInput ReadChoice(InputState input)
    {
        return new BattleChooserInput
        {
            Pointer = new GridPointerInput
            {
                StepsRight = (input.IsDown("move-right") ? 1 : 0) - (input.IsDown("move-left") ? 1 : 0),
                StepsUp = (input.IsDown("move-up") ? 1 : 0) - (input.IsDown("move-down") ? 1 : 0),
                MousePlace = input.MousePosition is Vector2 mouse ? FindPlace(mouse, input) : null,
                IsMouseUsed = input.HasMouseMoved || input.WasPressed("menu-click"),
            },
            IsConfirmed = input.WasPressed("choose"),
            IsCancelled = input.WasPressed("back"),
            StepsToAction = input.WasPressed("next-action") ? 1 : 0,
            StepsToFighter = input.WasPressed("next-person") ? 1 : 0,
            EndsTurn = input.WasPressed("end-turn"),
        };
    }

    private Vector2? FindPlace(Vector2 mouse, InputState input)
    {
        return camera.ScreenToWorld(mouse, input.ScreenSize) is Vector3 place ? new Vector2(place.X, place.Y) : null;
    }

    private IReadOnlyList<BattleCommand> Think()
    {
        if (!isThinking)
        {
            opponent.Begin();
            isThinking = true;
        }

        // It thinks a little in each step, so the picture never stops.
        opponent.Step();
        isThinking = !opponent.IsReady;
        return opponent.IsReady ? opponent.Commands : [];
    }

    private void AddCommands(IReadOnlyList<BattleCommand> commands)
    {
        foreach (BattleCommand command in commands)
        {
            waiting.Enqueue(command);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.Clear(new Color(0.45f, 0.65f, 0.35f));
        DrawMap(frame);
        DrawChoice(frame);

        foreach (BattleFighter fighter in battle.Fighters.Where(fighter => fighter.IsHere))
        {
            Color color = fighter.Side == BattleSide.Heroes ? new Color(0.85f, 0.3f, 0.2f) : new Color(0.5f, 0.45f, 0.55f);
            Vector2 middle = GetMiddle(fighter.Area.Place);
            DrawBox(frame, middle, new Vector2(0.6f), color);

            // One small box for each point of health. What the choice would take away is dark.
            BattleEffect? effect = chooser.Forecast?.Effects.FirstOrDefault(effect => effect.Fighter == fighter.Number);

            for (int point = 0; point < fighter.Health; point++)
            {
                bool isLost = effect is not null && point >= effect.HealthAfter;
                DrawBox(frame, middle + new Vector2((point * 0.14f) - 0.35f, 0.42f), new Vector2(0.1f), isLost ? Color.Black : Color.White);
            }
        }
    }

    private void DrawMap(Frame frame)
    {
        for (int row = 0; row < battle.Rows; row++)
        {
            for (int column = 0; column < battle.Columns; column++)
            {
                BattleTile tile = battle.GetTile(new GridPlace(column, row));

                if (tile.IsClosed == true || tile.Steps > 1)
                {
                    Color color = tile.IsClosed == true ? new Color(0.35f, 0.35f, 0.4f) : new Color(0.45f, 0.4f, 0.25f);
                    DrawBox(frame, GetMiddle(new GridPlace(column, row)), Vector2.One, color);
                }
            }
        }
    }

    private void DrawChoice(Frame frame)
    {
        foreach (BattlePlace place in chooser.Places)
        {
            DrawBox(frame, GetMiddle(place.Place), new Vector2(0.9f), new Color(0.5f, 0.75f, 0.85f));
        }

        foreach (int target in chooser.Targets)
        {
            DrawBox(frame, GetMiddle(battle.Fighters[target].Area.Place), new Vector2(0.9f), new Color(1f, 0.5f, 0.2f));
        }

        if (chooser.Tile is GridPlace tile)
        {
            DrawBox(frame, GetMiddle(tile), new Vector2(0.75f), Color.White);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("chosen", chooser.Fighter?.Name ?? "nobody");
        state.Add("action", chooser.Action ?? "none");
        state.Add("refusal", chooser.Refusal);
        state.AddList("effects", chooser.Forecast?.Effects ?? [], (item, effect) =>
        {
            item.Add("fighter", battle.Fighters[effect.Fighter].Name);
            item.Add("healthAfter", effect.HealthAfter);
        });
        state.AddList("events", events, (item, happened) => item.Add("kind", happened.Kind));
        battle.ReportState(state.AddGroup("battle"));
    }

    private static Vector2 GetMiddle(GridPlace tile)
    {
        return new Vector2(tile.Column + 0.5f, tile.Row + 0.5f);
    }

    private void DrawBox(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.Draw(new Sprite(white!) { Position = new Vector3(middle, 0f), Size = size, Tint = color });
    }
}
