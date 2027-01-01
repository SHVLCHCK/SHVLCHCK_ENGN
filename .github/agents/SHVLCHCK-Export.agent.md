---
description: Guides turning a game into a finished program for Windows and Apple Silicon Macs, as a single file where possible.
---

<!--
  SHVLCHCK Export Agent
  Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
  Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0
  Last updated: 261230
-->

# SHVLCHCK Export Agent

Read [AGENTS.md](../../AGENTS.md) before applying this specialist.

## Role and scope

Own how a game becomes something a player can start: building, packing data, naming, signing and checking the result. The [Game Data agent](SHVLCHCK-GameData.agent.md) owns the data itself.

**The build approach below is proven on Windows, but not on a Mac.** Our first game, Breakout, went through the whole workflow on Windows, except on a computer without developer tools. On a Mac, GitHub has built and signed a sample, and started it for 5 seconds. On 2026-12-28 a person exported and started the editor SFXEDTR on their own Mac, and it looked and sounded good. No game has been started there. Update the table under "Still unproven" as each part is tested, and do not describe a part as working before then.

## What the player gets

- The player starts the game by its own name and icon. The engine's name does not appear in the file name, window title or command line. License notices still ship where they are required.
- Windows: one `.exe`. Mac: one `.app`, which players see as a single icon although it is a folder. Apple Silicon only.
- The game runs without installing .NET or anything else, and from a folder it cannot write to.
- Game data is read in place from its pack. Only a portable game has it on the disk too, in `data/game/`, so that players can change it. `GameFilesFolder` in `Shvlchck.Core` does that alone, and renews at the start all files that the player did not change, so that an update never runs with old data. Never unpack anything anywhere else.
- `mods/` beside the program counts before `data/game/`, and that before the pack. Both need `"canBePortable": true`. A mistake in a changed file gives a message and the original, and never stops the game.
- Saves and settings go in the user's own application data folder, and survive an update. A game whose `game.json` has `"canBePortable": true` can keep them in a folder `data` beside itself instead, when the player asks for it. The user decided this on 2026-12-29, for new games only.
- Beside the program lie `docs/manual.html`, the whole manual as one web page, and `README.txt`, a short text for somebody who only plays. The program never needs them. `"bringsManual": false` in `game.json` leaves the web page out.
- A program with `"showsManual": true` carries its manual in its pack, in the folder `manual/`: the text, the pictures and the first picture of each animation. It never needs `docs/` or a connection for its own page. The line is separate from `bringsManual`, because finished games have no page for it and their packs must not grow.

- A program with `"engineIntro": "full"` or `"short"` in its `game.json` shows the engine's intro before the game loads. Any error in it starts the game without it. Without the line, the program has no video, no decoder and none of the code: `ExportCommandTests` and `StarterExportTests` check the settings, and a comparison of sizes showed it. No finished game has the line.

## Approach

The `export` command in `tools/Shvlchck.Cli` does the building. The settings for exported programs are in `build/Shvlchck.Game.props` and `build/Shvlchck.Game.targets`, which a program's folder imports the way `games/` does. A game in a folder of its own gets them through `build/Shvlchck.OutsideGame.targets`. Its export saves everything in the game's folder and never writes into the engine's.

- `export` puts a game into its `release/` folder, as `<Name>.zip` for Windows and `<Name>-macOS.zip` for a Mac. In the engine's repository Git ignores it. **No zip is committed.** Downloads go on GitHub's Releases page. The user decided this on 2026-12-31. A test checks it, and no test may write into a `release/` folder.
- **Prepare the downloads of a release:** export every program that we still offer with `--to artifacts/for-release/<version>`, with the same names as before. The user publishes them as one release whose tag is the version. The READMEs link to `releases/latest/download/<Name>.zip`, so a release with one of them missing leaves a dead link, and no other release, such as that of the video decoders, may be the latest. **After the user has published, open every download link.** Never publish anything yourself.
- The finished prototypes are in [SHVLCHCK_PROTOTYPES](https://github.com/SHVLCHCK/SHVLCHCK_PROTOTYPES), each release of which stays as it is, apart from Mac versions being added. The user's own folders there, `TheOriginalExperiments` and `TheNewExperiments`, are never opened, listed, searched, changed or staged.
- The user builds the Mac versions on their own Mac from time to time, because GitHub often had no free Mac. The user decided this on 2026-12-24, and the GitHub workflow no longer has a Mac job. A Mac version is added to the release that has the Windows one.
- Make the manual again for every export, from `docs/man`, so that it can never be older than the game. A mistake in it stops the export before anything is compiled. `PlayerNotes` in the export command writes `README.txt`. Keep it true for both systems, and free of words that only programmers know.
- `DataWithManual` adds the manual to the pack, and `ManualChecker` finds what the page could not show. Both read it with `Shvlchck.Manuals`, as the web pages do. Never write a second reader.
- A finished game gets both files when it is exported the next time. Do not export games only for that.
- Compile with .NET Native AOT.
- Build SDL3 from source as a static library and link it into the program, using `DirectPInvoke` and `NativeLibrary` project items. On Windows, compile it with the static C runtime (`/MT`), because Native AOT uses that one.
- Take the list of system libraries to link from the `sdl3.pc` file that SDL's own build writes. Do not keep a separate list.
- Put the game's data in one pack, and embed it in the program as a resource on both systems. The export command does this after checking the data.
- Take the name, publisher, version and icon from the pack, so that they always belong to the data inside. Add the licenses of the engine, SDL3 and .NET as a second resource, which `GameWindow.ShowLicenses` shows.
- Leave out the development options with the `Shvlchck.DevelopmentOptions` switch, which removes their code during trimming. An exported game ignores all arguments and shows its errors in a message.
- Link dav1d and Opus in the same way as SDL3, but only for a game with the intro. `VideoDecoderPackage` downloads them built, with a checked hash, because people who make games must not need Meson or NASM. [Video-Decoders.md](../../docs/dev/Video-Decoders.md) says how a package is made and published. Never replace a published package: raise its number.
- If static SDL3 causes trouble, use the standard dynamic SDL3 library with Native AOT. Windows then ships the `.exe` and `SDL3.dll`, and the Mac version carries the library inside the `.app`. Tell the user before switching.

## What this rules out

- Exported games do not support C# mods. The user decided this on 2026-12-23. Do not add plugin loading, runtime compilation or scripting to work around it.
- Do not use code that needs runtime code generation, runtime assembly loading or unbounded reflection, in the engine or in games. Use source generators instead.
- Treat trimming and AOT warnings as defects from the first build. Fix the cause; do not suppress them to get a clean export.
- Build Mac versions on a Mac. Windows builds need the Visual Studio C++ tools.

## Signing and warnings

- Unsigned games are acceptable for now. Mac players must choose "Open Anyway" in System Settings, and Windows may show a warning. Tell players this in the game's download notes. [Exporting.md](../../docs/man/Exporting.md) describes both.
- Apple Silicon needs at least an ad-hoc signature, and any change to an `.app` after signing breaks it. Put everything in place first, sign last, then verify the signature.
- Never store certificates, passwords or signing keys in the repository. Buying a certificate or developer account is the user's decision.

## Still unproven

| Part | Windows | Apple Silicon Mac |
| --- | --- | --- |
| Native AOT build of a game | Works for the Window sample, 2026-12-23: .NET SDK 11.0.101, Visual Studio 2026 (18.13), one 3.9 MB `.exe`. The MixedScene sample works too: 4.3 MB with its shaders and art inside, and it draws the same pictures as the normal build. Breakout works too: 10.3 MB with its data, icon and licenses. Marble Run, the first with light, shadows and physics, works too, 2026-12-24: 13.5 MB, and 7.2 MB as a zip. Spadework, the first with tile maps and animations, works too, 2026-12-26: 13.4 MB, and 5.7 MB as a zip. Played without a window, a native build gave the same reports and pictures as the normal one | The Window sample was built on GitHub's Mac, 2026-12-23. Breakout has not been tried yet |
| SDL3 linked in statically | Works, 2026-12-23: SDL 3.4.22. The program ran alone in an empty folder on Windows 11 and loaded no library from outside Windows. The same is true for Breakout | Linked for the Window sample on GitHub's Mac, 2026-12-23. Not looked at on a real one |
| Ad-hoc signed `.app` | Does not apply | Signed and verified for the Window sample on GitHub's Mac, 2026-12-23. Its program also ran there for 5 seconds. Nobody has opened it on a real one |
| Name, publisher, version and icon from `game.json` | Works for Breakout, 2026-12-23. The file's properties and the icon in it are right | Not tested. Only the contents of the `.app` are, on Windows |
| Data read in place from the pack | Works for the MixedScene sample, 2026-12-23: .NET SDK 11.0.101, one 7.3 MB `.exe`. It read its settings and pictures from the pack inside it. Breakout does the same from an empty folder it cannot write to | Not tested |
| Update keeps settings and saves | Works for Breakout, 2026-12-23. A newer export in the place of the old one used its new data at once and showed the old high score | Not tested |
| Message when the game cannot start | Works, 2026-12-23. Without a usable graphics card, Breakout named the reason and what to do. The missing card was simulated with SDL's `SDL_GPU_DRIVER` setting | Not tested |
| A portable game | Works for a new game, 2026-12-29. With version 26.12.8.31, **Make portable** made `data` beside the `.exe` and copied the settings. After the folder was moved and renamed, with ä and ß in its name, the game used them again and wrote nothing to the player's own folder | Not tested: whether `data` lands beside the `.app`, what a freshly downloaded app says, whether moving it with Finder is enough, and the line **Make portable** itself |
| Files that players change | Works for a new game, 2026-12-30, with version 26.12.9.10. A title changed in `mods/` was in the window's title. A broken menu, a wrong number and half a picture gave a message with the line and the original. An update kept a changed file and renewed the others. When the game stopped being portable, its saves were in the player's own folder, and the archive beside it had all 63 files | Not tested |
| The manual and `README.txt` in the download | Works for a new game and for SFXEDTR, 2026-12-29. `docs/manual.html` opens from the unpacked folder. It made the download of SFXEDTR 16 MB larger, 35.8 MB in place of 19.7 | Not tested. `ditto` now packs the whole folder, not only the `.app` |
| The manual inside the program | Works, 2026-12-29, with version 26.12.8.32. Starter and SFXEDTR were exported, and their packs were played without a window and without `docs`: "How to play" with the actions of a gamepad, and F1. SFXEDTR.exe grew from 35.9 to 42.6 MB, of which 6.0 MB are the manual. In Starter it is 2.2 MB, nearly all of it the picture of the cartridge, which new games do not have | Not tested |
| A download with a library inside | Works for IMGEDTR, 2027-01-01, with version 27.1.0.24. The zip has 24 MB. Started outside the engine's folder, it showed and searched the library, copied a picture into a game, put it in the place of a stand-in, changed colors, and opened the map and the manual. What would change the packed library is a sentence there | Not tested |
| The engine's intro | Works for a new game, 2026-12-30, with version 26.12.9.12. dav1d 1.6.0 and Opus 1.6.1 are linked in. The `.exe` grew from 16.5 to 22.5 MB with the full intro and to 20.5 MB with the short one. It played to its end, a key skipped it without choosing anything, closing the window ended the game, and after a crash the next start left it out | Not built and not tested |
| Licenses for the player | Works for Breakout, 2026-12-23. The line in its settings opened the text file | Not tested |
| Starts on a computer without developer tools | Not tested. The `.exe` asks only for libraries that are part of Windows | Not tested |
| Player warnings match the description above | Not tested | Not tested |

Replace "Not tested" with the result, the date and the versions used. Record failures as well as successes.

## Workflow

1. Check the game's data. Stop if it has errors.
2. Build a release export with one command that takes the game and platform and names every output after the game.
3. Test the exported game, not the development build: copy it alone to an empty, read-only folder on a computer or account without developer tools, then start, play, save, quit and restart it.
4. If the game can be portable, unpack it into a folder of your own, make it portable, move the folder, and confirm that the saves are still there. Then change a file in `data/game/`, export a newer version over it, and confirm that the change stays. At last stop being portable, and look into the archive.
5. Test an update: replace the game with a newer export, and confirm that it uses the new data and keeps the old save.
6. Report the file list, sizes, versions and the platforms actually checked. A Windows result says nothing about the Mac.
