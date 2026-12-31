❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Exporting a game</h1>

</div>

Exporting turns a game into one program that players start by its own name. They need neither .NET nor anything else, and the engine's name does not appear unless the game shows it. A game made with `new` includes its manual both inside the game and as a web page. You can choose each copy separately.

**Windows is tested. On a Mac, only the editor SFXEDTR has been exported and started, on 2026-12-28. No game has been started on a real Mac yet.**

| CONTENTS |
|---|
| [What you need](#what-you-need) |
| [Export](#export) |
| [What is in the zip](#what-is-in-the-zip) |
| [Name, version and icon](#name-version-and-icon) |
| [A game that can be taken along](#a-game-that-can-be-taken-along) |
| [Files that players can change](#files-that-players-can-change) |
| [Show the engine's intro](#show-the-engines-intro) |
| [Licenses](#licenses) |
| [What differs from the development build](#what-differs-from-the-development-build) |
| [Before you give it to players](#before-you-give-it-to-players) |
| [What players see on Windows](#what-players-see-on-windows) |
| [What players see on a Mac](#what-players-see-on-a-mac) |

***

## What you need

A Windows game is exported on Windows, and a Mac game on a Mac with Apple Silicon. Besides the .NET 11 SDK you need:

- **On Windows:** Visual Studio with **Desktop development with C++**.
- **On a Mac:** Apple's command line tools (`xcode-select --install`) and [CMake](https://cmake.org/download).

## Export

In the folder of a game that has [a folder of its own](README.md#where-a-game-can-be), run this:

```sh
dotnet run --project engine -- export .
```

For a game in the engine's `games/` folder, run this in the engine's folder:

```sh
dotnet run --project tools/Shvlchck.Cli -- export games/prototypes/Breakout
```

The command first checks the game's data and its manual, and any problem stops it. It then packs the data, compiles the game and puts the data inside. The first export also downloads and builds SDL3, which can take a few minutes.

| System | Result |
|---|---|
| Windows | `games/prototypes/Breakout/release/Breakout.zip` |
| macOS | `games/prototypes/Breakout/release/Breakout-macOS.zip` |

A game with a folder of its own has its zip in `release/` there. Its export never writes into the engine's folder: it uses the SDL3 that the engine has already built, or builds one in the game's `artifacts/`.

A release folder that has no Mac zip yet has a `Where-is-the-MacOS-version.md` instead, which asks visitors to check back later. Delete it when you add the Mac zip.

To keep the zip out of the game's folder, such as for GitHub's Releases page, add `--to` and another folder. Zips there are not a part of the repository:

```sh
dotnet run --project tools/Shvlchck.Cli -- export games/prototypes/ActionRoguelite --to artifacts/release
```

A new export replaces the zip for its system. Give players only this zip. The zips in `games/` are part of the repository, so that visitors find each game next to its source, and Git keeps every version that is ever committed. Commit a new one only when it is worth its size. Newer games are on the Releases page instead. `artifacts/publish/` has files for finding the cause of a crash, which players do not need.

## What is in the zip

| File | What it is |
|---|---|
| `Fixin'.exe`, or `Fixin'.app` on a Mac | The game. It needs none of the other files |
| `docs/manual.html` | The whole manual as one web page with its pictures inside. It opens in every browser, also without a connection |
| `README.txt` | How to start the game, and where its saves and settings are. It is for somebody who only wants to play |

The command makes the manual anew each time from the `.md` files in the game's `docs/man/`. [What such a file can have](Command-Line.md#manual) is on the page about the tool. If `docs/man/README.md` is missing, the command skips the web page and says so. With `"showsManual": true` the missing file stops the export.

The manual makes the download larger by about the size of its pictures. To leave the web page out, add this line to `game.json`:

```json
"bringsManual": false
```

The page **How to play** inside the game is something else, and has a line of its own:

```json
"showsManual": true
```

With it, the export puts the manual into the program: its text, its pictures, and the first picture of each animation. The game can then always show it, also without a connection and when the folder `docs` is gone. The program grows by about the size of these pictures. New games have this line. [The manual inside the game](AI-Guide.md#the-manual-inside-the-game) says how a game shows it.

`README.txt` always comes along. It takes everything it says from `game.json` and the page for settings, so there is nothing to write. The games in `games/` get both files when they are exported the next time.

## Name, version and icon

They come from the game's `data/game.json`:

| Value | Where players see it |
|---|---|
| `title` | The file's name, the window's title and the file's properties. Characters that a file name cannot have are left out |
| `publisher` | The file's properties, and the folder with the player's saves |
| `version` | The file's properties |
| `icon` | The program's icon. It names a PNG of 1024 by 1024 pixels in the data folder, such as `"art/icon.png"`. It can be left out, and then the system shows a plain icon |

The program also says which version of the engine made it, such as `Made with SHVLCHCK 26.12.8.8`. Windows shows it in the file's properties, under **Details**, as **Legal trademarks**. A Mac app has it in its `Info.plist`, as `SHVLCHCKEngineVersion`. The export does this by itself.

Do not change `publisher` or `id` after players have the game. Their saves are in a folder with these names, so the game would no longer find them.

## A game that can be taken along

Players often want to take a game with them, such as on a USB stick. A game made with the `new` command can do that. It then keeps the player's files in a folder `data` beside itself. This line in `game.json` allows it:

```json
"canBePortable": true
```

The line **Make portable** on [the page for settings](AI-Guide.md#a-page-for-settings) does everything with one click. You can also make an empty folder `data` beside the exported game. At the next start, if you already have saves or settings in your own folder, choose **Copy them** to take them along or **Start anew** to leave them there and begin with an empty folder.

| Folder | What is in it |
|---|---|
| `data/save/` | Saved games |
| `data/config/` | Settings, and the player's keys |
| `data/game/` | All files of the game that [players can change](#files-that-players-can-change) |

Here is what happens then:

- Files are copied and never moved. The player's own folder keeps all it had.
- **Stop being portable** goes back in this order: it copies the saves and settings to the player's own folder, packs `data` into an archive beside the game, such as `data-2026-12-30.zip`, compares every file in it with the folder, and only then deletes the folder. If other saves are in the own folder by now, the game asks before it replaces them.
- The archive has everything that was in `data`, also files that somebody else put there. To be portable with all of it again, close the game, delete a newer `data` if there is one, and unpack the archive into a folder `data` beside the game.
- If something fails before the archive is complete, such as a full disk or a file that another program has open, `data` stays and the game goes on being portable.
- To take the game along, the player copies the whole folder. To install a new version, they replace only the program.
- Two different games cannot use the same `data`, so each game needs a folder of its own. The game says so.

The game cannot be portable everywhere. The page for settings then says why, and what to do:

| Where the game is | What the player does |
|---|---|
| Still inside the zip, or in the system's folder for temporary files | Unpack it to a folder of their own |
| In a folder where nothing can be written, such as `C:\Program Files`, or on a write-protected stick | Move the game to a folder that belongs to them |
| On a Mac, just downloaded | Quit the game, move it to another folder with Finder, and start it again |

The last one is a protection of macOS. It starts a downloaded app from a hidden folder until somebody has moved it with Finder. Nothing beside the app can be found from there. A game that has a `data` folder but cannot write to it says so at the start, and uses the player's own folder that time.

**This works on Windows. Nobody has tried it on a Mac yet.**

## Files that players can change

Every game that can be portable also lets players change its files: pictures, sounds, songs, texts, levels, the story and all numbers. The line `canBePortable` is enough, and your code needs nothing for it. Only the C# code and the shaders stay inside the program.

The game looks for each file in this order and takes the first one:

| Place | When it counts |
|---|---|
| 1. `mods/` beside the game | Whenever a player makes this folder, also in a game that is not portable |
| 2. `data/game/` beside the game | In a portable game. The game writes all its files there, so this is also where players see what there is |
| 3. Inside the program | Always. Without the other two, a game uses the values that it was exported with |

To change a file, a player edits it in `data/game/`, or puts only the changed one into `mods/` with the same name and folder. `mods/art/hero.png` counts instead of `art/hero.png`. The change is there at the next start.

**A mistake never stops the game.** It shows a message with the file, and with the line when it is a text file, and uses the next place in the table for this file. If the files only do not fit together, the game begins again without them.

**What happens with other files:**

- A new file, which the game does not have, is used when a changed file names it, or when the game lists all files of a folder, such as its levels. Otherwise nothing happens.
- A name with other capital letters than the game's own is not used, and a message says how to write it.
- Notes such as `README.txt` do no harm.
- In a changed `game.json`, `id` and `publisher` must stay, because the saves are kept under them.

**An update** replaces only the program. At its first start, a portable game compares `data/game/` with a list of what it wrote there itself, `data/game-files.txt`. It keeps the files that the player changed and renews all others. A deleted file comes back as the original. If a kept file no longer fits the new version, that is a mistake like any other.

**When nothing can be written beside the game,** `mods/` still works, because it is only read. A portable game says that it cannot write, and uses its own files and the player's own folder that time.

Results in lists of best scores are the same with and without changed files. Players cannot change the C# code, and there is no page that turns changes on and off. Two games in one folder would share `mods/`, so each game needs a folder of its own.

> **Careful:** Everything in the game's data can be read by players, also the end of the story. Never put a password or a key there.

The finished games in `games/prototypes/` do not have this. To leave it out of a new game, remove `canBePortable`. The game can then not be portable either.

## Show the engine's intro

A game can start with the engine's intro, a video with sound. This line in `game.json` turns it on:

```json
"engineIntro": "full"
```

| Value | What players see | The program grows by | The download grows by |
|---|---|---|---|
| `"full"` | The whole intro, 15 seconds | 6.0 MB | 5.2 MB |
| `"short"` | Its end, 4 seconds | 4.0 MB | 3.2 MB |
| No line | Nothing. The game starts at once | Nothing | Nothing |

On the shelf's page **Create a new game**, **Include engine intro** and **Use short intro** write the line for you.

- **It plays at every start of an exported game,** before the title screen. Any key, mouse button or button of a gamepad skips it, and that press does nothing in the game.
- **It follows the player's settings:** the main volume and the volume of the music, silence in the background, and full screen.
- **It never keeps a game from starting.** When something is wrong with it, the game starts without it. If a game ends while the intro plays, because of a crash or because somebody stopped it, the intro stays out until the game has another `version`.
- **While you make the game, it does not play.** To see it, start the game with `--intro`:

```sh
dotnet run --project src -- --intro
```

The first export with the intro also downloads the two libraries that play it. [The command `decoders`](Command-Line.md#decoders) does that alone, for `--intro`. If the download is not published yet, the command says so, and how to build the libraries yourself.

**On a Mac, the intro has not been tried yet.**

## Licenses

An exported game contains the engine, SDL3 and parts of .NET. With [the engine's intro](#show-the-engines-intro), it also contains dav1d and Opus. Their licenses ask you to pass their notices on, so the export command puts all of them in the game.

The game must offer a way to read them. Call `ShowLicenses()` on the window that `Load` gets as `devices.Window`. It opens the texts in the player's text program. Fixin' has a **Licenses** line in its settings, and a game made with the `new` command has one on its title screen. The command cannot notice when a game leaves this out.

If your game uses pictures, sounds or fonts by other people, put each license into the game's data as `<name>-license.txt`, such as `fonts/roboto-license.txt`. The export command adds all of them to the texts. Whether a license allows what you do with it is still yours to find out.

## What differs from the development build

- It reads its own data from inside the program. Only [a portable game](#a-game-that-can-be-taken-along) has them in a folder beside itself too, so that [players can change them](#files-that-players-can-change).
- It has only the shaders that its own system reads. A game run from the source has those for Windows and for a Mac.
- It ignores all options, such as `--headless`, `--record`, `--play` and `--intro`.
- Only an exported game shows [the engine's intro](#show-the-engines-intro) by itself, when it has one.
- Settings and saves are in `%APPDATA%` on Windows and in `~/Library/Application Support` on a Mac, in folders named after the publisher and the game's `id`. Only [a portable game](#a-game-that-can-be-taken-along) writes next to itself. The licenses are written to the temporary folder when the player asks for them.
- When it cannot start, or an error ends it, it shows a message. The message says what the player can do and has the error text for you.

A new version replaces the old file. It uses its own data at once, and the player's settings, saves and changed files stay.

## Before you give it to players

1. Raise `version` in `game.json`, and export.
2. Unpack the zip in another folder, better still on another computer, and play it. If you included the web page, open `docs/manual.html` too.
3. Put it over an older version, and check that your settings and saves are still there.
4. Bring `docs/man/README.md` in the game's folder up to date before you export. It explains the game and its controls to players, and becomes the page **How to play** and the manual in the zip.
5. Tell players what the game needs, and which warning to expect. The next two sections have the facts.

| System | Needs |
|---|---|
| Windows | 64-bit Windows 10 or newer, and a graphics card with Direct3D 12 |
| macOS | macOS 14 or newer on Apple Silicon. Intel Macs do not work |

## What players see on Windows

The game is not signed, because a certificate costs money. This part comes from the documents of Microsoft and has not been tried with Fixin'.

- **"Windows protected your PC"** can appear when the file was downloaded. The player clicks **More info**, then **Run anyway**. Windows can stop showing it once many people have downloaded the same file. Every new version is a new file and starts again. [Microsoft explains it here](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation).
- **Smart App Control**, which is on for some Windows 11 computers, can block the game completely. It has no exception for a single program. [Microsoft's answers are here](https://support.microsoft.com/windows/smart-app-control-faq-285ea03d-fa88-4d56-882e-6698afdb7003). Do not ask players to turn off protection for your game.

## What players see on a Mac

The game has only the free kind of signature that Apple Silicon requires, which does not say who made it. This part comes from Apple's documents and has not been tried with Fixin'.

1. The player opens the game. macOS refuses and says "Apple could not verify" that it is free of malware. The player closes the message.
2. In **System Settings** they choose **Privacy & Security**, scroll down to **Security** and click **Open Anyway**. The button is there for about an hour after the attempt.
3. They confirm with their password. From then on the game opens normally.

This happens to files that a browser downloaded. Tell players these steps with your download, and never tell them to turn off the protection as a whole.

Holding Control while clicking the game no longer gets around this since macOS 15. [Apple explains the steps here](https://support.apple.com/en-us/102445).

Give players the `.zip` as the export command made it. Unpacking and packing it again on another system can lose the information that the program may be run.

***

❰ [Back to repository main page](../../README.md)
