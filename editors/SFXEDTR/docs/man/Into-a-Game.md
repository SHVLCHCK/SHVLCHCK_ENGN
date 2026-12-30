# Into a game

This page is about using an effect in a game that is made with SHVLCHCK_ENGN.

## Copy it

![The place on the left for copying, with two numbered controls](Copy-into-a-Game.png)

1. Choose the **Game**.
2. When your game is not in the list, press **Another folder** once and choose its folder. The editor remembers it. Started from the repository, it knows the games in it.

Then press **Copy**. The game gets the saved version of the effect and its sounds, in its folders `data/effects` and `data/sounds`.

- Save your changes first. A game gets only what is saved.
- The copy belongs to the game. When you change the effect in the library later, the game does not change. Copy it again to bring it up to date.
- When the game already has another version of the effect, the editor asks before it replaces it.

## Start it in the game

A copy does nothing by itself. The game has to start it, for example when something explodes. That is a line of code. [Play an effect from the library](../../../../docs/man/AI-Guide.md#play-an-effect-from-the-library) shows it.

## Tell an AI agent

You don't have to write the code yourself. An AI agent that works on your game can do it. Tell it four things:

1. What happened: that you copied an effect into the game, and its file.
2. When it plays.
3. Where it is.
4. Whether it goes on, and what ends it.

For example:

> I copied the effect `data/effects/fire-and-blasts/dragon-sneeze.json` into the game with SFXEDTR. Play it at the dragon's nose each time it sneezes. Read "Play an effect from the library" in the engine's AI guide first.

For an effect that goes on, such as a campfire:

> Play `data/effects/fire-and-blasts/campfire.json` on the fireplace in the camp. It goes on until the player pours water on it. Then end it softly.

Good to know when you talk with an agent:

- The name of the file is in the note below **Copy** after copying.
- The agent can change numbers in the file too. [Every value](Every-Value.md) has their names in the column "In the file".
- When you want to change the effect yourself later, change it in the editor and copy it again. A change that the agent made in the game's file would be replaced, and the editor asks before that.

***

❰ [Back to the manual](README.md)
