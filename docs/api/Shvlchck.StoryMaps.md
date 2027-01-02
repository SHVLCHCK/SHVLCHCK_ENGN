❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.StoryMaps</h1>

</div>

Checks whether a player can finish a story on a map. It connects people, quests and things the player can find. It uses [Shvlchck.Conversations](Shvlchck.Conversations.md), [Shvlchck.Core](Shvlchck.Core.md), [Shvlchck.Finds](Shvlchck.Finds.md), [Shvlchck.Quests](Shvlchck.Quests.md), [Shvlchck.TileMaps](Shvlchck.TileMaps.md).

| Type | What it does |
| --- | --- |
| [StoryCheck](#storycheck) | Walks through a story of one area in thought, so that a mistake in it shows at once and not when the player is stuck. |
| [StoryPerson](#storyperson) | Somebody to talk to, who stands at a mark of a map. |

## StoryCheck

[Source](../../src/Shvlchck.StoryMaps/StoryCheck.cs) · [AI guide](../man/AI-Guide.md#check-that-the-game-can-be-finished)

`static class StoryCheck`

Walks through a story of one area in thought, so that a mistake in it shows at once and not when the player is stuck.

Call the methods on `StoryCheck` directly.

| Member | What it does |
| --- | --- |
| `static void ThrowIfWrong(WalkArea area, string startMark, FindsFile finds, QuestsFile quests, IEnumerable<StoryPerson> people, IEnumerable<KeyValuePair<string, string>> factsOfPlaces, Func<string, string?> findSentenceMistake)` | Throws with the file and the line when a chest, a key, a fact or a step of a quest can never be reached. `area` — The map before anything was opened, under the name of its file. `startMark` — The mark where the player begins. `finds` — The chests, doors and things. `quests` — The quests. `people` — Who says what. `factsOfPlaces` — The facts that only the code of the game sets, by the mark where it happens, such as a win in the place to which a way leads. `findSentenceMistake` — Says what is wrong with a sentence of a quest on its page, or null. `ShvlchckException` — Thrown when the story cannot be finished. `ArgumentNullException` if `area` is null. `ArgumentNullException` if `finds` is null. `ArgumentNullException` if `quests` is null. `ArgumentNullException` if `people` is null. `ArgumentNullException` if `factsOfPlaces` is null. `ArgumentNullException` if `findSentenceMistake` is null. |

Given `WalkArea area, string startMark, FindsFile finds, QuestsFile quests, IEnumerable<StoryPerson> people, IEnumerable<KeyValuePair<string, string>> facts, Func<string, string?> check`.

```csharp
StoryCheck.ThrowIfWrong(area, startMark, finds, quests, people, facts, check);
```

## StoryPerson

[Source](../../src/Shvlchck.StoryMaps/StoryPerson.cs) · [AI guide](../man/AI-Guide.md#check-that-the-game-can-be-finished)

`sealed record StoryPerson(string Name, TileMark Tile, ConversationFile Conversation)`

Somebody to talk to, who stands at a mark of a map. `Name` — The name, which is also the mark. `Tile` — The tile on which the person stands. `Conversation` — What the person says.

Pass the arguments shown above. They are also properties and can be read back in order with `Deconstruct`.

| Member | What it does |
| --- | --- |
| `static StoryPerson? FindNear(IEnumerable<StoryPerson> people, Vector2 feet, float withinTiles)` | Gives who is near enough to talk to, or null. `people` — Everybody. `feet` — Where the hero stands, in tiles. `withinTiles` — How far away the edge of the tile may be. `ArgumentNullException` if `people` is null. |

Given `IEnumerable<StoryPerson> people, Vector2 feet`.

```csharp
var person = StoryPerson.FindNear(people, feet, 1f);
```

***

❰ [Back to the API reference](README.md)
