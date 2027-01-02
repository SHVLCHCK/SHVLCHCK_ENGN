// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.BattleViews;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Grids;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A battle in turns with pictures of the library: a smith and a beekeeper keep rats out of a barnyard.</summary>
internal sealed class BarnGame(GameStart start) : Game, IDisposable
{
    private readonly BarnLook look = start.Data.Read(BarnLook.FileName, BarnLook.Format);
    private BattleTurns? turns;
    private BattlePicture? picture;
    private BattleWords? words;
    private BattleSounds? sounds;

    protected override void Load(GameDevices devices)
    {
        int stepsPerSecond = start.Data.ReadGameFile().StepsPerSecond;
        FightersFile fighters = FightersFile.Load(start.Data, "fighters.json");
        BattleFile file = BattleFile.Load(start.Data, "battle.json", fighters);
        Battle battle = new(fighters, file, BattleLevel.Normal);

        turns = new BattleTurns(battle, look.Pointing, start.Random);
        picture = new BattlePicture(start.Data, look.Battle, BarnLook.FileName, "ground.json", file, battle, devices.Graphics, stepsPerSecond);
        words = new BattleWords(look.Texts, look.Battle, BarnLook.FileName);
        sounds = new BattleSounds(start.Data, look.Sounds, devices.Mixer);
    }

    protected override void Update(StepTime time, InputState input)
    {
        // The rules decide at once. They wait here until the picture has shown it.
        turns!.Step(ReadChoice(input), time.StepSeconds, picture!.Show.IsShowing);
        picture.Step(turns.Events, turns.Way);

        foreach (BattleEvent begun in picture.Show.Begun)
        {
            sounds!.Play(begun);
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
                MousePlace = input.MousePosition is Vector2 pixel ? picture!.FindPlace(pixel, input.ScreenSize) : null,
                IsMouseUsed = input.HasMouseMoved || input.WasPressed("menu-click"),
            },
            IsConfirmed = input.WasPressed("choose"),
            IsCancelled = input.WasPressed("back"),
            StepsToAction = input.WasPressed("next-action") ? 1 : 0,
            StepsToFighter = input.WasPressed("next-person") ? 1 : 0,
            EndsTurn = input.WasPressed("end-turn"),
        };
    }

    protected override void Draw(Frame frame)
    {
        picture!.Draw(frame, turns!.Chooser, frame.Blend);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("isShowing", picture!.Show.IsShowing);
        state.Add("top", words!.WriteTop(turns!.Battle, isChoosingLevel: false));
        state.Add("choice", words.WriteChoice(turns.Battle, turns.Chooser, turns.DoneCount));
        turns.Battle.ReportState(state.AddGroup("battle"));
    }

    public void Dispose()
    {
        picture?.Dispose();
    }
}
