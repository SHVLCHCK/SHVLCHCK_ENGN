// 261230_code
// 261230_documentation
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Games.CommonGround.Yard;

/// <summary>What the player wants in one step.</summary>
/// <param name="Choice">What they do in the battle.</param>
/// <param name="StepsToLevel">1 for a harder battle, -1 for an easier one, and 0 for neither.</param>
internal readonly record struct YardWish(BattleChooserInput Choice, int StepsToLevel);

/// <summary>
/// The rules of the yard: a battle of three villagers, whose turns the player chooses and whose enemies the computer plays. All rules of the
/// battle itself are in the engine and in the files.
/// </summary>
internal sealed class YardField
{
    public const string FightersFileName = "yard/fighters.json";
    public const string BattleFileName = "yard/battle.json";

    private readonly RandomNumbers random;
    private readonly GridPointerSettings pointing;
    private readonly Queue<BattleCommand> waiting = [];
    private BattleOpponent opponent;

    public YardField(GameData data, GridPointerSettings pointing, RandomNumbers random)
    {
        this.random = random;
        this.pointing = pointing;
        Fighters = FightersFile.Load(data, FightersFileName);
        File = BattleFile.Load(data, BattleFileName, Fighters);
        (Battle, Chooser, opponent) = Create(BattleLevel.Normal);
    }

    public FightersFile Fighters { get; }

    public BattleFile File { get; }

    public Battle Battle { get; private set; }

    public BattleChooser Chooser { get; private set; }

    /// <summary>Whether the other side is about to do something.</summary>
    public bool IsRaidersTurn => !IsChoosingLevel && Battle.End == BattleEnd.None && Battle.Turn != BattleSide.Heroes;

    /// <summary>Whether the player chooses a level, before the first battle and after each one.</summary>
    public bool IsChoosingLevel { get; private set; } = true;

    /// <summary>Whether the computer thinks. The game goes on meanwhile.</summary>
    public bool IsThinking { get; private set; }

    /// <summary>Counts the battles, so that the picture notices a new one.</summary>
    public int BattleNumber { get; private set; } = 1;

    /// <summary>Counts what was done, so that others notice a change.</summary>
    public int DoneCount { get; private set; }

    /// <summary>What happened in the last step, in its order.</summary>
    public IReadOnlyList<BattleEvent> Events { get; private set; } = [];

    /// <summary>The way of whoever went in the last step.</summary>
    public List<GridPlace> Way { get; } = [];

    /// <param name="wish">What the player wants.</param>
    /// <param name="seconds">How long the step is.</param>
    /// <param name="isShowing">Whether the picture still shows what happened before. Then nothing new happens.</param>
    public void Step(in YardWish wish, float seconds, bool isShowing)
    {
        Events = [];

        if (isShowing || (waiting.Count == 0 && (IsChoosingLevel || Battle.End != BattleEnd.None)))
        {
            // The pointer moves on, but a button counts only when the player can see what it does.
            Chooser.Step(new BattleChooserInput { Pointer = wish.Choice.Pointer }, seconds);

            if (!isShowing)
            {
                ChooseLevel(wish);
            }
            else if (Battle.End == BattleEnd.None && !Chooser.IsTurn)
            {
                // The computer thinks while the player still watches, so that nobody waits for it.
                Think();
            }

            return;
        }

        if (waiting.Count == 0 && Chooser.IsTurn)
        {
            AddAll(Chooser.Step(wish.Choice, seconds));
        }
        else
        {
            Chooser.Step(new BattleChooserInput { Pointer = wish.Choice.Pointer }, seconds);
            Think();
        }

        if (waiting.TryDequeue(out BattleCommand command))
        {
            Do(command);
        }
    }

    private void ChooseLevel(in YardWish wish)
    {
        bool isBegun = IsChoosingLevel && wish.Choice.IsConfirmed;
        int level = Math.Clamp((int)Battle.Level + (IsChoosingLevel ? wish.StepsToLevel : 0), 0, (int)BattleLevel.Hard);

        // The battle that is over stays in the picture until the next one begins.
        if (level != (int)Battle.Level || (isBegun && Battle.End != BattleEnd.None))
        {
            (Battle, Chooser, opponent) = Create((BattleLevel)level);
            BattleNumber++;
        }

        IsChoosingLevel = !isBegun;
    }

    private void Think()
    {
        if (waiting.Count > 0)
        {
            return;
        }

        if (!IsThinking)
        {
            opponent.Begin();
            IsThinking = true;
        }

        opponent.Step();

        if (opponent.IsReady)
        {
            IsThinking = false;
            AddAll(opponent.Commands);
        }
    }

    private void AddAll(IReadOnlyList<BattleCommand> commands)
    {
        foreach (BattleCommand command in commands)
        {
            waiting.Enqueue(command);
        }
    }

    private void Do(BattleCommand command)
    {
        Way.Clear();

        if (command.Kind == BattleCommandKind.Go)
        {
            Battle.CopyWay(command.Fighter, command.Place, Way);
        }

        Events = Battle.Do(command);
        DoneCount++;
    }

    private (Battle Battle, BattleChooser Chooser, BattleOpponent Opponent) Create(BattleLevel level)
    {
        Battle battle = new(Fighters, File, level);
        return (battle, new BattleChooser(battle, pointing), new BattleOpponent(battle, random));
    }
}
