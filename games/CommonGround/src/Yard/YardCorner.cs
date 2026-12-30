// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Graphics;
using Shvlchck.Grids;

namespace Shvlchck.Games.CommonGround.Yard;

/// <summary>The yard: a battle in turns on a map with tiles. It connects the rules to the player.</summary>
internal sealed class YardCorner : ICorner
{
    /// <summary>A stick counts as a direction from this strength on.</summary>
    private const float DirectionStrength = 0.5f;

    private readonly CornerTools tools;
    private readonly YardPicture picture;
    private readonly BattleWords words;
    private readonly Dictionary<string, Sound> soundsOfActions;
    private readonly Dictionary<string, Sound> soundsOfEvents;
    private readonly Sound wonSound;
    private readonly Sound lostSound;

    public YardCorner(CornerTools tools)
    {
        this.tools = tools;
        YardLook look = tools.Data.Read(YardLook.FileName, YardLook.Format);
        Field = new YardField(tools.Data, look.Pointing, tools.Random);
        picture = new YardPicture(tools, Field, look);
        words = new BattleWords(look.Texts, look.Figures, look.Conditions);
        soundsOfActions = look.Sounds.Actions.ToDictionary(sound => sound.Key, sound => Sound.Load(tools.Data, sound.Value));
        soundsOfEvents = look.Sounds.Events.ToDictionary(sound => sound.Key, sound => Sound.Load(tools.Data, sound.Value));
        wonSound = Sound.Load(tools.Data, look.Sounds.Won);
        lostSound = Sound.Load(tools.Data, look.Sounds.Lost);
    }

    public YardField Field { get; }

    /// <summary>A battle can be won early or with everybody well, so no single number says how good it was.</summary>
    public CornerResult? Result => null;

    public bool IsWon => Field.Battle.Winner == BattleSide.Heroes;

    public void Step(InputState input)
    {
        BattleChooserInput choice = new()
        {
            Pointer = new GridPointerInput
            {
                StepsRight = GetDirection(input, "move-right", "move-left"),
                StepsUp = GetDirection(input, "move-up", "move-down"),
                MousePlace = input.MousePosition is Vector2 pixel ? picture.FindPlace(pixel, input.ScreenSize) : null,
                IsMouseUsed = input.HasMouseMoved || input.WasPressed("menu-click"),
            },
            IsConfirmed = input.WasPressed("choose"),
            IsCancelled = input.WasPressed("back"),
            StepsToAction = GetSteps(input),
            StepsToFighter = input.WasPressed("next-person") ? 1 : 0,
            EndsTurn = input.WasPressed("end-turn"),
        };
        Field.Step(new YardWish(choice, GetSteps(input)), 1f / tools.StepsPerSecond, picture.Show.IsShowing);
        picture.Step();
        tools.Music.SetMood(CornerMusic.Fight, Field.IsRaidersTurn);

        foreach (BattleEvent begun in picture.Show.Begun)
        {
            PlaySound(begun);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        picture.Draw(frame, blend);
        tools.Help.Draw(frame, tools.Help.NameControls(words.WriteTop(Field.Battle, Field.IsChoosingLevel)), isAtTop: true);

        if (!Field.IsChoosingLevel && Field.Chooser.IsTurn && !picture.Show.IsShowing)
        {
            tools.Help.Draw(frame, tools.Help.NameControls(words.WriteChoice(Field.Battle, Field.Chooser, Field.DoneCount)), isAtTop: false);
        }
    }

    public void ReportState(GameState state)
    {
        GameState yard = state.AddGroup("yard");
        yard.Add("isChoosingLevel", Field.IsChoosingLevel);
        yard.Add("isThinking", Field.IsThinking);
        yard.Add("isShowing", picture.Show.IsShowing);
        yard.Add("top", words.WriteTop(Field.Battle, Field.IsChoosingLevel));
        yard.Add("choice", words.WriteChoice(Field.Battle, Field.Chooser, Field.DoneCount));
        yard.Add("chosen", Field.Chooser.Fighter?.Name);

        if (Field.Chooser.Tile is GridPlace tile)
        {
            yard.Add("column", tile.Column);
            yard.Add("row", tile.Row);
        }

        Field.Battle.ReportState(yard.AddGroup("battle"));
    }

    public void Dispose()
    {
        picture.Dispose();
    }

    private void PlaySound(in BattleEvent begun)
    {
        if (begun.Kind == BattleEventKind.Ended)
        {
            bool isWon = begun.Side == BattleSide.Heroes;
            CornerMusic.PlayEnd(tools, isWon ? CornerMusic.Won : CornerMusic.Lost, isWon ? wonSound : lostSound);
        }
        else if ((begun.Kind == BattleEventKind.Acted && soundsOfActions.TryGetValue(begun.Name!, out Sound? sound))
            || soundsOfEvents.TryGetValue(BattleWords.ToKey(begun.Kind), out sound))
        {
            tools.Mixer.PlayEffect(sound);
        }
    }

    private static int GetSteps(InputState input)
    {
        return (input.WasPressed("more") ? 1 : 0) - (input.WasPressed("fewer") ? 1 : 0);
    }

    private static int GetDirection(InputState input, string more, string less)
    {
        return (input.GetStrength(more) >= DirectionStrength ? 1 : 0) - (input.GetStrength(less) >= DirectionStrength ? 1 : 0);
    }
}
