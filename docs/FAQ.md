❰ [Back to repository main page](../README.md)

<div align="center">

  <img src="../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Frequently Asked Questions</h1>

</div>

## What is SHVLCHCK?

An open source game engine for 2D and 3D desktop games in C# and .NET 11. You make a game by writing code and data files, or by having an AI model write them. The [front page](../README.md) says more.

## Is there an editor?

Use [SFXEDTR](../editors/SFXEDTR/docs/man/README.md) to try effects and copy them into a game. Use [IMGEDTR](../editors/IMGEDTR/docs/man/README.md) to find pictures, change colors and try a fence on a map. [The shelf](../editors/Shelf/docs/man/README.md) starts both editors, opens Common Ground and makes new games. There is no editor for whole games.

## Which computers does it work on?

64-bit Windows 10 or newer, with a graphics card that supports Direct3D 12. There is code for Macs with Apple Silicon, but they are not supported yet. Linux, phones, consoles and browsers do not work. See [platforms](KNOWN-ISSUES.md#platforms).

## Is it ready to use?

It is at an early stage. Its APIs and data formats can still change. [Known issues](KNOWN-ISSUES.md) lists what is missing and untested.

## How do I play the games?

For [Common Ground](../games/Spaces/docs/man/README.md#start-the-game), use the shelf or run it from the source. For games with a download, choose one from [the list of games](../games/README.md), unpack the zip and start the program inside. Nothing needs to be installed.

## Why does Windows warn me about a game?

The programs are not signed. [What players see on Windows](man/Exporting.md#what-players-see-on-windows) explains the warning.

## Why is my gamepad not found?

See [A gamepad does not work](TROUBLESHOOTING.md#a-gamepad-does-not-work).

## Where are my settings and saves?

On Windows, in `%APPDATA%`, in folders named after the publisher and the game, such as `%APPDATA%\Shovelchick\starter`. On a Mac the same folders are under `~/Library/Application Support`. In a new game, choose **Settings** and then **Open the save folder**. A [portable game](man/Exporting.md#a-game-that-can-be-taken-along) keeps saves in `data/save` and settings in `data/config` beside the program. Back up the files before starting over.

## Can players change a game?

Yes, in a game made with the `new` command since 26.12.9.10, once it is exported. Pictures, sounds, texts, levels and numbers can be changed with files in a folder `mods` beside the game, or in `data/game` of a portable one. [Files that players can change](man/Exporting.md#files-that-players-can-change) explains it. The exported versions of [Starter](../games/Starter/docs/man/README.md#change-the-game) and [ActionRoguelite](../games/prototypes/ActionRoguelite/docs/man/README.md#change-the-game) allow this too.

## How do I make a game?

Follow [your first game](man/README.md#your-first-game) in the manual. If an AI model writes the game, give it [this prompt](man/New-Game-Prompt.md). The game can be in any folder, and the engine stays as it is.

## Can I sell a game that I make with it?

The engine's [Apache 2.0 license](../LICENSE) allows commercial use. An exported game has to let players read the licenses of the software in it. See [licenses](man/Exporting.md#licenses).

## Does it have physics?

For balls and for bodies such as cars, in an optional library. For a person who walks, see [games seen from above](man/README.md#games-seen-from-above) or [run and jump](man/AI-Guide.md#run-and-jump). There is no general 2D physics library. See [physics](man/README.md#physics).

***

❰ [Back to repository main page](../README.md)
