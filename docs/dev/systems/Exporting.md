❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Exporting</h1>

</div>

Exporting turns a game into one program with its own name and icon. Players do not need .NET or the engine. The commands around it make, check, run and pack games. The manual of a game becomes web pages and a page inside the game.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `tools/Shvlchck.Cli` | All commands: `setup`, `new`, `check`, `run`, `export`, `manual` and more | |
| `Shvlchck.Manuals` | Reads a manual and its pages, for menus, editors and the commands | `Core` |
| `Shvlchck.Videos` | Plays the engine's intro. It has no public types | `Audio`, `Core` |

## Public names

`GameManual` in Manuals. For a game, `GameStart.IsExported` and `GameWindow.ShowLicenses` in [Engine](Engine-Base.md) belong here too.

## Decisions that hold

**The program**

- **`check` runs first,** and any mistake in the data stops the export.
- **One file:** native code with SDL3 built in, and the game's data as a pack inside. The pack is read in place and never unpacked, so a new version never runs with old data.
- **Only the shaders of its own system are inside.** A new game has about 13 MB.
- **`game.json` names the game,** its version, publisher and icon. The first release of a game is 1.0.0.
- **Blocks and plain sounds that stand in for real ones give a warning,** and the export goes on. [New games](New-Games.md) has what counts as one.
- **An extra file that the program would need stops the export.** So does a link in the manual to a file that is not there.
- **Windows versions are built on Windows and Mac versions on a Mac.** A Mac needs macOS 14 or newer. Players choose *Open Anyway*, because the programs are not signed.
- **Each game must offer its licenses itself,** with `ShowLicenses`.
- **Downloads are on GitHub's Releases page and never in the repository.** Every release has all downloads with the same names, because `releases/latest/download/` leads to the newest one. `export --to <folder>` chooses where the zip goes.

**Portable games and files beside the game**

- **`"canBePortable": true` lets a player keep everything beside the game.** Settings go into `data/config/`, saved games into `data/save/`. `data/game.txt` says whose folder it is.
- **Files are copied, read back, and only then used.** Nothing is deleted without a yes. It is refused inside a zip or a temporary folder.
- **`data/game-files.txt` has checksums,** so the game can tell its own files from those that a player changed.

**Manuals**

- **One reader for the web page, the page in the game and the page in an editor.** GitHub decides what is right. Unknown Markdown is an error with file and line.
- **A web page is one file without JavaScript.**
- **`bringsManual` and `showsManual` are two switches,** because a game can bring a manual without a page for it.
- **`docs/html/` is compared with the manuals only when the version ends in 0.**

**The intro**

- **`"engineIntro"` turns it on.** No other game has any of its files. It makes a program 4 to 6 MB larger.
- **The sound leads and the picture follows.** Any press skips it.
- **A note, `engine-intro-running.txt`, is there while it plays.** After a crash, the game starts without the intro.
- **The two decoders are a download of their own,** the release `video-decoders-1`. [Video decoders](../Video-Decoders.md) says how to build them.

**A game in a folder of its own**

- **`engine-folder.txt` says where the engine is.** Such a game never changes the engine, and has its own `artifacts/engine/`.
- **`new` writes `engine-version.json`,** which is never changed.

## What is still weak

- Nobody has started an exported game on a real Mac.
- No warning when a game never offers its licenses. No signing. The program holds the paths of the folders it was built in.
- Two games in one folder share `mods/`.
- A manual shows only the first picture of a GIF, and no JPEG. It cannot be searched, and it is in one language.
- Games cannot play videos of their own.
- csb has not judged the intro yet.

## Read next

- The manuals [Exporting](../../man/Exporting.md) and [Command line](../../man/Command-Line.md), and [Export](../../man/AI-Guide.md#export) in the guide
- [The rules for exporting](../../../.github/agents/SHVLCHCK-Export.agent.md), and [Development](../DEVELOPMENT.md#export-a-program)

**History:** steps 2, 8, 38b, 101, 102, 112, 113, 126, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
