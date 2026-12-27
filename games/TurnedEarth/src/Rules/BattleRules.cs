// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>
/// The rules of a battle: which commands are allowed, what each one will do, and doing it. Everything uses whole numbers, and there
/// is no chance.
/// </summary>
/// <remarks>
/// It keeps room to work in, so that it makes no garbage. One of them serves any number of copies of a battle, but only one thread.
/// </remarks>
internal sealed class BattleRules
{
    private readonly BattleSetup setup;
    private readonly GridWays ways;

    public BattleRules(BattleSetup setup)
    {
        this.setup = setup;
        ways = new GridWays(setup.Map.Columns, setup.Map.Rows);
    }

    /// <summary>Says whether a command is allowed.</summary>
    /// <returns>The reason why not, or <see cref="Refusal.None"/>.</returns>
    public Refusal Check(Battle battle, BattleCommand command)
    {
        if (battle.Winner is not null)
        {
            return Refusal.BattleIsOver;
        }

        if (command.Kind == CommandKind.EndTurn)
        {
            return Refusal.None;
        }

        Refusal refusal = CheckPiece(battle, command.Piece);

        if (refusal != Refusal.None)
        {
            return refusal;
        }

        return command.Kind switch
        {
            CommandKind.Go => CheckGo(battle, command.Piece, command.Place),
            CommandKind.Strike => CheckStrike(battle, command.Piece, battle.GetPiece(command.Piece).Place, command.Target),
            CommandKind.Finish => Refusal.None,
            CommandKind.TakeBack => CheckTakeBack(battle, command.Piece),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command.Kind, "There is no such kind of command."),
        };
    }

    /// <summary>Does what a command says. When everybody of a side has finished, the other side begins its turn by itself.</summary>
    /// <exception cref="InvalidOperationException">Thrown when the command is not allowed. Nothing has changed then.</exception>
    public void Do(Battle battle, BattleCommand command)
    {
        Refusal refusal = Check(battle, command);

        if (refusal != Refusal.None)
        {
            throw new InvalidOperationException($"The rules do not allow {command}, because of {refusal}. Ask Check first.");
        }

        switch (command.Kind)
        {
            case CommandKind.Go:
                battle.Go(command.Piece, command.Place);
                break;

            case CommandKind.Strike:
                DoStrike(battle, command.Piece, command.Target);
                PassTurnWhenFinished(battle);
                break;

            case CommandKind.Finish:
                battle.Finish(command.Piece);
                PassTurnWhenFinished(battle);
                break;

            case CommandKind.TakeBack:
                battle.TakeBack(command.Piece);
                break;

            case CommandKind.EndTurn:
                battle.PassTurn();
                break;
        }
    }

    /// <summary>Lists every command that is allowed now, always in the same order.</summary>
    /// <param name="battle">The situation.</param>
    /// <param name="commands">The list. What was in it is gone.</param>
    public void ListCommands(Battle battle, List<BattleCommand> commands)
    {
        commands.Clear();

        if (battle.Winner is not null)
        {
            return;
        }

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            if (CheckPiece(battle, piece) == Refusal.None)
            {
                AddCommandsOf(battle, piece, commands);
            }
        }

        commands.Add(BattleCommand.EndTurn);
    }

    /// <summary>Lists where somebody can go now, the nearest first. It is empty when they cannot go.</summary>
    /// <param name="battle">The situation.</param>
    /// <param name="piece">Who goes.</param>
    /// <param name="places">The list. What was in it is gone.</param>
    public void ListPlaces(Battle battle, int piece, List<GridPlace> places)
    {
        places.Clear();

        if (battle.Winner is not null || CheckPiece(battle, piece) != Refusal.None || battle.GetPiece(piece).HasGone)
        {
            return;
        }

        FindWays(battle, piece);

        foreach (GridPlace place in ways.Reached)
        {
            if (place != battle.GetPiece(piece).Place && IsFree(battle, piece, place))
            {
                places.Add(place);
            }
        }
    }

    /// <summary>Finds the way that somebody takes to a place, and how many steps it takes.</summary>
    /// <param name="battle">The situation.</param>
    /// <param name="piece">Who goes.</param>
    /// <param name="place">Where to go. It must be one of <see cref="ListPlaces"/>.</param>
    /// <param name="way">The list for the way, with the first and the last place. What was in it is gone.</param>
    /// <returns>The number of steps.</returns>
    public int FindWay(Battle battle, int piece, GridPlace place, List<GridPlace> way)
    {
        FindWays(battle, piece);
        ways.CopyWay(place, way);
        return ways.GetSteps(place);
    }

    /// <summary>Says whether somebody could strike somebody else from a place, without asking whether they can get there.</summary>
    public Refusal CheckStrike(Battle battle, int striker, GridPlace from, int target)
    {
        if (target < 0 || target >= battle.PieceCount)
        {
            return Refusal.NobodyThere;
        }

        if (battle.GetSide(target) == battle.GetSide(striker))
        {
            return Refusal.TargetIsFriend;
        }

        if (battle.GetPiece(target).IsOut)
        {
            return Refusal.TargetIsOut;
        }

        GridArea strikerArea = new(from, battle.GetKind(striker).Size);
        return strikerArea.FindSideOf(battle.GetArea(target)) is null ? Refusal.TargetIsNotBeside : Refusal.None;
    }

    /// <summary>Says exactly what a blow will do.</summary>
    /// <param name="battle">The situation. It does not change.</param>
    /// <param name="striker">Who strikes.</param>
    /// <param name="from">Where they strike from. It can be a place where they are going first.</param>
    /// <param name="target">Who is struck. They must be right beside that place.</param>
    public BlowResult Foresee(Battle battle, int striker, GridPlace from, int target)
    {
        GridArea targetArea = battle.GetArea(target);
        GridDirection direction = new GridArea(from, battle.GetKind(striker).Size).FindSideOf(targetArea)
            ?? throw new ArgumentException("Nobody can strike somebody who is not right beside them.", nameof(target));

        Blow blow = battle.GetKind(striker).Blow;
        int heartsLeft = battle.GetPiece(target).Hearts;

        if (blow.Hearts >= heartsLeft)
        {
            return new BlowResult(heartsLeft, HeartsFromPush: 0, IsOut: true, PushedTo: null);
        }

        if (!blow.Pushes)
        {
            return new BlowResult(blow.Hearts, HeartsFromPush: 0, IsOut: false, PushedTo: null);
        }

        GridArea pushed = targetArea with { Place = targetArea.Place.Next(direction) };

        if (HasRoom(battle, target, striker, pushed))
        {
            return new BlowResult(blow.Hearts, HeartsFromPush: 0, IsOut: false, pushed.Place);
        }

        int heartsFromPush = Math.Min(setup.HeartsForPushAgainst, heartsLeft - blow.Hearts);
        return new BlowResult(blow.Hearts, heartsFromPush, IsOut: blow.Hearts + heartsFromPush == heartsLeft, PushedTo: null);
    }

    private static Refusal CheckPiece(Battle battle, int piece)
    {
        if (piece < 0 || piece >= battle.PieceCount)
        {
            return Refusal.NobodyThere;
        }

        PieceState state = battle.GetPiece(piece);
        return state.IsOut ? Refusal.IsOut
            : battle.GetSide(piece) != battle.Turn ? Refusal.NotTheirTurn
            : state.IsFinished ? Refusal.IsFinished
            : Refusal.None;
    }

    private static Refusal CheckTakeBack(Battle battle, int piece)
    {
        PieceState state = battle.GetPiece(piece);
        return !state.HasGone ? Refusal.HasNotGone
            : !IsFree(battle, piece, state.PlaceBefore) ? Refusal.PlaceIsTaken
            : Refusal.None;
    }

    private static void PassTurnWhenFinished(Battle battle)
    {
        if (battle.Winner is not null)
        {
            return;
        }

        for (int piece = 0; piece < battle.PieceCount; piece++)
        {
            if (CheckPiece(battle, piece) == Refusal.None)
            {
                return;
            }
        }

        battle.PassTurn();
    }

    /// <summary>Says whether nobody else stands where somebody would stand. It does not look at the ground.</summary>
    private static bool IsFree(Battle battle, int piece, GridPlace place)
    {
        GridArea area = new(place, battle.GetKind(piece).Size);

        for (int index = 0; index < area.TileCount; index++)
        {
            int other = battle.FindPieceAt(area.GetTile(index));

            if (other != Battle.Nobody && other != piece)
            {
                return false;
            }
        }

        return true;
    }

    private Refusal CheckGo(Battle battle, int piece, GridPlace place)
    {
        PieceState state = battle.GetPiece(piece);

        if (state.HasGone)
        {
            return Refusal.HasGone;
        }

        if (state.Place == place)
        {
            return Refusal.StandsThere;
        }

        FindWays(battle, piece);
        return !ways.IsReached(place) ? Refusal.OutOfReach
            : !IsFree(battle, piece, place) ? Refusal.PlaceIsTaken
            : Refusal.None;
    }

    private void DoStrike(Battle battle, int striker, int target)
    {
        BlowResult result = Foresee(battle, striker, battle.GetPiece(striker).Place, target);
        battle.TakeHearts(target, result.Hearts);

        if (result.PushedTo is GridPlace pushedTo)
        {
            battle.MoveTo(target, pushedTo);
        }

        battle.Finish(striker);
    }

    private void AddCommandsOf(Battle battle, int piece, List<BattleCommand> commands)
    {
        PieceState state = battle.GetPiece(piece);

        if (!state.HasGone)
        {
            FindWays(battle, piece);

            foreach (GridPlace place in ways.Reached)
            {
                if (place != state.Place && IsFree(battle, piece, place))
                {
                    commands.Add(BattleCommand.Go(piece, place));
                }
            }
        }

        for (int target = 0; target < battle.PieceCount; target++)
        {
            if (CheckStrike(battle, piece, state.Place, target) == Refusal.None)
            {
                commands.Add(BattleCommand.Strike(piece, target));
            }
        }

        commands.Add(BattleCommand.Finish(piece));

        if (CheckTakeBack(battle, piece) == Refusal.None)
        {
            commands.Add(BattleCommand.TakeBack(piece));
        }
    }

    private void FindWays(Battle battle, int piece)
    {
        ways.Find(
            new GroundForSide(battle, battle.GetSide(piece)), battle.GetPiece(piece).Place, battle.GetKind(piece).Size, battle.GetKind(piece).Steps);
    }

    /// <summary>Says whether somebody who is pushed has room. Whoever strikes is never in the way, because they push away from themselves.</summary>
    private bool HasRoom(Battle battle, int pushed, int striker, GridArea area)
    {
        for (int index = 0; index < area.TileCount; index++)
        {
            GridPlace tile = area.GetTile(index);
            int other = battle.FindPieceAt(tile);

            if (setup.Map.IsClosed(tile) || (other != Battle.Nobody && other != pushed && other != striker))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The ground as somebody of one side finds it: they can go through friends, but not through the others.</summary>
    private readonly struct GroundForSide(Battle battle, Side side) : IGridGround
    {
        public int GetSteps(GridPlace tile)
        {
            int piece = battle.FindPieceAt(tile);
            return piece != Battle.Nobody && battle.GetSide(piece) != side
                ? GridWays.Closed
                : battle.Setup.Map.GetGround(tile).Steps;
        }
    }
}
