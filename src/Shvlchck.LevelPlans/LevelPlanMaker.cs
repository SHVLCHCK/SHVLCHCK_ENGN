// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.LevelPlans;

/// <summary>Makes a plan from a number: which rooms there are, and which ways lead from one to another.</summary>
/// <remarks>It knows nothing about what happens in the rooms. It draws lots in a fixed order, so the same number always gives the same plan.</remarks>
public sealed class LevelPlanMaker
{
    private readonly LevelPlanRules rules;
    private readonly IReadOnlyList<LevelPlanRoom> rooms;

    /// <summary>All rows of all levels, one after another.</summary>
    private readonly (int Level, int Row, LevelPlanRow Entry)[] rows;

    /// <summary>Checks the rules and the rooms.</summary>
    /// <param name="rules">What all plans have in common.</param>
    /// <param name="rooms">The rooms, in any order. With another room, all plans can change.</param>
    /// <exception cref="ArgumentException">Thrown when a plan could not be made with every number. <see cref="LevelPlanRulesCheck"/> says why.</exception>
    public LevelPlanMaker(LevelPlanRules rules, IReadOnlyList<LevelPlanRoom> rooms)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(rooms);

        if (LevelPlanRulesCheck.FindMistakes(rules, rooms).FirstOrDefault() is string mistake)
        {
            throw new ArgumentException(mistake, nameof(rules));
        }

        this.rules = rules;
        this.rooms = [.. rooms.OrderBy(room => room.Name, StringComparer.Ordinal)];
        rows = LevelPlanRulesCheck.ListRows(rules);
    }

    /// <summary>Makes a plan.</summary>
    /// <param name="number">
    /// Any number. The same one always gives the same plan with the same rules and rooms. Another one nearly always gives another plan, but two can be alike,
    /// and from 4,194,304 numbers on they repeat.
    /// </param>
    /// <returns>The plan.</returns>
    public LevelPlan Make(int number)
    {
        RandomNumbers random = new(LevelPlan.FindSeed(number));
        string[][] kinds = ChooseKinds(random);
        int[][][] ways = [.. Enumerable.Range(0, rows.Length).Select(row => row + 1 < rows.Length ? LeadOn(kinds[row].Length, kinds[row + 1], random) : EndHere(kinds[row].Length))];
        return new LevelPlan(number, ChooseRooms(kinds, ways, random));
    }

    private static int[][] EndHere(int places)
    {
        return [.. Enumerable.Range(0, places).Select(_ => Array.Empty<int>())];
    }

    private string[][] ChooseKinds(RandomNumbers random)
    {
        string[][] kinds = new string[rows.Length][];

        for (int row = 0; row < rows.Length; row++)
        {
            kinds[row] = ChooseKinds(rows[row].Entry, row == 0 ? [] : kinds[row - 1], random);
        }

        return kinds;
    }

    /// <summary>
    /// Draws the kinds of one row. One place keeps a kind that may repeat, so that another kind is always left for the next row. Whenever there can
    /// be two kinds, there are two, because a choice between the same signs is none.
    /// </summary>
    private string[] ChooseKinds(LevelPlanRow row, string[] before, RandomNumbers random)
    {
        List<string> chosen = [];
        bool needsRepeating = row.Places > 1 && LevelPlanRulesCheck.ListOpenKinds(rules, row, before).Any(MayRepeat);

        while (chosen.Count < row.Places)
        {
            string[] possible = [.. LevelPlanRulesCheck.ListOpenKinds(rules, row, before).Where(kind => MayRepeat(kind) || !chosen.Contains(kind))];
            string[] others = [.. possible.Where(kind => !chosen.Contains(kind))];
            bool isLast = chosen.Count == row.Places - 1;

            if (needsRepeating && chosen.Count == 0)
            {
                possible = [.. possible.Where(MayRepeat)];
            }
            else if (isLast && chosen.Count > 0 && chosen.Distinct().Count() == 1 && others.Length > 0)
            {
                possible = others;
            }

            chosen.Add(PickKind(row, possible, random));
        }

        random.Shuffle(chosen);
        return [.. chosen];
    }

    private static string PickKind(LevelPlanRow row, string[] possible, RandomNumbers random)
    {
        float lot = random.NextFloat() * possible.Sum(kind => row.Kinds[kind]);

        foreach (string kind in possible)
        {
            lot -= row.Kinds[kind];

            if (lot < 0f)
            {
                return kind;
            }
        }

        return possible[^1];
    }

    private bool MayRepeat(string kind)
    {
        return LevelPlanRulesCheck.MayRepeat(rules, kind);
    }

    /// <summary>Leads from the places of one row to those of the next one. Nobody ends up at a place without a way, and no place is left out.</summary>
    private int[][] LeadOn(int count, string[] next, RandomNumbers random)
    {
        List<int>[] ways = [.. Enumerable.Range(0, count).Select(_ => new List<int>())];
        List<int> from = [.. Enumerable.Range(0, count)];
        List<int> to = [.. Enumerable.Range(0, next.Length)];
        random.Shuffle(from);
        random.Shuffle(to);

        for (int index = 0; index < to.Count; index++)
        {
            ways[from[index % count]].Add(to[index]);
        }

        foreach (List<int> own in ways)
        {
            int wanted = Math.Min(random.NextInteger(rules.Ways.Least, rules.Ways.Most), next.Length);

            while (own.Count < wanted || (HasOneSign(own, next) && own.Count < Math.Min(rules.Ways.Most, next.Length)))
            {
                int[] left = [.. Enumerable.Range(0, next.Length).Where(place => !own.Contains(place))];
                int[] others = [.. left.Where(place => own.All(taken => next[taken] != next[place]))];
                own.Add(random.Pick(others.Length > 0 ? others : left));
            }

            own.Sort();
        }

        return [.. ways.Select(own => own.ToArray())];
    }

    private static bool HasOneSign(List<int> ways, string[] next)
    {
        return ways.Select(place => next[place]).Distinct().Count() == 1;
    }

    private LevelPlanPlace[] ChooseRooms(string[][] kinds, int[][][] ways, RandomNumbers random)
    {
        List<LevelPlanPlace> places = [];
        int before = 0;

        for (int row = 0; row < rows.Length; row++)
        {
            int first = places.Count;
            int next = first + kinds[row].Length;

            for (int column = 0; column < kinds[row].Length; column++)
            {
                int[] leadsTo = [.. ways[row][column].Select(place => next + place)];
                string[] directlyBefore = [.. places.Skip(before).Take(first - before).Where(place => place.LeadsTo.Contains(first + column)).Select(place => place.Room)];
                string room = PickRoom(rows[row].Level, kinds[row][column], leadsTo.Length, directlyBefore, places, random);
                places.Add(new LevelPlanPlace(first + column, rows[row].Level, rows[row].Row, column, kinds[row][column], room, random.NextBool(), leadsTo));
            }

            before = first;
        }

        return [.. places];
    }

    /// <summary>Prefers rooms that the plan does not have yet, and never takes the one from which somebody comes.</summary>
    private string PickRoom(int level, string kind, int ways, string[] directlyBefore, List<LevelPlanPlace> places, RandomNumbers random)
    {
        LevelPlanRoom[] possible =
            [.. rooms.Where(room => room.Kind == kind && room.FitsLevel(level) && room.ExitCount >= ways && !directlyBefore.Contains(room.Name))];
        int[] uses = [.. possible.Select(room => places.Count(place => place.Room == room.Name))];
        int least = uses.Min();
        return random.Pick([.. possible.Where((_, index) => uses[index] == least)]).Name;
    }
}
