// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Battles;

/// <summary>Writes a battle down and reads it again. What does not fit any more is refused, because the files can have changed.</summary>
internal static class SavedBattleReader
{
    public static SavedBattle Write(BattleState state)
    {
        return new SavedBattle
        {
            Level = state.Setup.Level,
            Round = state.Round,
            Turn = state.Turn,
            Fighters = [.. Enumerable.Range(0, state.FighterCount).Select(fighter => Write(state, fighter))],
        };
    }

    /// <summary>Puts what was written down into a battle that has just begun.</summary>
    public static void Read(SavedBattle saved, BattleState state)
    {
        string[] names = [.. state.Setup.Fighters.Select(fighter => fighter.Name)];

        if (!saved.Fighters.Select(fighter => fighter.Name).SequenceEqual(names))
        {
            throw Refuse("Other fighters take part in this battle now");
        }

        if (saved.Round < 1 || saved.Round > state.Setup.Aim.LastRound + 1)
        {
            throw Refuse($"It is in round {saved.Round}, but the battle has {state.Setup.Aim.LastRound}");
        }

        state.Round = saved.Round;
        state.Turn = saved.Turn;

        for (int fighter = 0; fighter < saved.Fighters.Count; fighter++)
        {
            Read(saved.Fighters[fighter], state, fighter);
        }

        ThrowIfPlacesAreWrong(state);
        state.OccupyAll();
    }

    private static SavedFighter Write(BattleState state, int fighter)
    {
        FighterState who = state[fighter];
        ActionSetup[] actions = state.Setup.Fighters[fighter].Actions;
        return new SavedFighter
        {
            Name = state.Setup.Fighters[fighter].Name,
            Health = who.Health,
            IsWaiting = who.IsWaiting,
            Column = who.Place.Column,
            Row = who.Place.Row,
            ColumnBefore = who.PlaceBefore.Column,
            RowBefore = who.PlaceBefore.Row,
            HasGone = who.HasGone,
            HasRun = who.HasRun,
            IsFinished = who.IsFinished,
            Conditions = Enumerable.Range(0, state.Setup.Conditions.Length).Where(condition => state.GetTurnsLeft(fighter, condition) > 0)
                .ToDictionary(condition => state.Setup.ConditionNames[condition], condition => state.GetTurnsLeft(fighter, condition)),
            UsesLeft = Enumerable.Range(0, actions.Length).Where(action => actions[action].Action.Uses is not null)
                .ToDictionary(action => actions[action].Name, action => state.GetUsesLeft(fighter, action)),
        };
    }

    private static void Read(SavedFighter saved, BattleState state, int fighter)
    {
        FighterSetup setup = state.Setup.Fighters[fighter];

        if (saved.Health < 0 || saved.Health > setup.Kind.Health)
        {
            throw Refuse($"The {saved.Name} has {saved.Health} health in it, but can have {setup.Kind.Health} at the most");
        }

        state[fighter] = new FighterState
        {
            Place = new GridPlace(saved.Column, saved.Row),
            PlaceBefore = new GridPlace(saved.ColumnBefore, saved.RowBefore),
            Health = saved.Health,
            IsWaiting = saved.IsWaiting,
            HasGone = saved.HasGone,
            HasRun = saved.HasRun,
            IsFinished = saved.IsFinished,
        };

        foreach ((string name, int turns) in saved.Conditions)
        {
            int condition = Array.IndexOf(state.Setup.ConditionNames, name);

            if (condition < 0 || turns < 0)
            {
                throw Refuse($"There is no condition '{name}' that lasts {turns} turns");
            }

            state.SetTurnsLeft(fighter, condition, turns);
        }

        foreach ((string name, int uses) in saved.UsesLeft)
        {
            int action = BattleRules.FindAction(state, fighter, name);

            if (action < 0 || uses < 0 || uses > (setup.Actions[action].Action.Uses ?? 0))
            {
                throw Refuse($"The {saved.Name} cannot do '{name}' {uses} more times");
            }

            state.SetUsesLeft(fighter, action, uses);
        }
    }

    private static void ThrowIfPlacesAreWrong(BattleState state)
    {
        HashSet<GridPlace> taken = [];

        for (int fighter = 0; fighter < state.FighterCount; fighter++)
        {
            if (!state[fighter].IsHere)
            {
                continue;
            }

            GridArea area = state.GetArea(fighter);
            string name = state.Setup.Fighters[fighter].Name;

            if (!state.Setup.Map.HasRoom(area) || !state.Setup.Map.HasRoom(area with { Place = state[fighter].PlaceBefore }))
            {
                throw Refuse($"The {name} would stand in a wall or outside the map");
            }

            for (int index = 0; index < area.TileCount; index++)
            {
                if (!taken.Add(area.GetTile(index)))
                {
                    throw Refuse($"The {name} would stand on somebody else");
                }
            }
        }
    }

    private static ShvlchckException Refuse(string reason)
    {
        return new ShvlchckException(
            BattleErrorCodes.WrongSavedBattle,
            $"The battle that was written down does not fit any more. {reason}. Begin the battle anew, or put the files back as they were.");
    }
}
