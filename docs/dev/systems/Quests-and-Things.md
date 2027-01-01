❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Quests and things</h1>

</div>

This system has what a player looks for, carries and gets better with: quests, chests, doors and keys, a bag with squares, and numbers that upgrades change.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Quests` | Quests with steps, and what is new in them | `Core`, `SavedGames` |
| `Shvlchck.Finds` | Things to find, chests, doors, keys and gates, and a check that a game can be finished | `Core`, `SavedGames`, `TileMaps` |
| `Shvlchck.Inventory` | Things in grids of squares: a bag, a chest, what is worn, and what lies on the ground | `Core` |
| `Shvlchck.InventoryViews` | The page with the bag | `Core`, `Dragging`, `Graphics`, `Inventory`, `Menus` |
| `Shvlchck.Numbers` | Numbers with changes and limits, and choosing one of several upgrades | `Core` |

The page that lists quests is `QuestsMenu` in [`Shvlchck.Menus`](Menus.md).

## Public names

- **Quests:** `QuestsFile`, `QuestEntry`, `QuestStepEntry`, `QuestLog`, `QuestState`, `QuestStatus`, `QuestEvent`, `QuestEventKind`
- **Finds:** `FindsFile`, `ThingEntry`, `ChestEntry`, `DoorEntry`, `LockEntry`, `ChestsAndDoors`, `ChestOrDoor`, `Opening`, `OpeningOutcome`, `CarriedThings`, `CarriedThing`, `ThingChange`, `ThingWords`, `FactSource`, `MarkInArea`, `WalkArea`, `FindsWorld`, `FindsCheck`, `FindsCheckResult`
- **Inventory:** `InventoryFile`, `ThingRule`, `ThingGridRule`, `SquareRule`, `ThingGrids`, `InventoryGrid`, `InventoryPlace`, `SquarePlace`, `PlacedThing`, `InventoryThing`, `ThingStack`, `ThingMove`, `MoveAnswer`, `GroundThings`, `GroundThing`
- **InventoryViews:** `IInventoryGame`, `InventoryPage`, `InventoryPainter`, `InventoryInput`, `InventoryCommand`, `InventoryReply`, `InventoryLookFile`, and the parts of the page, which begin with `Inventory`
- **Numbers:** `NumberSettings`, `NumberCounter`, `NumberSource`, `NumberChange`, `NumberStep`, `NumberResult`, `NumberReason`, `UpgradeSettings`, `UpgradeOffers`, `UpgradesCheck`

The files are `quests.json`, `finds.json` and `inventory.json`.

## Decisions that hold

**Quests and finds**

- **Everything is a fact or a number of the saved game.** Their names begin with `carries-`, `opened-`, `found-`, `finished-` or `failed-`. So conversations can ask for them, and nothing new has to be saved.
- **A chest or a door is a mark on the map.** After one has opened, the game calls `UpdateAfterMapChange` of its way finders.
- **What a conversation gives and takes is in `finds.json`,** not in the conversation.
- **A quest can be done in one of several ways** (`doneWithOneOf`) and can fail (`failsWith`).
- **`FindsCheck` tries whether the game can be finished.** It looks for a way to the end, and for a way to lose a key for good. It runs when the game loads and in its tests. The `check` command does not know it.

**The bag**

- **First ask, then change.** `MoveAnswer` says whether a thing fits, and why not, before anything moves. The page shows the same answer.
- **Grids and rules do not know the game.** Rules say which square accepts what.
- **What is worn is one list** in `inventory.json`.
- **Two of the same kind can differ,** with `variant`.
- **The page has one wide and one narrow layout** and no scrolling.

**Numbers**

- **Changes count group after group. In each group, first all that add, then all that multiply.** Limits come last.
- **The order never depends on when something was found,** because changes are sorted by name.
- **A result has its reasons,** so a page can say where a number comes from.
- **The page on which upgrades are chosen is drawn by the game.**

## What is still weak

- `FindsCheck` ignores the conditions of conversations and gives up after 5,000 situations.
- A shop is missing. A bag needs one question to the game before a move for it, such as whether there is enough money.
- Levels and experience are missing.
- `Finds` and `Inventory` both know what somebody carries, and that stays. The first counts things for quests in the saved game, and the second has a place in squares for each.

## Read next

- [The space Quests and things](../../../games/Spaces/src/QuestsAndThings/README.md) in Common Ground, to see a quest with a key and two chests, a bag with things to wear, and upgrades
- [Quests, doors, keys and chests](../../man/AI-Guide.md#quests-doors-keys-and-chests) and [Things in a bag and a chest](../../man/AI-Guide.md#things-in-a-bag-and-a-chest) in the guide
- [The rules for quests and finds](../../../.github/agents/SHVLCHCK-Fights.agent.md), and [for bags and numbers](../../../.github/agents/SHVLCHCK-RoomsAndThings.agent.md)

**History:** steps 109, 118, 119, 120, 125 (K), in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
