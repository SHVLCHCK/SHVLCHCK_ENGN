# Well, Spoken

A visual novel: you read a story, hear its people, and decide what the heroine says and does. Winter is over, the well of the village gives only mud, and there is something in its wall.

The game is not finished. The whole story is there, about half an hour for one time through. The people are drawn. The places and jars are plain shapes until they are painted, and the song is borrowed from another program.

## The story

Old clay jars are stuck in the wall of the well. Somebody spoke into each of them long ago, and **a jar speaks only once.** So you decide who stands beside the heroine when one is opened. Whoever was there knows what it said, and talks differently from then on. Everybody else has only her word.

There are three endings, and none of them is a punishment. No single answer decides which one you get. At the end you choose what she says into a jar of her own. The next new story begins with that jar.

## Controls

| | Keyboard | Mouse | Gamepad |
|---|---|---|---|
| Finish the line, and then go on | Enter or Space | Click | Bottom button |
| Choose an answer | Up and down arrow keys, or W and S, and then Enter or Space | Click it | Left stick or direction buttons, and then the bottom button |
| Go back to the last choice | B | **Last choice** | Left shoulder button |
| See everything that was said so far | H | **Said so far** | Left button |
| Skip what you have read before | K | **Skip read** | Right shoulder button |
| Let the story go on by itself | R | **Read on** | Top button |
| Pause | Escape or P | | Start button |
| Move in a menu or a list | Up and down arrow keys, or W and S | Point at it | Left stick or direction buttons |
| Do what the line of the menu says | Enter or Space | Click | Bottom button |
| Change a volume | Left and right arrow keys, or A and D | Drag the bar | Left stick or direction buttons |

The game also pauses when you switch to another window.

## Reading

- **Words follow the voice.** Each word appears when it is spoken. The villagers murmur, and the voices in the jars say real words. With the volume of the voices at 0, the words appear at an even speed.
- **One button is enough.** The first press shows the whole line and lets the voice fade. The next one goes on. While you only watch, it ends the waiting.
- **Skipping stops by itself** at the first line you have not read yet, at a choice, and when you press the button. The game remembers what you have read, also when you begin a new story.
- **Reading by itself** waits until the voice is silent, and stops at choices.
- **Said so far** lists every line and every answer. Choose a line to hear it again. The arrow keys to the left and right move by a whole page. Escape, Backspace, the right mouse button or H leads back.

## Saving

The game saves at every line. **Go on reading** on the title screen continues at exactly the line where you stopped, with everybody in their place. There is one saved story, and **New story** takes its place. The jar that you closed at the end of a story is kept, also when you begin a new one, until you finish another.

After an ending, you can go back to the last choice, begin again, or return to the title screen.

When a newer version of the game has changed a scene, the story goes on at the last part of your way that still exists.

## Start the game

There is no download yet. Run this in the folder of the repository. [Build and run](../../../docs/dev/DEVELOPMENT.md#build-and-run) says what you need first:

```sh
dotnet run --project games/WellSpoken/src
```

## Write a scene

The story is in `src/data`, and changing it needs no code:

| File | What is in it |
|---|---|
| `story.json` | The scenes. The first one is the beginning |
| `story/` | One file for each scene: its parts, lines, stage directions and choices |
| `cast.json` | Who can be on the stage, how much room they need, and who stands in front of whom. The name of each person is also that of their voice |
| `faces.json` | How people look with each feeling, and what one of them does differently |
| `movement.json` | How much and how fast people breathe, blink, turn, walk and speak |
| `figures/`, `art/` | The pictures of the people. A program [draws them](#draw-the-people), so do not change these files by hand |
| `places.json` | The places, and their echoes |
| `stage.json` | Where people stand, and how dark those are who listen |
| `sounds.json` | The sounds, the echoes and the song |
| `reading.json` | How the text looks, and how fast the story goes on |
| `menus.json` | The menus, and an end screen for each ending |
| `voices/` | The voices from the voice editor, the sounds of words, and the feelings |

A line says who speaks, and what:

```json
{
  "before": [{ "enter": "smith", "at": "right" }, { "wait": 0.4 }],
  "who": "smith",
  "feeling": "afraid",
  "says": "Who said that?"
}
```

`before` lists what happens on the stage first. There are seven directions:

| Direction | What it does |
|---|---|
| `{ "enter": "smith", "at": "right" }` | Somebody comes in. Without `at`, they stand where `cast.json` says |
| `{ "leave": "smith" }` | Somebody goes away |
| `{ "who": "smith", "lookAt": "heroine" }` | Somebody looks at another one until the next line. Without it, everybody looks at whoever speaks |
| `{ "who": "smith", "feels": "touched" }` | Somebody shows a feeling in their face and posture, during this line and a moment longer. Put it before `wait` to show it in a pause |
| `{ "changePlace": "shaft" }` | Another place is seen. Everybody who is there comes along |
| `{ "wait": 0.5 }` | Nothing happens for this many seconds, and the box with the words is away |
| `{ "playSound": "dig" }` | A sound is heard |

`feeling` changes the voice and the face, and `feels` only the face. Use `feels` for the badger and for everybody who listens. `voices/feelings.json` has the feelings of the voices: afraid, angry, happy, proud, sad, tired and whisper. `faces.json` has these and also amused, stern, surprised, thoughtful and touched. A line that is read with different people around can name feelings for all of them, and whoever is not there is left out.

A scene begins with an empty stage, so its first line needs `changePlace`. After the lines, a part has `choices`, `goTo` or `ways`, as in [a conversation of the engine](../../../docs/man/AI-Guide.md#talk-to-people). A scene ends with `next`, which names the scenes that follow and the facts they need, or with `ending`, the name of an ending. Each ending needs a screen in `ended` of `menus.json`.

Two facts are not set by any scene: `the-village-knows` and `the-badger-knows`. The rules for them are in `src/Telling/StoryRule.cs`, because they depend on several things at once. A choice that sets a fact beginning with `my-jar-` is a sentence in the jar for the next story, which then starts with the same fact beginning with `found-jar-`.

Run these after every change. The first one finds wrong values, unknown voices and words whose sound is only guessed. The second one reads the story in every way that a player could. It reports lines, choices and endings that nobody can reach, ways that never end, and people who speak or feel something without being there:

```sh
dotnet run --project tools/Shvlchck.Cli -- check games/WellSpoken
dotnet test --project tests/Shvlchck.WellSpoken.Tests
```

## Look at the people

While the game runs from the source code, two more keys help whoever changes it. A game that was exported does not have them:

| Key | What it does |
|---|---|
| F6 | Opens a page with one person after the other, and leads back. The arrow keys choose the person and the feeling, also in the middle of a change. Space lets them speak, R lets them walk away and come back, B lets them look to the other side, and K switches calm movements on |
| F5 | Reads the data again and goes on at the same line. The menus, the settings and the song need a new start. If a file has a mistake, the picture says where, and the game goes on with the old data |

So you can leave the game open, change a number in `faces.json` or `movement.json`, and press F5. The schemas say what each number means.

## Draw the people

`art` draws the people with code. `art/People` has a file for each of them. Run this after a change, from the folder of the repository:

```sh
dotnet run --project games/WellSpoken/art -- games/WellSpoken/src/data
```

A person is made of parts, such as the head, the eyes and the mouth, and each part has pictures for the numbers that change it. The game moves the parts by whole pixels and never turns or scales them. A test compares the saved pictures with the code. The painter is in `tools/Shvlchck.PixelArt/Portraits`, and Call a Spade uses it too, so run its art program as well after a change there.
