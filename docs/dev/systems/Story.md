❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Story</h1>

</div>

This system lets people talk. A **conversation** is small talk with answers, in a box over any game. A **scene** is a part of a longer story, with people who come and go, look, feel and speak, and the player can go back, skip and save. A **painted place** is a picture with a light, things and air, in which a story or a small game can happen. A **tip** is a sentence that each player reads once, when they need it.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Conversations` | Conversations from files, the box that types them, and their check | `Core`, `Graphics`, `Menus` |
| `Shvlchck.Scenes` | Stories in scenes, reading, saving a way through a story, and trying every way | `Conversations`, `Core`, `Graphics`, `Menus`, `SavedGames` |
| `Shvlchck.PaintedPlaces` | Places from painted layers, with a light, things and air, and the soft way from one to the next. Also one painting that lives and fills a window, such as behind a title | `Core`, `Graphics`, `Particles` |
| `Shvlchck.Tips` | Tips that show once, one at a time and the most important one first | `Core` |

The large people of a scene are in [Figures](Figures.md), and their voices in [Sound](Sound.md). A scene needs neither.

## Public names

- **Conversations:** `ConversationFile`, `Conversation`, `ConversationPart`, `ConversationLine`, `ConversationChoice`, `ConversationWay`, `ConversationBox`, `ConversationInput`, `ConversationPlace`, `ConversationPainter`, `ConversationStyle`, `ChoicesStyle`, `GoOnSignStyle`, `TypingSpeed`, `ScrollingText`
- **Scenes, the story:** `Story`, `StoryFile`, `StoryScene`, `SceneFile`, `ScenePart`, `SceneLine`, `SceneWay`, `StageDirection`, `StoryRule`, `Chapters`, `SceneCastMember`, `SceneFormat`
- **Scenes, reading:** `SceneReader`, `SceneInput`, `SceneReaderSettings`, `ILineSpeaker`, `IDirectionHandler`, `ISceneTask`, `Stage`, `StagePerson`, `StageSpot`, `SaidPage`, `ReadLines`
- **Scenes, ways and saving:** `StoryProgress`, `StoryBook`, `StoryPosition`, `StoryExplorer`, `StoryWays`, `StoryReport`
- **Painted places:** `PaintedPlaceSet`, `PlaceShow`, `PlacePainter`, and `PaintedView` for one painting behind a title
- **Tips:** `FirstTimeTips`

Errors: `SHV11001` for a conversation, `SHV15001` for a story, `SHV40001` for painted places, `SHV40002` for a painting that fills the window, `SHV41001` for tips. All mistakes come at once.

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

**One painting that fills the window** (`PaintedView`)

- **It is in the same library as painted places,** because both need pictures, things and particles, and a title needs nothing else. It is not a painted place: those are counted in pixels of layers and have a fixed shape, and this one fills every window.
- **Everything repeats in a round.** What breaks or opens has its moments in it, so the same second always looks the same, and tests can look at it.
- **The edge of the painting can never be seen.** The file is a mistake when its zoom leaves too little room for its movement, and the message says which zoom is enough.
- **`IsCalm` leaves only slow lights and a few sparks.** Nothing flashes, and things are whole.

**Painted places**

- **They are a library of their own,** because they need `Particles`, and most stories do not. They know no scene: a game calls `GoTo` with the place that its stage has.
- **Two places with the same picture share everything but the light, the things and the air.** So evening comes softly. Before another picture it gets dark, and bright again after it.
- **The engine draws no people.** `FindFeet` says where they stand, and `PeopleLayer` between which layers. The light of the place falls on whatever is drawn in the frame, so they fit in.
- **Everything is counted in the pixels of the pictures,** so a painter can read the numbers off.
- **A fact can show one place as another one,** and the game keeps the facts.

**Tips**

- **The game says what would help in each step,** and the library decides which tip shows. So the rules of a game stay out of it.
- **A tip counts as read only once it was closed, or was there long enough.** One that is interrupted comes again.
- **What was read belongs to the player** and not to a saved game.

## What is still weak

- One person speaks at a time. At most three answers, no time limit, one language, and no colored words.
- The stage has five spots, and nobody walks from one to another.
- A game cannot set a fact in the middle of a scene.
- Whoever goes on pressing the button after a conversation begins the next one.
- **Painted places:** the view never scrolls through a picture, nobody finds a way in it, and nothing connects a place with sounds or music. The game does that by the name of the place.
- **Tips:** nobody has read them as a new player yet, so the 12 seconds are a guess.
- Well, Spoken and Call a Spade, which are in the archive, have their own, older code.
- `Conversations` and `Scenes` are two libraries on purpose. A scene is read as a conversation, in the same box, and adds people on a stage, saving, and trying every way.

## Read next

- [The space Story](../../../games/Spaces/src/Story/README.md) in Common Ground, to see a talk that remembers answers, a scene with two large people, a walk through painted places, and tips
- [Talk to people](../../man/AI-Guide.md#talk-to-people), [Stories with scenes and large figures](../../man/AI-Guide.md#stories-with-scenes-and-large-figures), [Painted places](../../man/AI-Guide.md#painted-places) and [Tips for the first time](../../man/AI-Guide.md#tips-for-the-first-time) in the guide, and the manual [Scenes](../../man/Scenes.md)
- [The rules for conversations](../../../.github/agents/SHVLCHCK-SeenFromAbove.agent.md) and [for scenes, painted places and tips](../../../.github/agents/SHVLCHCK-Scenes.agent.md)

**History:** step 135 (F10), in [its making-of](../makingof/R27.01.00.10.md), and steps 40, 46, 72, 74, 75, 77, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
