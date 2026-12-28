❰ [Back to the editors](../../README.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>The shelf</h1>

</div>

The shelf shows cartridges. A click on one starts an editor or makes a new game, so you do not have to type any commands.

<div align="center">

  <img src="../img/Shelf.png" alt="The shelf with the cartridges SFXEDTR and Starter" width="720">

</div>

| CONTENTS |
|---|
| [Start it](#start-it) |
| [SFXEDTR](#sfxedtr) |
| [Make a new game](#make-a-new-game) |
| [Make it with an AI agent](#make-it-with-an-ai-agent) |
| [When something goes wrong](#when-something-goes-wrong) |
| [On a Mac](#on-a-mac) |

***

## Start it

Double-click **SHVLCHCK.cmd** in the engine's folder, the one with `Shvlchck.slnx`. A black window shows what happens, and closes when the shelf opens. The first time takes about a minute, because the shelf is built.

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). If it is missing, the black window says so and gives you the address. The first start also downloads SDL3, which opens the window. That needs the internet, once.

The shelf is not a download of its own, because it needs the engine's source.

Use the mouse, or the keyboard: **Tab** goes from one control to the next, **Enter** presses it, and **Escape** goes back to the shelf.

## SFXEDTR

The editor for special effects. It starts from the source, so that what you save goes into the engine's folder. The first start builds it, and the line below the cartridges says so while it works. A second click does not start it twice. [The manual of SFXEDTR](../../SFXEDTR/docs/manual.md) explains the editor.

## Make a new game

Choose the **Starter** cartridge. Give the game a name and say where its folder goes. The page shows the whole path of the game's folder before anything is made, and says at once when a name or a folder cannot be used.

- A name starts with a capital letter, has only the letters A to Z and digits, and does not end in `Game`, such as `StarCatch`.
- The game gets a folder of its own inside the folder you chose. It is never inside the engine's folder, and nothing is written over.

<div align="center">

  <img src="../img/NewGame.png" alt="The page for a new game after it was made" width="720">

</div>

**Make the game** does the same as the [`new` command](../../../docs/man/Command-Line.md#new). Then the shelf builds the game and plays a moment of it without a window, to see that it runs. After that you can:

- **Play it,**
- **Open its folder,** or
- **Make it with an AI agent.**

If the game does not run, it stays in its folder, and **Copy the details** gives you what to send when you ask for help.

## Make it with an AI agent

An AI agent is a program that can change files and run commands on your computer. [This page](../../../docs/man/New-Game-Prompt.md) explains it, and the shelf shows its steps. Write your idea and your name, then choose **Copy the prompt**. **The details** is a larger box, which you can leave empty. Write or paste as much about your game there as you like. Enter begins a new line, and paste it into the agent. The name and both folders are filled in.

<div align="center">

  <img src="../img/AgentPage.png" alt="The page about AI agents, with the fields for the idea, the details and who made it" width="720">

</div>

## When something goes wrong

- **The black window stays and shows a problem.** Copy what it says and ask for help with it.
- **A cartridge says that it did not start.** Choose **Copy the details**, and paste them where you ask for help.
- **The shelf does not start a second time.** Close the shelf that is already open first.

## On a Mac

Double-click **SHVLCHCK.command** in the engine's folder. It does what SHVLCHCK.cmd does on Windows, in a Terminal window. Leave that window open while you use the shelf, because closing it closes the shelf.

You need the .NET 11 SDK for Arm64 macOS, and macOS with Apple Silicon. If you got the folder as a ZIP from the website, macOS may refuse to open the file the first time. Open **System Settings**, then **Privacy & Security**, and click **Open Anyway**. The shelf was started on a real Mac on 2026-12-28.

***

❰ [Back to the editors](../../README.md)
