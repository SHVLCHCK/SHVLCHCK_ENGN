// 261231_code
// 261231_documentation
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Grids;

namespace Shvlchck.Games.Spaces.Fights.OnAGrid;

/// <summary>Two blue blocks fight against red ones in turns. The engine has the rules, and its opponent plays the red side.</summary>
internal sealed class GridFightSpace : ISpace
{
    private readonly SpaceTools tools;
    private readonly GridFightFile file;
    private readonly FightersFile fighters;
    private readonly BattleFile battleFile;
    private readonly GridFightPainter painter;
    private readonly Camera camera;
    private readonly Dictionary<string, Sound> attackSounds;
    private readonly Sound hitSound;
    private readonly Sound beatenSound;
    private int shownCommands;
    private int stepsToShow;
    private int stepsShown;

    public GridFightSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(GridFightFile.FileName, GridFightFile.Format);
        fighters = FightersFile.Load(tools.Data, GridFightFile.FightersFileName);
        battleFile = BattleFile.Load(tools.Data, GridFightFile.BattleFileName, fighters);
        BeginBattle();

        camera = SpaceMaps.CreateStillCamera(Battle.Columns, Battle.Rows, file.TilesAround);
        painter = new GridFightPainter(tools.Blocks);
        attackSounds = file.AttackSounds.ToDictionary(sound => sound.Key, sound => Sound.Load(tools.Data, sound.Value));
        hitSound = Sound.Load(tools.Data, file.HitSound);
        beatenSound = Sound.Load(tools.Data, file.BeatenSound);
    }

    /// <summary>Whose turn it is, and what each side does. It also lets the opponent think.</summary>
    public BattleTurns Turns { get; private set; }

    public Battle Battle => Turns.Battle;

    /// <summary>Whether the last command is still being shown. The rules did it at once.</summary>
    public bool IsShowing => stepsShown < stepsToShow;

    public string TopText
    {
        get
        {
            if (Turns.AreOver && !IsShowing)
            {
                return Battle.Winner == BattleSide.Heroes ? file.Texts.Won : file.Texts.Lost;
            }

            if (Battle.Turn != BattleSide.Heroes)
            {
                return file.Texts.TheirTurn;
            }

            string top = file.Texts.YourTurn.Fill(("round", Battle.Round), ("last", Battle.Aim.LastRound));
            return Turns.Chooser.Action is string attack ? $"{top}\n{DescribeAttack(attack)}" : top;
        }
    }

    public string HelpText => Turns.AreOver ? file.Texts.HelpAtEnd : file.Texts.Help;

    public void Step(InputState input)
    {
        if (Turns.AreOver && !IsShowing && input.WasPressed("choose"))
        {
            BeginBattle();
            return;
        }

        stepsShown++;

        // The opponent thinks a little in each step, also while something is shown, so the picture never stops.
        Turns.Step(ReadChoice(input), 1f / tools.StepsPerSecond, IsShowing);

        if (Turns.DoneCount != shownCommands)
        {
            Show();
        }
    }

    public void Draw(Frame frame, float blend)
    {
        frame.UseCamera(camera);
        float share = IsShowing ? Math.Min((stepsShown + blend) / stepsToShow, 1f) : 1f;
        painter.Draw(frame, Turns, share);
    }

    public void ReportState(GameState state)
    {
        state.Add("chosen", Turns.Chooser.Fighter?.Name);
        state.Add("attack", Turns.Chooser.Action);
        state.Add("tile", Turns.Chooser.Tile?.ToString());
        state.Add("isShowing", IsShowing);
        Battle.ReportState(state.AddGroup("battle"));
    }

    [MemberNotNull(nameof(Turns))]
    private void BeginBattle()
    {
        Turns = new BattleTurns(new Battle(fighters, battleFile), file.Pointing, tools.Random);
        (shownCommands, stepsToShow) = (0, 0);
    }

    private BattleChooserInput ReadChoice(InputState input)
    {
        return new BattleChooserInput
        {
            Pointer = new GridPointerInput
            {
                StepsRight = (input.IsDown("move-right") ? 1 : 0) - (input.IsDown("move-left") ? 1 : 0),
                StepsUp = (input.IsDown("move-up") ? 1 : 0) - (input.IsDown("move-down") ? 1 : 0),
                MousePlace = input.MousePosition is Vector2 mouse && camera.ScreenToWorld(mouse, input.ScreenSize) is Vector3 place
                    ? new Vector2(place.X, place.Y)
                    : null,
                IsMouseUsed = input.HasMouseMoved || input.WasPressed("menu-click"),
            },
            IsConfirmed = input.WasPressed("choose"),
            IsCancelled = input.WasPressed("take-back"),
            StepsToAction = input.WasPressed("next-attack") ? 1 : 0,
            EndsTurn = input.WasPressed("end-turn"),
        };
    }

    /// <summary>The rules are done at once. This plays the sounds and says how long the picture needs to show what happened.</summary>
    private void Show()
    {
        bool hasGone = Turns.Events.Any(one => one.Kind == BattleEventKind.Went);
        float seconds = hasGone ? file.SecondsPerTile * (Turns.Way.Count - 1) : file.SecondsPerAction;
        stepsToShow = (int)(seconds * tools.StepsPerSecond);
        (shownCommands, stepsShown) = (Turns.DoneCount, 0);

        foreach (BattleEvent one in Turns.Events)
        {
            Sound? sound = one.Kind switch
            {
                BattleEventKind.Acted => attackSounds.GetValueOrDefault(one.Name!),
                BattleEventKind.LostHealth => hitSound,
                BattleEventKind.WentOut => beatenSound,
                _ => null,
            };

            if (sound is not null)
            {
                tools.Mixer.PlayEffect(sound);
            }
        }
    }

    private string DescribeAttack(string attack)
    {
        // The engine plays the choice in thought, so the number is right before anything happens.
        int damage = Turns.Chooser.Forecast?.Effects.Sum(effect => effect.HealthBefore - effect.HealthAfter) ?? 0;
        return (damage > 0 ? file.Texts.AttackWithDamage : file.Texts.Attack)
            .Fill(("attack", file.AttackNames.GetValueOrDefault(attack, attack)), ("damage", damage));
    }
}
