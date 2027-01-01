❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Story</h1>

</div>

This system lets people talk. A **conversation** is small talk with answers, in a box over any game. A **scene** is a part of a longer story, with people who come and go, look, feel and speak, and the player can go back, skip and save.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Conversations` | Conversations from files, the box that types them, and their check | `Core`, `Graphics`, `Menus` |
| `Shvlchck.Scenes` | Stories in scenes, reading, saving a way through a story, and trying every way | `Conversations`, `Core`, `Graphics`, `Menus`, `SavedGames` |

The large people of a scene are in [Figures](Figures.md), and their voices in [Sound](Sound.md). A scene needs neither.

## Public names

- **Conversations:** `ConversationFile`, `Conversation`, `ConversationPart`, `ConversationLine`, `ConversationChoice`, `ConversationWay`, `ConversationBox`, `ConversationInput`, `ConversationPlace`, `ConversationPainter`, `ConversationStyle`, `ChoicesStyle`, `GoOnSignStyle`, `TypingSpeed`, `ScrollingText`
- **Scenes, the story:** `Story`, `StoryFile`, `StoryScene`, `SceneFile`, `ScenePart`, `SceneLine`, `SceneWay`, `StageDirection`, `StoryRule`, `Chapters`, `SceneCastMember`, `SceneFormat`
- **Scenes, reading:** `SceneReader`, `SceneInput`, `SceneReaderSettings`, `ILineSpeaker`, `IDirectionHandler`, `ISceneTask`, `Stage`, `StagePerson`, `StageSpot`, `SaidPage`, `ReadLines`
- **Scenes, ways and saving:** `StoryProgress`, `StoryBook`, `StoryPosition`, `StoryExplorer`, `StoryWays`, `StoryReport`

Errors: `SHV11001` for a conversation, `SHV15001` for a story. All mistakes come at once.

## Decisions that hold

**Conversations**

- **A conversation has named parts with lines, and then up to three answers or one way on.** `end` is always written, so a forgotten way is a mistake and not an end.
- **It begins at the first beginning whose facts are right.** That is how somebody says new things later.
- **`needs`, `unless` and `sets` are all there is.** Nothing calculates in a file. For anything cleverer, C# sets a fact and the file asks for it.
- **`ways` lets facts decide where a part leads,** and not the player.
- **All conversations are checked together:** parts that nobody reaches, talks without a way out, facts that are never set, letters that the font lacks, and words that do not fit.
- **Answers show only after the whole text,** and not in the first quarter of a second. Otherwise somebody chooses one by accident.

**Scenes**

- **They are a library of their own, not more fields in a conversation.** A game with small talk would get fields that do nothing for it. A scene still becomes a conversation, so parts, answers, facts and the check exist once.
- **Only the way through a story is saved:** which parts, which answers and which line. Everything else is worked out by going the way again. So going back, skipping and saving cannot disagree.
- **Two ways are the same situation** when they have the same part, the same people and the same facts that something later asks for. So `StoryExplorer` can try every way.
- **A game adds directions of its own** with a record that inherits `StageDirection`. The engine knows no jars.
- **Voices, sounds and tasks come in through `ILineSpeaker` and `IDirectionHandler`.**
- **`StoryRule` is the only place for C# that sets a fact from other facts.**
- **The first press finishes a line, the second goes on.** Skipping stops at the first line that was not read yet, and at a choice.
- **`feels` changes the face and never the voice.** To show it during a pause, it stands before `wait`.

## What is still weak

- One person speaks at a time. At most three answers, no time limit, one language, and no colored words.
- The stage has five spots, and nobody walks from one to another.
- A game cannot set a fact in the middle of a scene.
- Whoever goes on pressing the button after a conversation begins the next one.
- **Painted places** are only in Well, Spoken, and **first-time tips** only in Call a Spade. Step F10 of [the plan](../Plan.md) rebuilds both for the engine.
- `Conversations` and `Scenes` are looked at in step F14.

## Read next

- [The space Story](../../../games/Spaces/src/Story/README.md) in the new Common Ground, to see a talk that remembers answers, and a scene with two large people
- [Talk to people](../../man/AI-Guide.md#talk-to-people) and [Stories with scenes and large figures](../../man/AI-Guide.md#stories-with-scenes-and-large-figures) in the guide, and the manual [Scenes](../../man/Scenes.md)
- [The rules for conversations](../../../.github/agents/SHVLCHCK-SeenFromAbove.agent.md) and [for scenes](../../../.github/agents/SHVLCHCK-Scenes.agent.md)

**History:** steps 40, 46, 72, 74, 75, 77, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
