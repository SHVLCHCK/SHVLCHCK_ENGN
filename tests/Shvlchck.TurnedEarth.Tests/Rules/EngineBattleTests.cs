// 261230_code
// 261230_documentation
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Grids;
using EngineBattle = Shvlchck.Battles.Battle;
using EngineCommand = Shvlchck.Battles.BattleCommand;

namespace Shvlchck.TurnedEarth.Tests.Rules;

/// <summary>
/// Compares the battles of the engine with those of this game, on the map of the mill. Both play the same commands, with everybody of the mill
/// where chance puts them. They must allow the same ways and blows, and end up the same. Digging, grain and hidden areas are only in this game.
/// </summary>
public sealed class EngineBattleTests
{
    private const int BattleCount = 60;
    private const int MostRounds = 25;

    private static readonly Dictionary<string, string> ActionsOfPieces = new()
    {
        ["heroine"] = "shovel",
        ["smith"] = "hammer",
        ["beekeeper"] = "bees",
        ["baker"] = "rolling-pin",
        ["rat"] = "bite",
        ["boar"] = "tusks",
        ["toad"] = "spit",
    };

    private static readonly string[] People = ["heroine", "smith", "beekeeper", "baker", "rat", "rat", "boar", "boar", "toad"];

    [Fact]
    public void TheEngineHasTheSameRules()
    {
        int blows = 0;

        Parallel.For(0, BattleCount, number =>
        {
            RandomNumbers random = new(number);
            (Games.TurnedEarth.Rules.Battle old, EngineBattle engine) = CreateSame(random);
            BattleRules rules = new(old.Setup);

            while (engine.End == Battles.BattleEnd.None && engine.Round < MostRounds)
            {
                AssertAreSame(old, engine);
                AssertAllowTheSame(old, rules, engine);
                EngineCommand[] commands = [.. engine.ListCommands()];
                EngineCommand[] acts = [.. commands.Where(command => command.Kind == BattleCommandKind.Act)];
                EngineCommand chosen = acts.Length > 0 && random.NextBool(0.8f) ? random.Pick(acts) : random.Pick(commands);
                Interlocked.Add(ref blows, chosen.Kind == BattleCommandKind.Act ? 1 : 0);
                engine.Do(chosen);
                rules.Do(old, Translate(chosen));
            }

            Assert.Equal(engine.Winner is null, old.Winner is null);
        });

        Assert.True(blows > 500, $"Only {blows} blows were compared.");
    }

    private static (Games.TurnedEarth.Rules.Battle Old, EngineBattle Engine) CreateSame(RandomNumbers random)
    {
        BattleMap map = TestFiles.Read(TestFiles.GameFolder, "battles/mill.json").Battle.Map;
        IReadOnlyDictionary<string, PieceEntry> pieces = ReadPieces();
        GridPlace[] open = [.. ListTiles(map).Where(tile => !map.IsClosed(tile))];
        random.Shuffle(open);

        // The numbers of the engine go by reading order, so both get the people in that order.
        (string Name, GridPlace Place)[] people =
        [
            .. People.Zip(open).OrderByDescending(person => person.Second.Row).ThenBy(person => person.Second.Column),
        ];
        BattlePiece[] oldPieces =
        [
            .. people.Select(person => new BattlePiece(person.Name, WithoutDigging(pieces[person.Name].ToKind(person.Name)), GetSide(person.Name), person.Place)),
        ];
        BattleNumbers numbers = TestFiles.Game.Battle.Numbers;
        using GameData trials = GameData.OpenFolder(Path.Combine(AppContext.BaseDirectory, "Trials"));
        FightersFile fighters = FightersFile.Load(trials, "mill.fighters.json");
        return (new Games.TurnedEarth.Rules.Battle(new BattleSetup(map, oldPieces, numbers)), new EngineBattle(fighters, Draw(map, people)));
    }

    private static Shvlchck.Battles.BattleFile Draw(BattleMap map, IReadOnlyList<(string Name, GridPlace Place)> people)
    {
        Dictionary<string, BattleTile> legend = [];
        List<string> rows = [];

        for (int row = map.Rows - 1; row >= 0; row--)
        {
            char[] drawing = new char[map.Columns];

            for (int column = 0; column < map.Columns; column++)
            {
                GridPlace place = new(column, row);
                GroundKind ground = map.GetGround(place);
                string? name = people.FirstOrDefault(person => person.Place == place).Name;

                // Every kind of ground, and everybody, gets a character of their own.
                char character = name is null
                    ? (char)('a' + ground.Steps + 1 + (ground.Hides ? 10 : 0))
                    : (char)('0' + people.Index().First(person => person.Item.Place == place).Index);
                drawing[column] = character;
                legend[character.ToString()] = new BattleTile
                {
                    Steps = ground.Steps < 0 ? null : ground.Steps,
                    IsClosed = ground.Steps < 0,
                    StopsThrows = ground.Hides,
                    Fighter = name,
                    Side = name is null ? null : GetSide(name) == Side.Villagers ? BattleSide.Heroes : BattleSide.Enemies,
                };
            }

            rows.Add(new string(drawing));
        }

        return new Shvlchck.Battles.BattleFile
        {
            Aim = new BattleAim { Kind = AimKind.HoldOut, LastRound = MostRounds + 1 }, Legend = legend, Rows = rows,
        };
    }

    private static void AssertAreSame(Games.TurnedEarth.Rules.Battle old, EngineBattle engine)
    {
        Assert.Equal((old.Round, (int)old.Turn), (engine.Round, (int)engine.Turn));

        for (int piece = 0; piece < old.PieceCount; piece++)
        {
            PieceState state = old.GetPiece(piece);
            BattleFighter fighter = engine.Fighters[piece];
            Assert.Equal(state.Hearts, fighter.Health);
            Assert.Equal(state.IsOut, fighter.IsOut);

            if (!state.IsOut)
            {
                Assert.Equal(state.Place, fighter.Area.Place);
                Assert.Equal(state.IsDazed, fighter.Conditions.Any(condition => condition.Name == "dazed"));
            }
        }
    }

    private static void AssertAllowTheSame(Games.TurnedEarth.Rules.Battle old, BattleRules rules, EngineBattle engine)
    {
        List<GridPlace> oldPlaces = [];
        List<BattlePlace> places = [];

        for (int piece = 0; piece < old.PieceCount; piece++)
        {
            rules.ListPlaces(old, piece, oldPlaces);
            engine.ListPlaces(piece, places);
            Assert.Equal(oldPlaces, places.Select(place => place.Place));

            for (int target = 0; target < old.PieceCount; target++)
            {
                EngineCommand act = EngineCommand.Act(piece, ActionsOfPieces[engine.Fighters[piece].Name], target);

                if (AssertBothAllow(old, rules, engine, act))
                {
                    AssertForeseeTheSame(old, engine, act);
                }

                if (engine.Fighters[piece].Name == "baker")
                {
                    AssertBothAllow(old, rules, engine, EngineCommand.Act(piece, "honey-cake", target));
                }
            }
        }
    }

    private static bool AssertBothAllow(Games.TurnedEarth.Rules.Battle old, BattleRules rules, EngineBattle engine, EngineCommand command)
    {
        Refusal refusal = rules.Check(old, Translate(command));
        BattleRefusal ours = engine.Check(command);
        Assert.True((refusal == Refusal.None) == (ours == BattleRefusal.None), $"{command}: {refusal} here, but {ours} in the engine.");
        return refusal == Refusal.None;
    }

    private static void AssertForeseeTheSame(Games.TurnedEarth.Rules.Battle old, EngineBattle engine, EngineCommand act)
    {
        BlowResult result = Blows.Foresee(old, act.Fighter, old.GetPiece(act.Fighter).Place, act.Target);
        BattleForecast forecast = engine.Foresee(act);
        BattleEffect? effect = forecast.Effects.FirstOrDefault(effect => effect.Fighter == act.Target);
        Assert.Equal(result.Hearts, (effect?.HealthBefore - effect?.HealthAfter) ?? 0);
        Assert.Equal(result.IsOut, effect?.IsOut ?? false);
        GridPlace before = old.GetPiece(act.Target).Place;
        Assert.Equal(result.PushedTo ?? before, effect?.To ?? before);
    }

    private static Games.TurnedEarth.Rules.BattleCommand Translate(EngineCommand command)
    {
        return command.Kind switch
        {
            BattleCommandKind.Go => Games.TurnedEarth.Rules.BattleCommand.Go(command.Fighter, command.Place),
            BattleCommandKind.Act => command.Action == "honey-cake"
                ? Games.TurnedEarth.Rules.BattleCommand.Feed(command.Fighter, command.Target)
                : Games.TurnedEarth.Rules.BattleCommand.Strike(command.Fighter, command.Target),
            BattleCommandKind.Finish => Games.TurnedEarth.Rules.BattleCommand.Finish(command.Fighter),
            BattleCommandKind.TakeBack => Games.TurnedEarth.Rules.BattleCommand.TakeBack(command.Fighter),
            _ => Games.TurnedEarth.Rules.BattleCommand.EndTurn,
        };
    }

    private static IReadOnlyDictionary<string, PieceEntry> ReadPieces()
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        return data.Read(PiecesFile.FileName, PiecesFile.Format).Pieces;
    }

    private static PieceKind WithoutDigging(PieceKind kind)
    {
        return kind.Special?.Kind == SpecialKind.Dig ? kind with { Special = null } : kind;
    }

    private static Side GetSide(string name)
    {
        return name is "rat" or "boar" or "toad" ? Side.Raiders : Side.Villagers;
    }

    private static IEnumerable<GridPlace> ListTiles(BattleMap map)
    {
        return Enumerable.Range(0, map.Columns * map.Rows).Select(tile => new GridPlace(tile % map.Columns, tile / map.Columns));
    }
}
