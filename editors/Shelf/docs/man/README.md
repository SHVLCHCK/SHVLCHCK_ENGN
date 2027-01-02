❰ [Back to the editors](../../../README.md)

<div align="center">

  <img src="../../img/Logo.png" alt="SHVLCHCK">

  <h1>The shelf</h1>

</div>

The shelf is a wooden case with cartridges. A click on one starts an editor or a game, or makes a new game, so you do not have to type any commands.

<div align="center">

  <img src="../../img/Shelf.png" alt="A wooden shelf with the cartridges SFXEDTR, IMGEDTR, Starter and Common Ground. IMGEDTR is raised, and a box says what it does. Under Starter is the button Use an AI Agent" width="720">

</div>

| CONTENTS |
|---|
| [Start it](#start-it) |
| [SFXEDTR](#sfxedtr) |
| [IMGEDTR](#imgedtr) |
| [Make a new game](#make-a-new-game) |
| [Use an AI agent](#use-an-ai-agent) |
| [Common Ground](#common-ground) |
| [When something goes wrong](#when-something-goes-wrong) |
| [On a Mac](#on-a-mac) |

***

## Start it

Open the engine's folder, the one with `Shvlchck.slnx`, then `start` and `Windows`, and double-click **Shelf.cmd**. A black window shows what happens, and closes when the shelf opens. The first time takes about a minute, because the shelf is built.

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). If it is missing, the black window says so and gives you the address. The first start also downloads SDL3, which opens the window. That needs the internet, once.

The shelf is not a download of its own, because it needs the engine's source.

Point at a cartridge, and it rises from its board and says what it does. Click it or the name below it to choose it.

The keyboard works too: **Tab** or the arrow keys go from one control to the next, **Enter** presses it, and **Escape** goes back to the shelf.

The shelf grows with the window. A wide one has room for more cartridges on each board, and a high one has more boards. In a low window, scroll with the mouse wheel.

Press **F1** for this manual. On the pages for a new game and an AI agent it opens at the steps for that page. Press **F1** again to return. If a question is open, answer it first.

## SFXEDTR

The editor for special effects. It starts from the source, so that what you save goes into the engine's folder. The first start builds it, and a box below the cartridges says so while it works. A second click does not start it twice. [The manual of SFXEDTR](../../../SFXEDTR/docs/man/README.md) explains the editor.

## IMGEDTR

The Image Editor, with every picture of our library. Find a picture for your game, copy it into the game, and change its colors. It starts from the source, like SFXEDTR, so that a picture you add or save goes into the engine's folder. [The manual of IMGEDTR](../../../IMGEDTR/docs/man/README.md) explains the editor.

## Make a new game

Choose the **Starter** cartridge to make a new game. To play the example with the ball, follow [the instructions for Starter](../../../../games/Starter/docs/man/README.md#start-the-game). Give the game a name and say where its folder goes. The page shows the whole path of the game's folder before anything is made, and says at once when a name or a folder cannot be used.

- A name starts with a capital letter and has only English letters and digits, such as `StarCatch`.
- The game gets a folder of its own inside the folder you chose. It is never inside the engine's folder, and nothing is written over.

<div align="center">

  <img src="../../img/NewGame.png" alt="The page for a new game after it was made" width="720">

</div>

**Make the game** does the same as the [`new` command](../../../../docs/man/Command-Line.md#new). Then the shelf builds the game and plays a moment of it without a window, to see that it runs. After that you can:

- **Play it,**
- **Open its folder,** or
- **Use an AI Agent.**

The game is nearly empty: a title screen, settings, a manual, a pause menu and one empty screen to play on. [Your first game](../../../../docs/man/README.md#your-first-game) shows how to copy a fight, a quest or a race into it with one command each.

If the game does not run, it stays in its folder, and **Copy the details** gives you what to send when you ask for help.

## Use an AI agent

An AI agent is a program that can change files and run commands on your computer. **Use an AI Agent**, under the Starter cartridge, opens the page **Create a new game**. [This page](../../../../docs/man/New-Game-Prompt.md) explains AI agents, and the link **here** at the top of the shelf's page opens it on the web. Below it is what you need, with links to the .NET 11 SDK and to what an export needs. Then say what your game is, press **Create**, choose **Copy game generation prompt** and paste the prompt into the agent. Rest the mouse on a control to see what it does, or why it is pale.

**Try it with an example.** **Example game**, at the right of the heading **Game**, writes a finished idea for mini golf with special effects into the form: title, subtitle, summary, description and filename. Change what you like. Your author, version, location and files stay, and the shelf asks before it writes over something that you wrote. [The whole text is here](../../../../docs/man/New-Game-Prompt.md#example-a-mini-golf-game).

<div align="center">

  <img src="../../img/AgentPage.png" alt="The page Create a new game, filled in with the example game" width="720">

</div>

| Field | What goes in it |
|---|---|
| **Title** * | The name that players see |
| **Subtitle** | A line under the title |
| **Summary** | What the player does, in a sentence or two. If you leave it and the description empty, the agent asks you |
| **Description** | Everything else about your game. **Enter** begins a new line, the box grows with the text and then scrolls |
| **Author** * | The name that players see as the maker |
| **Version** * | The version of your game. It starts at 1.0.0.0 |
| **Filename** * | The name of the game's folder and program. **From title** makes one, so "My Great Game!" becomes `MyGreatGame`. You can change it |
| **Location** * | The folder that the game's folder goes into. It starts empty. The button with the folder opens a window to choose it |
| **Include engine intro** | The finished game shows [the engine's intro video](../../../../docs/man/Exporting.md#show-the-engines-intro) when it starts. Any key skips it |
| **Use short intro** | The intro has 4 seconds in place of 15. It appears when **Include engine intro** is checked |
| **Resources** | Files for the game, see below. The number under the word says how many are attached, of 30 |

Fields with * have to be filled in. The boxes grow with the window.

**Create** makes the game's folder inside the location, with a small game that works. That takes about a minute, as with **Make the game**, and the game gets your title, subtitle, author and version. It is pale until the location can be used, and also when the folder has a game already, so nothing is written over.

**Open** shows the game's folder, or the location while the game has no folder yet. That is where you start the agent.

**Copy game generation prompt** puts the prompt on the clipboard. It is pale until the game's folder has a game. If you change the title, subtitle, author, version or the intro after **Create**, the new ones go into the game when you copy. A game that was made another time is not changed: the prompt tells the agent what to set in it. The title screen's letters are only the common English ones, so a title with other letters is also left to the agent.

**Files for the game.** Drop them on the window, or click the box and choose one. The circle with the **i** lists the kinds of files. For each file, say what it is for: an example of the art style, a file to use in the game, music or a sound, a design document, or something else. A note says more, such as "the calm colors". The files are copied into a folder `resources` in the game's folder when you copy the prompt, and the prompt lists them. No file is written over.

- AI agents match an art style only roughly, and most cannot listen to music.
- A game takes PNG and JPG pictures, WAV sounds and `.song` files of the Soundtrack Editor. GIF, BMP, WEBP, MP3, OGG, FLAC, M4A and MIDI files are fine as examples, but a game cannot use them.
- Only add files that you are allowed to use.

## Common Ground

A map of everything that the engine can do, with a small place to try for each part, made of plain blocks and lines. It starts from the source, like SFXEDTR, and the first start builds it. It is made to be copied from. [Its manual](../../../../games/Spaces/docs/man/README.md) explains how to play.

## When something goes wrong

- **The black window stays and shows a problem.** Copy what it says and ask for help with it.
- **A cartridge says that it did not start.** Choose **Copy the details** in the box below the cartridges, and paste them where you ask for help.
- **The shelf does not start a second time.** Close the shelf that is already open first.

## On a Mac

Open the engine's folder, then `start` and `MacOS`, and double-click **Shelf.command**. It does what Shelf.cmd does on Windows, in a Terminal window. Leave that window open while you use the shelf, because closing it closes the shelf.

You need the .NET 11 SDK for Arm64 macOS, and macOS with Apple Silicon. The shelf was started on a real Mac on 2026-12-28, before its file moved to `start/MacOS`.

**The first start of the shelf on a Mac.** A clone made with [GitHub Desktop](https://desktop.github.com) has no problem, so get the engine that way if you can. Files that came as a ZIP from a browser are marked, and macOS says "Apple could not verify" that they are free of malware and does not open them. Then:

1. Double-click the file once, and close the message with **Done**.
2. Open **System Settings**, then **Privacy & Security**, scroll down to **Security** and click **Open Anyway**. The button is there for about an hour after the try.
3. Confirm, with your password if it asks. From then on the file opens with a double-click.

[Apple explains it here](https://support.apple.com/en-us/102445). Do this only for files that you trust, and never turn off the protection as a whole.

***

❰ [Back to the editors](../../../README.md)
