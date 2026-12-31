// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>
/// A battle in turns on a grid. It knows the rules and draws nothing: the game asks what is possible and what would come of it, gives a
/// <see cref="BattleCommand"/>, and shows the events that come back.
/// </summary>
/// <remarks>
/// Within a turn, the fighters of a side act in any order. Each of them can go once and then do one action. When nobody of a side can do
/// anything more, the turn passes by itself. There is no chance, so everything happens exactly as <see cref="Foresee"/> says.
/// </remarks>
public sealed class Battle
{
    private readonly BattleRules rules;

    /// <summary>A second situation, in which things are tried out.</summary>
    private readonly BattleState rehearsal;
    private readonly List<(GridPlace Place, bool IsRun)> places = [];

    /// <summary>Begins a battle.</summary>
    /// <param name="fighters">Who can fight, from <see cref="FightersFile.Load"/>.</param>
    /// <param name="battle">The battle, from <see cref="BattleFile.Load"/> with the same fighters.</param>
    /// <param name="level">How hard it is.</param>
    public Battle(FightersFile fighters, BattleFile battle, BattleLevel level = BattleLevel.Normal)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(battle);
        Setup = new BattleSetup(fighters, battle, level);
        State = new BattleState(Setup);
        rehearsal = State.Copy();
        rules = new BattleRules(Setup.Map);
        Fighters = [.. Setup.Fighters.Select((_, number) => new BattleFighter(this, number))];
    }

    /// <summary>Gets how hard the battle is.</summary>
    public BattleLevel Level => Setup.Level;

    /// <summary>Gets what the battle is about.</summary>
    public BattleAim Aim => Setup.Aim;

    /// <summary>Gets how many tiles the map is wide.</summary>
    public int Columns => Setup.Map.Columns;

    /// <summary>Gets how many tiles the map is high.</summary>
    public int Rows => Setup.Map.Rows;

    /// <summary>Gets the number of the round, from 1 to the last one.</summary>
    public int Round => Math.Min(State.Round, Aim.LastRound);

    /// <summary>Gets the side whose turn it is.</summary>
    public BattleSide Turn => State.Turn;

    /// <summary>Gets why the battle is over, or <see cref="BattleEnd.None"/> while it goes on.</summary>
    public BattleEnd End => BattleRules.FindEnd(State);

    /// <summary>Gets who has won, or null while the battle goes on.</summary>
    public BattleSide? Winner => BattleRules.FindWinner(End);

    /// <summary>
    /// Gets everybody who takes part on this level, also those who are out or come later. The place in the list is the number of the fighter.
    /// </summary>
    public IReadOnlyList<BattleFighter> Fighters { get; }

    internal BattleSetup Setup { get; }

    internal BattleState State { get; }

    /// <summary>Counts how often something was done, so that others notice that the situation is another one.</summary>
    internal int ChangeCount { get; private set; }

    /// <summary>Goes on with a battle that was written down.</summary>
    /// <param name="fighters">The same fighters as before.</param>
    /// <param name="battle">The same battle as before.</param>
    /// <param name="saved">What <see cref="Save"/> gave.</param>
    /// <returns>The battle.</returns>
    /// <exception cref="ShvlchckException">Thrown when what was written down does not fit this battle any more. The message says why.</exception>
    public static Battle Continue(FightersFile fighters, BattleFile battle, SavedBattle saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        Battle continued = new(fighters, battle, saved.Level);
        SavedBattleReader.Read(saved, continued.State);
        return continued;
    }

    /// <summary>Writes the battle down, so that it can go on later. It can be a part of a saved game.</summary>
    /// <returns>Everything that can change in the battle.</returns>
    public SavedBattle Save()
    {
        return SavedBattleReader.Write(State);
    }

    /// <summary>Says whether a command is allowed now.</summary>
    /// <param name="command">The command.</param>
    /// <returns>The reason why not, or <see cref="BattleRefusal.None"/>.</returns>
    public BattleRefusal Check(BattleCommand command)
    {
        return rules.Check(State, command);
    }

    /// <summary>
    /// Says exactly what some commands would do, one after the other, without doing them. It stops before the turn passes to the other side, unless
    /// one of them ends the turn.
    /// </summary>
    /// <param name="commands">The commands, such as going somewhere and doing an action there.</param>
    /// <returns>What would happen, or why it is not allowed.</returns>
    public BattleForecast Foresee(params ReadOnlySpan<BattleCommand> commands)
    {
        rehearsal.CopyFrom(State);
        List<BattleEvent> events = [];
        rehearsal.Events = events;

        foreach (BattleCommand command in commands)
        {
            BattleRefusal refusal = rules.Check(rehearsal, command);

            if (refusal != BattleRefusal.None)
            {
                return new BattleForecast(refusal, [], []);
            }

            rules.DoOnly(rehearsal, command);
        }

        return new BattleForecast(BattleRefusal.None, events, BattleEffect.FindAll(State, rehearsal));
    }

    /// <summary>Does something. When nobody of the side can do anything more, the other side begins its turn.</summary>
    /// <param name="command">The command. <see cref="Check"/> must allow it.</param>
    /// <returns>What happened, in its order.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the command is not allowed. Nothing has changed then.</exception>
    public IReadOnlyList<BattleEvent> Do(BattleCommand command)
    {
        BattleRefusal refusal = Check(command);

        if (refusal != BattleRefusal.None)
        {
            throw new InvalidOperationException($"The rules do not allow {command}, because of {refusal}. Ask Check first.");
        }

        List<BattleEvent> events = [];
        State.Events = events;
        rules.DoOnly(State, command);
        BattleRules.PassTurnWhenFinished(State);
        State.Events = null;
        ChangeCount++;
        return events;
    }

    /// <summary>Lists every command that is allowed now, always in the same order.</summary>
    /// <returns>The commands. The list is empty when the battle is over.</returns>
    public IReadOnlyList<BattleCommand> ListCommands()
    {
        if (End != BattleEnd.None)
        {
            return [];
        }

        List<BattleCommand> commands = [];

        for (int fighter = 0; fighter < State.FighterCount; fighter++)
        {
            if (BattleRules.CheckFighter(State, fighter) == BattleRefusal.None)
            {
                AddCommandsOf(fighter, commands);
            }
        }

        commands.Add(BattleCommand.EndTurn());
        return commands;
    }

    /// <summary>Lists where a fighter can go now, the nearest first.</summary>
    /// <param name="fighter">The number of the fighter.</param>
    /// <param name="found">The list. What was in it is gone. It stays empty when the fighter cannot go.</param>
    public void ListPlaces(int fighter, List<BattlePlace> found)
    {
        ArgumentNullException.ThrowIfNull(found);
        found.Clear();

        if (End != BattleEnd.None)
        {
            return;
        }

        rules.ListPlaces(State, fighter, places);

        foreach ((GridPlace place, bool isRun) in places)
        {
            found.Add(new BattlePlace(place, isRun));
        }
    }

    /// <summary>Finds the way that a fighter takes to a place.</summary>
    /// <param name="fighter">The number of the fighter.</param>
    /// <param name="place">One of the places of <see cref="ListPlaces"/>.</param>
    /// <param name="way">The list for the way, from where the fighter stands to the place, with both. What was in it is gone.</param>
    public void CopyWay(int fighter, GridPlace place, List<GridPlace> way)
    {
        rules.CopyWay(State, fighter, place, way);
    }

    /// <summary>Finds who stands on a tile.</summary>
    /// <param name="tile">Any tile, also one outside the map.</param>
    /// <returns>The fighter, or null when nobody stands there.</returns>
    public BattleFighter? FindFighterAt(GridPlace tile)
    {
        int fighter = State.FindFighterAt(tile);
        return fighter == BattleState.Nobody ? null : Fighters[fighter];
    }

    /// <summary>Says what the file has for a tile.</summary>
    /// <param name="tile">A tile of the map.</param>
    /// <returns>What the legend says about it.</returns>
    /// <exception cref="ArgumentException">Thrown when the tile is outside the map.</exception>
    public BattleTile GetTile(GridPlace tile)
    {
        return Setup.Map.Contains(tile)
            ? Setup.Map.GetTile(tile)
            : throw new ArgumentException($"{tile} is not in the map of {Columns} by {Rows} tiles.", nameof(tile));
    }

    /// <summary>Writes the whole battle into the state of a game, for somebody who cannot see the picture.</summary>
    /// <param name="state">The state, or a group of it.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        BattleReport.Write(this, state);
    }

    private void AddCommandsOf(int fighter, List<BattleCommand> commands)
    {
        rules.ListPlaces(State, fighter, places);
        commands.AddRange(places.Select(place => BattleCommand.Go(fighter, place.Place)));
        ActionSetup[] actions = Setup.Fighters[fighter].Actions;

        for (int action = 0; action < actions.Length; action++)
        {
            for (int target = 0; target < State.FighterCount; target++)
            {
                if (BattleRules.CheckAct(State, fighter, action, target) == BattleRefusal.None)
                {
                    commands.Add(BattleCommand.Act(fighter, actions[action].Name, target));
                }
            }
        }

        commands.Add(BattleCommand.Finish(fighter));

        if (Check(BattleCommand.TakeBack(fighter)) == BattleRefusal.None)
        {
            commands.Add(BattleCommand.TakeBack(fighter));
        }
    }
}

/// <summary>A tile where a fighter can go.</summary>
/// <param name="Place">The tile.</param>
/// <param name="IsRun">Whether the fighter has to run there, and can do nothing else in this turn.</param>
public readonly record struct BattlePlace(GridPlace Place, bool IsRun);
