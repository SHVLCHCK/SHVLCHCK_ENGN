❰ [Back to the manual](README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Let an AI agent make a game</h1>

</div>

You tell an AI agent what game you want, and it makes it with SHVLCHCK, in a folder of its own on your computer. You do not have to write code, and you do not need to have used an AI agent before.

| CONTENTS |
|---|
| [What an AI agent is](#what-an-ai-agent-is) |
| [Programs that can do it](#programs-that-can-do-it) |
| [What you need](#what-you-need) |
| [From nothing to a game](#from-nothing-to-a-game) |
| [Without the shelf](#without-the-shelf) |
| [The prompt](#the-prompt) |
| [Choosing special effects](#choosing-special-effects) |
| [Choosing pictures](#choosing-pictures) |
| [What it asks for on the way](#what-it-asks-for-on-the-way) |
| [How to go on](#how-to-go-on) |
| [Keep a version that works](#keep-a-version-that-works) |
| [When it is stuck, or says it is done although it is not](#when-it-is-stuck-or-says-it-is-done-although-it-is-not) |
| [When the engine lacks something](#when-the-engine-lacks-something) |
| [An example](#an-example) |
| [Example: a mini golf game](#example-a-mini-golf-game) |
| [What you get](#what-you-get) |
| [A manual that is good to read on a screen](#a-manual-that-is-good-to-read-on-a-screen) |
| [What the AI agent cannot do](#what-the-ai-agent-cannot-do) |

***

## What an AI agent is

A chat in a browser only talks: it can write code, but you have to copy it into files and run it yourself. An **AI agent** is a program on your computer that can also read and change files in the folders you give it, and run commands. So it writes the game, builds it, looks at the result and corrects its own mistakes, and asks you when it may do something.

## Programs that can do it

These are some, listed by name. We recommend none of them. Most cost money, at least when you use them a lot, and what is free changes often, so look at their own pages.

| Program | Where to start |
|---|---|
| Antigravity, by Google | [antigravity.google/download](https://antigravity.google/download/) |
| Claude Code, by Anthropic | [The desktop app](https://code.claude.com/docs/en/desktop-quickstart) |
| Codex, by OpenAI | [openai.com/codex](https://openai.com/codex/) |
| Cursor, which now also calls itself Grok Build | [cursor.com/download](https://cursor.com/download) |
| GitHub Copilot in Visual Studio Code | [Copilot in VS Code](https://code.visualstudio.com/docs/copilot/overview) |

Choose a version that runs on your computer, such as a desktop app. One that works only in the browser or on a server cannot reach your folders.

## What you need

- 64-bit Windows 10 or newer, with a graphics card that supports Direct3D 12. [A Mac](#on-a-mac) may work too.
- The [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). The SDK is what builds programs. The "runtime" alone is not enough.
- An internet connection, at least the first time.
- One of the AI agents above.
- Only to make a file for other players: Visual Studio with **Desktop development with C++**. [Exporting a game](Exporting.md#what-you-need) has the details.

## From nothing to a game

The [shelf](../../editors/Shelf/docs/man/README.md) is a small program of the engine with cartridges. It makes a game for you, and fills in the prompt.

1. Get the engine: on [its page](https://github.com/SHVLCHCK/SHVLCHCK_ENGN), choose **Code** and then **Download ZIP**, and unpack it into a folder of your choice.
2. Install the .NET 11 SDK, if you do not have it, and double-click **start/Windows/Shelf.cmd** (on a Mac, **start/MacOS/Shelf.command**) in the engine's folder. The shelf opens.
3. On the shelf, choose **Use an AI Agent** and fill in the form. A title, an author, a version, a filename and a location are enough. To try it with a finished idea, press **Example game**. With **Include engine intro**, your finished game shows [the engine's intro video](Exporting.md#show-the-engines-intro) when it starts.
4. Press **Create**. The shelf makes a nearly empty game that already works, which takes about a minute. Then choose **Copy game generation prompt**.
5. Install an AI agent, and open the folder of your new game in it. The shelf's **Open** button shows that folder.
6. Paste the prompt into the agent, and let it work. It asks when it may do something.
7. Play your game: ask the agent to start it.
8. Say what should be different, one thing at a time, and play again.

Windows may warn you about Shelf.cmd, because it came from the internet. If you got it from the page above, choose **More info** and then **Run anyway**.

## Without the shelf

Get the engine and the .NET 11 SDK as in steps 1 and 2, and install an AI agent. Make an empty folder for your game, outside the engine's folder, and open it in the agent. Give the agent access to the engine's folder too. Then copy [the prompt](#the-prompt), fill in the lines at the top and paste it. The agent makes the game itself. Files for the game, such as pictures, go into a folder `resources` in the folder of the game.

Getting the engine with [Git](https://git-scm.com) works as well, and makes it easy to get new versions later:

```sh
git clone https://github.com/SHVLCHCK/SHVLCHCK_ENGN
```

### On a Mac

The shelf was started on a real Mac on 2026-12-28, before its file moved to **start/MacOS/Shelf.command**. Nobody has made a game this way on a Mac yet, so expect problems. A Terminal window opens with the shelf. Leave it open while you use the shelf.

You need the .NET 11 SDK for Arm64 macOS, and macOS with Apple Silicon.

**The first start of the shelf on a Mac.** A clone made with [GitHub Desktop](https://desktop.github.com) has no problem, so get the engine that way if you can. Files that came as a ZIP from a browser are marked, and macOS says "Apple could not verify" that they are free of malware and does not open them. Then:

1. Double-click the file once, and close the message with **Done**.
2. Open **System Settings**, then **Privacy & Security**, scroll down to **Security** and click **Open Anyway**. The button is there for about an hour after the try.
3. Confirm, with your password if it asks. From then on the file opens with a double-click.

[Apple explains it here](https://support.apple.com/en-us/102445). Do this only for files that you trust, and never turn off the protection as a whole.

## The prompt

The shelf fills this in for you. By hand, fill in the lines at the top, from **THE GAME** to **Folder for the game**, and leave out the lines that you have nothing for. Leave the rest as it is, because the AI agent takes the name and the folder from there. **Engine intro** is about [a short video of the engine](Exporting.md#show-the-engines-intro) that a finished game can show when it starts.

```text
Make a game with the SHVLCHCK game engine.

THE GAME: <a sentence or two about what the player does, or leave the blank out and write that you want to be asked>

DESCRIPTION: <how you win or lose, 2D or 3D, how it should look and feel, the controls and anything else, in as many lines as you like, or delete this line>

RESOURCES: <one line for each file in the folder "resources": its name, what it is for and anything to know about it, or delete this line>

Title: <the name that players see>
Subtitle: <a line under the title, or delete this line>
Made by: <the name that players see as the maker>
Version: <the version of the game, such as 1.0.0.0>
Engine intro: <full, short or none>
Name: <GameName> (the name of its folder and program: starts with a capital letter, only letters and digits)
Folder of the engine: <the folder that has the file Shvlchck.slnx>
Folder for the game: <a folder outside the engine's folder, new or with this game in it>

SETUP:
1. If the folder for the game has no game in it yet, run this once in the engine's folder. If the game is already there, do not run it:
   dotnet run --project tools/Shvlchck.Cli -- new <GameName> "<folder for the game>"
   The game is nearly empty then. If it should have music, a list of best times or a village with somebody who walks around, add that at the end, such as: --with music,best-times,pictures
2. From then on, run all commands in the game's folder.
3. In src/data/game.json, "title" is the Title above, "publisher" is Made by and "version" is Version. The title screen, in src/data/menus.json, shows the Title, and the Subtitle if there is one. Change what differs.
   If the Engine intro above is full or short, the same file has the line "engineIntro" with that word, such as "engineIntro": "full". If it is none, the file has no such line. After that, leave it as it is, and build no intro of your own for the engine.
4. Read the game's AGENTS.md, and all of docs/man/AI-Guide.md and docs/man/Engine-Systems.md in the engine's folder, before writing code. Do not guess names from other engines.
5. If a build says that SDL3 is missing, run this once: dotnet run --project engine -- setup
6. Do not write a fight, a quest, a bag, cards, cars or anything like that from nothing. Common Ground has a small working place for each system of the engine. Run this in the game's folder to list them:
   dotnet run --project engine -- add
   Then copy the ones that are closest to what this game needs, such as:
   dotnet run --project engine -- add fights/from-above
   Each works right away, with its tests. Read the page that the command names, and put the places together into this game, as "Take places from Common Ground" in the AI guide says. Take out what the game does not need.
7. The game has a page for settings, src/data/settings-page.json. Keep it, and add a line for everything else that players can set, as "A page for settings" in the AI guide shows. Lines of the engine that the game does not need are left out. Keep "canBePortable" in src/data/game.json too.
8. The game has a page on which players choose their own keys and buttons. Keep it. When the actions in src/data/input.json change, change "keys" in src/data/menus.json to match, and the texts that name keys, in the look.json that AGENTS.md names. Where a text names a key, ask for it with start.Controls.GetName, as the AI guide shows.

ONLY THE ENGINE'S SYSTEMS:
The game uses only systems that the engine has. Never build a missing one yourself.
- A system is something that other games could use too, with other names, numbers and pictures. Examples: fighting (health, damage, weapons), enemies that notice, follow or attack, inventories, upgrades, quests, shops and money, experience and skills, crafting, computer drivers.
- A rule makes this one game itself, and you write it. Examples: how points count, how many lives there are, when somebody wins, when and where the next star falls, a ghost that goes back and forth and costs a life when touched, what one card does.
- If you are not sure which of the two something is, it is a system.
- Parts that draw count too, such as a map with fences that join, hearts, the bar of a boss, or a battle that is shown step by step. The engine has these. Only the pictures and the data files are the game's.
Do this before you write any code:
1. List every system that the game needs, also those that the description only implies.
2. Look for each one in docs/man/Engine-Systems.md in the engine's folder. A system that is not on that page is missing.
3. If the engine has all of them, show the list and go on.
4. If one is missing, STOP. Write no code, not even for the other parts. Tell the user which system is missing, suggest a version of the game that works without it, and fill in the request from that page. Then end your turn and wait for the user's answer.
This also holds when the description asks for the system, when it would be small or only for this game, and when you would give it another name. Do not copy it from the games in the engine's folder: some have older systems of their own that the engine does not have. Only Common Ground there is made to be copied from, because all of its systems are the engine's. The command `add` copies its places.
It holds for every later wish too, such as "add enemies", and when you notice only halfway that a system is missing.
When you are done, list every system that is in the game's own code, or say that there is none.

SPECIAL EFFECTS:
The engine has a library of finished effects with sounds: hits, things that break, explosions, fire, magic, damage numbers, rewards, weather, water, scene changes and more. Use it. Do not build an effect that it already has.
1. List all effects. Run this in the engine's folder:
   dotnet run --project tools/Shvlchck.Cli -- effects
2. Before you write code, make a list of the moments in the game that deserve an effect, such as a hit, something that breaks, points, a win and a loss, and choose one for each. Effects that the description names come first.
3. Copy each one into the game, also from the engine's folder:
   dotnet run --project tools/Shvlchck.Cli -- effects <effect> "<folder for the game>"
4. Play it as "Play an effect from the library" in docs/man/AI-Guide.md shows, with its sound, shake and flash.
- Something that breaks must fall into pieces of itself, not vanish behind particles. "Break, dissolve and change the picture" in the same guide shows how.
- Do not use everything at once. Small things get small effects, and the player must always see what is going on.
- If an effect is missing, use the closest one and say so at the end.

PICTURES:
The engine has a library of pictures for any game: people, animals, houses, plants, a fence, things and grounds, in pixel art and as cartoons. Look there before you draw anything.
1. List them. Run this in the engine's folder. docs/man/Pictures.md there shows what they look like:
   dotnet run --project tools/Shvlchck.Cli -- pictures
2. Choose one style for the whole game, pixel art or cartoon, that fits the description. Pictures that the description or RESOURCES name come first.
3. Copy each one into the game, also from the engine's folder. The command then says how the game shows it:
   dotnet run --project tools/Shvlchck.Cli -- pictures <picture> "<folder for the game>"
4. Show it as "Pictures from the library" and "A picture instead of a block" in docs/man/AI-Guide.md say. Write no reader for its pieces and no code for fences that join: the engine has both.
- Reserved pictures are the main characters of other games. Leave them alone, unless the description asks for one by its name.
- Draw a picture of your own only if nothing in the library fits, in the same style, and say at the end which ones you drew. If a program draws it, keep the program in the game's folder.
- The places from Common Ground are made of blocks and plain sounds. This lists what is left of them, and a finished game has none. Run it in the game's folder:
  dotnet run --project engine -- placeholders

RULES:
- The files that are listed under RESOURCES are in the folder "resources" of the game. Look at each one before you begin, and use it only for what it says. Draw in the style of an example of the art style as closely as the engine allows. Copy a file to be used in the game into src/data: the engine reads PNG and JPG pictures, WAV sounds and .song files, and no MP3 or OGG. If you cannot open, hear or use a file, say so at the end.
- The engine is read-only. If it has a bug, do not work around it by changing the engine. Say what is wrong, and suggest a simpler way for the game.
- Do not add packages or other libraries, and do not copy code or art from other projects.
- Keep speeds, sizes, colors and texts in the game's data files.
- Do not commit or push.

HOW TO WORK:
- Begin only when no system is missing, or when the user has answered.
- Start with the smallest version that can be played, then add one thing at a time.
- After each change, use the "run" command with written input, and look at the screenshots and the state it prints.
- Write tests for the rules, and use the "check" command after changing data.

WHEN YOU ARE DONE:
- Run the game's tests and "check".
- Run "placeholders", and say which blocks and plain sounds are left and why.
- Bring docs/man/README.md up to date, for somebody who only plays. The game shows it under "How to play", one page for each heading with ##, and an export also puts it into the download as a web page. Keep pages short, name every key, and leave out what only programmers need. "check" finds what the page cannot show.
- Then say how to play it, which values change how it feels, what you could not check, and what you missed in the engine.
- List every system that is in the game's own code, or say that there is none.
- List which effect plays at which moment.
- List the pictures from the library that the game uses, and those that you drew.
```

To get a file for other people too, add this line at the end: `Then export the game, and say where the file is.`

## Choosing special effects

The AI agent picks effects that fit your game. To choose them yourself, open SFXEDTR, look around, and name the ones you like in the description: "Bricks of glass break with Shattering glass, and every hit shows a Damage number." To change one, edit it in SFXEDTR and copy it into your game.

## Choosing pictures

The AI agent looks in [the library of pictures](Pictures.md) first, which has people, animals, houses, plants, a fence, things and grounds. To choose them yourself, look at that page and name the ones you like in the description: "The hero is the villager child, and the red house stands at the lake."

- **Choose one style,** pixel art or cartoon. The two do not fit into one game.
- **The main characters of our own games are Reserved.** The agent leaves them alone unless you ask for one.
- **The agent draws a picture of its own only if nothing in the library fits.** You can also give it pictures that you made or may use.

## What it asks for on the way

Agents ask before they do something that could matter. Read what it wants to do. If you do not understand it, ask it to say it in simple words first.

**Usually fine to allow:**

- Reading files in the game's folder and in the engine's folder.
- Changing and adding files in the game's folder.
- Running `dotnet` commands, which build, test and play the game.
- Downloading what .NET needs for the first build.

**Say no:**

- **Any change in the engine's folder.** The engine is shared by all your games. If the agent says it is needed, ask it to do the game without it.
- Deleting or changing files outside the game's folder.
- Installing other programs or libraries that you did not ask for.
- Sending your files anywhere, such as uploading or publishing.
- Turning off protections of your computer, or asking for your passwords.

Some programs can be set to do everything without asking. Leave that off at first.

## How to go on

Ask for one thing at a time, and play after each. Say what you do, what you see, and what you want instead.

Good requests:

- "The basket is too slow when I hold the arrow key. Make it about twice as fast."
- "When a star lands in the basket, make a short, high sound and show a small spark where it was caught."
- "Add a second kind of star that falls faster and counts three points. It should be gold, and rare."
- "After the game ends, show a list of my five best scores with the new one marked, and keep it after I close the game."

Too vague: **"Make it more fun."** The agent cannot play your game, so it has to guess what you mean. Say what felt boring instead, such as "after a minute nothing changes any more, so make the stars fall faster over time."

## Keep a version that works

Before you ask for something big, keep a copy of the game as it is now. Close the game, copy the whole folder of your game, and give the copy a name such as `StarCatch before the second level`. If the next change goes wrong, go back to the copy, or ask the agent to compare the two. If you know Git, a commit does the same.

## When it is stuck, or says it is done although it is not

- **It says it works, but it does not.** Tell it exactly what you did, what you saw and what you expected. "I pressed the space bar on the title screen and nothing happened" helps much more than "it is broken".
- **There is an error message.** Copy the whole message and paste it. Do not describe it.
- **It tries the same thing again and again.** Ask it to stop, explain what it has tried and what it is unsure about, and suggest a simpler way.
- **It goes in circles or forgets what you said.** Start a new conversation in the same folder. The game has an `AGENTS.md` that tells it how things work.
- **Things got worse.** Go back to the copy that [worked](#keep-a-version-that-works).
- **It wants to change the engine.** Say no, and ask it to say what is missing.

## When the engine lacks something

The AI agent compares your game with [what the engine has](Engine-Systems.md) before it writes code. If your game needs something that is missing, such as a shop or an inventory, it stops and tells you. You can then:

- **Choose the version without it** that the AI agent suggests.
- **Ask us for it.** The AI agent fills in [a short text](Engine-Systems.md#ask-for-a-missing-system) that you can send us as [an issue on GitHub](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/issues).

It should not build the missing system inside your game. If it does so anyway, stop it. At the end it lists every system that it wrote itself, and there should be none.

## An example

The lines at the top could look like this:

```text
THE GAME: You steer a basket along the bottom of the screen and catch falling stars.

DESCRIPTION:
Each star is a point. Three missed stars end the game.
2D, a calm night sky, slow at first and then faster. Left and right arrow keys, or A and D.

Title: Star Catch
Made by: Robin's Games
Version: 1.0.0.0
Engine intro: none
Name: StarCatch
Folder of the engine: C:\Games\SHVLCHCK_ENGN
Folder for the game: C:\Games\StarCatch
```

## Example: a mini golf game

A larger one, with special effects. The shelf has a button that fills it in, **Example game**. Without the shelf, copy these lines over the ones of the same name in [the prompt](#the-prompt), and write the lines that are not here yourself.

```text
THE GAME: A 3D mini golf game. Putt a ball through six small holes in as few strokes as you can, past walls, sand, water and a windmill.

DESCRIPTION:
The course: six holes, each on its own green with low wooden walls around it, played one after the other. Each has a par and one new idea: a straight line, a corner to bounce around, a slope, a sand trap, a pond with a narrow bridge, and last a windmill with a doorway. In the doorway a gate slides shut and open in time with the blades. The blades are only drawn and never touch the ball, so only the gate blocks it. The holes are data files, so that I can change them and add more.

A turn: the arrow keys or the left stick of a gamepad aim, and a line shows the direction. Hold Space or the gamepad's A button, and the power goes up and down. Let go to putt. With the mouse, drag back from the ball and let go. The next stroke begins when the ball lies still.

Rules: every putt is a stroke. A ball that rolls over the hole slowly enough drops in, and a fast one jumps over it. Sand stops the ball quickly. A ball in the water or off the course goes back to where it was hit, and costs one more stroke. After ten strokes the hole ends. A score card shows par and strokes for each hole and the total. Keep the five best totals. After the last hole, a page shows the list with the new place marked, and "Best rounds" on the title screen shows it too.

Look and feel: bright, friendly and a bit like a toy. Short green grass, warm wooden walls, a blue pond, a red flag in each hole, a blue sky with a few clouds and a light breeze. The camera looks down at an angle, follows the ball, and Q and E or the right stick turn it. The ball clicks when it is hit and knocks when it touches a wall, harder or softer with its speed.

Special effects, with their sounds:
- A putt: small-hit.
- A hard bounce off a wall: splinters. A hit against the sliding gate: metal-hit.
- Landing in sand: dust-cloud.
- Falling into water: small-splash.
- The ball drops in: confetti if the strokes are par or fewer, small-pop if they are more.
- A hole in one: victory, with its word changed to HOLE IN ONE!
- One stroke or more under par, but no hole in one: level-up, with its word changed to UNDER PAR.
- From one hole to the next: closing-circle, around the ball.
- The end of the course: finale.
Small things stay small, and the ball and the aim line are always easy to see.

Title: Windmill Greens
Subtitle: Six holes and one windmill
Name: WindmillGreens
```

## What you get

Everything about your game is in its own folder:

| Path | What it is |
|---|---|
| `src/` | The game: its code, and its data in `src/data/` |
| `tests/` | The tests of its rules |
| `docs/man/README.md` | How to play it. The game shows it under **How to play**, and in the zip for players it is also the web page `docs/manual.html` |
| `AGENTS.md` | What an AI model must know to work on it. Many find it by themselves, so you can also ask for changes later without this page |
| `engine-folder.txt` | Where the engine is. This is the only line to change when you move the engine |
| `engine/` and the other files | They connect the game to the engine. Leave them as they are |
| `resources/` | The files that you gave for the game, if any |
| `release/` | The zip for players, after an export. It has the game, its manual and a short text on how to start |
| `artifacts/` | What builds and test runs make. You can delete it at any time |

Open a terminal in the game's folder to use it yourself:

```sh
dotnet run --project src
dotnet test
dotnet run --project engine -- check .
dotnet run --project engine -- run . --steps 120 --screenshots end
dotnet run --project engine -- export .
```

The first one plays the game. [The command line tool](Command-Line.md) explains the others. Building the game needs the engine's folder, but the zip for players does not.

## A manual that is good to read on a screen

Players read `docs/man/README.md` inside the game, often with a gamepad and from a sofa. Ask for these:

- **A few words at the top** about what the game is and how it is won. They are the first page.
- **A main heading, with `##`, for each thing that a player looks up,** such as Controls, Rules and Tips. Each one becomes a page and a line in the list of contents, so it needs a short and clear name.
- **Short pages.** What fits on one screen is read. A long page scrolls.
- **Tables with two to four narrow columns.** A wider one is shown as a list of small blocks when the text is large.
- **The keys of a new player.** The game adds a table with the keys that this player has now at the top of the page **Controls**.
- **Pictures as PNG or JPG, only where they help.** They make the game larger. Of an animation, only the first picture is seen.
- **Few links to web pages.** The game has to open a browser for them, and asks before it does.

## What the AI agent cannot do

- **Without the internet**, it cannot get the engine, and the first build of a game cannot download SDL3 and the packages that .NET needs for tests and exports. Once a game was built, tested and exported on your computer, all of this also works offline.
- **Without access to the engine's folder**, it can neither read the guide nor build anything. It should stop and ask you for access. If it starts to write code from memory instead, stop it, because the names will be wrong.
- **It cannot see the game move, hear it or feel how it plays.** It looks at single pictures and at numbers. Play the game yourself, and say what to change.
- **It cannot add what the engine does not have.** [What the engine has](Engine-Systems.md) lists the systems, and [the guide](AI-Guide.md#what-the-engine-does-not-have) smaller things, such as 3D models from other programs.

***

❰ [Back to the manual](README.md)
