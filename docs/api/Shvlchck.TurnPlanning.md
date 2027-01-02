❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.TurnPlanning</h1>

</div>

This library assembles turns for a computer player in a two-sided game. It can score an opponent’s reply and compare outcomes across guesses about hidden information. It depends on [Shvlchck.Core](../../src/Shvlchck.Core/) for random numbers and settings metadata.

| Type | What it does |
| --- | --- |
| [TurnPlanner](#turnplanner) | Searches for a turn and chooses a plan. |
| [TurnPlannerSettings](#turnplannersettings) | Sets how much work the planner does. |
| [ITurnGame](#iturngame) | Supplies game rules, state copying and scores. |
| [TurnPlan](#turnplan) | Holds moves, replies and a score for one candidate turn. |
| [TurnOutcome](#turnoutcome) | Holds the result of one opponent reply in one possible situation. |

A situation is a game state. A move is one action, and a turn can contain several moves. The game provides the rules and the scoring. In the types below, `TSituation` is a class and `TMove` is the game’s move type.

## TurnPlanner

[Source](../../src/Shvlchck.TurnPlanning/TurnPlanner.cs) · [AI guide](../man/AI-Guide.md#a-computer-opponent)

Construct `TurnPlanner<TSituation, TMove>(ITurnGame<TSituation, TMove> game)` once and keep it for later turns. Null rules throw `ArgumentNullException`. The planner can call the interface as soon as it is constructed.

| Property | Meaning |
| --- | --- |
| `bool IsDone { get; }` | True when no search is active. Starts true before any plan has been made. |
| `int SituationCount { get; }` | Situations examined since the last start, initially 0. |
| `IReadOnlyList<TurnPlan<TSituation, TMove>> Plans { get; }` | Candidate plans. Read after completion. Answered plans are ordered first, with better scores first within each group. The planner reuses this list and its contents. |
| `int ChosenIndex { get; }` | Index of the chosen plan in `Plans`, meaningful after a completed search. |
| `TurnPlan<TSituation, TMove> ChosenPlan { get; }` | Selected plan. Throws `InvalidOperationException` while planning or before there is a plan. |

`void Begin(TSituation start, TurnPlannerSettings settings, RandomNumbers random)` starts a new search using a copy of the starting situation. It discards earlier results. Provide a random number source for selecting near-equal plans. The planner keeps that source and can advance it.

`void BeginWithGuesses(IReadOnlyList<TSituation> guesses, TurnPlannerSettings settings, RandomNumbers random)` starts from at least one possible situation. Put the same known information and current side in all guesses. The planner copies them. It builds moves in the first guess, then checks replies across guesses for plans it answers. Provide moves that remain legal across the guesses. With no replies requested, only the first guess affects planning. All guesses share the search budget.

[Planning with hidden information](../man/AI-Guide.md#guess-what-is-hidden)

Both start methods throw `ArgumentNullException` for null arguments and `ArgumentException` for invalid settings. The guesses overload also throws `ArgumentException` for an empty list or different sides to play. Exceptions from game rules propagate.

`int Step(int mostSituations)` advances the search by up to the given number of examined situations and returns how many it examined. Call each game step until `IsDone`, or pass `int.MaxValue` to finish under the full search budget. Returns 0 if already done. A nonpositive budget throws `ArgumentOutOfRangeException`.

*Not compiled.*

```csharp
TurnPlanner<Situation, int> planner = new(game);
planner.Begin(start, settings, random);
planner.Step(int.MaxValue);
int[] moves = planner.ChosenPlan.Moves.ToArray();
```

## TurnPlannerSettings

[Source](../../src/Shvlchck.TurnPlanning/TurnPlannerSettings.cs) · [AI guide](../man/AI-Guide.md#a-computer-opponent)

Read the record from game data or initialize all five required properties. They are init-only integers with no defaults. The start methods validate the inclusive ranges.

| Property | Meaning |
| --- | --- |
| `int PlansKept` | Candidate turns kept after each move, 1 to 1,000. |
| `int PlansAnswered` | How many candidate turns get an opponent reply, 0 to 1,000. Use 0 to skip replies. |
| `int AnswersKept` | Candidate replies kept after each move, 1 to 1,000. |
| `int MostSituations` | Total situation budget per turn, 1 to 10,000,000. |
| `int AlmostEqual` | Maximum score difference from the best plan for random selection, 0 to 1,000,000. Zero still allows random selection among plans tied for the best score. The planner chooses among plans with the same answered status as the first plan. |

*Not compiled.*

```csharp
TurnPlannerSettings settings = new()
{
    PlansKept = 8, PlansAnswered = 3, AnswersKept = 4, MostSituations = 500, AlmostEqual = 0
};
```

## ITurnGame

[Source](../../src/Shvlchck.TurnPlanning/ITurnGame.cs) · [AI guide](../man/AI-Guide.md#a-computer-opponent)

Implement it on a game rules object and pass that object to the planner. Calls should give consistent results for the same inputs. Keep move ordering stable.

| Method | Meaning |
| --- | --- |
| `TSituation CreateSituation()` | Creates fresh reusable state storage. The planner copies into it before use. |
| `void Copy(TSituation from, TSituation to)` | Copies the source into the destination. Copy mutable contents so changing the destination leaves the source alone. |
| `int GetTurn(TSituation situation)` | Turn identifier. Change it whenever the turn passes. |
| `int GetSide(TSituation situation)` | Side whose turn it is, such as 0 or 1. |
| `void ListMoves(TSituation situation, bool isAnswer, List<TMove> moves)` | Adds possible moves, in a stable order, to the initially empty list. Leave it empty when no move is possible. The answer flag allows a reduced set when planning for the other side. |
| `bool TryMove(TSituation situation, TMove move)` | Applies a listed move to the supplied state and advances the turn if required. False means it was impossible and the planner discards the modified state. |
| `int Judge(TSituation situation, int side)` | Score for the given side. Higher is better. |
| `ulong GetKey(TSituation situation)` | Stable identifier used to recognize equivalent states. Equal states need the same value, and different states should rarely share one. Keep it stable across runs. |

## TurnPlan

[Source](../../src/Shvlchck.TurnPlanning/TurnPlan.cs) · [AI guide](../man/AI-Guide.md#a-computer-opponent)

Read it from `TurnPlanner.Plans` or `ChosenPlan`. The planner reuses plans, lists and situations on the next search. Copy out any data you want to keep before calling a start method again.

| Property | Meaning |
| --- | --- |
| `IReadOnlyList<TMove> Moves { get; }` | Planned moves in order. |
| `IReadOnlyList<TMove> Answer { get; }` | Best reply found for the first guess, or an empty list without a reply. |
| `TSituation Situation { get; }` | State after the planned moves, or after the first outcome’s reply when answered. |
| `IReadOnlyList<TurnOutcome<TSituation, TMove>> Outcomes { get; }` | Reply outcomes in guess order. Empty if the plan has not been answered. An answered plan without guesses has one outcome. |
| `int Score { get; }` | Value to the planning side. With outcomes, their mean is rounded toward zero. |
| `bool IsAnswered { get; }` | Whether outcomes are present. An empty reply can still produce an outcome. |

## TurnOutcome

[Source](../../src/Shvlchck.TurnPlanning/TurnOutcome.cs) · [AI guide](../man/AI-Guide.md#a-computer-opponent)

Read it from `TurnPlan.Outcomes`. Treat these objects and their contents as borrowed from the planner. Copy anything needed after the next search begins.

| Property | Meaning |
| --- | --- |
| `IReadOnlyList<TMove> Answer { get; }` | Reply moves found, or an empty list if none could be made. |
| `TSituation Situation { get; }` | Situation after the plan and reply for this guess. |
| `int Score { get; }` | Score of this situation from the planning side’s point of view. |

***

❰ [Back to the API reference](README.md)
